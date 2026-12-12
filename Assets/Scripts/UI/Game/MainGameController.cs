using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using GunGunAZ.UI.Views;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class MainGameController : MonoBehaviour {
        public GameObject playerPrefab;
        public PlayerPlateManager playerPlateManager;
        public SpriteRenderer backgroundRenderer;
        public SpriteRenderer terrainRenderer;
        public Camera camera;
        public ProjectileManager projectileManager;
        public MessageBoxManager messageBoxManager;
        public OffscreenIndicatorManager offscreenIndicatorManager;
        public PopupManager popupManager;
        public FollowCamera followCamera;
        public ParallaxBackgroundView parallaxBackground;
        public CrateViewManager crateViewManager;
        public MineViewManager mineViewManager;
        public DroppedWeaponVFX droppedWeaponVFX;
        public EndgameUI endgameUI;
        public DustEffectManager dustEffectManager;

        private Dictionary<string, PlayerController> _playerControllers = new Dictionary<string, PlayerController>();
        private GameClient _client;

        private void Start() {
            _client = GameManager.Instance.Client;
            _client.GotSnapshot += HandlePlayerSnapshots;
            _client.PlayerRespawned += HandlePlayerRespawned;
            _client.PlayerDied += HandlePlayerDied;
            _client.PlayerFired += HandlePlayerFired;
            _client.PlayerHit += HandlePlayerHit;
            _client.PlayerLeft += HandlePlayerLeft;
            _client.PlayerLoadout += HanldePlayerLoadout;
            _client.CrateSpawned += HandleCrateSpawned;
            _client.CrateCollected += HandleCrateCollected;
            _client.MineSpawned += HandleMineSpawned;
            _client.MineExploded += HandleMineExploded;
            _client.GameEnded += HandleGameEnded;

            MapData map = GameManager.Instance.MapDatas.Get(_client.SelectedMapId);
            backgroundRenderer.sprite = map.Background;
            terrainRenderer.sprite = map.Terrain;

            dustEffectManager.SetTerrain(terrainRenderer);

            for (int i = 0; i < _client.IngamePlayers.Count; i++) {
                PlayerInfo player = _client.IngamePlayers[i];

                string playerName = player.PlayerName;
                Color playerColor = GameConfig.PlayerColors[i];
                WeaponData weapon = GameManager.Instance.WeaponDatas.Get(_client.StarterInfo.StarterWeaponId);

                AudioSource playerSfxSource = gameObject.AddComponent<AudioSource>();
                playerSfxSource.playOnAwake = false;

                GameObject playerObject = Instantiate(playerPrefab);
                PlayerController controller = playerObject.GetComponent<PlayerController>();
                controller.sfxSource = playerSfxSource;
                controller.Initialize(player, GameConfig.PlayerColors[i]);
                controller.SetGun(weapon.Sprite, weapon.FireSfx, weapon.ReloadSfx, false);
                controller.OnGunDiscarded += (sprite, pos, rot, scale, facingRight, sortingLayerID, sortingOrder) => {
                    droppedWeaponVFX.TossGun(sprite, pos, rot, scale, facingRight, sortingLayerID, sortingOrder);
                };
                controller.dustEffectManager = dustEffectManager;

                _playerControllers.Add(playerName, controller);
                playerObject.SetActive(false);

                Sprite avatar = controller.character.Body.sprite;
                playerPlateManager.Add(playerName, avatar, playerColor, weapon.Name, _client.StarterInfo.Lives, weapon.Ammo);
            }

            PlayerController localController = _playerControllers[_client.ClientPlayer.PlayerName];

            if (followCamera != null) {
                followCamera.Initialize(localController, _playerControllers.Values, terrainRenderer);
            }
            if (parallaxBackground != null) {
                parallaxBackground.Initialize();
            }

            offscreenIndicatorManager.Inititalize(_playerControllers.Values.ToList());

            mineViewManager.Initialize(map.WalkableMask);

            camera.transform.localPosition = new Vector3(0f, 0f, -10f);
            _client.SendReady();
        }

        private void HandleMineExploded(uint mineId) {
            if (mineViewManager != null && mineViewManager.Explode(mineId, out Vector2 explosionPos) && popupManager != null) {
                Vector3 center = new Vector3(explosionPos.x, explosionPos.y, 0f);
                popupManager.ShowAround(
                    center,
                    new Vector2(GameConfig.MineHeight, GameConfig.MineHeight),
                    "BOOM!!",
                    new Color(1f, 0.45f, 0.1f)
                );
            }
        }

        private void HandleMineSpawned(Mine mine) {
            mineViewManager.Spawn(mine);
        }

        private void OnDestroy() {
            if (_client == null) return;

            _client.GotSnapshot -= HandlePlayerSnapshots;
            _client.PlayerRespawned -= HandlePlayerRespawned;
            _client.PlayerDied -= HandlePlayerDied;
            _client.PlayerFired -= HandlePlayerFired;
            _client.PlayerHit -= HandlePlayerHit;
            _client.PlayerLeft -= HandlePlayerLeft;
            _client.PlayerLoadout -= HanldePlayerLoadout;
            _client.CrateSpawned -= HandleCrateSpawned;
            _client.CrateCollected -= HandleCrateCollected;
            _client.GameEnded -= HandleGameEnded;
            _client.MineSpawned -= HandleMineSpawned;
            _client.MineExploded -= HandleMineExploded;
        }

        private void HandleGameEnded(string wonPlayer) {
 
            endgameUI.gameObject.SetActive(true);
            endgameUI.Show(wonPlayer, string.IsNullOrEmpty(wonPlayer) ? Color.white : _playerControllers[wonPlayer].PlayerColor);
        }

        private void HandleCrateCollected(uint crateId) {
            crateViewManager.Collect(crateId);
        }

        private void HandleCrateSpawned(Crate crate) {
            crateViewManager.Spawn(crate.Id, crate.Position, crate.LandY);
        }

        private void HanldePlayerLoadout(string playerName, string weaponId, int ammo) {
            WeaponData weapon = GameManager.Instance.WeaponDatas.Get(weaponId);
            _playerControllers[playerName].SetGun(weapon.Sprite, weapon.FireSfx, weapon.ReloadSfx, true);

            playerPlateManager.SetWeaponName(playerName, weapon.Name);
            playerPlateManager.SetAmmo(playerName, ammo);
        }

        private void HandlePlayerLeft(string playerName) {
            if (_playerControllers.TryGetValue(playerName, out PlayerController controller)) {
                if (controller.sfxSource != null && controller.sfxSource.gameObject == gameObject) {
                    Destroy(controller.sfxSource);
                }
                Destroy(controller.gameObject);
                _playerControllers.Remove(playerName);
            }

            playerPlateManager.SetLives(playerName, 0);
        }

        private void HandlePlayerHit(string playerName, uint projectileId, int hitStreak) {
            projectileManager.Hit(projectileId);

            PlayerController player = _playerControllers[playerName];
            Vector3 center = player.transform.position + new Vector3(0f, GameConfig.PlayerSize.y * 0.5f, 0f);

            popupManager.ShowAround(center, GameConfig.PlayerSize, hitStreak == 1 ? "HIT" : "HIT x" + hitStreak.ToString(), player.PlayerColor);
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

            messageBoxManager.AddPlayerDiedMessage(
                playerName,
                _playerControllers[playerName].PlayerColor,
                damagedSource,
                string.IsNullOrEmpty(damagedSource) ? Color.white : _playerControllers[damagedSource].PlayerColor
            );
        }

        private void HandlePlayerRespawned(string playerName, string weaponId, int ammo, Vector2 pos) {
            PlayerController controller = _playerControllers[playerName];
            WeaponData weapon = GameManager.Instance.WeaponDatas.Get(weaponId);

            controller.gameObject.SetActive(true);
            controller.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            controller.SetGun(weapon.Sprite, weapon.FireSfx, weapon.ReloadSfx, false);

            playerPlateManager.SetWeaponName(playerName, weapon.Name);
            playerPlateManager.SetAmmo(playerName, ammo);
        }

        private void HandlePlayerSnapshots(PlayerSnapshot[] snapshots) {
            foreach (PlayerSnapshot playerSnapshot in snapshots) {
                _playerControllers[playerSnapshot.Name].HandlePlayerState(playerSnapshot);
            }
        }
    }
}