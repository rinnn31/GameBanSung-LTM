using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    internal class S2CCrateCollectedPacket : INetMessage {
        public MessageType Type => MessageType.CrateCollected;

        public uint CrateId { get; set; }

        public void Deserialize(NetDataReader reader) {
            CrateId = reader.GetUInt();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(CrateId);
        }
    }
}
