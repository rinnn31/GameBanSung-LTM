using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using GunGi.Network.Packets;
using GunGunAZ.GameCore.Data;
using GunGunAZ.GameCore.Match;
using GunGunAZ.Network;
using GunGunAZ.Network.Packets;
using GunGunAZ.Shared;
using GunGunAZ.Shared.Player;
using GunGunAZ.Shared.Terrain;
using LiteNetLib;
using UnityEngine;

namespace GunGunAZ.GameCore {
    // Fake networks dispatch these same handlers, without scene or socket dependencies.
    public interface IGameServerNet : IMatchNet {
        bool IsRunning { get; }
        int Port { get; }
        event Action<int, string> PeerDisconnected;
        void Subscribe<T>(Action<int, T> handler) where T : INetMessage, new();
        void Subscribe<T>(Action<int, T, DeliveryMethod> handler) where T : INetMessage, new();
        void Send(int peerId, INetMessage message);
        void Disconnect(int peerId, string reason);
        void Poll();
        void Close();
    }
    public enum RoomPhase { Lobby, Countdown, Loading, InGame, GameOver }
    public enum TurnPhase { Acting, Resolving, Settling }

    public class GameServer : IMatchNet {
        private IGameServerNet _net;
        private readonly Func<IGameServerNet> _networkFactory;
        private readonly Func<MapData, TerrainMask> _loadTerrain;
        private readonly Func<MatchState, ItemDataList, IMatchResolver> _resolverFactory;
        private readonly System.Random _random;
        private readonly IMatchSimulation _simulation;
        private readonly Stopwatch _clock = new Stopwatch();
        private readonly PlayerData[] _players = new PlayerData[Constants.MaxConnection];
        private readonly Dictionary<int, int> _slots = new Dictionary<int, int>();
        private readonly Dictionary<int, short[]> _selectedItems = new Dictionary<int, short[]>();
        private readonly HashSet<int> _ready = new HashSet<int>();
        private readonly bool[] _wasMoving = new bool[Constants.MaxConnection];
        private readonly double[] _positionElapsed = new double[Constants.MaxConnection];
        private readonly bool[] _pendingAim = new bool[Constants.MaxConnection];
        private readonly bool[] _pendingAimReliable = new bool[Constants.MaxConnection];
        private MapDataList _maps;
        private ItemDataList _items;
        private int _hostId = -1, _mapIndex;
        private uint _phaseTicks;
        private double _accumulator;
        private TurnManager _turns;
        private IMatchResolver _resolver;
        private bool _stopping, _startingMatch;
        public RoomPhase Phase { get; private set; } = RoomPhase.Lobby;
        public TurnPhase TurnPhase { get; private set; }
        public MatchState CurrentMatch { get; private set; }

