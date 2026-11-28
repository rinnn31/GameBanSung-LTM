using UnityEngine;

namespace GunGunAZ.GameCore {
    public class GameConfig {
        public static readonly int DisconnectTimeout = 5000;

        public static readonly string ConnectionKey = "GunGunAZ";

        public static readonly byte MaxPlayer = 4;

        public static readonly int SecondsToStart = 5;

        /* Các hằng số dùng trong trận */
        public static readonly Vector2 PlayerSize = new Vector2(0.4f, 0.8f);

        public static readonly Vector2 Grip = new Vector2(0.17f, 0.13f);

        public static readonly float WalkMoveSpeed = 2.0f;

        public static readonly float AirMoveSpeed = 2.4f;

        public static readonly float AirAccel = 7.5f;

        public static readonly float AirDrag = 1.2f;

        public static readonly float CounterKnockBrake = 2.5f;

        public static readonly int MaxJump = 2;

        public static readonly float JumpVelocity = 3.55f;

        public static readonly float KnockDecay = 0.5f;

        public static readonly float Gravity = 11f;

        public static readonly float PixelsPerUnit = 100;

        public static readonly Color[] PlayerColors = { Color.red, Color.green, Color.blue, Color.purple };

        public static readonly float RespawnTime = 2f;

        public static readonly int StarterLives = 5;

        public static readonly float WeaponSwapDelay = 2f;

        public static readonly float CrateSpawnInterval = 15f;

        public static readonly float MaxCrates = 2;

        public static readonly float CrateMinSpacing = 1.5f;

        public static readonly Vector2 CrateSize = new Vector2(0.4f, 0.4f);

        public static readonly float CrateFallSpeed = 7f;

        public static readonly float MapSizeMultiplier = 2.5f;

        public static readonly int StartMines = 3;

        public static readonly float MineHeight = 0.3f;

        public static readonly float MineGravity = 13f;

        public static readonly float MineFuseDuration = 2.5f;

        public static readonly float MineThrowSpeedX = 1.5f;

        public static readonly float MineThrowSpeedY = 0.65f;

        public static readonly float MineBounceDamping = 0.15f;

        public static readonly float MineGroundSlideDamping = 0.35f;

        public static readonly float MineBounceMinVelocity = 0.8f;

        public static readonly float MineBlastRadius = 1.5f;

        public static readonly float MineMaxKnockbackX = 7.5f;

        public static readonly float MineMaxKnockbackY = 5.2f;

        public static readonly float InvulnerabilityTime = 5f;
    }
}