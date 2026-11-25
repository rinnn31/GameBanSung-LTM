using GunGunAZ.GameCore;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class CrateView : MonoBehaviour {
        public SpriteRenderer spriteRenderer;

        private float _landY;
        private bool _landed;

        private void Awake() {
            if (spriteRenderer == null) {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }
            ApplyConfigSize();
        }

        private void ApplyConfigSize() {
            if (spriteRenderer == null || spriteRenderer.sprite == null) return;

            Vector2 spriteSize = spriteRenderer.sprite.bounds.size;
            if (spriteSize.x > 0f && spriteSize.y > 0f) {
                transform.localScale = new Vector3(
                    GameConfig.CrateSize.x / spriteSize.x,
                    GameConfig.CrateSize.y / spriteSize.y,
                    1f
                );
            }
        }

        public void Begin(Vector2 origin, float landY) {
            _landY = landY;
            _landed = origin.y <= landY;

            Vector3 pos = _landed ? new Vector3(origin.x, landY, 0f) : new Vector3(origin.x, origin.y, 0f);
            transform.localPosition = pos;
        }

        public void Tick(float dt) {
            if (_landed) return;

            Vector3 pos = transform.localPosition;
            pos.y -= GameConfig.CrateFallSpeed * dt;

            if (pos.y <= _landY) {
                pos.y = _landY;
                _landed = true;
            }

            transform.localPosition = pos;
        }
    }
}