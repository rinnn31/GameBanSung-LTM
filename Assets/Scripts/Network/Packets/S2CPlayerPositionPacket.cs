using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class S2CPlayerPositionPacket : INetMessage {
        public MessageType Type => MessageType.PlayerPosition;
        public byte PlayerSlotIdx;
        public Vector2 Position;
        public sbyte Facing;
        public byte Hp;
        public bool IsSnap;
        public uint Tick;
        public void Serialize(NetDataWriter w) { w.Put(PlayerSlotIdx); w.Put(Position.x); w.Put(Position.y); w.Put(Facing); w.Put(Hp); w.Put(IsSnap); w.Put(Tick); }
        public void Deserialize(NetDataReader r) { PlayerSlotIdx = r.GetByte(); Position = new Vector2(r.GetFloat(), r.GetFloat()); Facing = r.GetSByte(); Hp = r.GetByte(); IsSnap = r.GetBool(); Tick = r.GetUInt(); }
    }
}

