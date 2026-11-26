using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CMineExplodedPacket : INetMessage {
        public MessageType Type => MessageType.MineExploded;

        public uint MineId;

        public void Serialize(NetDataWriter writer) {
            writer.Put(MineId);
        }

        public void Deserialize(NetDataReader reader) {
            MineId = reader.GetUInt();
        }
    }
}