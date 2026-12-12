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
using Random = UnityEngine.Random;

namespace GunGunAZ.GameCore {
    public class GameServer {
        private enum GamePhase : byte { Lobby, MainGame, PostGame }

        private NetEndpoint _endpoint;
        private Dictionary<int, PlayerInfo> _connectionMappings = new Dictionary<int, PlayerInfo>();
        private int _hostId;

        private volatile GamePhase _phase = GamePhase.Lobby;
        private volatile bool _isCountdown = false;
        private ReadyCounter _readyCounter;

        private PlayerInfo[] _lobbyPlayers = new PlayerInfo[GameConfig.MaxPlayer];
        private bool[] _playerInLobby = new bool[GameConfig.MaxPlayer];
        private List<PlayerInfo> _ingamePlayer = new List<PlayerInfo>();
        private readonly HashSet<string> _botNames = new HashSet<string>();

        private int _selectedMapIndex = 0;
        private MatchController _matchController;
        private uint _tick = 0;

        public event Action<MatchController, List<string>> OnMatchBotsRequired;
        public event Action OnMatchBotsCleared;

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
            _endpoint.Subscribe<C2SReturnToLobbyPacket>(HandleReturnToLobby);
            _endpoint.Subscribe<C2SKickPlayerPacket>(HandleKickPlayerPacket);
            _endpoint.Subscribe<C2SAddBotPacket>(HandleAddBotPacket);

            ResetGameState();

            return transport.StartServer(0);
        }

        public void Stop() {
            _endpoint?.Close();
            _endpoint = null;

            ResetGameState();
        }

        private void ResetGameState() {
            _phase = GamePhase.Lobby;
            _connectionMappings.Clear();
            _selectedMapIndex = 0;
            for (int i = 0; i < _lobbyPlayers.Length; i++) {
                _lobbyPlayers[i] = null;
                _playerInLobby[i] = false;
            }
            _ingamePlayer.Clear();
            _isCountdown = false;
            _matchController = null;
            _tick = 0;
            _botNames.Clear();
            OnMatchBotsCleared?.Invoke();
        }

        public bool IsRunning() => _endpoint != null && _endpoint.Transport.IsRunning;

        public int GetServerPort() {
            return _endpoint != null ? _endpoint.Transport.GetLocalPort() : -1;
        }

        public void Update(float dt) {
            _endpoint?.Poll();

            if (_phase == GamePhase.MainGame && _matchController != null) {
                _matchController.Update(dt);
                _tick++;

                List<PlayerSnapshot> playerSnapshots = _matchController?.GetAllPlayerSnapshots();
                if (playerSnapshots != null && playerSnapshots.Count > 0) {
                    _endpoint?.SendToAll(new S2CSnapshotPacket() { Tick = _tick, PlayerSnaps = playerSnapshots.ToArray() }, LiteNetLib.DeliveryMethod.Unreliable);
                }
            }
        }

        private bool AllPlayersInLobby() {
            for (int i = 0; i < _lobbyPlayers.Length; i++) {
                if (_lobbyPlayers[i] != null && !_playerInLobby[i] && !_botNames.Contains(_lobbyPlayers[i].PlayerName)) {
                    return false;
                }
            }
            return true;
        }

        private void RemovePeerFromRoom(int peerId) {
            if (!_connectionMappings.TryGetValue(peerId, out PlayerInfo leftPlayer)) {
                return;
            }

            _connectionMappings.Remove(peerId);
            for (int i = 0; i < _lobbyPlayers.Length; i++) {
                if (_lobbyPlayers[i] != null && _lobbyPlayers[i].IsSamePlayer(leftPlayer)) {
                    _lobbyPlayers[i] = null;
                    _playerInLobby[i] = false;
                    break;
                }
            }

            _endpoint.SendToAll(new S2CPlayerLeftPacket() { PlayerName = leftPlayer.PlayerName });

            if (_phase == GamePhase.PostGame && AllPlayersInLobby()) {
                _phase = GamePhase.Lobby;
            }

            if (_phase == GamePhase.Lobby && _isCountdown) {
                _isCountdown = false;
                _endpoint.SendToAll(new S2CGameCountdownAbortedPacket());
            }

            _matchController?.RemovePlayer(leftPlayer.PlayerName);
        }

        #region Client Packet Handler
        private void HandleClientDisconnected(int peerId, string reason) {
            RemovePeerFromRoom(peerId);
        }

