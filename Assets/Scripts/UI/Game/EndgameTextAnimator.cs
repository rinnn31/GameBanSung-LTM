using System.Collections;
using TMPro;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class EndGameTextAnimator : MonoBehaviour {
        public AnimationCurve scaleCurve = new AnimationCurve(
            new Keyframe(0.0f, 3.2f),  // Bắt đầu to gấp 3.2 lần
            new Keyframe(0.5f, 0.88f), // Đập xuống hơi lún nhẹ để tạo lực
            new Keyframe(0.75f, 1.08f),// Nảy bật ngược lên
            new Keyframe(1.0f, 1.0f)   // Ổn định về kích thước chuẩn
        );

        public float delayBeforeStart = 0.12f;
        public float duration = 0.42f;

        public float textShakeStrength = 10f;
        public float panelShakeStrength = 8f;

        private TextMeshProUGUI tmpText;
        private RectTransform rectTransform;
        private Vector3 originalTextPos;

        private void Awake() {
            tmpText = GetComponent<TextMeshProUGUI>();
            rectTransform = GetComponent<RectTransform>();
            originalTextPos = rectTransform.anchoredPosition;
        }

        private void OnEnable() {
            StopAllCoroutines();
            StartCoroutine(PlaySlamRoutine());
        }

        private IEnumerator PlaySlamRoutine() {
            // Đặt trạng thái ban đầu: ẩn chữ và phóng to
            rectTransform.anchoredPosition = originalTextPos;
            rectTransform.localScale = Vector3.one * scaleCurve.Evaluate(0f);

            Color color = tmpText.color;
            color.a = 0f;
            tmpText.color = color;

            // Chờ khoảng trễ ban đầu (dùng unscaledDeltaTime để chạy ngay cả khi Time.timeScale = 0)
            if (delayBeforeStart > 0f) {
                yield return new WaitForSecondsRealtime(delayBeforeStart);
            }

            float elapsed = 0f;

            while (elapsed < duration) {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // 1. Cập nhật độ phóng to/nhỏ theo biểu đồ AnimationCurve
                float currentScale = scaleCurve.Evaluate(t);
                rectTransform.localScale = Vector3.one * currentScale;

                // 2. Hiện rõ dần cực nhanh trong 35% thời gian đầu
                color.a = Mathf.Clamp01(t / 0.35f);
                tmpText.color = color;

                // 3. Rung lắc từ khoảnh khắc chữ đập xuống đáy (t >= 0.48) đến khi kết thúc
                if (t >= 0.48f) {
                    float shakeProgress = (t - 0.48f) / 0.52f;
                    float damper = 1f - shakeProgress; // Giảm dần độ rung

                    Vector2 textOffset = Random.insideUnitCircle * (textShakeStrength * damper);
                    rectTransform.anchoredPosition = originalTextPos + (Vector3)textOffset;
                }

                yield return null;
            }

            // Đưa mọi thứ về đúng vị trí và tỷ lệ gốc tuyệt đối
            rectTransform.localScale = Vector3.one;
            rectTransform.anchoredPosition = originalTextPos;
            color.a = 1f;
            tmpText.color = color;
        }
    }
}
