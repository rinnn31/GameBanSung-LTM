using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {

    /// <summary>
    /// Gói tin gửi khi người chơi nhấn nút bắn
    /// </summary>
    public class C2SFirePacket : INetMessage {
        public MessageType Type => MessageType.Fire;

        public float Power { get; set; }

        public float Angle { get; set; }

        public void Deserialize(NetDataReader reader) {
            Power = reader.GetFloat();
            Angle = reader.GetFloat();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(Power);
            writer.Put(Angle);
        }
    }
}
