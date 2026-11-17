using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {

    /// <summary>
    /// Gói tin gửi khi có người chơi sử dụng item
    /// </summary>
    public class S2CItemUsedPacket : INetMessage {
        public MessageType Type => MessageType.ItemUsed;

        public byte PlayerIdx {  get; set; }

        public string ItemId { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerIdx = reader.GetByte();
            ItemId = reader.GetString();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerIdx);
            writer.Put(ItemId);
        }
    }
}
