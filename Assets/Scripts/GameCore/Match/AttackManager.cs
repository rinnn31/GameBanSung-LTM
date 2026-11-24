using GunGunAZ.GameCore.Data;
using System.Linq;

namespace GunGunAZ.GameCore.Match {
    public class AttackManager {
        public WeaponData GetStarterOrDefaultWeapon() {
            WeaponList list = GameManager.Instance.WeaponDatas;

            WeaponData weapon = list.Elements.Where(w => w.StarterWeapon).FirstOrDefault();
            if (weapon == null) {
                weapon = list.Elements[0];
            }

            return weapon;
        }
    }
}
