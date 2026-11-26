using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class DustEffectManager : MonoBehaviour {
        public ParticleSystem dustParticles;
        [Range(0.5f, 5f)]
        public float sizeMultiplier = 2f;

        private SpriteRenderer _terrainRenderer;

        private readonly Color _fallbackColor = new Color(0.85f, 0.82f, 0.75f, 0.9f);

        private void Awake() {
            if (dustParticles == null) {
                dustParticles = GetComponent<ParticleSystem>();
            }
        }

        public void SetTerrain(SpriteRenderer renderer) {
            _terrainRenderer = renderer;
        }

        public void EmitRunDust(Vector2 footPos, float moveDir) {
            if (dustParticles == null || Mathf.Abs(moveDir) < 0.01f) return;

            Color dustColor = SampleGroundColor(footPos);
            float backDir = -Mathf.Sign(moveDir);

            for (int i = 0; i < 2; i++) {
                var emitParams = new ParticleSystem.EmitParams {
                    position = new Vector3(
                        footPos.x + Random.Range(-0.04f, 0.04f),
                        footPos.y + Random.Range(0.01f, 0.04f),
                        0f
                    ),
                    velocity = new Vector3(
                        backDir * Random.Range(0.4f, 0.9f),
                        Random.Range(0.25f, 0.65f),
                        0f
                    ),
                    startColor = dustColor,
                    startSize = Random.Range(0.08f, 0.14f) * sizeMultiplier,
                    startLifetime = Random.Range(0.22f, 0.35f)
                };
                dustParticles.Emit(emitParams, 1);
            }
        }

        public void EmitLandDust(Vector2 footPos, float fallSpeed) {
            if (dustParticles == null) return;

            Color dustColor = SampleGroundColor(footPos);
            float intensity = Mathf.Clamp(Mathf.Abs(fallSpeed) / 6f, 0.6f, 1.5f);
            int count = Mathf.RoundToInt(7 * intensity);

            for (int i = 0; i < count; i++) {
                float side = (i % 2 == 0) ? 1f : -1f;
                var emitParams = new ParticleSystem.EmitParams {
                    position = new Vector3(
                        footPos.x + side * Random.Range(0.02f, 0.1f),
                        footPos.y + Random.Range(0.01f, 0.03f),
                        0f
                    ),
                    velocity = new Vector3(
                        side * Random.Range(0.7f, 1.6f) * intensity,
                        Random.Range(0.15f, 0.55f),
                        0f
                    ),
                    startColor = dustColor,
                    startSize = Random.Range(0.10f, 0.17f) * sizeMultiplier,
                    startLifetime = Random.Range(0.28f, 0.42f)
                };
                dustParticles.Emit(emitParams, 1);
            }
        }

        private Color SampleGroundColor(Vector2 worldFootPos) {
            if (_terrainRenderer == null || _terrainRenderer.sprite == null) {
                return _fallbackColor;
            }

            Sprite sprite = _terrainRenderer.sprite;
            Texture2D tex = sprite.texture;
            if (tex == null || !tex.isReadable) {
                return _fallbackColor;
            }

            Vector2 localPos = _terrainRenderer.transform.InverseTransformPoint(worldFootPos);
            Bounds bounds = sprite.bounds;

            float u = (localPos.x - bounds.min.x) / bounds.size.x;
            float v = (localPos.y - bounds.min.y) / bounds.size.y;

            if (u < 0f || u > 1f || v < 0f || v > 1f) {
                return _fallbackColor;
            }

            Rect rect = sprite.textureRect;
            int texX = Mathf.Clamp(Mathf.FloorToInt(rect.x + u * rect.width), 0, tex.width - 1);
            int startTexY = Mathf.Clamp(Mathf.FloorToInt(rect.y + v * rect.height), 0, tex.height - 1);

            // Quét xuống tối đa 6 pixel để bỏ qua viền trong suốt và lấy đúng màu mặt đất/cỏ
            for (int offset = 0; offset <= 6; offset++) {
                int y = startTexY - offset;
                if (y < 0) break;

                Color pixel = tex.GetPixel(texX, y);
                if (pixel.a >= 0.4f) {
                    // Pha thêm chút trắng để màu đất biến thành màu bụi phấn tự nhiên
                    Color dust = Color.Lerp(pixel, Color.white, 0.28f);
                    dust.a = 0.85f;
                    return dust;
                }
            }

            return _fallbackColor;
        }
    }
}