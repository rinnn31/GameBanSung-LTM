using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class S2CPlayerMoveStatePacket : INetMessage {
        public MessageType Type => MessageType.PlayerMoveState;
        public byte PlayerSlotIdx;
        public sbyte Direction;
        public Vector2 Position;
        public void Serialize(NetDataWriter w) { w.Put(PlayerSlotIdx); w.Put(Direction); w.Put(Position.x); w.Put(Position.y); }
        public void Deserialize(NetDataReader r) { PlayerSlotIdx = r.GetByte(); Direction = r.GetSByte(); Position = new Vector2(r.GetFloat(), r.GetFloat()); }
    }
}

