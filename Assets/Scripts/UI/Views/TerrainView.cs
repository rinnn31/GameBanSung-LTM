
using GunGunAZ.GameCore.Terrain;
using UnityEngine;

namespace GunGunAZ.UI.Views {
    public class TerrainView : MonoBehaviour {
        public SpriteRenderer spriteRenderer;

        private Texture2D runtimeTexture;
        private Sprite runtimeSprite;

        private int width;
        private int height;


        public void Initialize(
            Texture2D source,
            float pixelsPerUnit,
            Vector2 size,
            Vector2 sourcePosition) {
            width = Mathf.RoundToInt(size.x);
            height = Mathf.RoundToInt(size.y);

            runtimeTexture = new Texture2D(
                width,
                height,
                TextureFormat.RGBA32,
                false
            );

            runtimeTexture.filterMode = FilterMode.Point;
            runtimeTexture.wrapMode = TextureWrapMode.Clamp;

            // Mặc định toàn bộ texture trong suốt.
            Color32[] pixels = new Color32[width * height];

            Color32[] sourcePixels = source.GetPixels32();

            int startX = Mathf.RoundToInt(sourcePosition.x);
            int startY = Mathf.RoundToInt(sourcePosition.y);

            // Copy source vào đúng vị trí trong texture đích.
            for (int sy = 0; sy < source.height; sy++) {
                for (int sx = 0; sx < source.width; sx++) {
                    int targetX = startX + sx;
                    int targetY = startY + sy;

                    if (targetX < 0 || targetX >= width ||
                        targetY < 0 || targetY >= height)
                        continue;

                    pixels[targetY * width + targetX] =
                        sourcePixels[sy * source.width + sx];
                }
            }

            runtimeTexture.SetPixels32(pixels);
            runtimeTexture.Apply(false);

            runtimeSprite = Sprite.Create(
                runtimeTexture,
                new Rect(0, 0, width, height),
                Vector2.zero,
                pixelsPerUnit
            );

            spriteRenderer.sprite = runtimeSprite;
            spriteRenderer.sortingOrder = 1;

            transform.position = Vector3.zero;
        }

        public void Erase(int x, int y, TerrainMask mask) {
            if (runtimeTexture == null || mask == null)
                return;

            int maskWidth = mask.Width;
            int maskHeight = mask.Height;

            int xMin = Mathf.Max(0, x);
            int yMin = Mathf.Max(0, y);
            int xMax = Mathf.Min(width, x + maskWidth);
            int yMax = Mathf.Min(height, y + maskHeight);

            if (xMin >= xMax || yMin >= yMax)
                return;

            int w = xMax - xMin;
            int h = yMax - yMin;

            Color[] pixels = runtimeTexture.GetPixels(
                xMin, yMin, w, h
            );

            for (int py = 0; py < h; py++) {
                for (int px = 0; px < w; px++) {
                    int maskX = xMin + px - x;
                    int maskY = yMin + py - y;

                    // Mask đánh dấu vùng không còn solid thì xóa.
                    if (!mask.IsSolid(maskX, maskY)) {
                        int index = py * w + px;
                        pixels[index].a = 0;
                    }
                }
            }

            runtimeTexture.SetPixels(xMin, yMin, w, h, pixels);
            runtimeTexture.Apply(false);
        }

        private void OnDestroy() {
            if (runtimeSprite != null)
                Destroy(runtimeSprite);

            if (runtimeTexture != null)
                Destroy(runtimeTexture);
        }
    }
}