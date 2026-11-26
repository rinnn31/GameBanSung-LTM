using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {

    public class C2SReturnToLobbyPacket : INetMessage {
        public MessageType Type => MessageType.ReturnToLobby;

        public void Deserialize(NetDataReader reader) {
        }

        public void Serialize(NetDataWriter writer) {
        }
    }
}
