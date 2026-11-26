using LiteNetLib.Utils;
using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    public class Mine : INetSerializable {
        public uint Id;
        public string OwnerName;
        public Vector2 Position;
        public Vector2 Velocity;
        public Vector2 LandPosition;
        public float LandTime;
        public float FuseDuration;

        public float ElapsedTime;

        public void Serialize(NetDataWriter writer) {
            writer.Put(Id);
            writer.Put(OwnerName);
            writer.Put(Position.x);
            writer.Put(Position.y);
            writer.Put(Velocity.x);
            writer.Put(Velocity.y);
            writer.Put(LandPosition.x);
            writer.Put(LandPosition.y);
            writer.Put(LandTime);
            writer.Put(FuseDuration);
        }

        public void Deserialize(NetDataReader reader) {
            Id = reader.GetUInt();
            OwnerName = reader.GetString();
            Position = new Vector2(reader.GetFloat(), reader.GetFloat());
            Velocity = new Vector2(reader.GetFloat(), reader.GetFloat());
            LandPosition = new Vector2(reader.GetFloat(), reader.GetFloat());
            LandTime = reader.GetFloat();
            FuseDuration = reader.GetFloat();
            ElapsedTime = 0f;
        }
    }
}