        public GameServer(Func<IGameServerNet> networkFactory = null,
            Func<MapData, TerrainMask> loadTerrain = null,
            Func<MatchState, ItemDataList, IMatchResolver> resolverFactory = null,
            System.Random random = null, IMatchSimulation simulation = null) {
            _networkFactory = networkFactory ?? (() => new ServerNetwork());
            _loadTerrain = loadTerrain ?? (map => TerrainLoader.FromTexture(map.LandTexture));
            _resolverFactory = resolverFactory ?? ((match, items) => new MatchResolver(match, items));
            _random = random ?? new System.Random();
            _simulation = simulation ?? new SimulationAdapter();
        }
        public bool Start(MapDataList maps, ItemDataList items) {
            if (IsRunning() || maps?.List == null || maps.List.Count == 0 || maps.List.Any(m => m == null) || items == null) return false;
            _maps = maps; _items = items;
            _net = _networkFactory();
            if (_net == null || !_net.IsRunning) { _net?.Close(); _net = null; return false; }
            _net.PeerDisconnected += HandleClientDisconnected;
            _net.Subscribe<C2SJoinRoomPacket>(HandleJoin);
            _net.Subscribe<C2SChangeMapPacket>(HandleChangeMap);
            _net.Subscribe<C2SUpdateItemPacket>(HandleItems);
            _net.Subscribe<C2SStartGamePacket>(HandleStart);
            _net.Subscribe<C2SSceneReadyPacket>(HandleReady);
            _net.Subscribe<C2SMoveInputPacket>(HandleMove);
            _net.Subscribe<C2SAimPacket>(HandleAim);
            _net.Subscribe<C2SUseItemPacket>(HandleUseItem);
            _net.Subscribe<C2SFirePacket>(HandleFire);
            _net.Subscribe<C2SReturnToLobbyPacket>(HandleReturn);
            _clock.Restart();
            return true;
        }
        public bool IsRunning() => _net != null && _net.IsRunning;
        public int GetServerPort() => _net?.Port ?? -1;
        public void SendToAll(INetMessage message, DeliveryMethod method) => _net?.SendToAll(message, method);
        private void Send(INetMessage message) => SendToAll(message, DeliveryMethod.ReliableOrdered);
        public void Stop() {
            if (_stopping) return;
            _stopping = true;
            var net = _net; _net = null;
            if (net != null) { net.PeerDisconnected -= HandleClientDisconnected; net.Close(); }
            _slots.Clear(); _selectedItems.Clear(); _ready.Clear();
            Array.Clear(_players, 0, _players.Length);
            ClearMatch(); _hostId = -1; _mapIndex = 0; Phase = RoomPhase.Lobby;
            _accumulator = 0; _phaseTicks = 0; _clock.Reset();
            _stopping = false;
        }
        // Non-Unity hosts can use the monotonic clock; GameManager passes dt explicitly.
        public void Update() {
            float dt = (float)_clock.Elapsed.TotalSeconds;
            _clock.Restart(); Update(dt);
        }
        public void Update(float dt) {
            if (!IsRunning()) return;
            _net.Poll();
            if (!IsRunning() || !Finite(dt) || dt < 0) return;
            _accumulator += dt;
            while (IsRunning() && _accumulator + 1e-9 >= GameConfig.FixedDt) {
                _accumulator -= GameConfig.FixedDt;
                FixedStep();
            }
        }
        private void FixedStep() {
            _phaseTicks++;
            if (Phase == RoomPhase.Countdown) {
                if (Elapsed(GameConfig.CountdownSeconds)) BeginLoading();
                return;
            }
            if (Phase == RoomPhase.Loading) {
                if (Elapsed(GameConfig.SceneLoadTimeoutSeconds)) {
                    _startingMatch = true;
                    foreach (int peer in _slots.Keys.ToArray()) {
                        if (_ready.Contains(_slots[peer])) continue;
                        var net = _net;
                        HandleClientDisconnected(peer, "Scene load timeout");
                        net?.Disconnect(peer, "Scene load timeout");
                        if (!IsRunning()) break;
                    }
                    _startingMatch = false;
                    if (IsRunning() && Phase == RoomPhase.Loading) StartMatch();
                }
                return;
            }
            if (Phase != RoomPhase.InGame) return;
            var match = CurrentMatch;
            match.Tick++;
            if (TurnPhase == TurnPhase.Acting && _turns.IsTimeUp) EnterSettling();
            else if (TurnPhase == TurnPhase.Resolving) {
                _resolver.Step();
                if (!_resolver.IsIdle && Elapsed(GameConfig.ResolveTimeoutSeconds)) _resolver.AbortAll();
                if (_resolver.IsIdle) EnterSettling();
            }
            FlushAim();
            // Resolver packets are sent before Position/Lost, in increasing slot order.
            for (int slot = 0; slot < match.Players.Length; slot++) {
                var p = match.Players[slot];
                if (p == null || !p.IsAlive) continue;
                int direction = p.MoveDirection;
                SimResult result = p.Hp <= 0 ? SimResult.None : _simulation.Step(p, match.Terrain);
                if (p.MoveDirection != direction) SendMoveState(p);
                bool lost = p.Hp <= 0 || result == SimResult.FellOff;
                SyncPlayer(p, lost);
                if (lost) Lose(p, p.Hp <= 0 ? LostReason.HpZero : LostReason.FellOff);
            }
            if (TurnPhase == TurnPhase.Acting && (!match.Players[match.CurrentSlot].IsAlive || match.Alive().Count() <= 1)) EnterSettling();
            if (TurnPhase != TurnPhase.Settling || !_resolver.IsIdle) return;
            if (match.Alive().All(_simulation.IsSettled)) FinishTurn();
            else if (Elapsed(GameConfig.SettleTimeoutSeconds)) {
                foreach (var p in match.Alive()) {
                    StopMoving(p); p.Velocity = Vector2.zero;
                    SendPosition(p, DeliveryMethod.ReliableOrdered);
                    _wasMoving[p.PlayerSlotIdx] = false;
                }
                FinishTurn();
            }
        }
        private bool Elapsed(float seconds) => _phaseTicks * (double)GameConfig.FixedDt + 0.000001 >= seconds;
        private void SetPhase(RoomPhase phase) { Phase = phase; _phaseTicks = 0; }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private void HandleJoin(int peer, C2SJoinRoomPacket packet) {
            if (_slots.ContainsKey(peer)) return;
            if (Phase != RoomPhase.Lobby) { _net.Disconnect(peer, "Phòng đang chơi rồi"); return; }
            var player = packet.Player;
            if (player == null || string.IsNullOrWhiteSpace(player.PlayerName) || player.PlayerName.Length < 3 || player.PlayerName.Length > 16) {
                _net.Disconnect(peer, "Tên không hợp lệ"); return;
            }
            if (_players.Any(p => p != null && string.Equals(p.PlayerName, player.PlayerName, StringComparison.OrdinalIgnoreCase))) {
                _net.Disconnect(peer, "Tên đã có người trong phòng sử dụng"); return;
            }
            int slot = Array.FindIndex(_players, p => p == null);
            if (slot < 0) { _net.Disconnect(peer, "Phòng đầy người"); return; }
            _players[slot] = player; _slots.Add(peer, slot);
            if (slot == 0) _hostId = peer;
            _selectedItems[slot] = Array.Empty<short>();
            _net.Send(peer, new S2CJoinAcceptedPacket {
                Players = (PlayerData[])_players.Clone(), SelectedMapId = _maps.List[_mapIndex].Id,
                HostPlayerName = _players[0].PlayerName, IsHost = peer == _hostId, MySlotIdx = (byte)slot
            });
            foreach (int other in _slots.Keys)
                if (other != peer) _net.Send(other, new S2CPlayerJoinedPacket { PlayerSlotIdx = slot, Player = player });
        }
        private void HandleChangeMap(int peer, C2SChangeMapPacket packet) {
            if (peer != _hostId || Phase != RoomPhase.Lobby || (packet.Delta != -1 && packet.Delta != 1)) return;
            _mapIndex = (_mapIndex + packet.Delta + _maps.List.Count) % _maps.List.Count;
            Send(new S2CMapChangedPacket { NewMapId = _maps.List[_mapIndex].Id });
        }
        private void HandleItems(int peer, C2SUpdateItemPacket packet) {
            if (Phase != RoomPhase.Lobby || !_slots.TryGetValue(peer, out int slot) || packet.Items == null || packet.Items.Length > GameConfig.MaxItemSlots) return;
            var ids = new HashSet<short>();
            foreach (short id in packet.Items) {
                if (id < 0 || _items.Get(id) == null || !ids.Add(id)) return;
            }
            _selectedItems[slot] = (short[])packet.Items.Clone();
        }
        private void HandleStart(int peer, C2SStartGamePacket packet) {
            if (peer != _hostId || Phase != RoomPhase.Lobby || _slots.Count < 2) return;
            SetPhase(RoomPhase.Countdown);
            Send(new S2CGameStartingPacket { SecondsToStart = (int)GameConfig.CountdownSeconds });
        }
        private void BeginLoading() {
            try {
                var terrain = _loadTerrain(_maps.List[_mapIndex]);
                if (terrain == null) throw new InvalidOperationException("Map has no terrain.");
                CurrentMatch = new MatchState { Terrain = terrain, Items = _items, Players = new PlayerIngameData[_players.Length], Net = this };
                foreach (int slot in _slots.Values) {
                    var ids = new short[GameConfig.MaxItemSlots];
                    for (int i = 0; i < ids.Length; i++) ids[i] = -1;
                    Array.Copy(_selectedItems[slot], ids, _selectedItems[slot].Length);
                    CurrentMatch.Players[slot] = new PlayerIngameData {
                        PlayerSlotIdx = slot, Hp = GameConfig.PlayerHp, IsAlive = true, Facing = 1,
                        ItemIds = ids, ItemCooldownLeft = new byte[ids.Length]
                    };
                }
                _resolver = _resolverFactory(CurrentMatch, _items);
                if (_resolver == null) throw new InvalidOperationException("Missing match resolver.");
                _turns = new TurnManager(CurrentMatch, _random, _simulation.OnTurnStart);
                _ready.Clear(); SetPhase(RoomPhase.Loading);
                Send(new S2CGameStartedPacket());
            } catch (Exception e) {
                ClearMatch(); SetPhase(RoomPhase.Lobby);
                UnityEngine.Debug.LogError("Không thể tải map: " + e.Message);
                Send(new S2CGameCountdownAbortedPacket());
            }
        }
        private void HandleReady(int peer, C2SSceneReadyPacket packet) {
            if (Phase != RoomPhase.Loading || !_slots.TryGetValue(peer, out int slot)) return;
            _ready.Add(slot);
            if (_slots.Values.All(s => _ready.Contains(s))) StartMatch();
        }
        private void StartMatch() {
            var map = _maps.List[_mapIndex];
            var alive = CurrentMatch.Alive().ToArray();
            for (int i = 0; i < alive.Length; i++) {
                var p = alive[i];
                p.Position = map.SpawnPoints != null && p.PlayerSlotIdx < map.SpawnPoints.Length
                    ? _simulation.FitPosition(CurrentMatch.Terrain, map.SpawnPoints[p.PlayerSlotIdx])
                    : _simulation.FindSpawn(CurrentMatch.Terrain, CurrentMatch.Terrain.Width / (float)Constants.PixelsPerUnit * (i + 1) / (alive.Length + 1));
                p.NeedsReliableSync = true; p.SyncIsSnap = true;
                SendPosition(p, DeliveryMethod.ReliableOrdered);
            }
            SetPhase(RoomPhase.InGame);
            if (alive.Length <= 1) { EnterSettling(); return; }
            NextTurn();
        }
        private PlayerIngameData ActingPlayer(int peer) {
            if (Phase != RoomPhase.InGame || TurnPhase != TurnPhase.Acting || !_slots.TryGetValue(peer, out int slot) || slot != CurrentMatch.CurrentSlot) return null;
            var p = CurrentMatch.Players[slot];
            return p != null && p.IsAlive && p.Hp > 0 && !p.HasFired ? p : null;
        }
        private void HandleMove(int peer, C2SMoveInputPacket packet) {
            var p = ActingPlayer(peer);
            if (p == null || packet.Direction < -1 || packet.Direction > 1 || (packet.Direction != 0 && p.MoveBudgetLeft <= 0)) return;
            if (p.MoveDirection == packet.Direction) return;
            p.MoveDirection = packet.Direction;
            if (p.MoveDirection != 0) p.Facing = p.MoveDirection;
            SendMoveState(p);
            if (p.MoveDirection == 0) p.NeedsReliableSync = true;
        }
        private void HandleAim(int peer, C2SAimPacket packet, DeliveryMethod method) {
            var p = ActingPlayer(peer);
            if (p == null || !Finite(packet.Angle) ||
                (method != DeliveryMethod.Sequenced && method != DeliveryMethod.ReliableOrdered)) return;
            int slot = p.PlayerSlotIdx;
            // A final reliable angle wins over continuous samples delayed on the other channel.
            if (_pendingAimReliable[slot] && method == DeliveryMethod.Sequenced) return;
            p.AimAngle = Mathf.Clamp(packet.Angle, -90f, 90f);
            _pendingAim[slot] = true;
            _pendingAimReliable[slot] = method == DeliveryMethod.ReliableOrdered;
        }
        private void FlushAim() {
            // Coalesce the batch polled this frame: at most one angle per player/tick.
            // A compliant client can therefore discard Tick <= lastTick without losing the final angle.
            for (int slot = 0; slot < _pendingAim.Length; slot++) {
                if (!_pendingAim[slot]) continue;
                var p = CurrentMatch.Players[slot];
                if (p != null && p.IsAlive && !p.HasFired && TurnPhase == TurnPhase.Acting && slot == CurrentMatch.CurrentSlot) {
                    SendToAll(new S2CPlayerAimPacket {
                        PlayerSlotIdx = (byte)slot, Angle = p.AimAngle, Tick = CurrentMatch.Tick
                    }, _pendingAimReliable[slot] ? DeliveryMethod.ReliableOrdered : DeliveryMethod.Sequenced);
                }
                _pendingAim[slot] = false;
                _pendingAimReliable[slot] = false;
            }
        }
        private void HandleUseItem(int peer, C2SUseItemPacket packet) {
            var p = ActingPlayer(peer);
            if (p != null) _simulation.TryUseInstant(CurrentMatch, p, packet.ItemSlotIdx);
        }
        private void HandleFire(int peer, C2SFirePacket packet) {
            var p = ActingPlayer(peer);
            if (p == null || !Finite(packet.Angle) || !Finite(packet.Power) || packet.Power < 0 || packet.Power > 1 || packet.ItemSlotIdx < -1) return;
            float angle = Mathf.Clamp(packet.Angle, -90f, 90f);
            if (!_resolver.TryBeginShot(p, angle, packet.Power, packet.ItemSlotIdx)) return;
            p.AimAngle = angle; p.HasFired = true; StopMoving(p);
            TurnPhase = TurnPhase.Resolving; _phaseTicks = 0;
        }
        private void StopMoving(PlayerIngameData p) {
            if (p.MoveDirection == 0) return;
            p.MoveDirection = 0; p.NeedsReliableSync = true; SendMoveState(p);
        }
        private void SendMoveState(PlayerIngameData p) => Send(new S2CPlayerMoveStatePacket {
            PlayerSlotIdx = (byte)p.PlayerSlotIdx, Direction = (sbyte)p.MoveDirection, Position = p.Position
        });
        private void EnterSettling() {
            if (CurrentMatch != null) foreach (var p in CurrentMatch.Alive()) StopMoving(p);
            Array.Clear(_pendingAim, 0, _pendingAim.Length);
            Array.Clear(_pendingAimReliable, 0, _pendingAimReliable.Length);
            TurnPhase = TurnPhase.Settling; _phaseTicks = 0;
        }
        private void FinishTurn() {
            var alive = CurrentMatch.Alive().ToArray();
            if (alive.Length > 1) NextTurn();
            else {
                SetPhase(RoomPhase.GameOver);
                Send(new S2CMatchEndPacket { WinnerSlotIdx = alive.Length == 0 ? (sbyte)-1 : (sbyte)alive[0].PlayerSlotIdx });
            }
        }
        private void NextTurn() {
            var p = _turns.NextTurn();
            TurnPhase = TurnPhase.Acting; _phaseTicks = 0;
            Send(new S2CTurnStartPacket {
                PlayerSlotIdx = (byte)p.PlayerSlotIdx, TurnTimeMs = (int)(GameConfig.TurnTimeSeconds * 1000),
                MoveBudget = p.MoveBudgetLeft, Wind = CurrentMatch.Wind, TerrainSolidCount = CurrentMatch.Terrain.SolidCount,
                ItemCooldowns = (byte[])p.ItemCooldownLeft.Clone()
            });
        }
        private void SyncPlayer(PlayerIngameData p, bool lost) {
            int slot = p.PlayerSlotIdx;
            bool moving = !_simulation.IsSettled(p);
            // Idle time must not become a backlog of snapshots when movement resumes.
            if (moving) _positionElapsed[slot] += GameConfig.FixedDt;
            else _positionElapsed[slot] = 0;
            if (p.NeedsReliableSync || lost || (_wasMoving[slot] && !moving)) SendPosition(p, DeliveryMethod.ReliableOrdered);
            else if (moving && _positionElapsed[slot] + 1e-7 >= 1d / GameConfig.PositionSendRate) SendPosition(p, DeliveryMethod.Sequenced);
            _wasMoving[slot] = moving;
        }
        private void SendPosition(PlayerIngameData p, DeliveryMethod method) {
            SendToAll(new S2CPlayerPositionPacket {
                PlayerSlotIdx = (byte)p.PlayerSlotIdx, Position = p.Position, Facing = (sbyte)p.Facing,
                Hp = (byte)Mathf.Clamp(p.Hp, 0, GameConfig.PlayerHp), IsSnap = p.SyncIsSnap, Tick = CurrentMatch.Tick
            }, method);
            p.NeedsReliableSync = false; p.SyncIsSnap = false;
            // Preserve only the fractional interval; reliable corrections reset the cadence.
            _positionElapsed[p.PlayerSlotIdx] = method == DeliveryMethod.Sequenced
                ? Math.Max(0, _positionElapsed[p.PlayerSlotIdx] - 1d / GameConfig.PositionSendRate) : 0;
        }
        private void Lose(PlayerIngameData p, LostReason reason) {
            if (!p.IsAlive) return;
            StopMoving(p); p.IsAlive = false;
            Send(new S2CPlayerLostPacket { PlayerSlotIdx = (byte)p.PlayerSlotIdx, Reason = reason });
        }
        private void HandleClientDisconnected(int peer, string reason) {
            if (_stopping || !_slots.TryGetValue(peer, out int slot)) return;
            if (peer == _hostId) { Stop(); return; }
            if (Phase == RoomPhase.InGame) {
                var p = CurrentMatch.Players[slot];
                if (p != null) Lose(p, reason == "RemoteConnectionClose" ? LostReason.Quit : LostReason.Disconnected);
                if (TurnPhase == TurnPhase.Acting && (slot == CurrentMatch.CurrentSlot || CurrentMatch.Alive().Count() <= 1)) EnterSettling();
            } else if (Phase == RoomPhase.Loading) CurrentMatch.Players[slot] = null;
            _slots.Remove(peer); _players[slot] = null; _selectedItems.Remove(slot); _ready.Remove(slot);
            Send(new S2CPlayerLeftPacket { PlayerSlotIdx = (byte)slot });
            if (Phase == RoomPhase.Countdown) {
                SetPhase(RoomPhase.Lobby); Send(new S2CGameCountdownAbortedPacket());
            } else if (Phase == RoomPhase.Loading && !_startingMatch && _slots.Values.All(s => _ready.Contains(s))) StartMatch();
        }
        private void HandleReturn(int peer, C2SReturnToLobbyPacket packet) {
            if (peer != _hostId || Phase != RoomPhase.GameOver) return;
            ClearMatch(); SetPhase(RoomPhase.Lobby); Send(new S2CReturnToLobbyPacket());
        }
        private void ClearMatch() {
            CurrentMatch = null; _turns = null; _resolver = null; _ready.Clear();
            Array.Clear(_wasMoving, 0, _wasMoving.Length);
            Array.Clear(_positionElapsed, 0, _positionElapsed.Length);
            Array.Clear(_pendingAim, 0, _pendingAim.Length);
            Array.Clear(_pendingAimReliable, 0, _pendingAimReliable.Length);
        }
        private sealed class SimulationAdapter : IMatchSimulation {
            public SimResult Step(PlayerIngameData p, TerrainMask t) => PlayerSim.Step(p, t);
            public bool IsSettled(PlayerIngameData p) => PlayerSim.IsSettled(p);
            public Vector2 FitPosition(TerrainMask t, Vector2 desired) => PlayerSim.FitPosition(t, desired);
            public Vector2 FindSpawn(TerrainMask t, float x) => PlayerSim.FindSpawn(t, x);
            public void OnTurnStart(PlayerIngameData p) => ItemSystem.OnTurnStart(p);
            public bool TryUseInstant(MatchState m, PlayerIngameData p, int slot) => ItemSystem.TryUseInstant(m, p, slot);
        }
        private sealed class ServerNetwork : IGameServerNet {
            private readonly NetEndpoint _endpoint;
            public bool IsRunning => _endpoint.Transport != null && _endpoint.Transport.IsRunning;
            public int Port => _endpoint.Transport?.GetLocalPort() ?? -1;
            public event Action<int, string> PeerDisconnected {
                add { _endpoint.PeerDisconnected += value; }
                remove { _endpoint.PeerDisconnected -= value; }
            }
            public ServerNetwork() {
                var transport = new LiteNetTransport(Constants.ConnectionKey, Constants.MaxConnection);
                _endpoint = new NetEndpoint(transport); transport.StartServer(0);
            }
            public void Subscribe<T>(Action<int, T> handler) where T : INetMessage, new() => _endpoint.Subscribe(handler);
            public void Subscribe<T>(Action<int, T, DeliveryMethod> handler) where T : INetMessage, new() => _endpoint.Subscribe(handler);
            public void Send(int peerId, INetMessage message) => _endpoint.Send(peerId, message);
            public void SendToAll(INetMessage message, DeliveryMethod method) => _endpoint.SendToAll(message, method);
            public void Disconnect(int peerId, string reason) => _endpoint.Disconnect(peerId, reason);
            public void Poll() => _endpoint.Poll();
            public void Close() => _endpoint.Close();
        }
    }
}
