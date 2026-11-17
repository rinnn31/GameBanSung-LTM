using System;
using GunGunAZ.Shared;
using LiteNetLib.Utils;
using UnityEngine;
namespace GunGunAZ.Network.Packets {
    public class S2CProjectileExplodedPacket : INetMessage {
        public MessageType Type => MessageType.ProjectileExploded;
        public ushort ProjectileId;
        public ProjectileOutcome Outcome;
        public Vector2 Position;
        public Vector2Int CenterPx;
        public int RadiusPx;
        public HitInfo[] Hits = Array.Empty<HitInfo>();
        public void Serialize(NetDataWriter w) {
            w.Put(ProjectileId); w.Put((byte)Outcome); w.Put(Position.x); w.Put(Position.y); w.Put(CenterPx.x); w.Put(CenterPx.y); w.Put(RadiusPx);
            if (Hits != null && Hits.Length > Constants.MaxConnection) throw new InvalidOperationException("Too many hits.");
            w.Put((byte)(Hits?.Length ?? 0));
            if (Hits != null) foreach (var h in Hits) { w.Put(h.PlayerSlotIdx); w.Put(h.Damage); }
        }
        public void Deserialize(NetDataReader r) {
            ProjectileId=r.GetUShort(); Outcome=(ProjectileOutcome)r.GetByte(); Position=new Vector2(r.GetFloat(),r.GetFloat()); CenterPx=new Vector2Int(r.GetInt(),r.GetInt()); RadiusPx=r.GetInt();
            int count=r.GetByte(); if(count>Constants.MaxConnection) throw new InvalidOperationException("Too many hits.");
            Hits=new HitInfo[count]; for(int i=0;i<count;i++) Hits[i]=new HitInfo { PlayerSlotIdx=r.GetByte(), Damage=r.GetByte() };
        }
    }
}
