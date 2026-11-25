using GunGunAZ.GameCore;
using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class DroppedWeaponVFX : MonoBehaviour {
        private class DroppedGun {
            public SpriteRenderer Renderer;
            public Transform Tf;
            public Vector2 Velocity;
            public float AngularVelocity;
            public float Age;
            public float LifeTime;
        }

        public float throwSpeedX = 1.4f;
        public float throwSpeedY = 3.2f;
        public float spinSpeed = 540f;
        public float lifeTime = 1.2f;
        public float fadeStartRatio = 0.6f;

        private readonly List<DroppedGun> _active = new List<DroppedGun>();

        public void TossGun(Sprite gunSprite, Vector3 worldPos, Quaternion rotation, Vector3 worldScale, bool facingRight, int sortingLayerID, int sortingOrder) {
            if (gunSprite == null) return;

            GameObject go = new GameObject("DroppedGun");
            go.transform.SetParent(transform);
            go.transform.position = worldPos;
            go.transform.rotation = rotation;
            go.transform.localScale = worldScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = gunSprite;
            sr.sortingLayerID = sortingLayerID;
            sr.sortingOrder = sortingOrder - 1; // Nằm ngay sau lớp nhân vật đang cầm súng mới

            // Văng ngược về phía sau lưng nhân vật + ngẫu nhiên nhẹ cho tự nhiên
            float backDir = facingRight ? -1f : 1f;
            float vx = backDir * throwSpeedX * Random.Range(0.85f, 1.15f);
            float vy = throwSpeedY * Random.Range(0.9f, 1.1f);

            // Xoay ngửa ra sau
            float spin = -backDir * spinSpeed * Random.Range(0.8f, 1.2f);

            _active.Add(new DroppedGun {
                Renderer = sr,
                Tf = go.transform,
                Velocity = new Vector2(vx, vy),
                AngularVelocity = spin,
                Age = 0f,
                LifeTime = lifeTime
            });
        }

        private void Update() {
            float dt = Time.deltaTime;

            for (int i = _active.Count - 1; i >= 0; i--) {
                DroppedGun gun = _active[i];
                gun.Age += dt;

                if (gun.Age >= gun.LifeTime) {
                    if (gun.Tf != null) {
                        Destroy(gun.Tf.gameObject);
                    }
                    _active.RemoveAt(i);
                    continue;
                }

                // Rơi theo trọng lực chuẩn của game
                gun.Velocity.y -= GameConfig.Gravity * dt;
                gun.Tf.position += (Vector3)(gun.Velocity * dt);
                gun.Tf.Rotate(0f, 0f, gun.AngularVelocity * dt);

                // Mờ dần ở giai đoạn cuối
                float k = gun.Age / gun.LifeTime;
                if (k >= fadeStartRatio) {
                    float alpha = 1f - (k - fadeStartRatio) / (1f - fadeStartRatio);
                    gun.Renderer.color = new Color(1f, 1f, 1f, alpha);
                }
            }
        }
    }
}