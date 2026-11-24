using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using GunGunAZ.UI.Game;
using GunGunAZ.UI.Views;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GunGunAZ.UI.Scenes {
    public class MainGameController : MonoBehaviour {
        public GameObject playerPrefab;
        public PlayerPlateManager playerPlateManager;
        public SpriteRenderer backgroundRenderer;
        public SpriteRenderer terrainRenderer;
        public Camera camera;
        public ProjectileManager projectileManager;

        private Dictionary<string, PlayerController> _playerControllers = new Dictionary<string, PlayerController>();
        private GameClient _client;

        private void OnEnable() {
            _client = GameManager.Instance.Client;
            _client.GotSnapshot += HandlePlayerSnapshots;
            _client.PlayerRespawned += HandlePlayerRespawned;
            _client.PlayerDied += HandlePlayerDied;
            _client.PlayerFired += HandlePlayerFired;
            _client.PlayerHit += HandlePlayerHit;

            MapData map = GameManager.Instance.MapDatas.Get(_client.SelectedMapId);
            backgroundRenderer.sprite = map.Background;
            terrainRenderer.sprite = map.Terrain;

            for(int i = 0; i< _client.IngamePlayers.Count; i++) {
                PlayerInfo player = _client.IngamePlayers[i];

                string playerName = player.PlayerName;
                Color playerColor = GameConfig.PlayerColors[i];
                WeaponData weapon = GameManager.Instance.WeaponDatas.Get(_client.StarterInfo.StarterWeaponId);

                GameObject playerObject = Instantiate(playerPrefab);
                PlayerController controller = playerObject.GetComponent<PlayerController>();
                controller.Initialize(player, GameConfig.PlayerColors[i]);
                controller.SetGun(weapon.Sprite, weapon.SFX);

                _playerControllers.Add(playerName, controller);
                playerObject.SetActive(false);

                Sprite avatar = controller.character.Body.sprite;
                playerPlateManager.Add(playerName, avatar, playerColor, weapon.Name, _client.StarterInfo.Lives, weapon.Ammo);
            }

            camera.transform.localPosition = new Vector3(0f, 0f, -10f);
            _client.SendReady();
        }

        private void HandlePlayerHit(string arg1, uint arg2) {
            throw new System.NotImplementedException();
        }

        private void HandlePlayerFired(string playerName, Projectile[] projectiles, int remainingCount) {
            _playerControllers[playerName].PlayFiringAnimation();
            foreach (var projectile in projectiles) {
                projectileManager.Spawn(projectile.Id, projectile.Position, projectile.Velocity, projectile.MaxDistance);
            }
            playerPlateManager.SetAmmo(playerName, remainingCount);
        }

        private void HandlePlayerDied(string playerName, string damagedSource, int remainingLiveCount) {
            PlayerController controller = _playerControllers[playerName];
            controller.gameObject.SetActive(false);
            playerPlateManager.SetLives(playerName, remainingLiveCount);
        }

        private void HandlePlayerRespawned(string playerName, string weaponId, int ammo, Vector2 pos) {
            PlayerController controller = _playerControllers[playerName];
            controller.gameObject.SetActive(true);
            controller.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        }

        private void HandlePlayerSnapshots(PlayerSnapshot[] snapshots) {
            foreach (PlayerSnapshot playerSnapshot in snapshots) {
                _playerControllers[playerSnapshot.Name].HandlePlayerState(playerSnapshot);
            }
        }
    }
}
