using LiteNetLib.Utils;

namespace GunGunAZ.GameCore.Data {
    public class MatchStarterInfo : INetSerializable {
        public int Lives { get; set; }
        public string StarterWeaponId { get; set; }
        public int StarterWeaponAmmo {  get; set; }

        public void Deserialize(NetDataReader reader) {
            Lives = reader.GetInt();
            StarterWeaponId = reader.GetString();
            StarterWeaponAmmo = reader.GetInt();
        }

        public void Serialize(NetDataWriter writer) {
            writer.Put(Lives);
            writer.Put(StarterWeaponId);
            writer.Put(StarterWeaponAmmo);
        }
    }
}
