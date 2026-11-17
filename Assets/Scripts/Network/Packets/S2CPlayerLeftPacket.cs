using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CPlayerLeftPacket : INetMessage {
        public MessageType Type => MessageType.PlayerLeft;

        public byte PlayerSlotIdx { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerSlotIdx = reader.GetByte();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerSlotIdx);
        }
    }
}
