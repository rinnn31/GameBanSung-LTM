using GunGi.Network.Packets;
using GunGunAZ.GameCore.Data;
using GunGunAZ.Network;
using GunGunAZ.Network.Packets;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GunGunAZ.GameCore {
    public class GameClient {
        private NetEndpoint _endpoint;

        public PlayerInfo[] LobbyPlayers { get; private set; }
        public List<PlayerInfo> IngamePlayers { get; private set; }
        public MatchStarterInfo StarterInfo { get; private set; }
        public string SelectedMapId { get; private set; }
        public bool IsHost { get; private set; }
        public string HostPlayerName { get; private set; }
        public PlayerInfo ClientPlayer { get; private set; }

        public event Action Connected;
        public event Action<string> Disconnected;

        public event Action JoinAccepted;
        public event Action<int, PlayerInfo> PlayerJoined;
        public event Action<string> PlayerLeft;
        public event Action<string> MapChanged;
        public event Action<int> GameStarting;
        public event Action GameCountdownAborted;

        public event Action GameStarted;
        public event Action<PlayerSnapshot[]> GotSnapshot;
        public event Action<string, string, int, Vector2> PlayerRespawned;
        public event Action<string, string, int> PlayerDied;
        public event Action<string, Projectile[], int> PlayerFired;
        public event Action<string, uint, int> PlayerHit;
        public event Action<string, string, int> PlayerLoadout;
        public event Action<Crate> CrateSpawned;
        public event Action<uint> CrateCollected;

        private uint _lastServerTick = 0;

        public void Connect(string host, int port, PlayerInfo player) {
            if (IsRunning()) {
                Debug.LogError("Client đã kết nối đến 1 server rồi, không thể kết nối thêm");
                return;
            }

            LiteNetTransport transport = new LiteNetTransport(GameConfig.ConnectionKey, GameConfig.MaxPlayer);
            _endpoint = new NetEndpoint(transport);

            _endpoint.PeerConnected += (id) => {
                Connected?.Invoke();
                _endpoint.Send(id, new C2SJoinRoomPacket() { Player = player });
            };
            _endpoint.PeerDisconnected += (id, reason) => { Disconnected?.Invoke(reason); };

            _endpoint.Subscribe<S2CJoinAcceptedPacket>((id, packet) => HandleJoinAccepted(id, packet, player));
            _endpoint.Subscribe<S2CPlayerJoinedPacket>(HandlePlayerJoined);
            _endpoint.Subscribe<S2CPlayerLeftPacket>(HandlePlayerLeft);

            _endpoint.Subscribe<S2CMapChangedPacket>(HandleMapChanged);
            _endpoint.Subscribe<S2CGameStartingPacket>((id, packet) => GameStarting?.Invoke(packet.SecondsToStart));
            _endpoint.Subscribe<S2CGameCountdownAbortedPacket>((id, packet) => GameCountdownAborted?.Invoke());
            _endpoint.Subscribe<S2CGameStartedPacket>(HandleGameStarted);
            _endpoint.Subscribe<S2CSnapshotPacket>(HandleSnapshot);
            _endpoint.Subscribe<S2CPlayerRespawnedPacket>((id, packet) => PlayerRespawned?.Invoke(packet.PlayerName, packet.WeaponId, packet.Ammo, packet.SpawnPos));
            _endpoint.Subscribe<S2CPlayerDiedPacket>((id, packet) => PlayerDied?.Invoke(packet.PlayerName, packet.DamagedSource, packet.RemainingLives));
            _endpoint.Subscribe<S2CPlayerFiredPacket>((id, packet) => PlayerFired?.Invoke(packet.PlayerName, packet.Projectiles, packet.RemainingBullets));
            _endpoint.Subscribe<S2CPlayerHitPacket>((id, packet) => PlayerHit?.Invoke(packet.PlayerName, packet.ProjectileId, packet.HitStreak));
            _endpoint.Subscribe<S2CPlayerLoadoutPacket>((id, packet) => PlayerLoadout?.Invoke(packet.PlayerName, packet.WeaponId, packet.Ammo));
            _endpoint.Subscribe<S2CCrateSpawnedPacket>((id, packet) => CrateSpawned?.Invoke(packet.Crate));
            _endpoint.Subscribe<S2CCrateCollectedPacket>((id, packet) => CrateCollected?.Invoke(packet.CrateId));

            transport.StartClient();
            transport.Connect(host, port);
        }

        public void Close() {
            _endpoint.Close();
            _endpoint = null;

            LobbyPlayers = null;
            SelectedMapId = null;
            IsHost = false;
            HostPlayerName = null;
            ClientPlayer = null;
        }

        public int Port => _endpoint.Transport.GetLocalPort();

        public bool IsRunning() => _endpoint != null && _endpoint.Transport.IsRunning;

        public void Update() {
            _endpoint?.Poll();
        }

        #region Server To Client
        private void HandleJoinAccepted(int peerId, S2CJoinAcceptedPacket packet, PlayerInfo player) {
            LobbyPlayers = packet.Players;
            SelectedMapId = packet.SelectedMapId;

            ClientPlayer = player;
            HostPlayerName = packet.HostPlayerName;
            IsHost = packet.IsHost;

            JoinAccepted?.Invoke();
        }

        private void HandlePlayerJoined(int peerId, S2CPlayerJoinedPacket packet) {
            LobbyPlayers[packet.PlayerSlotIdx] = packet.Player;

            PlayerJoined?.Invoke(packet.PlayerSlotIdx, packet.Player);
        }

        private void HandlePlayerLeft(int peerId, S2CPlayerLeftPacket packet) {
            for (int i = 0; i < LobbyPlayers.Length; i++) {
                if (LobbyPlayers[i].PlayerName.ToLower() == packet.PlayerName.ToLower()) {
                    LobbyPlayers[i] = null;
                    PlayerLeft?.Invoke(packet.PlayerName);
                }
            }
        }

        private void HandleMapChanged(int peerId, S2CMapChangedPacket packet) {
            SelectedMapId = packet.NewMapId;

            MapChanged?.Invoke(SelectedMapId);
        }

        private void HandleGameStarted(int peerId, S2CGameStartedPacket packet) {
            _lastServerTick = 0;
            SelectedMapId = packet.MapId;
            IngamePlayers = packet.Players.ToList();
            StarterInfo = packet.StarterInfo;
            GameStarted?.Invoke();
        }

        private void HandleSnapshot(int peerId, S2CSnapshotPacket packet) {
            if (packet.Tick <= _lastServerTick) return;
            _lastServerTick = packet.Tick;

            GotSnapshot?.Invoke(packet.PlayerSnaps);
        }

        #endregion

        #region Client To Server
        public void SendChangeMap(int delta) {
            if (IsHost) {
                _endpoint.SendToAll(new C2SChangeMapPacket() { Delta = delta });
            }
        }

        public void SendStartGame() {
            if (IsHost) {
                _endpoint.SendToAll(new C2SStartGamePacket());
            }
        }

        public void SendInput(InputState state, bool force = false) {
            _endpoint.SendToAll(
                new C2SInputPacket() { State = state }, 
                force ? LiteNetLib.DeliveryMethod.ReliableOrdered : LiteNetLib.DeliveryMethod.Unreliable
            );
        }

        public void SendReady() {
            _endpoint.SendToAll(new C2SSceneReadyPacket());
        }

        #endregion
    }
}
