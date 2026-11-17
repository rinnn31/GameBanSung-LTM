using UnityEngine;

namespace GunGunAZ.Shared.Terrain {
    /// <summary>
    /// Nạp PNG địa hình (MapData.LandTexture) thành TerrainMask. Server và client gọi cùng hàm
    /// với cùng texture nên mask khởi tạo giống nhau.
    /// </summary>
    public static class TerrainLoader {
        /// <summary>
        /// Đọc kênh alpha của texture: alpha &gt;= alphaThreshold là đất.
        /// Nên bật Read/Write, RGBA32, không nén, Filter = Point cho PNG (DOC mục 8).
        /// Nếu texture chưa bật Read/Write thì đọc qua GPU (cần có thiết bị đồ họa) và in cảnh báo.
        /// </summary>
        public static TerrainMask Load(Texture2D texture, float pixelsPerUnit,
            byte alphaThreshold = TerrainMask.DefaultAlphaThreshold) {
            if (texture == null) throw new System.ArgumentNullException(nameof(texture));

            Color32[] pixels = ReadPixels(texture);
            int width = texture.width;
            int height = texture.height;

            byte[] alpha = new byte[width * height];
            for (int i = 0; i < alpha.Length; i++) {
                alpha[i] = pixels[i].a;
            }

            return TerrainMask.FromAlpha(alpha, width, height, pixelsPerUnit, alphaThreshold);
        }

        private static Color32[] ReadPixels(Texture2D texture) {
            if (texture.isReadable) {
                return texture.GetPixels32();
            }

            Debug.LogWarning($"[TerrainLoader] Texture '{texture.name}' chưa bật Read/Write, đang đọc qua GPU. " +
                             "Nên bật Read/Write + RGBA32 + không nén để mask giống nhau trên mọi máy.");

            RenderTexture rt = RenderTexture.GetTemporary(texture.width, texture.height, 0,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            RenderTexture previous = RenderTexture.active;
            Texture2D copy = null;
            try {
                Graphics.Blit(texture, rt);
                RenderTexture.active = rt;
                copy = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false, true);
                copy.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0, false);
                copy.Apply(false, false);
                return copy.GetPixels32();
            } finally {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
                if (copy != null) {
                    if (Application.isPlaying) Object.Destroy(copy);
                    else Object.DestroyImmediate(copy);
                }
            }
        }
    }
}
