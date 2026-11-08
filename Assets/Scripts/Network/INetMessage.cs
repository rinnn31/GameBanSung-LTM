using LiteNetLib.Utils;

namespace GunGunAZ.Network {
    public interface INetMessage {
        MessageType Type { get; }
        void Serialize(NetDataWriter writer);
        void Deserialize(NetDataReader reader);
    }
}
