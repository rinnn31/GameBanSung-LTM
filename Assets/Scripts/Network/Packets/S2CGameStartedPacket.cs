using LiteNetLib.Utils;
using System;

namespace GunGunAZ.Network.Packets {
    public class S2CGameStartedPacket : INetMessage {
        public MessageType Type => MessageType.GameStarted;

        public void Deserialize(NetDataReader reader) {
        }

        public void Serialize(NetDataWriter writer) {
        }
    }
}
