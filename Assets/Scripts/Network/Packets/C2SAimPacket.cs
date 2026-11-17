using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class C2SAimPacket : INetMessage {
        public MessageType Type => MessageType.Aim;
        public float Angle;
        public void Serialize(NetDataWriter w) { w.Put(Angle); }
        public void Deserialize(NetDataReader r) { Angle = r.GetFloat(); }
    }
}

