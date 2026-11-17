#if UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using GunGi.Network.Packets;
using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using GunGunAZ.GameCore.Match;
using GunGunAZ.Network;
using GunGunAZ.Network.Packets;
using GunGunAZ.Shared;
using GunGunAZ.Shared.Player;
using GunGunAZ.Shared.Terrain;
using LiteNetLib;
using NUnit.Framework;
using UnityEngine;

namespace GunGunAZ.Tests.EditMode {
    public class GameServerTests {
        private sealed class FakeNet : IGameServerNet {
            public bool IsRunning { get; private set; } = true;
            public int Port => 12345;
            public event Action<int, string> PeerDisconnected;
            private readonly Dictionary<Type, Action<int, INetMessage, DeliveryMethod>> _handlers = new Dictionary<Type, Action<int, INetMessage, DeliveryMethod>>();
            public readonly List<(int Peer, INetMessage Packet, DeliveryMethod Method)> Sent = new List<(int, INetMessage, DeliveryMethod)>();
            public readonly List<(int Peer, string Reason)> Rejected = new List<(int, string)>();
            public void Subscribe<T>(Action<int, T> handler) where T : INetMessage, new() => _handlers[typeof(T)] = (peer, message, method) => handler(peer, (T)message);
            public void Subscribe<T>(Action<int, T, DeliveryMethod> handler) where T : INetMessage, new() => _handlers[typeof(T)] = (peer, message, method) => handler(peer, (T)message, method);
            public void Receive(int peer, INetMessage packet, DeliveryMethod method = DeliveryMethod.ReliableOrdered) => _handlers[packet.GetType()](peer, packet, method);
            public void Send(int peer, INetMessage packet) => Sent.Add((peer, packet, DeliveryMethod.ReliableOrdered));
            public void SendToAll(INetMessage packet, DeliveryMethod method) => Sent.Add((-1, packet, method));
            public void Disconnect(int peer, string reason) { Rejected.Add((peer, reason)); PeerDisconnected?.Invoke(peer, reason); }
            public void Leave(int peer, string reason = "Timeout") => PeerDisconnected?.Invoke(peer, reason);
            public void Poll() { }
            public void Close() => IsRunning = false;
            public IEnumerable<T> Packets<T>() => Sent.Select(s => s.Packet).OfType<T>();
        }
        private sealed class FakeSimulation : IMatchSimulation {
            public readonly HashSet<int> Falling = new HashSet<int>();
            public readonly HashSet<int> FellOff = new HashSet<int>();
            public int Uses;
            public bool IsSettled(PlayerIngameData p) => !Falling.Contains(p.PlayerSlotIdx) && p.MoveDirection == 0;
            public SimResult Step(PlayerIngameData p, TerrainMask t) {
                p.IsGrounded = !Falling.Contains(p.PlayerSlotIdx);
                p.Position += new Vector2(p.MoveDirection * GameConfig.MoveSpeed * GameConfig.FixedDt, 0);
                if (p.MoveDirection != 0) p.MoveBudgetLeft = Mathf.Max(0, p.MoveBudgetLeft - GameConfig.MoveSpeed * GameConfig.FixedDt);
                if (p.MoveBudgetLeft == 0) p.MoveDirection = 0;
                return FellOff.Contains(p.PlayerSlotIdx) ? SimResult.FellOff : SimResult.None;
            }
            public Vector2 FitPosition(TerrainMask t, Vector2 p) => p;
            public Vector2 FindSpawn(TerrainMask t, float x) => new Vector2(x, 1);
            public void OnTurnStart(PlayerIngameData p) {
                p.ItemUsedThisTurn = false;
                for (int i = 0; i < p.ItemCooldownLeft.Length; i++) if (p.ItemCooldownLeft[i] > 0) p.ItemCooldownLeft[i]--;
            }
            public bool TryUseInstant(MatchState m, PlayerIngameData p, int slot) {
                Uses++;
                if (slot >= p.ItemIds.Length || p.ItemIds[slot] < 0 || p.ItemUsedThisTurn || p.ItemCooldownLeft[slot] > 0) return false;
                p.Hp = Math.Min(GameConfig.PlayerHp, p.Hp + 30); p.NeedsReliableSync = true;
                p.ItemUsedThisTurn = true; p.ItemCooldownLeft[slot] = 3;
                m.Send(new S2CItemUsedPacket { PlayerSlotIdx = (byte)p.PlayerSlotIdx, ItemSlotIdx = (byte)slot, ItemId = p.ItemIds[slot] });
                return true;
            }
        }
        private sealed class FakeResolver : IMatchResolver {
            public bool IsIdle { get; set; } = true;
            public bool Accept = true;
            public int Shots, Steps, Aborts;
            public Action OnStep;
            private readonly MatchState _match;
            public FakeResolver(MatchState match) { _match = match; }
            public bool TryBeginShot(PlayerIngameData p, float angle, float power, int slot) {
                if (!Accept) return false;
                Shots++; IsIdle = false;
                _match.Send(new S2CPlayerFirePacket { PlayerSlotIdx = (byte)p.PlayerSlotIdx, Angle = angle, Power = power, ItemId = -1 });
                return true;
            }
            public void Step() { Steps++; OnStep?.Invoke(); }
            public void AbortAll() { Aborts++; IsIdle = true; _match.Send(new S2CProjectileExplodedPacket { Outcome = ProjectileOutcome.Fizzle }); }
        }
        private FakeNet _net;
        private FakeSimulation _simulation;
        private FakeResolver _resolver;
        private GameServer _server;
        private MapDataList _maps;
        private ItemDataList _items;
        private int _loads;
        [SetUp] public void SetUp() {
            _loads = 0;
            _net = new FakeNet(); _simulation = new FakeSimulation();
            _maps = ScriptableObject.CreateInstance<MapDataList>();
            _maps.List = new List<MapData>();
            foreach (string id in new[] { "first", "second" }) {
                var map = ScriptableObject.CreateInstance<MapData>(); map.Id = id; _maps.List.Add(map);
            }
            _items = ScriptableObject.CreateInstance<ItemDataList>(); _items.List = new List<ItemData>();
            for (short id = 1; id <= 4; id++) {
                var item = ScriptableObject.CreateInstance<ItemData>(); item.Id = "item" + id; item.ItemId = id; _items.List.Add(item);
            }
            _server = new GameServer(() => _net, map => { _loads++; return new TerrainMask(2000, 1000); },
                (m, i) => _resolver = new FakeResolver(m), new System.Random(123), _simulation);
            Assert.That(_server.Start(_maps, _items), Is.True);
        }
        [TearDown] public void TearDown() {
            _server.Stop();
            foreach (var map in _maps.List) UnityEngine.Object.DestroyImmediate(map);
            foreach (var item in _items.List) UnityEngine.Object.DestroyImmediate(item);
            UnityEngine.Object.DestroyImmediate(_maps); UnityEngine.Object.DestroyImmediate(_items);
        }
        private void Join(int peer, string name) => _net.Receive(peer, new C2SJoinRoomPacket { Player = new PlayerData { PlayerName = name } });
        private void Ticks(int count) { for (int i = 0; i < count; i++) _server.Update(GameConfig.FixedDt); }
        private void Load(int count = 2) {
            Join(42, "Host"); Join(7, "Guest");
            if (count > 2) Join(99, "Third");
            if (count > 3) Join(100, "Fourth");
            _net.Receive(42, new C2SStartGamePacket()); Ticks(150);
            Assert.That(_server.Phase, Is.EqualTo(RoomPhase.Loading));
        }
        private void Ready(int count = 2) {
            _net.Receive(42, new C2SSceneReadyPacket()); _net.Receive(7, new C2SSceneReadyPacket());
            if (count > 2) _net.Receive(99, new C2SSceneReadyPacket());
            if (count > 3) _net.Receive(100, new C2SSceneReadyPacket());
        }
        private void Play(int count = 2) { Load(count); Ready(count); _net.Sent.Clear(); }

