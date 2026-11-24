using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Game {
    public class PlayerPlateView : MonoBehaviour {
        public TMP_Text txtPlayerName;
        public TMP_Text txtLiveCount;
        public TMP_Text txtWeaponName;
        public TMP_Text txtAmmo;
        public Image imgAvatar;

        public void Initialize(string playerName, Color color, Sprite avatar, int lives, string weaponName, int ammo) {
            txtPlayerName.text = playerName;
            txtPlayerName.color = color;
            txtLiveCount.text = lives.ToString();
            txtWeaponName.text = weaponName;
            txtAmmo.text = ammo.ToString();
            imgAvatar.sprite = avatar;
        }

        public void SetAmmo(int ammo) {
            if (ammo == -1) {
                txtAmmo.text = "\u221E";
            } else if (ammo == 0) {
                txtAmmo.text = "-";
            } else {
                txtAmmo.text = ammo.ToString();
            }
        }

        public void SetLives(int lives) {
            if (lives == -1) {
                txtLiveCount.text = "\u221E";
            } else {
                txtLiveCount.text = lives.ToString();
            }
        }

        public void SetWeapon(string weaponName) {
            txtWeaponName.text = weaponName;
        }

    }
}
