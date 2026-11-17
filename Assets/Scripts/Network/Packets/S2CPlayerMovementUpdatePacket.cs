using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {

    /// <summary>
    /// Gói tin đồng bộ trạng thái chuyển động của người chơi (di chuyển, thay đổi góc bắn)
    /// </summary>
    public class S2CPlayerMovementUpdatePacket : INetMessage {
        public MessageType Type => MessageType.PlayerMovementUpdate;

        public byte PlayerIdx { get; set; }

        public sbyte Direction { get; set; }

        public float Angle { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerIdx = reader.GetByte();
            Direction = reader.GetSByte();
            Angle = reader.GetFloat();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerIdx);
            writer.Put(Direction);
            writer.Put(Angle);
        }
    }
}
