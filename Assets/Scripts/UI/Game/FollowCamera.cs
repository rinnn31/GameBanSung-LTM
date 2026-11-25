using GunGunAZ.UI.Views;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    [RequireComponent(typeof(Camera))]
    public class FollowCamera : MonoBehaviour {
        [Header("Map Bounds Multiplier")]
        [Tooltip("2.5 = 250% kích thước của Terrain")]
        public float mapSizeMultiplier = 2.5f;

        [Header("Follow & Look-Ahead")]
        public float smoothTime = 0.12f;
        public float lookAheadX = 1.2f;
        public float lookAheadSmooth = 5f;
        public Vector2 baseOffset = new Vector2(0f, 0.5f);

        [Header("Arena Pull (Kết hợp đấu trường)")]
        [Range(0f, 0.4f)]
        public float centerPullWeight = 0.15f;

        public Bounds ExpandedMapBounds { get; private set; }

        private Camera _cam;
        private PlayerController _target;
        private SpriteRenderer _terrainRenderer;
        private Vector3 _velocity;
        private float _currentLookAheadX;

        private void Awake() {
            _cam = GetComponent<Camera>();
        }

        public void Initialize(PlayerController localPlayer, SpriteRenderer terrainRenderer) {
            _target = localPlayer;
            _terrainRenderer = terrainRenderer;
            RecalculateMapBounds();

            if (_target != null) {
                Vector3 startPos = CalculateTargetPosition(true);
                transform.position = new Vector3(startPos.x, startPos.y, transform.position.z);
            }
        }

        public void RecalculateMapBounds() {
            if (_terrainRenderer == null || _terrainRenderer.sprite == null) return;

            Bounds rawBounds = _terrainRenderer.bounds;
            ExpandedMapBounds = new Bounds(rawBounds.center, rawBounds.size * mapSizeMultiplier);
        }

        private void LateUpdate() {
            if (_target == null) return;

            Vector3 desiredPos = CalculateTargetPosition(false);
            desiredPos.z = transform.position.z;

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, smoothTime);
        }

        private Vector3 CalculateTargetPosition(bool instant) {
            float facingDir = _target.character.Body.transform.localScale.x >= 0f ? 1f : -1f;
            float targetLookAhead = facingDir * lookAheadX;

            _currentLookAheadX = instant
                ? targetLookAhead
                : Mathf.Lerp(_currentLookAheadX, targetLookAhead, Time.deltaTime * lookAheadSmooth);

            Vector3 focusPos = _target.transform.position + new Vector3(baseOffset.x + _currentLookAheadX, baseOffset.y, 0f);

            if (ExpandedMapBounds.size.sqrMagnitude > 0f) {
                // Kéo nhẹ camera về tâm bản đồ mở rộng
                focusPos = Vector3.Lerp(focusPos, ExpandedMapBounds.center, centerPullWeight);

                // Kẹp biên (Clamp) theo kích thước Map x 250%
                float camHalfH = _cam.orthographicSize;
                float camHalfW = camHalfH * _cam.aspect;

                float minX = ExpandedMapBounds.min.x + camHalfW;
                float maxX = ExpandedMapBounds.max.x - camHalfW;
                float minY = ExpandedMapBounds.min.y + camHalfH;
                float maxY = ExpandedMapBounds.max.y - camHalfH;

                focusPos.x = (minX > maxX) ? ExpandedMapBounds.center.x : Mathf.Clamp(focusPos.x, minX, maxX);
                focusPos.y = (minY > maxY) ? ExpandedMapBounds.center.y : Mathf.Clamp(focusPos.y, minY, maxY);
            }

            return focusPos;
        }

        // Vẽ khung viền màu vàng trong Scene View để bạn dễ căn chỉnh giới hạn 250%
        private void OnDrawGizmosSelected() {
            if (_terrainRenderer == null || _terrainRenderer.sprite == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(_terrainRenderer.bounds.center, _terrainRenderer.bounds.size * mapSizeMultiplier);
        }
    }
}