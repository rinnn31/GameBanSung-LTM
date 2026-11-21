using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.GameCore.Data {

    [CreateAssetMenu(fileName = "WeaponList", menuName = "Game/WeaponList")]
    public class WeaponList : ScriptableObject {
        public List<WeaponData> Elements;

        public WeaponData Get(string id) => Elements.Find(x => x.Id == id);
    }
}
