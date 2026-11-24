using UnityEngine;

namespace GunGunAZ.GameCore {
    public class GameConfig {
        public static readonly int DisconnectTimeout = 5000;

        public static readonly string ConnectionKey = "GunGunAZ";

        public static readonly byte MaxPlayer = 4;

        public static readonly int SecondsToStart = 5;

        /* Các hằng số dùng trong trận */
        public static readonly float WalkMoveSpeed = 1f;

        public static readonly float AirMoveSpeed = 0.9f;

        public static readonly int MaxJump = 2;

        public static readonly float JumpVelocity = 4f;

        public static readonly float KnockDecay = 0.5f;

        public static readonly float Gravity = 10f;

        public static readonly float PixelSize = 100;

        public static readonly Color[] PlayerColors = { Color.red, Color.green, Color.blue, Color.purple };

        public static readonly float RespawnTime = 2f;

        public static readonly int StarterLives = 5;
    }
}
