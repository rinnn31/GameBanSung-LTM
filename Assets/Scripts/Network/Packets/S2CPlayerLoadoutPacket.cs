using LiteNetLib.Utils;
using UnityEngine;

namespace GunGunAZ.Network.Packets {
    public class S2CPlayerLoadoutPacket : INetMessage {
        public MessageType Type => MessageType.PlayerLoadout;

        public string PlayerName { get; set; }
        public string WeaponId { get; set; }
        public int Ammo { get; set; }

        public void Deserialize(NetDataReader reader) {
            PlayerName = reader.GetString();
            WeaponId = reader.GetString();
            Ammo = reader.GetInt();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerName);
            writer.Put(WeaponId);
            writer.Put(Ammo);
        }
    }
}
