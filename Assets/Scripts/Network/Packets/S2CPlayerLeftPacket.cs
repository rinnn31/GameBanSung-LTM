using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    internal class S2CPlayerLeftPacket : INetMessage {
        public MessageType Type => MessageType.PlayerLeft;

        public string PlayerName { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerName = reader.GetString();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerName);
        }
    }
}
