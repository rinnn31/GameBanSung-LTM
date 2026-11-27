using System.Collections;
using UnityEngine;

namespace GunGunAZ.UI.Menu{
    public class TitleDropAnimator : MonoBehaviour {
        public RectTransform gunGunRect;
        public RectTransform azRect;

        public AudioSource audioSource;
        public AudioClip gunGunLandClip;
        public AudioClip azSlamClip;

        public float startDelay = 0.2f;
        public float dropHeight = 600f;
        public float gunGunDuration = 0.45f;
        public float delayBeforeAZ = 0.2f;
        public float azDuration = 0.22f;

        private Vector2 _gunGunTargetPos;
        private Vector2 _azTargetPos;

        private void Awake() {
            if (gunGunRect != null) {
                _gunGunTargetPos = gunGunRect.anchoredPosition;
                gunGunRect.anchoredPosition = _gunGunTargetPos + Vector2.up * dropHeight;
                gunGunRect.gameObject.SetActive(false);
            }

            if (azRect != null) {
                _azTargetPos = azRect.anchoredPosition;
                azRect.anchoredPosition = _azTargetPos + Vector2.up * dropHeight;
                azRect.gameObject.SetActive(false);
            }
        }

        private void Start() {
            StartCoroutine(PlayIntroSequence());
        }

        private IEnumerator PlayIntroSequence() {
            yield return new WaitForSeconds(startDelay);

            if (gunGunRect != null) {
                gunGunRect.gameObject.SetActive(true);
                yield return DropBounce(gunGunRect, _gunGunTargetPos, gunGunDuration, gunGunLandClip);
            }

            yield return new WaitForSeconds(delayBeforeAZ);

            if (azRect != null) {
                azRect.gameObject.SetActive(true);
                yield return SlamDrop(azRect, _azTargetPos, azDuration, azSlamClip);
            }
        }

        private IEnumerator DropBounce(RectTransform target, Vector2 endPos, float duration, AudioClip clip) {
            Vector2 startPos = endPos + Vector2.up * dropHeight;
            float elapsed = 0f;
            bool soundPlayed = false;

            while (elapsed < duration) {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Phát tiếng ngay thời điểm chạm đáy đầu tiên (~36% chu kỳ EaseOutBounce)
                if (!soundPlayed && t >= 0.36f) {
                    soundPlayed = true;
                    PlaySound(clip);
                }

                float eased = EaseOutBounce(t);
                target.anchoredPosition = Vector2.LerpUnclamped(startPos, endPos, eased);
                yield return null;
            }

            target.anchoredPosition = endPos;
        }

        private IEnumerator SlamDrop(RectTransform target, Vector2 endPos, float duration, AudioClip clip) {
            Vector2 startPos = endPos + Vector2.up * dropHeight;
            float elapsed = 0f;

            // Rơi gia tốc nhanh (EaseInQuad)
            while (elapsed < duration) {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t;
                target.anchoredPosition = Vector2.Lerp(startPos, endPos, eased);
                yield return null;
            }

            target.anchoredPosition = endPos;
            PlaySound(clip);

            // Hiệu ứng phình to rồi thu về khi chạm đích (Punch Scale)
            float punchDuration = 0.16f;
            elapsed = 0f;
            while (elapsed < punchDuration) {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / punchDuration);
                float scale = 1f + Mathf.Sin(t * Mathf.PI) * 0.25f;
                target.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            target.localScale = Vector3.one;
        }

        private void PlaySound(AudioClip clip) {
            if (audioSource != null && clip != null) {
                audioSource.PlayOneShot(clip);
            }
        }

        private static float EaseOutBounce(float x) {
            const float n1 = 7.5625f;
            const float d1 = 2.75f;

            if (x < 1f / d1) {
                return n1 * x * x;
            } else if (x < 2f / d1) {
                x -= 1.5f / d1;
                return n1 * x * x + 0.75f;
            } else if (x < 2.5f / d1) {
                x -= 2.25f / d1;
                return n1 * x * x + 0.9375f;
            } else {
                x -= 2.625f / d1;
                return n1 * x * x + 0.984375f;
            }
        }
    }
}