        [Test] public void HostUsesPeerIdAndLobbySlotsAreReusable() {
            Join(42, "Host"); Join(7, "Guest");
            Assert.That(_net.Packets<S2CJoinAcceptedPacket>().First().IsHost, Is.True);
            Assert.That(_net.Packets<S2CJoinAcceptedPacket>().Last().MySlotIdx, Is.EqualTo(1));
            _net.Receive(7, new C2SStartGamePacket()); Assert.That(_server.Phase, Is.EqualTo(RoomPhase.Lobby));
            _net.Leave(7); Join(99, "Replacement");
            Assert.That(_net.Packets<S2CPlayerLeftPacket>().Single().PlayerSlotIdx, Is.EqualTo(1));
            Assert.That(_net.Packets<S2CJoinAcceptedPacket>().Last().MySlotIdx, Is.EqualTo(1));
            _net.Receive(42, new C2SChangeMapPacket { Delta = -1 });
            Assert.That(_net.Packets<S2CMapChangedPacket>().Last().NewMapId, Is.EqualTo("second"));
            _net.Receive(42, new C2SStartGamePacket()); Assert.That(_server.Phase, Is.EqualTo(RoomPhase.Countdown));
            Join(101, "LateGuest"); Assert.That(_net.Rejected.Last().Reason, Is.EqualTo("Phòng đang chơi rồi"));
            _net.Leave(99); Assert.That(_server.Phase, Is.EqualTo(RoomPhase.Lobby));
            Assert.That(_net.Packets<S2CGameCountdownAbortedPacket>().Count(), Is.EqualTo(1));
            Ticks(200); Assert.That(_net.Packets<S2CGameStartedPacket>(), Is.Empty);
        }
        [Test] public void DuplicateJoinsAndNamesCannotAllocateSlots() {
            Join(42, "Host"); Join(42, "Again"); Join(7, "HOST"); Join(99, "Guest");
            Assert.That(_net.Packets<S2CJoinAcceptedPacket>().Count(), Is.EqualTo(2));
            Assert.That(_net.Packets<S2CJoinAcceptedPacket>().Last().MySlotIdx, Is.EqualTo(1));
        }
        [Test] public void LobbyItemValidationAndSnapshotPreserveSlotOrder() {
            Join(42, "Host"); Join(7, "Guest");
            _net.Receive(42, new C2SUpdateItemPacket { Items = new short[] { 2, 1 } });
            foreach (var invalid in new short[][] { null, new short[] { 1, 1 }, new short[] { 99 }, new short[] { 1, 2, 3, 4 } })
                _net.Receive(42, new C2SUpdateItemPacket { Items = invalid });
            _net.Receive(42, new C2SStartGamePacket());
            _net.Receive(42, new C2SUpdateItemPacket { Items = new short[] { 4 } });
            Ticks(150);
            Assert.That(_server.CurrentMatch.Players[0].ItemIds, Is.EqualTo(new short[] { 2, 1, -1 }));
        }
        [Test] public void LoadingWaitsForEveryoneThenSendsSpawnsBeforeFirstTurn() {
            Load(); _net.Sent.Clear();
            _net.Receive(42, new C2SSceneReadyPacket()); Ticks(10);
            Assert.That(_net.Packets<S2CTurnStartPacket>(), Is.Empty);
            _net.Receive(7, new C2SSceneReadyPacket());
            Assert.That(_net.Packets<S2CPlayerPositionPacket>().Count(), Is.EqualTo(2));
            Assert.That(_net.Packets<S2CPlayerPositionPacket>().All(p => p.IsSnap && p.Hp == 100), Is.True);
            Assert.That(_net.Sent.Last().Packet, Is.TypeOf<S2CTurnStartPacket>());
            var turn = _net.Packets<S2CTurnStartPacket>().Single();
            Assert.That(turn.PlayerSlotIdx, Is.Zero); Assert.That(turn.TurnTimeMs, Is.EqualTo(30000));
            Assert.That(_server.CurrentMatch.Players[0].Position.x, Is.EqualTo(20f / 3).Within(0.001));
        }
        [Test] public void LoadingTimeoutRemovesUnreadyGuestAndStillFinishes() {
            Load(); _net.Receive(42, new C2SSceneReadyPacket()); Ticks(750); Ticks(1);
            Assert.That(_net.Rejected.Any(r => r.Peer == 7), Is.True);
            Assert.That(_server.Phase, Is.EqualTo(RoomPhase.GameOver));
            Assert.That(_net.Packets<S2CMatchEndPacket>().Single().WinnerSlotIdx, Is.Zero);
        }
        [Test] public void HostLoadingTimeoutClosesRoom() {
            Load(); _net.Receive(7, new C2SSceneReadyPacket()); Ticks(750);
            Assert.That(_server.IsRunning(), Is.False);
        }
        [Test] public void InputsRejectWrongPlayerAndInvalidNumbersAndLockAfterShot() {
            Play(); var p = _server.CurrentMatch.Players[0];
            _net.Receive(7, new C2SMoveInputPacket { Direction = 1 });
            _net.Receive(42, new C2SMoveInputPacket { Direction = 2 }); Assert.That(p.MoveDirection, Is.Zero);
            _net.Receive(42, new C2SAimPacket { Angle = float.NaN }); Assert.That(p.AimAngle, Is.Zero);
            _net.Receive(42, new C2SAimPacket { Angle = 100 }); Assert.That(p.AimAngle, Is.EqualTo(90));
            foreach (float power in new[] { -1, 2, float.NaN, float.PositiveInfinity }) _net.Receive(42, new C2SFirePacket { Power = power });
            Assert.That(_resolver.Shots, Is.Zero);
            _resolver.Accept = false; _net.Receive(42, new C2SFirePacket { Power = 1 }); Assert.That(p.HasFired, Is.False);
            _resolver.Accept = true; _net.Receive(42, new C2SMoveInputPacket { Direction = 1 });
            _net.Receive(42, new C2SFirePacket { Angle = 120, Power = 1 });
            _net.Receive(42, new C2SFirePacket { Power = 1 }); _net.Receive(42, new C2SMoveInputPacket { Direction = 1 });
            _net.Receive(42, new C2SUseItemPacket()); _net.Receive(42, new C2SAimPacket { Angle = -45 });
            Assert.That(_resolver.Shots, Is.EqualTo(1)); Assert.That(_simulation.Uses, Is.Zero);
            Assert.That(p.MoveDirection, Is.Zero); Assert.That(p.AimAngle, Is.EqualTo(90));
        }
        [Test] public void FixedTimeAndTurnTimeoutStopMovementWithoutConsumingItems() {
            Play(); var p = _server.CurrentMatch.Players[0];
            p.ItemCooldownLeft[0] = 2;
            _net.Receive(42, new C2SMoveInputPacket { Direction = 1 });
            uint tick = _server.CurrentMatch.Tick;
            _server.Update(GameConfig.FixedDt / 2); Assert.That(_server.CurrentMatch.Tick, Is.EqualTo(tick));
            _server.Update(GameConfig.FixedDt / 2); Assert.That(_server.CurrentMatch.Tick, Is.EqualTo(tick + 1));
            Ticks(1499);
            Assert.That(_server.CurrentMatch.CurrentSlot, Is.EqualTo(1));
            Assert.That(p.MoveDirection, Is.Zero); Assert.That(p.ItemCooldownLeft[0], Is.EqualTo(2));
            Assert.That(_resolver.Shots, Is.Zero);
        }
        [Test] public void MovingPositionsAreSequencedAndStoppingSendsReliableFinalState() {
            Play(); _net.Receive(42, new C2SMoveInputPacket { Direction = 1 }); Ticks(50);
            int positions = _net.Sent.Count(s => s.Packet is S2CPlayerPositionPacket && s.Method == DeliveryMethod.Sequenced);
            Assert.That(positions, Is.InRange(19, 20));
            _net.Receive(42, new C2SMoveInputPacket { Direction = 0 }); Ticks(1);
            var last = _net.Sent.Last(s => s.Packet is S2CPlayerPositionPacket);
            Assert.That(last.Method, Is.EqualTo(DeliveryMethod.ReliableOrdered));
            _net.Sent.Clear(); Ticks(10); Assert.That(_net.Packets<S2CPlayerPositionPacket>(), Is.Empty);
        }
        [Test] public void ReliableHpAndSnapSyncClearFlagsAfterUse() {
            Play(); var p = _server.CurrentMatch.Players[0]; p.ItemIds[0] = 1; p.Hp = 50;
            _net.Receive(7, new C2SUseItemPacket()); Assert.That(_simulation.Uses, Is.Zero);
            _net.Receive(42, new C2SUseItemPacket()); Ticks(1);
            Assert.That(_net.Sent[0].Packet, Is.TypeOf<S2CItemUsedPacket>());
            Assert.That(_net.Packets<S2CPlayerPositionPacket>().Last().Hp, Is.EqualTo(80));
            p.SyncIsSnap = true; p.NeedsReliableSync = true; Ticks(1);
            Assert.That(_net.Packets<S2CPlayerPositionPacket>().Last().IsSnap, Is.True);
            Assert.That(p.SyncIsSnap || p.NeedsReliableSync, Is.False);
        }
        [Test] public void ExplosionPositionLostAndDrawAreOrderedAndNotPremature() {
            Play(); var m = _server.CurrentMatch;
            _net.Receive(42, new C2SFirePacket { Power = 1 });
            _resolver.OnStep = () => {
                _resolver.OnStep = null;
                m.Send(new S2CProjectileExplodedPacket { Outcome = ProjectileOutcome.Explode });
                foreach (var p in m.Alive()) { p.Hp = 0; p.NeedsReliableSync = true; }
            };
            Ticks(1); Assert.That(_net.Packets<S2CMatchEndPacket>(), Is.Empty);
            Assert.That(_net.Packets<S2CPlayerLostPacket>().Count(), Is.EqualTo(2));
            _resolver.IsIdle = true; Ticks(1);
            Assert.That(_net.Packets<S2CMatchEndPacket>().Single().WinnerSlotIdx, Is.EqualTo(-1));
            var packets = _net.Sent.Select(s => s.Packet).ToList();
            Assert.That(packets.FindIndex(p => p is S2CProjectileExplodedPacket), Is.LessThan(packets.FindIndex(p => p is S2CPlayerPositionPacket)));
            Assert.That(packets.FindIndex(p => p is S2CPlayerPositionPacket), Is.LessThan(packets.FindIndex(p => p is S2CPlayerLostPacket)));
        }
        [Test] public void FellOffIsSentOnceAndTurnSkipsDeadPlayers() {
            Play(4); _simulation.FellOff.Add(1); Ticks(1);
            Assert.That(_net.Packets<S2CPlayerLostPacket>().Single().Reason, Is.EqualTo(LostReason.FellOff));
            Ticks(1499); Assert.That(_server.CurrentMatch.CurrentSlot, Is.EqualTo(2));
            Assert.That(_net.Packets<S2CPlayerLostPacket>().Count(), Is.EqualTo(1));
        }
        [Test] public void ResolverTimeoutAbortsAndSettlingTimeoutCannotHang() {
            Play(); _simulation.Falling.Add(0);
            _net.Receive(42, new C2SFirePacket { Power = 1 }); Ticks(1500);
            Assert.That(_resolver.Aborts, Is.EqualTo(1));
            Assert.That(_server.TurnPhase, Is.EqualTo(TurnPhase.Settling));
            Ticks(250); Assert.That(_server.CurrentMatch.CurrentSlot, Is.EqualTo(1));
        }
        [Test] public void CurrentPlayerDisconnectAdvancesAndLostPrecedesLeft() {
            Play(3); Ticks(1500); Assert.That(_server.CurrentMatch.CurrentSlot, Is.EqualTo(1));
            _net.Sent.Clear(); _net.Leave(7, "RemoteConnectionClose"); Ticks(1);
            Assert.That(_net.Sent[0].Packet, Is.TypeOf<S2CPlayerLostPacket>());
            Assert.That(_net.Sent[1].Packet, Is.TypeOf<S2CPlayerLeftPacket>());
            Assert.That(_net.Packets<S2CPlayerLostPacket>().Single().Reason, Is.EqualTo(LostReason.Quit));
            Assert.That(_server.CurrentMatch.CurrentSlot, Is.EqualTo(2));
        }
        [Test] public void DisconnectedShooterDoesNotCancelFlights() {
            Play(3); Ticks(1500); _net.Receive(7, new C2SFirePacket { Power = 1 });
            _net.Leave(7); Ticks(10);
            Assert.That(_resolver.Steps, Is.EqualTo(10)); Assert.That(_resolver.Aborts, Is.Zero);
            Assert.That(_server.TurnPhase, Is.EqualTo(TurnPhase.Resolving));
            _resolver.IsIdle = true; Ticks(1); Assert.That(_server.CurrentMatch.CurrentSlot, Is.EqualTo(2));
        }
        [Test] public void HostReturnStartsFreshSecondMatchAndPreservesLobbySelections() {
            Play(); var first = _server.CurrentMatch; first.Terrain.SetSolid(0, 0, true);
            first.Players[0].ItemCooldownLeft[0] = 3;
            _net.Leave(7); Ticks(1); Assert.That(_server.Phase, Is.EqualTo(RoomPhase.GameOver));
            _net.Receive(999, new C2SReturnToLobbyPacket()); Assert.That(_server.Phase, Is.EqualTo(RoomPhase.GameOver));
            _net.Receive(42, new C2SReturnToLobbyPacket()); Assert.That(_server.CurrentMatch, Is.Null);
            Join(99, "NewGuest"); _net.Receive(42, new C2SStartGamePacket()); Ticks(150);
            _net.Receive(42, new C2SSceneReadyPacket()); _net.Receive(99, new C2SSceneReadyPacket());
            Assert.That(_loads, Is.EqualTo(2)); Assert.That(_server.CurrentMatch, Is.Not.SameAs(first));
            Assert.That(_server.CurrentMatch.Terrain.SolidCount, Is.Zero);
            Assert.That(_server.CurrentMatch.Players[0].ItemCooldownLeft, Is.EqualTo(new byte[3]));
            Assert.That(_server.CurrentMatch.Tick, Is.Zero);
        }
        [TestCase(RoomPhase.Lobby)] [TestCase(RoomPhase.Countdown)] [TestCase(RoomPhase.Loading)]
        [TestCase(RoomPhase.InGame)] [TestCase(RoomPhase.GameOver)]
        public void HostLeavingClosesEveryPhase(RoomPhase phase) {
            Join(42, "Host"); Join(7, "Guest");
            if (phase != RoomPhase.Lobby) _net.Receive(42, new C2SStartGamePacket());
            if (phase >= RoomPhase.Loading) Ticks(150);
            if (phase >= RoomPhase.InGame) Ready();
            if (phase == RoomPhase.GameOver) { _net.Leave(7); Ticks(1); }
            Assert.That(_server.Phase, Is.EqualTo(phase));
            _net.Leave(42); Assert.That(_server.IsRunning(), Is.False);
        }
    }
}
#endif
