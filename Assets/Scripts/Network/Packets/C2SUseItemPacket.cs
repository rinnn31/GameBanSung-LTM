using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {

    /// <summary>
    /// Gói tin gửi khi người chơi muốn sử dụng vật phẩm (trọng lượt)
    /// </summary>
    public class C2SUseItemPacket : INetMessage {
        public MessageType Type => MessageType.UseItem;

        public byte ItemIdx { get; set; }

        public void Deserialize(NetDataReader reader) {
            ItemIdx = reader.GetByte();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(ItemIdx);
        }
    }
}
