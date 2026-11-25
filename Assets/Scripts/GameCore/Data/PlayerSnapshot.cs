using LiteNetLib.Utils;
using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    public enum Flags : byte {
        Alive = 1,
        JumpEvent = 2,
        OnGround = 4,
        Aiming = 8,
    }

    public class PlayerSnapshot : INetSerializable {
        public string Name { get; set; }
        public Vector2 Position { get; set; }
        public Vector2 Velocity { get; set; }
        public bool FacingRight { get; set; }
        public byte Flags { get; set; }

        public void Deserialize(NetDataReader reader) {
            Name = reader.GetString();
            Position = new Vector2(
                reader.GetFloat(),
                reader.GetFloat()
            );
            Velocity = new Vector2(
                reader.GetFloat(),
                reader.GetFloat()
            );
            FacingRight = reader.GetBool();
            Flags = reader.GetByte();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(Name);
            writer.Put(Position.x);
            writer.Put(Position.y);
            writer.Put(Velocity.x);
            writer.Put(Velocity.y);
            writer.Put(FacingRight);
            writer.Put(Flags);
        }
    }
}
