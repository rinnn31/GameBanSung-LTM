using LiteNetLib.Utils;
using System;

namespace GunGunAZ.Network.Packets {
    public class S2CGameStartedPacket : INetMessage {
        public MessageType Type => MessageType.GameStarted;

        public void Deserialize(NetDataReader reader) {
            throw new NotImplementedException();
        }

        public void Serialize(NetDataWriter writer) {
            throw new NotImplementedException();
        }
    }
}
