
using UnityEngine;

namespace GunGunAZ.UI.Helpers {
    [RequireComponent(typeof(Camera))]
    public class CameraMapBounds : MonoBehaviour {
        [SerializeField] private SpriteRenderer mapRenderer;

        private Camera cam;
        private Bounds mapBounds;

        private void Awake() {
            cam = GetComponent<Camera>();
        }

        private void Start() {
            if (mapRenderer == null) {
                Debug.LogError("Chưa gán Map Renderer!");
                return;
            }

            mapBounds = mapRenderer.bounds;
            ClampCamera();
        }

        private void LateUpdate() {
            ClampCamera();
        }

        private void ClampCamera() {
            float height = cam.orthographicSize;
            float width = height * cam.aspect;

            float minX = mapBounds.min.x + width;
            float maxX = mapBounds.max.x - width;
            float minY = mapBounds.min.y + height;
            float maxY = mapBounds.max.y - height;

            Vector3 pos = transform.position;

            pos.x = minX > maxX
                ? mapBounds.center.x
                : Mathf.Clamp(pos.x, minX, maxX);

            pos.y = minY > maxY
                ? mapBounds.center.y
                : Mathf.Clamp(pos.y, minY, maxY);

            transform.position = pos;
        }
    }
}