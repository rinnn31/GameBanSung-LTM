using UnityEngine;

namespace GunGunAZ.UI.Game {
    [RequireComponent(typeof(SpriteRenderer))]
    public class ParallaxBackgroundView : MonoBehaviour {
        public FollowCamera followCamera;

        [Range(0f, 1f)]
        [Tooltip("0 = đứng yên như Terrain, 1 = dính chặt theo Camera (ở rất xa). Nên để 0.6 - 0.85")]
        public float parallaxFactor = 0.75f;

        [Tooltip("Bù trừ thêm một chút lề an toàn để không bao giờ hở mép khi đổi tỉ lệ màn hình")]
        public float extraMargin = 0.5f;

        private SpriteRenderer _sr;
        private Camera _cam;
        private Vector3 _mapCenter;
        private bool _initialized;

        private void Awake() {
            _sr = GetComponent<SpriteRenderer>();
        }

        public void Initialize() {
            if (followCamera == null || _sr.sprite == null) return;

            _cam = followCamera.GetComponent<Camera>();
            Bounds mapBounds = followCamera.ExpandedMapBounds;
            _mapCenter = mapBounds.center;

            // 1. Tính kích thước khung nhìn của Camera
            float camHeight = _cam.orthographicSize * 2f;
            float camWidth = camHeight * _cam.aspect;

            // 2. Tính quãng đường tối đa Camera có thể di chuyển trong vùng 250% map
            float maxCamTravelX = Mathf.Max(0f, mapBounds.size.x - camWidth);
            float maxCamTravelY = Mathf.Max(0f, mapBounds.size.y - camHeight);

            // 3. Kích thước thực tế Background cần phủ = Khung camera + Phần trôi tương đối so với camera
            float relativeMoveFactor = 1f - parallaxFactor;
            float requiredWidth = camWidth + maxCamTravelX * relativeMoveFactor + extraMargin * 2f;
            float requiredHeight = camHeight + maxCamTravelY * relativeMoveFactor + extraMargin * 2f;

            // 4. Scale đồng nhất (Uniform Scale) theo chiều lớn hơn để giữ đúng tỉ lệ ảnh, không bị méo
            Vector2 spriteSize = _sr.sprite.bounds.size;
            float uniformScale = Mathf.Max(requiredWidth / spriteSize.x, requiredHeight / spriteSize.y);

            transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
            transform.position = new Vector3(_mapCenter.x, _mapCenter.y, transform.position.z);
            _initialized = true;
        }

        private void LateUpdate() {
            if (!_initialized || _cam == null) return;

            // Di chuyển background theo camera dựa trên hệ số parallaxFactor
            Vector3 camOffset = _cam.transform.position - _mapCenter;
            transform.position = new Vector3(
                _mapCenter.x + camOffset.x * parallaxFactor,
                _mapCenter.y + camOffset.y * parallaxFactor,
                transform.position.z
            );
        }
    }
}