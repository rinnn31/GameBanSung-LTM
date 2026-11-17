using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class C2SFirePacket : INetMessage {
        public MessageType Type => MessageType.Fire;
        public float Angle;
        public float Power;
        public sbyte ItemSlotIdx = -1;
        public void Serialize(NetDataWriter w) { w.Put(Angle); w.Put(Power); w.Put(ItemSlotIdx); }
        public void Deserialize(NetDataReader r) { Angle = r.GetFloat(); Power = r.GetFloat(); ItemSlotIdx = r.GetSByte(); }
    }
}

