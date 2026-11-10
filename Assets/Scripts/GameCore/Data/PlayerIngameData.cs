using System.Collections.Generic;

namespace GunGunAZ.GameCore.Data {
    public class Item {
        public string Id { get; set; }
        public int Cooldown { get; set; }
        public int CurrentCooldown { get; set; }
    }
    public class PlayerIngameData {
        public string PlayerName { get; set; }
        public List<Item> Items { get; set; }
        public int Health { get; set; }
        public int MaxHealth { get; set; }
    }
}
