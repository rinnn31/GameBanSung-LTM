using GunGunAZ.GameCore.Data;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    internal class S2CCrateSpawnedPacket : INetMessage {
        public MessageType Type => MessageType.CrateSpawned;

        public Crate Crate { get; set; }

        public void Deserialize(NetDataReader reader) {
            Crate = new Crate();
            Crate.Deserialize(reader);
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(Crate);
        }
    }
}
