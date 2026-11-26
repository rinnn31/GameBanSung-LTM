using GunGunAZ.GameCore;
using GunGunAZ.GameCore.Data;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class MineView : MonoBehaviour {
        public SpriteRenderer spriteRenderer;

        private const float AIR_SPIN_SPEED = 540f;
        private const float GROUND_SETTLE_SPEED = 720f;

        private Mine _mine;
        private WalkMask _walkMask;
        private Vector2 _position;
        private Vector2 _velocity;
        private float _elapsedTime;
        private float _currentAngle;
        private float _spinDirection;
        private float _targetRestAngle;
        private bool _hasRestAngle;

        private void Awake() {
            if (spriteRenderer == null) {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
            ApplyConfigSize();
        }

        private void ApplyConfigSize() {
            if (spriteRenderer == null || spriteRenderer.sprite == null) return;

            Vector2 spriteSize = spriteRenderer.sprite.bounds.size;
            if (spriteSize.y > 0f) {
                float uniformScale = GameConfig.MineHeight / spriteSize.y;
                transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
            }
        }

        public void Begin(Mine mine, WalkMask walkMask) {
            _mine = mine;
            _walkMask = walkMask;
            _position = mine.Position;
            _velocity = mine.Velocity;
            _elapsedTime = 0f;
            _currentAngle = 0f;
            _spinDirection = mine.Velocity.x >= 0f ? -1f : 1f;
            _hasRestAngle = false;

            if (spriteRenderer != null) {
                spriteRenderer.color = Color.white;
            }
            transform.localPosition = new Vector3(_position.x, _position.y, 0f);
            transform.localRotation = Quaternion.identity;
        }

        public void Tick(float dt) {
            if (_mine == null) return;

            _elapsedTime += dt;

            if (_elapsedTime >= _mine.LandTime) {
                _position = _mine.LandPosition;
                _velocity = Vector2.zero;
            } else if (_velocity != Vector2.zero) {
                Vector2 prevPos = _position;
                _velocity.y -= GameConfig.MineGravity * dt;
                Vector2 nextPos = prevPos + _velocity * dt;

                if (_velocity.y <= 0f && _walkMask != null && _walkMask.FindSurface(nextPos.x, nextPos.y, prevPos.y, out float top)) {
                    _position = new Vector2(nextPos.x, top);
                    if (Mathf.Abs(_velocity.y) > GameConfig.MineBounceMinVelocity) {
                        _velocity.y = -_velocity.y * GameConfig.MineBounceDamping;
                        _velocity.x *= GameConfig.MineGroundSlideDamping;
                    } else {
                        _velocity = Vector2.zero;
                    }
                } else {
                    _position = nextPos;
                }
            }

            transform.localPosition = new Vector3(_position.x, _position.y, 0f);
            UpdateRotation(dt);

            float remaining = _mine.FuseDuration - _elapsedTime;
            if (spriteRenderer != null && remaining <= 0.7f) {
                bool flash = Mathf.FloorToInt(remaining * 16f) % 2 == 0;
                spriteRenderer.color = flash ? Color.red : Color.white;
            }
        }

        private void UpdateRotation(float dt) {
            if (_velocity != Vector2.zero) {
                _currentAngle = Mathf.Repeat(_currentAngle + _spinDirection * AIR_SPIN_SPEED * dt, 360f);
            } else {
                if (!_hasRestAngle) {
                    float distTo90 = Mathf.Abs(Mathf.DeltaAngle(_currentAngle, 90f));
                    float distToNeg90 = Mathf.Abs(Mathf.DeltaAngle(_currentAngle, -90f));
                    _targetRestAngle = distTo90 <= distToNeg90 ? 90f : -90f;
                    _hasRestAngle = true;
                }
                _currentAngle = Mathf.MoveTowardsAngle(_currentAngle, _targetRestAngle, GROUND_SETTLE_SPEED * dt);
            }

            transform.localRotation = Quaternion.Euler(0f, 0f, _currentAngle);
        }
    }
}