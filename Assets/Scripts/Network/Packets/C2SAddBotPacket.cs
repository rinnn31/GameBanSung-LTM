using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    public class C2SAddBotPacket : INetMessage {
        public MessageType Type => MessageType.AddBot;

        public void Deserialize(NetDataReader reader) {
            
        }

        public void Serialize(NetDataWriter writer) {
        }
    }
}
