using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class PlayerPlateManager : MonoBehaviour {
        public GameObject platePrefab;
        public GameObject contentLayout;

        private Dictionary<string, PlayerPlateView> _plates = new Dictionary<string, PlayerPlateView>();

        public void Add(string playerName, Sprite avatar, Color color, string weaponName, int lives, int ammo) {
            GameObject plate = Instantiate(platePrefab);
            PlayerPlateView view = plate.GetComponent<PlayerPlateView>();
            view.Initialize(playerName, color, avatar, lives, weaponName, ammo);

            plate.transform.SetParent(contentLayout.transform);
            _plates.Add(playerName, view);
        }

        public void SetLives(string playerName, int lives) {
            _plates[playerName].SetLives(lives);
        }

        public void SetAmmo(string playerName, int ammo) {
            _plates[playerName].SetAmmo(ammo);
        }

        public void SetWeaponName(string playerName, string weaponName) {
            _plates[playerName].SetWeapon(weaponName);
        }
    }
}
