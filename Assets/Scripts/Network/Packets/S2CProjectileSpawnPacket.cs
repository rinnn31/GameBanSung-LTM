using GunGunAZ.Shared;
using LiteNetLib.Utils;
using UnityEngine;
namespace GunGunAZ.Network.Packets {
    public class S2CProjectileSpawnPacket : INetMessage {
        public MessageType Type => MessageType.ProjectileSpawn;
        public ushort ProjectileId, ParentId;
        public ProjectileKind Kind;
        public short ItemId;
        public Vector2 Origin, Velocity;
        public void Serialize(NetDataWriter w) { w.Put(ProjectileId); w.Put(ParentId); w.Put((byte)Kind); w.Put(ItemId); w.Put(Origin.x); w.Put(Origin.y); w.Put(Velocity.x); w.Put(Velocity.y); }
        public void Deserialize(NetDataReader r) { ProjectileId=r.GetUShort(); ParentId=r.GetUShort(); Kind=(ProjectileKind)r.GetByte(); ItemId=r.GetShort(); Origin=new Vector2(r.GetFloat(),r.GetFloat()); Velocity=new Vector2(r.GetFloat(),r.GetFloat()); }
    }
}
