using System.Collections.Generic;
using UnityEngine;
using GunGunAZ.GameCore.Match;

namespace GunGunAZ.GameCore.AI {
    public class RuntimeBotManager : MonoBehaviour {
        public BotAgent runtimeBotPrefab;
        private readonly List<BotAgent> _activeBots = new List<BotAgent>();

        public void BindServer(GameServer server) {
            server.OnMatchBotsRequired += SpawnBots;
            server.OnMatchBotsCleared += ClearBots;
        }

        public void UnbindServer(GameServer server) {
            server.OnMatchBotsRequired -= SpawnBots;
            server.OnMatchBotsCleared -= ClearBots;
        }

        private void SpawnBots(MatchController match, List<string> botNames) {
            ClearBots();
            if (match == null || botNames == null) return;

            for (int i = 0; i < botNames.Count; i++) {
                BotAgent bot = Instantiate(runtimeBotPrefab, transform);
                bot.name = $"BotAI_{botNames[i]}";
                bot.BindMatch(match, botNames[i]);
                _activeBots.Add(bot);
            }
        }

        private void ClearBots() {
            for (int i = 0; i < _activeBots.Count; i++) {
                if (_activeBots[i] != null) {
                    _activeBots[i].UnbindMatch();
                    Destroy(_activeBots[i].gameObject);
                }
            }
            _activeBots.Clear();
        }
    }
}