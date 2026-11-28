using System.Collections.Generic;
using UnityEngine;
using GunGunAZ.GameCore.Data;
using GunGunAZ.GameCore.Match;

namespace GunGunAZ.GameCore.AI {
    public class BotTrainingArena : MonoBehaviour {
        [SerializeField] private List<BotAgent> bots;
        [SerializeField] private bool randomizeMap = true;
        [SerializeField] private int fixedMapIndex = 0;
        [SerializeField] private int livesPerBot = 5;
        [SerializeField] private float maxEpisodeSeconds = 60f;
        [SerializeField] private bool drawGizmos = false;

        private MatchController _match;
        private float _episodeTimer;

        private readonly List<string> _names = new List<string>();
        private readonly Dictionary<string, int> _deaths = new Dictionary<string, int>();

        private bool _finishPending;
        private string _pendingWinner;

        private void Start() {
            StartNewMatch();
        }

        private void StartNewMatch() {
            if (_match != null) {
                _match.PlayerDied -= OnPlayerDied;
                _match.GameEnded -= OnMatchGameEnded;
            }

            _episodeTimer = 0f;
            _finishPending = false;
            _pendingWinner = null;

            _names.Clear();
            _deaths.Clear();
            for (int i = 0; i < bots.Count; i++) {
                string n = $"Bot_{i}";
                _names.Add(n);
                _deaths[n] = 0;
            }

            List<MapData> maps = GameManager.Instance.MapDatas.Elements;
            int idx = randomizeMap
                ? Random.Range(0, maps.Count)
                : Mathf.Clamp(fixedMapIndex, 0, maps.Count - 1);
            MapData map = maps[idx];

            _match = new MatchController(_names, map);
            _match.PlayerDied += OnPlayerDied;
            _match.GameEnded += OnMatchGameEnded;

            for (int i = 0; i < bots.Count; i++) {
                bots[i].SetLivesInfo(livesPerBot, GetLivesLeft);
                bots[i].BindMatch(_match, _names[i]);
            }
        }

        public int GetLivesLeft(string botName) {
            return _deaths.TryGetValue(botName, out int d) ? Mathf.Max(0, livesPerBot - d) : 0;
        }

        private void OnPlayerDied(string victimName, string killerName, int remainingLives) {
            if (_finishPending) return;
            if (!_deaths.ContainsKey(victimName)) return;

            _deaths[victimName]++;

            int aliveCount = 0;
            string lastAlive = null;
            for (int i = 0; i < _names.Count; i++) {
                if (GetLivesLeft(_names[i]) > 0) {
                    aliveCount++;
                    lastAlive = _names[i];
                }
            }

            if (aliveCount <= 1) {
                RequestFinish(aliveCount == 1 ? lastAlive : null);
            }
        }

        private void OnMatchGameEnded(string winnerName) {
            if (_finishPending) return;
            RequestFinish(winnerName);
        }

        private void RequestFinish(string winner) {
            _finishPending = true;
            _pendingWinner = winner;
        }

        private void FinishMatch(string winner) {
            for (int i = 0; i < bots.Count; i++) {
                float result = string.IsNullOrEmpty(winner) ? 0f : (winner == _names[i] ? 1f : -1f);
                bots[i].FinishEpisode(result);
            }
            StartNewMatch();
        }

        private string DecideTimeoutWinner() {
            int bestLives = -1;
            string bestName = null;
            bool tie = false;
            for (int i = 0; i < _names.Count; i++) {
                int lives = GetLivesLeft(_names[i]);
                if (lives > bestLives) {
                    bestLives = lives;
                    bestName = _names[i];
                    tie = false;
                } else if (lives == bestLives) {
                    tie = true;
                }
            }
            return tie ? null : bestName;
        }

        private void FixedUpdate() {
            if (_match == null) return;

            _match.Update(Time.fixedDeltaTime);
            _episodeTimer += Time.fixedDeltaTime;

            // Kết thúc ván ở cuối FixedUpdate để đảm bảo toàn bộ reward trong tick hiện tại đã được ghi nhận
            if (_finishPending) {
                FinishMatch(_pendingWinner);
                return;
            }

            if (_episodeTimer >= maxEpisodeSeconds) {
                FinishMatch(DecideTimeoutWinner());
            }
        }

        private void OnDestroy() {
            if (_match != null) {
                _match.PlayerDied -= OnPlayerDied;
                _match.GameEnded -= OnMatchGameEnded;
            }
        }

        // Trực quan hóa thông tin về bản đồ, người chơi, đạn dược, thùng và mìn trong Scene view
        private void OnDrawGizmos() {
            if (!drawGizmos || _match == null) return;

            if (_match.Mask != null && _match.Mask.Lands != null) {
                Gizmos.color = Color.green;
                foreach (var land in _match.Mask.Lands) {
                    Gizmos.DrawLine(new Vector3(land.MinX, land.Y, 0f), new Vector3(land.MaxX, land.Y, 0f));
                }
            }

            foreach (var kvp in _match.Players) {
                var p = kvp.Value;
                if (!p.IsAlive) continue;

                Gizmos.color = p.Name == "Bot_0" ? Color.cyan : Color.red;
                Vector3 center = new Vector3(p.Position.x, p.Position.y + GameConfig.PlayerSize.y * 0.5f, 0f);
                Gizmos.DrawWireCube(center, new Vector3(GameConfig.PlayerSize.x, GameConfig.PlayerSize.y, 0f));

                float dir = p.FacingRight ? 0.7f : -0.7f;
                Gizmos.DrawLine(center, center + new Vector3(dir, 0f, 0f));
            }

            Gizmos.color = Color.yellow;
            foreach (var proj in _match.ActiveProjectiles) {
                Gizmos.DrawSphere(new Vector3(proj.Position.x, proj.Position.y, 0f), 0.1f);
            }

            Gizmos.color = new Color(1f, 0.5f, 0f);
            foreach (var crate in _match.ActiveCrates) {
                Gizmos.DrawWireCube(new Vector3(crate.Position.x, crate.Position.y + 0.25f, 0f), Vector3.one * 0.5f);
            }

            Gizmos.color = Color.magenta;
            foreach (var mine in _match.ActiveMines) {
                Gizmos.DrawSphere(new Vector3(mine.Position.x, mine.Position.y, 0f), 0.15f);
            }
        }
    }
}