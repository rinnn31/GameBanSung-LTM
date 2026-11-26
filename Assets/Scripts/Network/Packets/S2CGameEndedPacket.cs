using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CGameEndedPacket : INetMessage {
        public MessageType Type => MessageType.GameEnded;

        public string WonPlayer { get; set; }

        public void Deserialize(NetDataReader reader) {
            WonPlayer = reader.GetString();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(WonPlayer);
        }
    }
}
