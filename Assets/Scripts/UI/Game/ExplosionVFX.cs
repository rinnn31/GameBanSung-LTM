using GunGunAZ.GameCore;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class ExplosionVFX : MonoBehaviour {
        public Sprite shockwaveReferenceSprite;
        public float animationSpeed = 2f;

        private void Start() {
            Animator anim = GetComponent<Animator>();
            AudioSource audioSource = GetComponent<AudioSource>();
            SpriteRenderer sr = GetComponent<SpriteRenderer>();

            ApplyBlastScale(sr);

            float animDuration = 0f;
            if (anim != null) {
                anim.speed = Mathf.Max(animationSpeed, 0.01f);
                animDuration = anim.GetCurrentAnimatorStateInfo(0).length / anim.speed;
            }

            float audioDuration = audioSource != null && audioSource.clip != null
                ? audioSource.clip.length
                : 0f;

            if (sr != null && animDuration > 0f && audioDuration > animDuration) {
                Invoke(nameof(HideVisual), animDuration);
            }

            float destroyDelay = Mathf.Max(animDuration, audioDuration, 0.5f);
            Destroy(gameObject, destroyDelay);
        }

        private void ApplyBlastScale(SpriteRenderer sr) {
            Sprite refSprite = shockwaveReferenceSprite != null
                ? shockwaveReferenceSprite
                : sr != null ? sr.sprite : null;

            if (refSprite == null) {
                return;
            }

            float spriteDiameter = Mathf.Max(
                refSprite.bounds.size.x,
                refSprite.bounds.size.y
            );

            if (spriteDiameter > 0f) {
                float targetDiameter = GameConfig.MineBlastRadius * 2f;
                float scale = targetDiameter / spriteDiameter;
                transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void HideVisual() {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) {
                sr.enabled = false;
            }
        }
    }
}