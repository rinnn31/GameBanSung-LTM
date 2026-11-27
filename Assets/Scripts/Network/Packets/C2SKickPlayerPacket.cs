using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class C2SKickPlayerPacket : INetMessage {
        public MessageType Type => MessageType.KickPlayer;

        public string PlayerName { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerName = reader.GetString();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerName);
        }
    }
}
