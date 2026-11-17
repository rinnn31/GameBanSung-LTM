using GunGunAZ.Shared;
using LiteNetLib.Utils;
using UnityEngine;
namespace GunGunAZ.Network.Packets {
    public class S2CItemEffectPacket : INetMessage {
        // INetMessage.Type is explicit because the wire contract calls the item type Type.
        MessageType INetMessage.Type => MessageType.ItemEffect;
        public ItemType Type;
        public byte SourceSlot;
        public sbyte TargetSlot;
        public Vector2 FromPos, ToPos;
        public void Serialize(NetDataWriter w) { w.Put((byte)Type); w.Put(SourceSlot); w.Put(TargetSlot); w.Put(FromPos.x); w.Put(FromPos.y); w.Put(ToPos.x); w.Put(ToPos.y); }
        public void Deserialize(NetDataReader r) { Type=(ItemType)r.GetByte(); SourceSlot=r.GetByte(); TargetSlot=r.GetSByte(); FromPos=new Vector2(r.GetFloat(),r.GetFloat()); ToPos=new Vector2(r.GetFloat(),r.GetFloat()); }
    }
}


