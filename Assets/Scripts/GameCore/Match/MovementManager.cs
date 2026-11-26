using GunGunAZ.GameCore.Data;
using UnityEngine;

namespace GunGunAZ.GameCore.Match {
    public class MovementManager {
        private readonly WalkMask _mask;

        private readonly float _groundFriction;
        private readonly float _groundAccel;

        public MovementManager(WalkMask mask, float groundFriction, float groundAccel) {
            _mask = mask;
            _groundFriction = groundFriction > 0f ? groundFriction : 8f;
            _groundAccel = groundAccel > 0f ? groundAccel : 10f;
        }

        public void PlaceAt(ServerPlayer p, Vector2 pos) {
            p.Position = pos;
            p.Velocity = Vector2.zero;
            p.MoveVelX = 0f;
            p.KnockVelX = 0f;
            p.KnockControlLockTimer = 0f;
            p.IsGrounded = false;
            p.JumpLatch = false;
            p.JumpsLeft = GameConfig.MaxJump;
        }

        public void Step(ServerPlayer p, float dt) {
            if (!p.IsAlive || p.RespawnTimerLeft > 0f) {
                p.Velocity = Vector2.zero;
                p.MoveVelX = 0f;
                p.KnockVelX = 0f;
                p.KnockControlLockTimer = 0f;
                p.JumpLatch = false;
                return;
            }

            InputState input = p.InputState;

            int dir = 0;
            if (input.LeftKeyPressed && !input.RightKeyPressed) {
                dir = -1;
                p.FacingRight = false;
            } else if (input.RightKeyPressed && !input.LeftKeyPressed) {
                dir = 1;
                p.FacingRight = true;
            }

            float maxSpeed = p.IsGrounded ? GameConfig.WalkMoveSpeed : GameConfig.AirMoveSpeed;
            float targetVx = dir * maxSpeed;

            float rate;
            if (dir != 0) {
                bool isTurning = p.MoveVelX != 0f && Mathf.Sign(dir) != Mathf.Sign(p.MoveVelX);
                float baseAccel = p.IsGrounded ? _groundAccel : GameConfig.AirAccel;
                rate = isTurning ? baseAccel * 1.5f : baseAccel;
            } else {
                rate = p.IsGrounded ? _groundFriction : GameConfig.AirDrag;
            }

            p.MoveVelX = Mathf.MoveTowards(p.MoveVelX, targetVx, rate * dt);

            if (p.KnockControlLockTimer > 0f) {
                p.KnockControlLockTimer = Mathf.Max(0f, p.KnockControlLockTimer - dt);
            }

            float knockDecay = GameConfig.KnockDecay;
            if (p.KnockControlLockTimer <= 0f && dir != 0 && p.KnockVelX != 0f && Mathf.Sign(dir) != Mathf.Sign(p.KnockVelX)) {
                knockDecay += GameConfig.CounterKnockBrake;
            }

            p.KnockVelX = Mathf.MoveTowards(p.KnockVelX, 0f, knockDecay * dt);

            if (p.IsGrounded) p.JumpsLeft = GameConfig.MaxJump;

            if (p.JumpLatch) {
                if (p.IsGrounded) {
                    p.Velocity = new Vector2(p.Velocity.x, GameConfig.JumpVelocity);
                    p.IsGrounded = false;
                    p.JumpsLeft = Mathf.Max(0, GameConfig.MaxJump - 1);
                    p.JumpEvent = true;
                } else if (p.JumpsLeft > 0) {
                    p.Velocity = new Vector2(p.Velocity.x, GameConfig.JumpVelocity);
                    p.JumpsLeft--;
                    p.JumpEvent = true;
                }
                p.JumpLatch = false;
            }

            if (p.IsGrounded && input.DownKeyPressed && _mask.HasSurfaceBelow(p.Position)) {
                p.IsGrounded = false;
                p.Position = new Vector2(p.Position.x, p.Position.y - 0.05f);
            }

            if (p.IsGrounded) StepGround(p, p.MoveVelX, dt);
            else StepAir(p, p.MoveVelX, dt);
        }

        private void StepGround(ServerPlayer p, float ownVx, float dt) {
            float vx = ownVx + p.KnockVelX;
            p.Velocity = new Vector2(vx, 0f);

            float nx = p.Position.x + vx * dt;
            float y = p.Position.y;

            p.Position = new Vector2(nx, y);

            float probeY = y - 0.5f / GameConfig.PixelsPerUnit;
            if (!_mask.IsSolidAt(nx, probeY)) {
                p.IsGrounded = false;
            }
        }

        private void StepAir(ServerPlayer p, float ownVx, float dt) {
            Vector2 prev = p.Position;

            float vy = p.Velocity.y - GameConfig.Gravity * dt;
            float vx = ownVx + p.KnockVelX;
            p.Velocity = new Vector2(vx, vy);
            p.Position = prev + p.Velocity * dt;

            if (vy <= 0f && _mask.FindSurface(p.Position.x, p.Position.y, prev.y, out float top)) {
                p.Position = new Vector2(p.Position.x, top);
                p.Velocity = new Vector2(vx, 0f);
                p.IsGrounded = true;
                p.JumpsLeft = GameConfig.MaxJump;
            }
        }
    }
}