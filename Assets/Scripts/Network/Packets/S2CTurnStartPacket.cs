using System;
using GunGunAZ.Shared;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CTurnStartPacket : INetMessage {
        public MessageType Type => MessageType.TurnStart;
        public byte PlayerSlotIdx;
        public int TurnTimeMs;
        public float MoveBudget, Wind;
        public int TerrainSolidCount;
        public byte[] ItemCooldowns = Array.Empty<byte>();
        public void Serialize(NetDataWriter w) {
            if (ItemCooldowns == null || ItemCooldowns.Length > GameConfig.MaxItemSlots)
                throw new ArgumentException("Invalid cooldown count.");
            w.Put(PlayerSlotIdx); w.Put(TurnTimeMs); w.Put(MoveBudget); w.Put(Wind); w.Put(TerrainSolidCount);
            w.Put((byte)ItemCooldowns.Length);
            foreach (byte cooldown in ItemCooldowns) w.Put(cooldown);
        }
        public void Deserialize(NetDataReader r) {
            PlayerSlotIdx = r.GetByte(); TurnTimeMs = r.GetInt(); MoveBudget = r.GetFloat();
            Wind = r.GetFloat(); TerrainSolidCount = r.GetInt();
            int count = r.GetByte();
            if (count > GameConfig.MaxItemSlots) throw new ArgumentException("Invalid cooldown count.");
            ItemCooldowns = new byte[count];
            for (int i = 0; i < count; i++) ItemCooldowns[i] = r.GetByte();
        }
    }
}

