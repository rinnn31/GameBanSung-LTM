using GunGunAZ.Network;
using LiteNetLib.Utils;

namespace GunGi.Network.Packets {
    public class S2CGameCountdownAbortedPacket : INetMessage {
        public MessageType Type => MessageType.GameCountdownAborted;

        public void Deserialize(NetDataReader reader) {
        }

        public void Serialize(NetDataWriter writer) {
        }
    }
}