        private void HandleAddBotPacket(int id, C2SAddBotPacket packet) {
            if (id != _hostId || !_connectionMappings.ContainsKey(id) || _phase != GamePhase.Lobby || _isCountdown) return;

            int slotId = -1;
            for (int i = 0; i < _lobbyPlayers.Length; i++) {
                if (_lobbyPlayers[i] == null) {
                    slotId = i;
                    break;
                }
            }
            if (slotId == -1) return;

            string botName = $"Bot_{slotId + 1}";
            while (_lobbyPlayers.Any(p => p != null && p.PlayerName == botName)) {
                botName += "_AI";
            }

            PlayerInfo botInfo = CreateRandomBotInfo(botName);

            _lobbyPlayers[slotId] = botInfo;
            _playerInLobby[slotId] = true;
            _botNames.Add(botName);

            _endpoint.SendToAll(new S2CPlayerJoinedPacket() {
                Player = botInfo,
                PlayerSlotIdx = (byte)slotId
            });
        }

        private void HandleJoinRoomPacket(int id, C2SJoinRoomPacket packet) {
            PlayerInfo player = packet.Player;

            if (_phase != GamePhase.Lobby || _isCountdown || !AllPlayersInLobby()) {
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
            for (int i = 0; i < _lobbyPlayers.Length; i++) {
                if (_lobbyPlayers[i] == null) {
                    if (i == 0) {
                        isHost = true;
                        _hostId = id;
                    }
                    _lobbyPlayers[i] = player;
                    _playerInLobby[i] = true;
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

        private void HandleReturnToLobby(int peerId, C2SReturnToLobbyPacket packet) {
            // Chấp nhận cả PostGame lẫn Lobby (trường hợp Host về trước nên phase đã đổi thành Lobby)
            if ((_phase != GamePhase.PostGame && _phase != GamePhase.Lobby)
                || !_connectionMappings.TryGetValue(peerId, out PlayerInfo player)) {
                return;
            }

            for (int i = 0; i < _lobbyPlayers.Length; i++) {
                if (_lobbyPlayers[i] != null && _lobbyPlayers[i].IsSamePlayer(player)) {
                    _playerInLobby[i] = true;
                    break;
                }
            }

            // Host quay lại -> chuyển sang Lobby ngay lập tức để Host đổi map
            if (peerId == _hostId || AllPlayersInLobby()) {
                _phase = GamePhase.Lobby;
            }

            _endpoint.SendToAll(new S2CPlayerLobbyStatusPacket() {
                PlayerName = player.PlayerName,
                IsInLobby = true,
            });
        }

        private void HandleChangeMap(int id, C2SChangeMapPacket packet) {
            if (id != _hostId || !_connectionMappings.ContainsKey(id) || _phase != GamePhase.Lobby || _isCountdown) return;

            List<MapData> maps = GameManager.Instance.MapDatas.Elements;
            _selectedMapIndex = (_selectedMapIndex + packet.Delta + maps.Count) % maps.Count;

            _endpoint.SendToAll(new S2CMapChangedPacket() { NewMapId = maps[_selectedMapIndex].Id });
        }

        private void HandleKickPlayerPacket(int id, C2SKickPlayerPacket packet) {
            if (id != _hostId || !_connectionMappings.ContainsKey(id) || _phase != GamePhase.Lobby || _isCountdown) return;

            if (!IsRunning() || string.IsNullOrEmpty(packet.PlayerName) || packet.PlayerName == _connectionMappings[_hostId].PlayerName) return;

            // Xoá bot trước nếu có, vì bot không có peerId
            if (_botNames.Remove(packet.PlayerName)) {
                for (int i = 0; i < _lobbyPlayers.Length; i++) {
                    if (_lobbyPlayers[i] != null && _lobbyPlayers[i].PlayerName == packet.PlayerName) {
                        _lobbyPlayers[i] = null;
                        _playerInLobby[i] = false;
                        break;
                    }
                }
                _endpoint.SendToAll(new S2CPlayerLeftPacket() { PlayerName = packet.PlayerName });
                return;
            }

            int targetPeerId = -1;
            foreach (var kvp in _connectionMappings) {
                if (kvp.Value.PlayerName == packet.PlayerName && kvp.Key != _hostId) {
                    targetPeerId = kvp.Key;
                    break;
                }
            }

            if (targetPeerId != -1) {
                _endpoint.Disconnect(targetPeerId, "Bạn đã bị chủ phòng mời ra ngoài");
                RemovePeerFromRoom(targetPeerId);
            }
        }

        private int CountPlayers() {
            return _lobbyPlayers.Count(p => p != null);
        }


        private void HandleHostStartGame(int id, C2SStartGamePacket packet) {
            if (_hostId != id || _phase != GamePhase.Lobby || _isCountdown || CountPlayers() <= 1 || !AllPlayersInLobby()) return;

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

                    await UniTask.SwitchToMainThread();
                    await StartGame();
                }
                catch (Exception e) {
                    Debug.Log(e);
                }
            });
        }

        private void HandleInputPacket(int peerId, C2SInputPacket packet) {
            if (_phase != GamePhase.MainGame || _matchController == null) return;
            if (!_connectionMappings.TryGetValue(peerId, out PlayerInfo playerInfo)) return;

            for (int i = 0; i < _ingamePlayer.Count; i++) {
                if (_ingamePlayer[i] == playerInfo) {
                    _matchController.HandlePlayerInput(playerInfo.PlayerName, packet.State);
                }
            }
        }

        private void HandleReadyPacket(int peerId, C2SSceneReadyPacket packet) {
            if (_readyCounter != null && _connectionMappings.TryGetValue(peerId, out PlayerInfo playerInfo)) {
                _readyCounter.MarkReady(playerInfo.PlayerName);
            }
        }
        #endregion

        private async UniTask StartGame() {
            _isCountdown = false;

            _ingamePlayer.Clear();
            for (int i = 0; i < _lobbyPlayers.Length; i++) {
                if (_lobbyPlayers[i] != null) {
                    _ingamePlayer.Add(_lobbyPlayers[i]);
                    _playerInLobby[i] = false;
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
            _matchController.MineSpawned += HandleMineSpawned;
            _matchController.MineExploded += HandleMineExploded;
            _matchController.GameEnded += HandleGameEnded;

            _endpoint.SendToAll(new S2CGameStartedPacket() {
                Players = _ingamePlayer.ToArray(),
                StarterInfo = _matchController.GetStarterInfo(),
                MapId = map.Id
            });

            List<string> activeBots = _ingamePlayer
                .Where(p => _botNames.Contains(p.PlayerName))
                .Select(p => p.PlayerName)
                .ToList();
            OnMatchBotsRequired?.Invoke(_matchController, activeBots);

            await _readyCounter.WaitForAllReady(TimeSpan.FromSeconds(5));
            _readyCounter = null;

            _phase = GamePhase.MainGame;
        }

        private void HandleMineExploded(uint mineId) {
            _endpoint.SendToAll(new S2CMineExplodedPacket() {
                MineId = mineId
            });
        }

        private void HandleMineSpawned(Mine mine) {
            _endpoint.SendToAll(new S2CMineSpawnedPacket() {
                Mine = mine
            });
        }

        private void HandleGameEnded(string wonPlayer) {
            _phase = GamePhase.PostGame;
            _matchController = null;

            // Huỷ các bot agent và giữ lại các bot trong lobby cho lần chơi tiếp theo
            OnMatchBotsCleared?.Invoke();
            for (int i = 0; i < _playerInLobby.Length; i++) {
                _playerInLobby[i] = _lobbyPlayers[i] != null && _botNames.Contains(_lobbyPlayers[i].PlayerName);
            }

            _endpoint.SendToAll(new S2CGameEndedPacket() { WonPlayer = wonPlayer });
        }

        private void HandleCrateCollected(uint crateId, string collectedPlayer) {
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
                    Ammo = playerName == conn.Value.PlayerName ? ammo : 0,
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
                    RemainingBullets = playerName == conn.Value.PlayerName ? remainingBullets : 0,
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
                    Ammo = playerName == conn.Value.PlayerName ? ammo : 0,
                    SpawnPos = pos,
                });
            }
        }

