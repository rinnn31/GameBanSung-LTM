using GunGunAZ.GameCore.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace GunGunAZ.GameCore.Match {
    public class MatchController {
        public Dictionary<string, ServerPlayer> Players { get; private set; }

        public MapData Map {  get; private set; }

        public event Action<string, string, int, Vector2> PlayerRespawned;
        public event Action<string, string, int> PlayerDied;
        public event Action<string, List<Projectile>, int> PlayerFired;
        public event Action<string, uint, int> PlayerHit;
        public event Action<string, string, int> PlayerLoadout;
        public event Action<Crate> CrateSpawned;
        public event Action<Mine> MineSpawned;
        public event Action<uint> MineExploded;
        public event Action<uint, string> CrateCollected;
        public event Action<string> GameEnded;
        public event Action<string, string, Vector2, float, int> PlayerHitDetailed; // nạn nhân, người bắn, vận tốc đạn, power, streak
        public event Action<string, string, float> MineHit;                         // nạn nhân, chủ mìn, falloff

        // Các field dành riêng cho Bot Agent train
        public WalkMask Mask { get; private set; }
        public IReadOnlyList<Crate> ActiveCrates => _crateManager.Crates;
        public IReadOnlyList<Mine> ActiveMines => _mineManager.ActiveMines;
        public IReadOnlyCollection<ServerProjectile> ActiveProjectiles => _attackManager.ActiveProjectiles;

        private MovementManager _movementManager;
        private AttackManager _attackManager;
        private LifeManager _lifeManager;
        private CrateManager _crateManager;
        private MineManager _mineManager;

        private bool _gameEnded = false;
        private float _firstOnePlayerTick = 0;



        public MatchController(List<string> players, MapData map) {
            Map = map;
            WalkMask mapMask = WalkMask.FromTexture(Map.WalkableMask);
            Mask = mapMask;
            _movementManager = new MovementManager(mapMask, map.GroundFriction, map.GroundAccel);

            _attackManager = new AttackManager();
            _attackManager.OnFired += (player, projectiles) => PlayerFired?.Invoke(player.Name, projectiles, player.RemainingBullets);
            _attackManager.OnHit += (player, projectile, hitStreak) => {
                PlayerHit?.Invoke(player.Name, projectile.Id, hitStreak);
                if (projectile is ServerProjectile sp) {
                    PlayerHitDetailed?.Invoke(player.Name, sp.Source, sp.Velocity, sp.Power, hitStreak);
                }
            };
            _attackManager.OnWeaponChanged += (player, weapon) => PlayerLoadout?.Invoke(player.Name, weapon.Id, player.RemainingBullets);

            _lifeManager = new LifeManager(Map.Terrain.bounds, mapMask);
            _lifeManager.PlayerRespawned += (player, pos) => {
                player.InputState = new InputState(); // Xoá trạng thái phim từ lần chơi trước khi hồi sinh
                _movementManager.PlaceAt(player, pos);

                player.MineLatch = false;
                player.RemainingMines = GameConfig.StartMines; ;
                player.CurrentWeapon = _attackManager.GetStarterOrDefaultWeapon();
                player.RemainingBullets = -1;

                PlayerRespawned?.Invoke(player.Name, player.CurrentWeapon.Id, player.RemainingBullets, pos);
            };
            _lifeManager.PlayerDied += (player) => {
                player.InputState = new InputState();
                PlayerDied?.Invoke(player.Name, player.LastDamagedSource, player.RemainingLives);
            };

            _crateManager = new CrateManager(mapMask, _attackManager);
            _crateManager.OnCrateCollected += (crate, player, weapon) => {
                CrateCollected?.Invoke(crate.Id, player.Name);
            };
            _crateManager.OnCrateSpawned += (crate) => CrateSpawned?.Invoke(crate);

            _mineManager = new MineManager(mapMask);
            _mineManager.OnMineSpawned += (mine) => MineSpawned?.Invoke(mine);
            _mineManager.OnMineExploded += (mineId) => MineExploded?.Invoke(mineId);
            _mineManager.OnMineHitPlayer += (mine, victim, falloff) => MineHit?.Invoke(victim.Name, mine.OwnerName, falloff);

            Players = new Dictionary<string, ServerPlayer>();
            for (int i = 0; i < players.Count; i++) {
                Players.Add(players[i], new ServerPlayer() {
                    Name = players[i],
                    IsAlive = false,
                    RemainingLives = GameConfig.StarterLives,
                    RemainingMines = GameConfig.StartMines,
                    CurrentWeapon = _attackManager.GetStarterOrDefaultWeapon(),
                    RemainingBullets = _attackManager.GetStarterOrDefaultWeapon().Ammo
                });
            }
        }


        public Vector2 PredictMineLanding(string playerName, bool facingRight)
            => _mineManager.PredictLanding(Players[playerName], facingRight);

        public MatchStarterInfo GetStarterInfo() {
            WeaponData weapon = _attackManager.GetStarterOrDefaultWeapon();
            return new MatchStarterInfo() {
                Lives = GameConfig.StarterLives,
                StarterWeaponId = weapon.Id,
                StarterWeaponAmmo = weapon.Ammo,
            };
        }

        public void Update(float dt) {
            foreach (ServerPlayer p in Players.Values) {
                _movementManager.Step(p, dt);
                _attackManager.StepPlayer(p, dt);

                if (p.MineLatch) {
                    p.MineLatch = false;
                    _mineManager.TryThrowMine(p);
                }
            }
            
            if (!_gameEnded) {
                foreach (ServerPlayer p in Players.Values) {
                    _lifeManager.Step(p, dt);
                }
                _attackManager.StepProjectiles(dt, Players.Values);
                _crateManager.Step(dt, Players.Values.ToList());
                _mineManager.Step(dt, Players.Values.ToList());

                int remainingPlayers = Players.Count;
                string lastPlayerName = null;
                foreach (var player in Players.Values) {
                    if (player.RemainingLives > 0) {
                        lastPlayerName = player.Name;
                    } else {
                        remainingPlayers--;
                    }
                }

                bool shouldEnd = (Players.Count == 1 && remainingPlayers == 0) || (Players.Count > 1 && remainingPlayers <= 1);

                if (shouldEnd) {
                    _firstOnePlayerTick += dt;
                    if (_firstOnePlayerTick >= 2f) {
                        _gameEnded = true;
                        GameEnded?.Invoke(lastPlayerName);
                    }
                } else {
                    _firstOnePlayerTick = 0f;
                }
            }

            
        }

        public void RemovePlayer(string playerName) {
            if (Players.TryGetValue(playerName, out ServerPlayer player)) {
                player.RemainingLives = 0;
                player.IsAlive = false;
            }
        }

        public void HandlePlayerInput(string playerName, InputState newState) {
            if (_gameEnded) return;
            if (!Players[playerName].IsAlive) return;

            if (newState.JumpKeyPressed && !Players[playerName].InputState.JumpKeyPressed) {
                Players[playerName].JumpLatch = true;
            }
            if (newState.MineKeyPressed && !Players[playerName].InputState.MineKeyPressed) {
                Players[playerName].MineLatch = true;
            }

            Players[playerName].InputState = newState;
        }

        public List<PlayerSnapshot> GetAllPlayerSnapshots() {
            if (_gameEnded) return null;
            List<PlayerSnapshot> playerSnaps = new List<PlayerSnapshot>();

            foreach (var p in Players) {
                ServerPlayer player = p.Value;
                if (!player.IsAlive) continue;

                byte flags = 0;
                if (player.IsAlive) flags |= (byte)Flags.Alive;
                if (player.IsGrounded) flags |= (byte)Flags.OnGround;
                if (player.JumpEvent) {
                    flags |= (byte)Flags.JumpEvent;
                    player.JumpEvent = false;
                }
                if (player.Aiming) flags |= (byte)Flags.Aiming;

                PlayerSnapshot snap = new PlayerSnapshot() {
                    Name = p.Key,
                    Position = player.Position,
                    Velocity = player.Velocity,
                    FacingRight = player.FacingRight,
                    Flags = flags
                };
                playerSnaps.Add(snap);
            }

            return playerSnaps;
        }
    }
}
