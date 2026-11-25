using LiteNetLib.Utils;
using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    public class Crate : INetSerializable {
        public uint Id;
        public Vector2 Position;
        public float LandY;
        public bool Landed;

        public void Deserialize(NetDataReader reader) {
            Id = reader.GetUInt();
            Position = new Vector2(
                reader.GetFloat(),
                reader.GetFloat()
            );
            LandY = reader.GetFloat();
            Landed = reader.GetBool();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(Id);
            writer.Put(Position.x);
            writer.Put(Position.y);
            writer.Put(LandY);
            writer.Put(Landed);
        }
    }
}
