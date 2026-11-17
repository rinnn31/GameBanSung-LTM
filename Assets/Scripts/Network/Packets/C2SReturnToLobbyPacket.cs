using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class C2SReturnToLobbyPacket : INetMessage {
        public MessageType Type => MessageType.RequestReturnToLobby;
        public void Serialize(NetDataWriter w) {  }
        public void Deserialize(NetDataReader r) {  }
    }
}

