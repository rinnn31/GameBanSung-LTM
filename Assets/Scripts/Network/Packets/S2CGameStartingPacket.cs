using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CGameStartingPacket : INetMessage {
        public MessageType Type => MessageType.GameStarting;

        public int SecondsToStart { get; set; }

        public void Deserialize(NetDataReader reader) {
            SecondsToStart = reader.GetInt();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(SecondsToStart);
        }
    }
}
