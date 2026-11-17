using LiteNetLib.Utils;
using UnityEngine;
using GunGunAZ.Shared;

namespace GunGunAZ.Network.Packets {
    public class C2SUseItemPacket : INetMessage {
        public MessageType Type => MessageType.UseItem;
        public byte ItemSlotIdx;
        public void Serialize(NetDataWriter w) { w.Put(ItemSlotIdx); }
        public void Deserialize(NetDataReader r) { ItemSlotIdx = r.GetByte(); }
    }
}

