using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class S2CReturnToLobbyPacket : INetMessage {
        public MessageType Type => MessageType.ReturnToLobby;
        public void Serialize(NetDataWriter w) {  }
        public void Deserialize(NetDataReader r) {  }
    }
}

