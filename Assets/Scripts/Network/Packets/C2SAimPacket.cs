using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {

    /// <summary>
    /// Gói tin gửi khi người chơi thay đổi góc bắn
    /// </summary>
    public class C2SAimPacket : INetMessage {
        public MessageType Type => MessageType.Aim;

        public float Angle { get; set; }

        public void Deserialize(NetDataReader reader) {
            Angle = reader.GetFloat();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(Angle);
        }
    }
}
