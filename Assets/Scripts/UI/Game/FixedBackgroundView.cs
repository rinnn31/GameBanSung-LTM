using UnityEngine;

namespace GunGunAZ.UI.Game {
    [RequireComponent(typeof(SpriteRenderer))]
    public class FixedBackgroundView : MonoBehaviour {
        [SerializeField] public Camera targetCamera;
        [SerializeField] public float depthFromCamera = 10f;

        private SpriteRenderer _backgroundRenderer;

        private void Awake() {
            _backgroundRenderer = GetComponent<SpriteRenderer>();
            if (targetCamera == null) {
                targetCamera = Camera.main;
            }
        }

        private void LateUpdate() {
            if (targetCamera == null || _backgroundRenderer.sprite == null) return;

            Vector3 camPos = targetCamera.transform.position;
            transform.position = new Vector3(camPos.x, camPos.y, camPos.z + depthFromCamera);
            transform.rotation = targetCamera.transform.rotation;

            float worldHeight = targetCamera.orthographicSize * 2f;
            float worldWidth = worldHeight * targetCamera.aspect;

            Vector2 spriteSize = _backgroundRenderer.sprite.bounds.size;
            if (spriteSize.x <= 0f || spriteSize.y <= 0f) return;

            float scaleX = worldWidth / spriteSize.x;
            float scaleY = worldHeight / spriteSize.y;

            float uniformScale = Mathf.Max(scaleX, scaleY);

            transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
        }
    }
}