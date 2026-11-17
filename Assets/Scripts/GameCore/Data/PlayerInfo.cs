using LiteNetLib.Utils;
using System;
using UnityEngine;

namespace GunGunAZ.Shared.Player {
    public class PlayerInfo {
        public string PlayerName { get; set; }
        public string Hair {  get; set; }
        public string HairColor { get; set; }
        public string Mask { get; set; }
        public string MaskColor { get; set; }
        public string Helmet { get; set; }
        public string HelmetColor { get; set; }
        public string Armor { get; set; }
        public string ArmorColor { get; set; }

        public void Serialize(NetDataWriter writer) {
            writer.Put(PlayerName);
            writer.Put(Hair); writer.Put(HairColor);
            writer.Put(Mask); writer.Put(MaskColor);
            writer.Put(Helmet); writer.Put(Helmet);
            writer.Put(Armor); writer.Put(ArmorColor);
        }

        public static PlayerInfo Deserialize(NetDataReader reader) {
            return new PlayerInfo() {
                PlayerName = reader.GetString(),
                Hair = reader.GetString(),
                HairColor = reader.GetString(),
                Mask = reader.GetString(),
                MaskColor = reader.GetString(),
                Helmet = reader.GetString(),
                HelmetColor = reader.GetString(),
                Armor = reader.GetString(),
                ArmorColor = reader.GetString(),
            };
        }

        public static PlayerInfo FromPrefs() {
            PlayerInfo playerData = new PlayerInfo();

            playerData.PlayerName = PlayerPrefs.GetString("PlayerName", "Player#123");

            playerData.Hair = PlayerPrefs.GetString("Hair");
            playerData.HairColor = PlayerPrefs.GetString("HairColor");

            playerData.Helmet = PlayerPrefs.GetString("Helmet");
            playerData.HelmetColor = PlayerPrefs.GetString("HelmetColor");

            playerData.Mask = PlayerPrefs.GetString("Mask");
            playerData.MaskColor = PlayerPrefs.GetString("MaskColor");

            playerData.Armor = PlayerPrefs.GetString("Armor");
            playerData.ArmorColor = PlayerPrefs.GetString("ArmorColor");

            return playerData;
        }

        public void SaveToPrefs() {
            PlayerPrefs.SetString("PlayerName", PlayerName);

            PlayerPrefs.SetString("Hair", Hair);
            PlayerPrefs.SetString("HairColor", HairColor);

            PlayerPrefs.SetString("Helmet", Helmet);
            PlayerPrefs.SetString("HelmetColor", HelmetColor);

            PlayerPrefs.SetString("Mask", Mask);
            PlayerPrefs.SetString("MaskColor", MaskColor);

            PlayerPrefs.SetString("Armor", Armor);
            PlayerPrefs.SetString("ArmorColor", ArmorColor);

            PlayerPrefs.Save();
        }

        public Tuple<string, int, int, int> GetHairStyle() {
            int hue, saturation, value;
            string[] colors = HairColor.Split(':');

            if (!int.TryParse(colors[0], out hue) || !int.TryParse(colors[1], out saturation) || !int.TryParse(colors[2], out value)) {
                hue = 0;
                saturation = 0;
                value = 0;
            }

            return Tuple.Create(Hair, hue, saturation, value);
        }

        public Tuple<string, int, int, int> GetHelmetStyle() {
            int hue, saturation, value;
            string[] colors = HelmetColor.Split(':');

            if (!int.TryParse(colors[0], out hue) || !int.TryParse(colors[1], out saturation) || !int.TryParse(colors[2], out value)) {
                hue = 0;
                saturation = 0;
                value = 0;
            }

            return Tuple.Create(Helmet, hue, saturation, value);
        }

        public Tuple<string, int, int, int> GetMaskStyle() {
            int hue, saturation, value;
            string[] colors = MaskColor.Split(':');

            if (!int.TryParse(colors[0], out hue) || !int.TryParse(colors[1], out saturation) || !int.TryParse(colors[2], out value)) {
                hue = 0;
                saturation = 0;
                value = 0;
            }

            return Tuple.Create(Mask, hue, saturation, value);
        }

        public Tuple<string, int, int, int> GetArmorStyle() {
            int hue, saturation, value;
            string[] colors = ArmorColor.Split(':');

            if (colors.Length != 3 || !int.TryParse(colors[0], out hue) || !int.TryParse(colors[1], out saturation) || !int.TryParse(colors[2], out value)) {
                hue = 0;
                saturation = 0;
                value = 0;
            }

            return Tuple.Create(Armor, hue, saturation, value);
        }

        public bool IsSamePlayer(PlayerInfo other) {
            return other.PlayerName.ToLower() == PlayerName.ToLower();
        }
    }
}