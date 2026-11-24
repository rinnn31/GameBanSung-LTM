using GunGunAZ.GameCore.Data;
using LiteNetLib.Utils;

namespace GunGunAZ.Network.Packets {
    internal class S2CPlayerFiredPacket : INetMessage {
        public MessageType Type => MessageType.PlayerFired;

        public string PlayerName { get; set; }

        public Projectile[] Projectiles { get; set; }

        public int RemainingBullets { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerName = reader.GetString();
            Projectiles = reader.GetArray<Projectile>();
            RemainingBullets = reader.GetInt();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerName);
            writer.PutArray(Projectiles);
            writer.Put(RemainingBullets);
        }
    }
}
