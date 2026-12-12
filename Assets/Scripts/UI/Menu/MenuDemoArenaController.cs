using GunGunAZ.GameCore;
using GunGunAZ.GameCore.AI;
using GunGunAZ.GameCore.Data;
using GunGunAZ.GameCore.Match;
using GunGunAZ.UI.Game;
using GunGunAZ.UI.Views;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GunGunAZ.UI.Menu {
    public class MenuDemoArenaController : MonoBehaviour {
        public GameObject playerPrefab;
        public BotAgent runtimeBotPrefab;
        public SpriteRenderer backgroundRenderer;
        public SpriteRenderer terrainRenderer;
        public Camera arenaCamera;
        public ProjectileManager projectileManager;
        public OffscreenIndicatorManager offscreenIndicatorManager;
        public PopupManager popupManager;
        public FollowCamera followCamera;
        public ParallaxBackgroundView parallaxBackground;
        public CrateViewManager crateViewManager;
        public MineViewManager mineViewManager;
        public DroppedWeaponVFX droppedWeaponVFX;
        public DustEffectManager dustEffectManager;

        private readonly Dictionary<string, PlayerController> _playerControllers = new Dictionary<string, PlayerController>();
        private readonly List<BotAgent> _activeBots = new List<BotAgent>();
        private MatchController _matchController;
        private readonly List<string> _botNames = new List<string> { "Bot_1", "Bot_2" };
        private MapData _currentMap;

        private void Start() {
            StartDemoMatch();
        }

        private void Update() {
            if (_matchController == null) return;

            float dt = Time.deltaTime;
            _matchController.Update(dt);

            List<PlayerSnapshot> snapshots = _matchController.GetAllPlayerSnapshots();
            if (snapshots == null) return;

            for (int i = 0; i < snapshots.Count; i++) {
                if (_playerControllers.TryGetValue(snapshots[i].Name, out PlayerController controller)) {
                    controller.HandlePlayerState(snapshots[i]);
                }
            }
        }

        public void StartDemoMatch() {
            CleanupMatch();

            var maps = GameManager.Instance.MapDatas.Elements;
            MapData map = PickRandomDifferentMap(maps, _currentMap);
            _currentMap = map;

            backgroundRenderer.sprite = map.Background;
            terrainRenderer.sprite = map.Terrain;
            dustEffectManager.SetTerrain(terrainRenderer);
            mineViewManager.Initialize(map.WalkableMask);

            _matchController = new MatchController(new List<string>(_botNames), map);
            _matchController.PlayerRespawned += HandlePlayerRespawned;
            _matchController.PlayerDied += HandlePlayerDied;
            _matchController.PlayerFired += HandlePlayerFired;
            _matchController.PlayerHit += HandlePlayerHit;
            _matchController.PlayerLoadout += HandlePlayerLoadout;
            _matchController.CrateSpawned += HandleCrateSpawned;
            _matchController.CrateCollected += HandleCrateCollected;
            _matchController.MineSpawned += HandleMineSpawned;
            _matchController.MineExploded += HandleMineExploded;

            MatchStarterInfo starterInfo = _matchController.GetStarterInfo();
            WeaponData starterWeapon = GameManager.Instance.WeaponDatas.Get(starterInfo.StarterWeaponId);

            for (int i = 0; i < _botNames.Count; i++) {
                string botName = _botNames[i];
                Color botColor = GameConfig.PlayerColors[i % GameConfig.PlayerColors.Length];
                PlayerInfo botInfo = CreateRandomBotInfo(botName);

                GameObject playerObject = Instantiate(playerPrefab, transform);
                PlayerController controller = playerObject.GetComponent<PlayerController>();
                controller.sfxSource = null;
                controller.Initialize(botInfo, botColor);
                controller.SetGun(starterWeapon.Sprite, null, null, false);
                controller.OnGunDiscarded += (sprite, pos, rot, scale, facingRight, sortingLayerID, sortingOrder) => {
                    droppedWeaponVFX.TossGun(sprite, pos, rot, scale, facingRight, sortingLayerID, sortingOrder);
                };
                controller.dustEffectManager = dustEffectManager;

                _playerControllers.Add(botName, controller);
                playerObject.SetActive(false);
            }

            if (followCamera != null && _playerControllers.Count > 0) {
                PlayerController firstBot = _playerControllers[_botNames[0]];
                followCamera.Initialize(firstBot, _playerControllers.Values, terrainRenderer);
            }
            if (parallaxBackground != null) {
                parallaxBackground.Initialize();
            }
            if (offscreenIndicatorManager != null) {
                offscreenIndicatorManager.Inititalize(_playerControllers.Values.ToList());
            }
            if (arenaCamera != null) {
                arenaCamera.transform.localPosition = new Vector3(0f, 0f, -10f);
            }

            SpawnBotsForMatch(_matchController, _botNames);
        }

        private MapData PickRandomDifferentMap(IReadOnlyList<MapData> maps, MapData exclude) {
            if (maps.Count <= 1 || exclude == null) {
                return maps[Random.Range(0, maps.Count)];
            }

            MapData picked = exclude;
            while (picked == exclude) {
                picked = maps[Random.Range(0, maps.Count)];
            }
            return picked;
        }


        private PlayerInfo CreateRandomBotInfo(string botName) {
            PlayerInfo info = new PlayerInfo();
            info.PlayerName = botName;

            var pickRandomLayer = new System.Func<string, string>((layerName) => {
                var layers = GameManager.Instance.SkinCollections.Layers.Where(layer => layer.Name == layerName).First().Textures;
                if (layers.Count > 0) {
                    int index = Random.Range(0, layers.Count);
                    return layers[index].name;
                }
                return null;
            });
            info.Hair = pickRandomLayer("Hair");
            info.HairColor = $"{Random.Range(-180, 181)}:{Random.Range(-100, 101)}:{Random.Range(-100, 101)}";
            info.Mask = pickRandomLayer("Mask");
            info.MaskColor = $"{Random.Range(-180, 181)}:{Random.Range(-100, 101)}:{Random.Range(-100, 101)}";
            info.Helmet = pickRandomLayer("Helmet");
            info.HelmetColor = $"{Random.Range(-180, 181)}:{Random.Range(-100, 101)}:{Random.Range(-100, 101)}";
            info.Armor = pickRandomLayer("Armor");
            info.ArmorColor = $"{Random.Range(-180, 181)}:{Random.Range(-100, 101)}:{Random.Range(-100, 101)}";

            return info;
        }

        private void SpawnBotsForMatch(MatchController matchController, List<string> botNames) {
            if (runtimeBotPrefab == null || matchController == null || botNames == null) return;

            for (int i = 0; i < botNames.Count; i++) {
                BotAgent bot = Instantiate(runtimeBotPrefab, transform);
                bot.name = $"BotAI_{botNames[i]}";
                bot.BindMatch(matchController, botNames[i]);
                _activeBots.Add(bot);
            }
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

        private void HandleCrateCollected(uint crateId, string playerName) {
            crateViewManager.Collect(crateId);
        }

        private void HandleCrateSpawned(Crate crate) {
            crateViewManager.Spawn(crate.Id, crate.Position, crate.LandY);
        }

        private void HandlePlayerLoadout(string playerName, string weaponId, int ammo) {
            WeaponData weapon = GameManager.Instance.WeaponDatas.Get(weaponId);
            _playerControllers[playerName].SetGun(weapon.Sprite, null, null, true);
        }

        private void HandlePlayerHit(string playerName, uint projectileId, int hitStreak) {
            projectileManager.Hit(projectileId);

            PlayerController player = _playerControllers[playerName];
            Vector3 center = player.transform.position + new Vector3(0f, GameConfig.PlayerSize.y * 0.5f, 0f);
            popupManager.ShowAround(center, GameConfig.PlayerSize, hitStreak == 1 ? "HIT" : "HIT x" + hitStreak, player.PlayerColor);
        }

        private void HandlePlayerFired(string playerName, List<Projectile> projectiles, int remainingCount) {
            _playerControllers[playerName].PlayFiringAnimation();
            foreach (var projectile in projectiles) {
                projectileManager.Spawn(projectile.Id, projectile.Position, projectile.Velocity, projectile.MaxDistance);
            }
        }

        private void HandlePlayerDied(string playerName, string damagedSource, int remainingLiveCount) {
            _playerControllers[playerName].gameObject.SetActive(false);

            if (remainingLiveCount <= 0) {
                StartDemoMatch();
            }
        }

        private void HandlePlayerRespawned(string playerName, string weaponId, int ammo, Vector2 pos) {
            PlayerController controller = _playerControllers[playerName];
            WeaponData weapon = GameManager.Instance.WeaponDatas.Get(weaponId);

            controller.gameObject.SetActive(true);
            controller.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            controller.SetGun(weapon.Sprite, null, null, false);
        }

        private void CleanupMatch() {
            for (int i = 0; i < _activeBots.Count; i++) {
                if (_activeBots[i] != null) {
                    _activeBots[i].UnbindMatch();
                    Destroy(_activeBots[i].gameObject);
                }
            }
            _activeBots.Clear();

            if (_matchController != null) {
                _matchController.PlayerRespawned -= HandlePlayerRespawned;
                _matchController.PlayerDied -= HandlePlayerDied;
                _matchController.PlayerFired -= HandlePlayerFired;
                _matchController.PlayerHit -= HandlePlayerHit;
                _matchController.PlayerLoadout -= HandlePlayerLoadout;
                _matchController.CrateSpawned -= HandleCrateSpawned;
                _matchController.CrateCollected -= HandleCrateCollected;
                _matchController.MineSpawned -= HandleMineSpawned;
                _matchController.MineExploded -= HandleMineExploded;
                _matchController = null;
            }

            foreach (var kv in _playerControllers) {
                if (kv.Value != null) {
                    Destroy(kv.Value.gameObject);
                }
            }
            _playerControllers.Clear();

            crateViewManager.Clear();
            mineViewManager.Clear();
            projectileManager.Clear();
            popupManager.Clear();
        }

        private void OnDestroy() {
            CleanupMatch();
        }

        private void LateUpdate() {
            AudioSource[] arenaSources = GetComponentsInChildren<AudioSource>(true);
            for (int i = 0; i < arenaSources.Length; i++) {
                if (!arenaSources[i].mute) {
                    arenaSources[i].mute = true;
                }
            }
        }
    }
}