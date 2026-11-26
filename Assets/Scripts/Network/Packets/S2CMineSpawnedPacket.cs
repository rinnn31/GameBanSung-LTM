using GunGunAZ.GameCore.Data;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class S2CMineSpawnedPacket : INetMessage {
        public MessageType Type => MessageType.MineSpawned;

        public Mine Mine;

        public void Serialize(NetDataWriter writer) {
            Mine.Serialize(writer);
        }

        public void Deserialize(NetDataReader reader) {
            Mine = new Mine();
            Mine.Deserialize(reader);
        }
    }
}