using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    internal class S2CPlayerHitPacket : INetMessage {
        public MessageType Type => MessageType.PlayerHit;

        public string PlayerName { get; set; }

        public uint ProjectileId { get; set; }

        public int HitStreak { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerName = reader.GetString();
            ProjectileId = reader.GetUInt();
            HitStreak = reader.GetInt();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerName);
            writer.Put(ProjectileId);
            writer.Put(HitStreak);
        }
    }
}
