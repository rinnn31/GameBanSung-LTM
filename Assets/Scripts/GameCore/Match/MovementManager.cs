using GunGunAZ.GameCore.Data;
using UnityEngine;

namespace GunGunAZ.GameCore.Match {
    public class MovementManager {
        private readonly WalkMask _mask;

        public MovementManager(WalkMask mask) {
            _mask = mask;
        }

        public void PlaceAt(ServerPlayer p, Vector2 pos) {
            p.Position = pos;
            p.Velocity = Vector2.zero;
            p.KnockVelX = 0f;
            p.IsGrounded = false;
            p.JumpLatch = false;
            p.JumpsLeft = GameConfig.MaxJump;
        }

        public void Step(ServerPlayer p, float dt) {
            if (!p.IsAlive || p.RespawnTimerLeft > 0f) {
                p.Velocity = Vector2.zero;
                p.KnockVelX = 0f;
                p.JumpLatch = false;
                return;
            }

            InputState input = p.InputState;

            // Mặc định đứng yên; giữ cả Trái và Phải thì triệt tiêu nhau (dir = 0)
            int dir = 0;
            if (input.LeftKeyPressed && !input.RightKeyPressed) {
                dir = -1;
                p.FacingRight = false;
            } else if (input.RightKeyPressed && !input.LeftKeyPressed) {
                dir = 1;
                p.FacingRight = true;
            }

            float speed = p.IsGrounded ? GameConfig.WalkMoveSpeed : GameConfig.AirMoveSpeed;
            float walkVx = dir * speed;

            p.KnockVelX = Mathf.MoveTowards(p.KnockVelX, 0f, GameConfig.KnockDecay * dt);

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

            if (p.IsGrounded) StepGround(p, walkVx, dt);
            else StepAir(p, walkVx, dt);
        }

        private void StepGround(ServerPlayer p, float walkVx, float dt) {
            float vx = walkVx + p.KnockVelX;
            p.Velocity = new Vector2(vx, 0f);

            float nx = p.Position.x + vx * dt;
            float y = p.Position.y;

            p.Position = new Vector2(nx, y);

            float probeY = y - 0.5f / GameConfig.PixelsPerUnit;
            if (!_mask.IsSolidAt(nx, probeY)) {
                p.IsGrounded = false;
            }
        }

        void StepAir(ServerPlayer p, float walkVx, float dt) {
            Vector2 prev = p.Position;

            float vy = p.Velocity.y - GameConfig.Gravity * dt;
            float vx = walkVx + p.KnockVelX;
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
