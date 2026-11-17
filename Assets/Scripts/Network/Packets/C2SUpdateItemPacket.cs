using LiteNetLib.Utils;
using GunGunAZ.Shared;
using System;

namespace GunGunAZ.Network.Packets {
    public class C2SUpdateItemPacket : INetMessage {
        public MessageType Type => MessageType.UpdateItems;

        public short[] Items { get; set; } = Array.Empty<short>();

        public void Deserialize(NetDataReader reader) {
            int length = reader.GetInt();
            if (length < 0 || length > GameConfig.MaxItemSlots)
                throw new ArgumentException("Invalid item count.");
            Items = new short[length];
            for (int i = 0; i < length; i++) Items[i] = reader.GetShort();
        }

        public void Serialize(NetDataWriter writer) {
            if (Items == null || Items.Length > GameConfig.MaxItemSlots)
                throw new ArgumentException("Invalid item count.");

            writer.Put(Items.Length);
            foreach (short item in Items) {
                writer.Put(item);
            }
        }
    }
}
