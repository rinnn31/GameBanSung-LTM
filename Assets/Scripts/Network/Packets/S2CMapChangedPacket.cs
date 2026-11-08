using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CMapChangedPacket : INetMessage {
        public MessageType Type => MessageType.MapChanged;

        public string NewMapId { get; set; }

        public void Deserialize(NetDataReader reader) {
            NewMapId = reader.GetString();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(NewMapId);
        }
    }
}
