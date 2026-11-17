using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {

    /// <summary>
    /// Gói tin gửi khi người chơi thay đổi trạng thái di chuyển  (trong lượt)
    /// </summary>
    public class C2SMoveInputPacket : INetMessage {
        public MessageType Type => MessageType.MoveInput;

        public sbyte Direction { get; set; }

        public void Deserialize(NetDataReader reader) {
            Direction = reader.GetSByte();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(Direction);
        }
    }
}
