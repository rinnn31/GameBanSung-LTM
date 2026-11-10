using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class C2SStartGamePacket : INetMessage {
        public MessageType Type => MessageType.StartGame;

        public void Deserialize(NetDataReader reader) {
        }

        public void Serialize(NetDataWriter writer) {
        }
    }
}
