using UnityEngine;

namespace GunGunAZ.UI.Views {
    public class BackgroundLayer : MonoBehaviour {
        public SpriteRenderer background;

        private Sprite runtimeSprite;

        public void Initialize(Sprite layer, Vector2 size, float pixelsPerUnit) {
            runtimeSprite = Sprite.Create(
                layer.texture,
                layer.rect,
                Vector2.zero,
                pixelsPerUnit
            );

            background.sprite = runtimeSprite;

            Vector2 targetWorldSize = size / pixelsPerUnit;
            Vector2 originalWorldSize = runtimeSprite.bounds.size;

            background.transform.localScale = new Vector3(
                targetWorldSize.x / originalWorldSize.x,
                targetWorldSize.y / originalWorldSize.y,
                1f
            );

            // Góc dưới trái của Background tại (0,0).
            background.transform.position = Vector3.zero;

            background.sortingOrder = 0;
        }

        private void OnDestroy() {
            if (runtimeSprite != null) {
                Destroy(runtimeSprite);
            }
        }
    }
}
