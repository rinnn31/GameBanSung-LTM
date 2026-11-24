using LiteNetLib.Utils;
using UnityEngine;

namespace GunGunAZ.Network.Packets {
    public class S2CPlayerRespawnedPacket : INetMessage {
        public MessageType Type => MessageType.PlayerRespawned;

        public string PlayerName { get; set; }
        public string WeaponId { get; set; }
        public int Ammo { get; set; }
        public Vector2 SpawnPos { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerName = reader.GetString();
            WeaponId = reader.GetString();
            Ammo = reader.GetInt();
            SpawnPos = new Vector2(
                reader.GetFloat(),
                reader.GetFloat()
            );
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerName);
            writer.Put(WeaponId);
            writer.Put(Ammo);
            writer.Put(SpawnPos.x);
            writer.Put(SpawnPos.y);
        }
    }
}
