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
        public bool[] PlayerInLobbyStatus { get; private set; }
        public List<PlayerInfo> IngamePlayers { get; private set; }
        public MatchStarterInfo StarterInfo { get; private set; }
        public string SelectedMapId { get; private set; }
        public bool IsHost { get; private set; }
        public string HostPlayerName { get; private set; }
        public PlayerInfo ClientPlayer { get; private set; }
        public string LastDisconnectedReason { get; private set; }

        public bool AllPlayersInLobby {
            get {
                if (LobbyPlayers == null || PlayerInLobbyStatus == null) return false;
                for (int i = 0; i < LobbyPlayers.Length; i++) {
                    if (LobbyPlayers[i] != null && !PlayerInLobbyStatus[i]) {
                        return false;
                    }
                }
                return true;
            }
        }

        public event Action Connected;
        public event Action<string> Disconnected;

        public event Action JoinAccepted;
        public event Action<int, PlayerInfo> PlayerJoined;
        public event Action<string> PlayerLeft;
        public event Action LobbyStatusChanged;
        public event Action<string> MapChanged;
        public event Action<int> GameStarting;
        public event Action GameCountdownAborted;

        public event Action GameStarted;
        public event Action<string> GameEnded;
        public event Action<PlayerSnapshot[]> GotSnapshot;
        public event Action<string, string, int, Vector2> PlayerRespawned;
        public event Action<string, string, int> PlayerDied;
        public event Action<string, Projectile[], int> PlayerFired;
        public event Action<string, uint, int> PlayerHit;
        public event Action<string, string, int> PlayerLoadout;
        public event Action<Crate> CrateSpawned;
        public event Action<uint> CrateCollected;
        public event Action<Mine> MineSpawned;
        public event Action<uint> MineExploded;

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
                LastDisconnectedReason = null;
            };
            _endpoint.PeerDisconnected += (id, reason) => {
                NetEndpoint disconnectedEndpoint = _endpoint;
                _endpoint = null;

                disconnectedEndpoint?.Close();

                CleanupState();
                LastDisconnectedReason = reason;
                Disconnected?.Invoke(reason);
            };

            _endpoint.Subscribe<S2CJoinAcceptedPacket>((id, packet) => HandleJoinAccepted(id, packet, player));
            _endpoint.Subscribe<S2CPlayerJoinedPacket>(HandlePlayerJoined);
            _endpoint.Subscribe<S2CPlayerLeftPacket>(HandlePlayerLeft);
            _endpoint.Subscribe<S2CPlayerLobbyStatusPacket>(HandlePlayerLobbyStatus);

            _endpoint.Subscribe<S2CMapChangedPacket>(HandleMapChanged);
            _endpoint.Subscribe<S2CGameStartingPacket>((id, packet) => GameStarting?.Invoke(packet.SecondsToStart));
            _endpoint.Subscribe<S2CGameCountdownAbortedPacket>((id, packet) => GameCountdownAborted?.Invoke());
            _endpoint.Subscribe<S2CGameStartedPacket>(HandleGameStarted);
            _endpoint.Subscribe<S2CGameEndedPacket>((id, packet) => GameEnded?.Invoke(packet.WonPlayer));
            _endpoint.Subscribe<S2CSnapshotPacket>(HandleSnapshot);
            _endpoint.Subscribe<S2CPlayerRespawnedPacket>((id, packet) => PlayerRespawned?.Invoke(packet.PlayerName, packet.WeaponId, packet.Ammo, packet.SpawnPos));
            _endpoint.Subscribe<S2CPlayerDiedPacket>((id, packet) => PlayerDied?.Invoke(packet.PlayerName, packet.DamagedSource, packet.RemainingLives));
            _endpoint.Subscribe<S2CPlayerFiredPacket>((id, packet) => PlayerFired?.Invoke(packet.PlayerName, packet.Projectiles, packet.RemainingBullets));
            _endpoint.Subscribe<S2CPlayerHitPacket>((id, packet) => PlayerHit?.Invoke(packet.PlayerName, packet.ProjectileId, packet.HitStreak));
            _endpoint.Subscribe<S2CPlayerLoadoutPacket>((id, packet) => PlayerLoadout?.Invoke(packet.PlayerName, packet.WeaponId, packet.Ammo));
            _endpoint.Subscribe<S2CCrateSpawnedPacket>((id, packet) => CrateSpawned?.Invoke(packet.Crate));
            _endpoint.Subscribe<S2CCrateCollectedPacket>((id, packet) => CrateCollected?.Invoke(packet.CrateId));
            _endpoint.Subscribe<S2CMineExplodedPacket>((id, packet) => MineExploded?.Invoke(packet.MineId));
            _endpoint.Subscribe<S2CMineSpawnedPacket>((id, packet) => MineSpawned?.Invoke(packet.Mine));

            transport.StartClient();
            transport.Connect(host, port);
        }

        public void Close() {
            if (_endpoint != null) {
                _endpoint.Close();
                _endpoint = null;
            }
            CleanupState();
        }

        private void CleanupState() {
            LobbyPlayers = null;
            PlayerInLobbyStatus = null;
            IngamePlayers = null;
            StarterInfo = null;
            SelectedMapId = null;
            IsHost = false;
            HostPlayerName = null;
            ClientPlayer = null;
        }

        public int Port => _endpoint != null ? _endpoint.Transport.GetLocalPort() : -1;

        public bool IsRunning() => _endpoint != null && _endpoint.Transport.IsRunning;

        public void Update() {
            _endpoint?.Poll();
        }

        #region Server To Client
        private void HandleJoinAccepted(int peerId, S2CJoinAcceptedPacket packet, PlayerInfo player) {
            LobbyPlayers = packet.Players;
            PlayerInLobbyStatus = new bool[LobbyPlayers.Length];
            for (int i = 0; i < LobbyPlayers.Length; i++) {
                PlayerInLobbyStatus[i] = LobbyPlayers[i] != null;
            }

            SelectedMapId = packet.SelectedMapId;
            ClientPlayer = player;
            HostPlayerName = packet.HostPlayerName;
            IsHost = packet.IsHost;

            JoinAccepted?.Invoke();
        }

        private void HandlePlayerJoined(int peerId, S2CPlayerJoinedPacket packet) {
            if (LobbyPlayers == null) return;

            LobbyPlayers[packet.PlayerSlotIdx] = packet.Player;
            if (PlayerInLobbyStatus != null) {
                PlayerInLobbyStatus[packet.PlayerSlotIdx] = true;
            }

            PlayerJoined?.Invoke(packet.PlayerSlotIdx, packet.Player);
            LobbyStatusChanged?.Invoke();
        }

        private void HandlePlayerLeft(int peerId, S2CPlayerLeftPacket packet) {
            if (LobbyPlayers == null) return;

            for (int i = 0; i < LobbyPlayers.Length; i++) {
                if (LobbyPlayers[i] != null && LobbyPlayers[i].PlayerName.Equals(packet.PlayerName, StringComparison.OrdinalIgnoreCase)) {
                    LobbyPlayers[i] = null;
                    if (PlayerInLobbyStatus != null) {
                        PlayerInLobbyStatus[i] = false;
                    }
                    PlayerLeft?.Invoke(packet.PlayerName);
                    LobbyStatusChanged?.Invoke();
                    break;
                }
            }
        }

        private void HandlePlayerLobbyStatus(int peerId, S2CPlayerLobbyStatusPacket packet) {
            if (LobbyPlayers == null || PlayerInLobbyStatus == null) return;

            for (int i = 0; i < LobbyPlayers.Length; i++) {
                if (LobbyPlayers[i] != null && LobbyPlayers[i].PlayerName.Equals(packet.PlayerName, StringComparison.OrdinalIgnoreCase)) {
                    PlayerInLobbyStatus[i] = packet.IsInLobby;
                    LobbyStatusChanged?.Invoke();
                    break;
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

            if (PlayerInLobbyStatus != null) {
                for (int i = 0; i < PlayerInLobbyStatus.Length; i++) {
                    PlayerInLobbyStatus[i] = false;
                }
            }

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
            if (IsHost && IsRunning()) {
                _endpoint.SendToAll(new C2SChangeMapPacket() { Delta = delta });
            }
        }

        public void SendStartGame() {
            if (IsHost && IsRunning() && AllPlayersInLobby) {
                _endpoint.SendToAll(new C2SStartGamePacket());
            }
        }

        public void SendInput(InputState state, bool force = false) {
            if (!IsRunning()) return;

            _endpoint.SendToAll(
                new C2SInputPacket() { State = state },
                force ? LiteNetLib.DeliveryMethod.ReliableOrdered : LiteNetLib.DeliveryMethod.Unreliable
            );
        }

        public void SendReady() {
            if (IsRunning()) {
                _endpoint.SendToAll(new C2SSceneReadyPacket());
            }
        }

        public bool ReturnToLobby() {
            if (!IsRunning() || LobbyPlayers == null || ClientPlayer == null) {
                return false;
            }

            if (PlayerInLobbyStatus != null) {
                for (int i = 0; i < LobbyPlayers.Length; i++) {
                    if (LobbyPlayers[i] != null && LobbyPlayers[i].IsSamePlayer(ClientPlayer)) {
                        PlayerInLobbyStatus[i] = true;
                        break;
                    }
                }
            }

            _endpoint.SendToAll(new C2SReturnToLobbyPacket());
            return true;
        }

        public void LeaveToMenu() {
            if (IsHost && GameManager.Instance.Server.IsRunning()) {
                GameManager.Instance.Server.Stop();
            }
            Close();
        }

        public void KickPlayer(string playerName) {
            if (IsHost && HostPlayerName != playerName) {
                _endpoint.SendToAll(new C2SKickPlayerPacket() { PlayerName = playerName });
            }
        }

        public void AddBot() {
            if (IsHost) {
                _endpoint.SendToAll(new C2SAddBotPacket());
            }
        }
        #endregion
    }
}