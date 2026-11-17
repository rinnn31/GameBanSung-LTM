using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class C2SSceneReadyPacket : INetMessage {
        public MessageType Type => MessageType.SceneReady;
        public void Serialize(NetDataWriter w) {  }
        public void Deserialize(NetDataReader r) {  }
    }
}

