using LiteNetLib.Utils;
using UnityEngine;
namespace GunGunAZ.Network.Packets {
    public class S2CPlayerFirePacket : INetMessage {
        public MessageType Type => MessageType.PlayerFire;
        public byte PlayerSlotIdx;
        public float Angle, Power;
        public short ItemId;
        public ushort ProjectileId;
        public Vector2 Origin, Velocity;
        public void Serialize(NetDataWriter w) { w.Put(PlayerSlotIdx); w.Put(Angle); w.Put(Power); w.Put(ItemId); w.Put(ProjectileId); w.Put(Origin.x); w.Put(Origin.y); w.Put(Velocity.x); w.Put(Velocity.y); }
        public void Deserialize(NetDataReader r) { PlayerSlotIdx=r.GetByte(); Angle=r.GetFloat(); Power=r.GetFloat(); ItemId=r.GetShort(); ProjectileId=r.GetUShort(); Origin=new Vector2(r.GetFloat(),r.GetFloat()); Velocity=new Vector2(r.GetFloat(),r.GetFloat()); }
    }
}
