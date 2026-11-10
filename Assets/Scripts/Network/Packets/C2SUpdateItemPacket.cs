using LiteNetLib.Utils;
using System.Collections.Generic;

namespace GunGunAZ.Network.Packets {
    public class C2SUpdateItemPacket : INetMessage {
        public MessageType Type => MessageType.UpdateItems;

        public List<string> Items { get; set; }

        public void Deserialize(NetDataReader reader) {
            Items = new List<string>();
            int length = reader.GetInt();
            while (length-- > 0) {
                string item = reader.GetString();
                Items.Add(item);
            }
        }

        public void Serialize(NetDataWriter writer) {
            if (Items == null) return;

            writer.Put(Items.Count);
            foreach (string item in Items) {
                writer.Put(item);
            }
        }
    }
}
