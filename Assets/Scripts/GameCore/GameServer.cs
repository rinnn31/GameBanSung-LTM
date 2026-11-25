using Cysharp.Threading.Tasks;
using GunGi.Network.Packets;
using GunGunAZ.GameCore.Data;
using GunGunAZ.GameCore.Match;
using GunGunAZ.Network;
using GunGunAZ.Network.Packets;
using GunGunAZ.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GunGunAZ.GameCore {
    public  class GameServer {
        private enum GamePhase : byte { Lobby, MainGame }

        private NetEndpoint _endpoint;
        private Dictionary<int, PlayerInfo> _connectionMappings = new Dictionary<int, PlayerInfo>();
        private int _hostId;


        private volatile GamePhase _phase = GamePhase.Lobby;
        private volatile bool _isCountdown = false;
        private ReadyCounter _readyCounter;

        private PlayerInfo[] _lobbyPlayers = new PlayerInfo[GameConfig.MaxPlayer];
        private List<PlayerInfo> _ingamePlayer = new List<PlayerInfo>();

        private int _selectedMapIndex = 0;
        private MatchController _matchController;
        private uint _tick = 0;

        public bool Start() {
            if (IsRunning()) {
                Debug.LogError("Server đang chạy, không thể chạy thêm 1 server mới");
                return false;
            }

            LiteNetTransport transport = new LiteNetTransport(GameConfig.ConnectionKey, GameConfig.MaxPlayer);
            _endpoint = new NetEndpoint(transport);

            _endpoint.PeerDisconnected += HandleClientDisconnected;

            _endpoint.Subscribe<C2SJoinRoomPacket>(HandleJoinRoomPacket);
            _endpoint.Subscribe<C2SChangeMapPacket>(HandleChangeMap);
            _endpoint.Subscribe<C2SStartGamePacket>(HandleHostStartGame);
            _endpoint.Subscribe<C2SInputPacket>(HandleInputPacket);
            _endpoint.Subscribe<C2SSceneReadyPacket>(HandleReadyPacket);

            _phase = GamePhase.Lobby;
            _connectionMappings.Clear();
            _selectedMapIndex = 0;
            for (int i = 0; i < _lobbyPlayers.Length; i++) {
                _lobbyPlayers[i] = null;
            }
            _ingamePlayer.Clear();

            return transport.StartServer(0);
        }

        public void Stop() {
            _endpoint.Close();
            _endpoint = null;
        }

        public bool IsRunning() => _endpoint != null && _endpoint.Transport.IsRunning;

        public int GetServerPort() {
            if (_endpoint != null) {
                return _endpoint.Transport.GetLocalPort();
            } else return -1;
        }

        public void Update(float dt) {
            _endpoint?.Poll();

            if (_phase == GamePhase.MainGame && _matchController != null) {
                _matchController.Update(dt);
                _tick++;

                List<PlayerSnapshot> playerSnapshots = _matchController.GetAllPlayerSnapshots();
                if (playerSnapshots != null && playerSnapshots.Count > 0) {
                    _endpoint.SendToAll(new S2CSnapshotPacket() { Tick = _tick, PlayerSnaps = playerSnapshots.ToArray() }, LiteNetLib.DeliveryMethod.Unreliable);
                }
            }
        }

        #region Client Packet Handler
        private void HandleClientDisconnected(int peerId, string reason) {
            if (!_connectionMappings.ContainsKey(peerId)) {
                return;
            }

            _endpoint.SendToAll(new S2CPlayerLeftPacket() { PlayerName = _connectionMappings[peerId].PlayerName });

            // Nếu game đang đếm ngược bắt đầu thì huỷ
            if (_phase == GamePhase.Lobby && _isCountdown) {
                _isCountdown = false;

                _endpoint.SendToAll(new S2CGameCountdownAbortedPacket());
            }
            if (_matchController != null) {
                _matchController.RemovePlayer(_connectionMappings[peerId].PlayerName);
            }
        }

        private void HandleJoinRoomPacket(int id, C2SJoinRoomPacket packet) {
            PlayerInfo player = packet.Player;

            if (_phase != GamePhase.Lobby || _isCountdown) {
                _endpoint.Disconnect(id, "Phòng đang chơi rồi");
                return;
            }
            if (_lobbyPlayers.Any(p => p != null && p.IsSamePlayer(player))) {
                _endpoint.Disconnect(id, "Tên đã có người trong phòng sử dụng");
                return;
            }
            if (_lobbyPlayers.All(p => p != null)) {
                _endpoint.Disconnect(id, "Phòng đầy người");
                return;
            }

            bool isHost = false;
            int slotId = 0;
            for (int i = 0; i< _lobbyPlayers.Length; i++) {
                if (_lobbyPlayers[i] == null) {
                    if (i == 0) {
                        isHost = true;
                    }
                    _lobbyPlayers[i] = player;
                    slotId = i;
                    break;
                }
            }
            _connectionMappings[id] = player;

            _endpoint.Send(id, new S2CJoinAcceptedPacket() { 
                Players = _lobbyPlayers, 
                SelectedMapId = GameManager.Instance.MapDatas.Elements[_selectedMapIndex].Id, 
                HostPlayerName = _connectionMappings[_hostId].PlayerName,
                IsHost = isHost

            });
            foreach (var i in _connectionMappings.Keys) {
                if (_connectionMappings[i] != player) {
                    _endpoint.Send(i, new S2CPlayerJoinedPacket() { Player = player, PlayerSlotIdx = (byte)slotId });
                }
            }
        }

        private void HandleChangeMap(int id, C2SChangeMapPacket packet) {
            if (id != _hostId || !_connectionMappings.ContainsKey(id) || _phase != GamePhase.Lobby || _isCountdown) return;

            List<MapData> maps = GameManager.Instance.MapDatas.Elements;
            _selectedMapIndex = (_selectedMapIndex + packet.Delta + maps.Count) % maps.Count;

            _endpoint.SendToAll(new S2CMapChangedPacket() { NewMapId = maps[_selectedMapIndex].Id });
        }
    
        private void HandleHostStartGame(int id, C2SStartGamePacket packet) {
            if (_hostId != id || _phase != GamePhase.Lobby || _isCountdown || _connectionMappings.Count < 1) return;

            _phase = GamePhase.Lobby;
            _isCountdown = true;

            _endpoint.SendToAll(new S2CGameStartingPacket() { SecondsToStart = GameConfig.SecondsToStart });
            UniTask.RunOnThreadPool(async () => {
                try {
                    int totalTime = GameConfig.SecondsToStart * 1000;
                    while (totalTime > 0) {
                        if (!_isCountdown) return;

                        int delta = Math.Min(totalTime, 200);
                        await UniTask.Delay(delta);
                        totalTime -= delta;
                    }

                    await StartGame();

                } catch (Exception e) {
                    Debug.Log(e);
                }
            });
        }

        private void HandleInputPacket(int peerId, C2SInputPacket packet) {
            if (_phase != GamePhase.MainGame || _matchController == null) return;

            PlayerInfo playerInfo = _connectionMappings[peerId];
            if (playerInfo == null) return;

            for (int i = 0; i < _ingamePlayer.Count; i++) {
                if (_ingamePlayer[i] == playerInfo) {
                    _matchController.HandlePlayerInput(playerInfo.PlayerName, packet.State);
                }
            }
        }

        private void HandleReadyPacket(int peerId, C2SSceneReadyPacket packet) {
            if (_readyCounter != null) {
                _readyCounter.MarkReady(_connectionMappings[peerId].PlayerName);
            }
        }
        #endregion

        private async UniTask StartGame() {
            foreach (PlayerInfo p in _lobbyPlayers) {
                if (p != null) {
                    _ingamePlayer.Add(p);
                }
            }
            _readyCounter = new ReadyCounter(_ingamePlayer.Select(p => p.PlayerName).ToList());

            MapData map = GameManager.Instance.MapDatas.Elements[_selectedMapIndex];

            _matchController = new MatchController(_ingamePlayer.Select(p => p.PlayerName).ToList(), map);
            _matchController.PlayerRespawned += HandlePlayerRespawned;
            _matchController.PlayerDied += HandlePlayerDied;
            _matchController.PlayerFired += HandlePlayerFired;
            _matchController.PlayerHit += HandlePlayerHit;
            _matchController.PlayerLoadout += HandlePlayerLoadout;
            _matchController.CrateSpawned += HandleCrateSpawned;
            _matchController.CrateCollected += HandleCrateCollected;

            _endpoint.SendToAll(new S2CGameStartedPacket() {
                Players = _ingamePlayer.ToArray(),
                StarterInfo = _matchController.GetStarterInfo(),
                MapId = map.Id
            });

            // Chờ tất cả client sẵn sàng hoặc timeout và có ít nhất 1 client sẵn sàng
            await _readyCounter.WaitForAllReady(TimeSpan.FromSeconds(5));
            _readyCounter = null;

            _phase = GamePhase.MainGame;
        }

        private void HandleCrateCollected(uint crateId) {
            _endpoint.SendToAll(new S2CCrateCollectedPacket() { CrateId = crateId });
        }

        private void HandleCrateSpawned(Crate crate) {
            _endpoint.SendToAll(new S2CCrateSpawnedPacket() { Crate = crate });
        }

        private void HandlePlayerLoadout(string playerName, string weaponId, int ammo) {
            foreach (var conn in _connectionMappings) {
                _endpoint.Send(conn.Key, new S2CPlayerLoadoutPacket() {
                    PlayerName = playerName,
                    WeaponId = weaponId,
                    Ammo = playerName == conn.Value.PlayerName ? ammo : 0, // Người chơi chỉ biết số đạn còn lại của bản thân
                });
            }
        }

        private void HandlePlayerHit(string playerName, uint projectileId, int hitStreak) {
            _endpoint.SendToAll(new S2CPlayerHitPacket() {
                PlayerName = playerName,
                ProjectileId = projectileId,
                HitStreak = hitStreak
            });
        }

        private void HandlePlayerFired(string playerName, List<Projectile> projectiles, int remainingBullets) {
            foreach (var conn in _connectionMappings) {
                _endpoint.Send(conn.Key, new S2CPlayerFiredPacket() {
                    PlayerName = playerName,
                    Projectiles = projectiles.ToArray(),
                    RemainingBullets = playerName == conn.Value.PlayerName ? remainingBullets : 0, // Người chơi chỉ biết số đạn còn lại của bản thân
                });
            }
        }

        private void HandlePlayerDied(string playerName, string source, int remainingLives) {
            _endpoint.SendToAll(new S2CPlayerDiedPacket() {
                PlayerName = playerName,
                DamagedSource = source,
                RemainingLives = remainingLives
            });
        }

        private void HandlePlayerRespawned(string playerName, string weaponId, int ammo, Vector2 pos) {
            foreach (var conn in _connectionMappings) {
                _endpoint.Send(conn.Key, new S2CPlayerRespawnedPacket() {
                    PlayerName = playerName,
                    WeaponId = weaponId,
                    Ammo = playerName == conn.Value.PlayerName ? ammo : 0, // Người chơi chỉ biết số đạn còn lại của bản thân
                    SpawnPos = pos,
                });
            }
        }
    }
}
