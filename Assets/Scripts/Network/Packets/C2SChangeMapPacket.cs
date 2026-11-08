using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class C2SChangeMapPacket : INetMessage {
        public MessageType Type => MessageType.ChangeMap;

        public int Delta {  get; set; }

        public void Deserialize(NetDataReader reader) {
            Delta = reader.GetInt();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(Delta);
        }
    }
}
