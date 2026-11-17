using LiteNetLib.Utils;
using System.Collections.Generic;

namespace GunGunAZ.Network.Packets {

    /// <summary>
    /// Gói tin người chơi muốn cập nhật danh sách vật phẩm dùng trong trận (chỉ lobby)
    /// </summary>
    public class C2SUpdateItemPacket : INetMessage {
        public MessageType Type => MessageType.UpdateItems;

        public string[] Items { get; set; }

        public void Deserialize(NetDataReader reader) {
            Items = reader.GetStringArray();
        }

        public void Serialize(NetDataWriter writer) {
            writer.PutArray(Items, Items.Length);
        }
    }
}
