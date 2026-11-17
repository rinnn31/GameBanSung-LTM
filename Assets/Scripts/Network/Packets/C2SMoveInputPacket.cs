using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class C2SMoveInputPacket : INetMessage {
        public MessageType Type => MessageType.MoveInput;
        public sbyte Direction;
        public void Serialize(NetDataWriter w) { w.Put(Direction); }
        public void Deserialize(NetDataReader r) { Direction = r.GetSByte(); }
    }
}

