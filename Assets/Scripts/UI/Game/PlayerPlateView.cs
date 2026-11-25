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
        public TMP_Text txtGameOver;

        public void Initialize(string playerName, Color color, Sprite avatar, int lives, string weaponName, int ammo) {
            txtPlayerName.text = playerName;
            txtPlayerName.color = color;
            txtWeaponName.text = weaponName;
            imgAvatar.sprite = avatar;
            SetAmmo(ammo);
            SetLives(lives);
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

            txtGameOver.gameObject.SetActive(lives == 0);
        }

        public void SetWeapon(string weaponName) {
            txtWeaponName.text = weaponName;
        }

    }
}
