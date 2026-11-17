#if UNITY_INCLUDE_TESTS
using System;
using System.Linq;
using GunGunAZ.Network;
using GunGunAZ.Network.Packets;
using GunGunAZ.Shared;
using GunGunAZ.Shared.Player;
using LiteNetLib.Utils;
using NUnit.Framework;
using UnityEngine;

namespace GunGunAZ.Tests.EditMode {
    public class ServerPacketTests {
        private static void RoundTrip<T>(T packet) where T : INetMessage, new() {
            var writer = new NetDataWriter(); packet.Serialize(writer);
            byte[] bytes = writer.CopyData();
            var reader = new NetDataReader(bytes); var copy = new T(); copy.Deserialize(reader);
            Assert.That(reader.AvailableBytes, Is.Zero);
            writer.Reset(); copy.Serialize(writer);
            Assert.That(writer.CopyData(), Is.EqualTo(bytes));
            Assert.That(copy.Type, Is.EqualTo(packet.Type));
        }
        [Test] public void GameplayPacketsRoundTripSignedSlotsTicksAndVectors() {
            RoundTrip(new C2SSceneReadyPacket()); RoundTrip(new C2SReturnToLobbyPacket());
            RoundTrip(new S2CReturnToLobbyPacket()); RoundTrip(new S2CGameStartedPacket());
            RoundTrip(new C2SMoveInputPacket { Direction = -1 }); RoundTrip(new C2SAimPacket { Angle = -89.5f });
            RoundTrip(new C2SFirePacket { Angle = 90, Power = 0.75f, ItemSlotIdx = -1 });
            RoundTrip(new C2SUseItemPacket { ItemSlotIdx = 2 });
            RoundTrip(new S2CPlayerMoveStatePacket { PlayerSlotIdx = 3, Direction = -1, Position = new Vector2(1, 2) });
            RoundTrip(new S2CPlayerAimPacket { PlayerSlotIdx = 3, Angle = -90, Tick = uint.MaxValue });
            RoundTrip(new S2CPlayerPositionPacket { PlayerSlotIdx = 3, Facing = -1, Position = new Vector2(1, 2), Hp = 99, IsSnap = true, Tick = uint.MaxValue });
            RoundTrip(new S2CPlayerLostPacket { PlayerSlotIdx = 2, Reason = LostReason.Disconnected });
            RoundTrip(new S2CMatchEndPacket { WinnerSlotIdx = -1 });
            RoundTrip(new S2CTurnStartPacket { PlayerSlotIdx = 1, TurnTimeMs = 30000, MoveBudget = 6, Wind = -4.5f, TerrainSolidCount = 123, ItemCooldowns = new byte[] { 0, 4, 255 } });
        }
        [Test] public void LobbyWireMigrationPreservesSlotsAndRejectsBadItemCounts() {
            RoundTrip(new S2CJoinAcceptedPacket {
                Players = new[] { new PlayerData { PlayerName = "Host" }, null, new PlayerData { PlayerName = "Guest" }, null },
                MySlotIdx = 2, IsHost = false, HostPlayerName = "Host", SelectedMapId = "first"
            });
            RoundTrip(new S2CPlayerLeftPacket { PlayerSlotIdx = 2 });
            RoundTrip(new C2SUpdateItemPacket { Items = new short[] { 1, 3 } });
            RoundTrip(new C2SUpdateItemPacket { Items = Array.Empty<short>() });
            Assert.Throws<ArgumentException>(() => new C2SUpdateItemPacket { Items = null }.Serialize(new NetDataWriter()));
            Assert.Throws<ArgumentException>(() => new C2SUpdateItemPacket { Items = new short[4] }.Serialize(new NetDataWriter()));
            foreach (int count in new[] { -1, 4, int.MaxValue }) {
                var writer = new NetDataWriter(); writer.Put(count);
                Assert.Throws<ArgumentException>(() => new C2SUpdateItemPacket().Deserialize(new NetDataReader(writer.CopyData())));
            }
        }
        [Test] public void EveryPacketHasUniqueMessageTypeAndCooldownLengthIsBounded() {
            var packetTypes = typeof(INetMessage).Assembly.GetTypes().Where(t => !t.IsAbstract && typeof(INetMessage).IsAssignableFrom(t));
            var ids = packetTypes.Select(t => ((INetMessage)Activator.CreateInstance(t)).Type).ToArray();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Length));
            Assert.Throws<ArgumentException>(() => new S2CTurnStartPacket { ItemCooldowns = new byte[4] }.Serialize(new NetDataWriter()));
            var writer = new NetDataWriter(); writer.Put((byte)1); writer.Put(30); writer.Put(6f); writer.Put(0f); writer.Put(100); writer.Put((byte)255);
            Assert.Throws<ArgumentException>(() => new S2CTurnStartPacket().Deserialize(new NetDataReader(writer.CopyData())));
        }
    }
}
#endif
