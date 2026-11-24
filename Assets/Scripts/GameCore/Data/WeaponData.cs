using UnityEngine;

namespace GunGunAZ.GameCore.Data {

    [CreateAssetMenu(fileName = "WeaponData", menuName = "Game/WeaponData")]
    public class WeaponData : ScriptableObject {
        public string Id;
        public string Name;
        public Sprite Sprite;
        public float Recoil;
        public int FireCooldown;
        public bool IsHeavy;
        public float BulletSpeed;
        public float Power;
        public int Ammo;
        public int ProjectileCount;
        public float SpreadAngle;
        public bool StarterWeapon;
    }
}
