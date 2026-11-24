using LiteNetLib.Utils;
using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    public class Projectile : INetSerializable{
        public uint Id;
        public string Source;
        public Vector2 Velocity;
        public Vector2 Position;
        public float MaxDistance;

        public void Deserialize(NetDataReader reader) {
            Id = reader.GetUInt();
            Source = reader.GetString();
            Velocity = new Vector2(
                reader.GetFloat(),
                reader.GetFloat()
            );
            Position = new Vector2(
                reader.GetFloat(),
                reader.GetFloat()
            );
            MaxDistance = reader.GetFloat();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(Id);
            writer.Put(Source);
            writer.Put(Velocity.x);
            writer.Put(Velocity.y);
            writer.Put(Position.x);
            writer.Put(Position.y);
            writer.Put(MaxDistance);
        }
    }
}
