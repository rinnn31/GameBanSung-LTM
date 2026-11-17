using LiteNetLib.Utils;
using UnityEngine;

namespace GunGunAZ.Network.Packets {

    /// <summary>
    /// Gói tin gửi khi người chơi bắt đầu bắn
    /// </summary>
    public class S2CPlayerFiredPacket : INetMessage {
        public MessageType Type => MessageType.PlayerFired;

        public float Angle { get; set; }

        public byte PlayerIdx { get; set; }

        public Vector2 Origin { get; set; }

        public Vector2 Velocity { get; set; }

        public ushort ProjectileId { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerIdx = reader.GetByte();
            Angle = reader.GetFloat();
            Origin = new Vector2(
                reader.GetFloat(),
                reader.GetFloat()
            );
            Velocity = new Vector2(
                reader.GetFloat(),
                reader.GetFloat()
            );
            ProjectileId = reader.GetUShort();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerIdx);
            writer.Put(Angle);
            writer.Put(Origin.x);
            writer.Put(Origin.y);
            writer.Put(Velocity.x);
            writer.Put(Velocity.y);
            writer.Put(ProjectileId);
        }
    }
}
