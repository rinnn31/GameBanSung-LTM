using GunGunAZ.Shared;
using LiteNetLib.Utils;
namespace GunGunAZ.Network.Packets {
    public class S2CItemUsedPacket : INetMessage {
        public MessageType Type => MessageType.ItemUsed;
        public byte PlayerSlotIdx;
        public byte ItemSlotIdx;
        public short ItemId;
        public void Serialize(NetDataWriter w) { w.Put(PlayerSlotIdx); w.Put(ItemSlotIdx); w.Put(ItemId); }
        public void Deserialize(NetDataReader r) { PlayerSlotIdx=r.GetByte(); ItemSlotIdx=r.GetByte(); ItemId=r.GetShort(); }
    }
}