        private PlayerInfo CreateRandomBotInfo(string botName) {
            PlayerInfo info = new PlayerInfo();
            info.PlayerName = botName;

            var pickRandomLayer = new System.Func<string, string>((layerName) => {
                var layers = GameManager.Instance.SkinCollections.Layers.Where(layer => layer.Name == layerName).First().Textures;
                if (layers.Count > 0) {
                    int index = Random.Range(0, layers.Count);
                    return layers[index].name;
                }
                return null;
            });
            info.Hair = pickRandomLayer("Hair");
            info.HairColor = $"{Random.Range(-180, 181)}:{Random.Range(-100, 101)}:{Random.Range(-100, 101)}";
            info.Mask = pickRandomLayer("Mask");
            info.MaskColor = $"{Random.Range(-180, 181)}:{Random.Range(-100, 101)}:{Random.Range(-100, 101)}";
            info.Helmet = pickRandomLayer("Helmet");
            info.HelmetColor = $"{Random.Range(-180, 181)}:{Random.Range(-100, 101)}:{Random.Range(-100, 101)}";
            info.Armor = pickRandomLayer("Armor");
            info.ArmorColor = $"{Random.Range(-180, 181)}:{Random.Range(-100, 101)}:{Random.Range(-100, 101)}";

            return info;
        }
    }
}