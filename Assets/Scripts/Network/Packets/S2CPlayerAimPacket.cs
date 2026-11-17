using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class S2CPlayerAimPacket : INetMessage {
        public MessageType Type => MessageType.PlayerAim;
        public byte PlayerSlotIdx;
        public float Angle;
        public uint Tick;
        public void Serialize(NetDataWriter w) { w.Put(PlayerSlotIdx); w.Put(Angle); w.Put(Tick); }
        public void Deserialize(NetDataReader r) { PlayerSlotIdx = r.GetByte(); Angle = r.GetFloat(); Tick = r.GetUInt(); }
    }
}

