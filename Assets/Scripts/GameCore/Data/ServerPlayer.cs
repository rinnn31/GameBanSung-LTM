using UnityEngine;

namespace GunGunAZ.GameCore.Data {
    public class ServerPlayer {
        public string Name;

        /* Các trường liên quan đến chuyển động */
        public Vector2 Position = Vector2.zero;
        public Vector2 Velocity = Vector2.zero;
        public float KnockVelX = 0;
        public float MoveVelX = 0;
        public bool FacingRight = true;
        public bool JumpLatch = false; // trạng thái đang chờ nhảy
        public int JumpsLeft = 0;
        public bool JumpEvent = false; // Cờ trạng thái để gửi về cho client biết để chạy animation
        public float KnockControlLockTimer;
        public bool IsHitKnockback = false;

        /* Các trường liên quan đến vũ khí */
        public WeaponData CurrentWeapon = null;
        public int RemainingBullets = 0;
        public float FireCooldown = 0;
        public float WeaponSwapTimer;
        public int RemainingMines = 0;
        public bool MineLatch = false;

        /* Các trường liên quan đến trạng thái */
        public InputState InputState = new InputState();
        public bool IsGrounded = false;
        public bool IsAlive = true;
        public int RemainingLives = 0;
        public float RespawnTimerLeft = 0;
        public string LastDamagedSource = null;
        public float LastDamagedTime = 0f;
        public bool Aiming = false;
        public float AimingTimer = 0f;
    }
}
