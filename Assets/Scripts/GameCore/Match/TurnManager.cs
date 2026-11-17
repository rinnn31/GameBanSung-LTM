using GunGunAZ.GameCore.Data;
using GunGunAZ.Shared;
using System;

namespace GunGunAZ.GameCore.Match {
    public sealed class TurnManager {
        private readonly MatchState _match;
        private readonly Random _random;
        private readonly Action<PlayerIngameData> _onTurnStart;
        private uint _startedAt;

        public bool IsTimeUp => unchecked(_match.Tick - _startedAt) >= (uint)Math.Ceiling(GameConfig.TurnTimeSeconds / GameConfig.FixedDt);

        public TurnManager(MatchState match, Random random, Action<PlayerIngameData> onTurnStart = null) {
            _match = match ?? throw new ArgumentNullException(nameof(match));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _onTurnStart = onTurnStart ?? ItemSystem.OnTurnStart;
        }

        public PlayerIngameData NextTurn() {
            PlayerIngameData[] players = _match.Players;
            if (players == null || players.Length == 0) return null;
            for (int offset = 1; offset <= players.Length; offset++) {
                int slot = (_match.CurrentSlot + offset + players.Length) % players.Length;
                PlayerIngameData player = players[slot];
                if (player == null || !player.IsAlive) continue;
                _match.CurrentSlot = slot;
                _match.Wind = (float)(_random.NextDouble() * 2d - 1d) * GameConfig.WindRange;
                player.MoveBudgetLeft = GameConfig.MoveBudget;
                player.HasFired = false;
                player.MoveDirection = 0;
                _onTurnStart?.Invoke(player);
                _startedAt = _match.Tick;
                return player;
            }
            return null;
        }

        public void ResetClock() => _startedAt = _match.Tick;
    }
}
