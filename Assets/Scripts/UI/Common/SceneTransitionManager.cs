using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GunGunAZ.UI.Common {
    public class SceneTransitionManager : MonoBehaviour {
        public static SceneTransitionManager Instance { get; private set; }

        public RectTransform slidePanel;
        public Image slideImage;

        public float slideInDuration = 0.28f;
        public float slideOutDuration = 0.28f;
        public float minHoldDuration = 0.15f;

        private bool _isTransitioning;

        private void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            ResetVisualState();
        }

        private void ResetVisualState() {
            if (slideImage != null) {
                slideImage.raycastTarget = false;
            }
            if (slidePanel != null) {
                float width = GetCanvasWidth();
                slidePanel.anchoredPosition = new Vector2(-width, 0f);
            }
        }

        public void LoadScene(string sceneName) {
            if (_isTransitioning) return;
            LoadSceneRoutine(sceneName).Forget();
        }

        private async UniTaskVoid LoadSceneRoutine(string sceneName) {
            _isTransitioning = true;
            try {
                if (slideImage != null) slideImage.raycastTarget = true;

                // 1. SLIDE IN: Trượt từ trái (-width) vào giữa (0) để che scene cũ
                await AnimateSlide(-GetCanvasWidth(), 0f, slideInDuration, easeOut: true);

                float holdStart = Time.unscaledTime;

                // 2. LOAD SCENE: Tải ngầm trong khi SlidePanel đang che toàn màn hình
                AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
                if (op == null) {
                    Debug.LogError($"Không tìm thấy scene '{sceneName}' trong Build Settings!");
                    return;
                }

                op.allowSceneActivation = false;
                while (op.progress < 0.9f) {
                    await UniTask.Yield();
                }

                op.allowSceneActivation = true;
                await op.ToUniTask();

                // Chờ 2 frame để scene mới chạy xong Awake/Start và ổn định FPS,
                // tránh spike deltaTime làm giật mất đoạn Slide Out
                await UniTask.Yield();
                await UniTask.Yield();

                // Đảm bảo panel giữ đủ thời gian tối thiểu nếu scene load quá nhanh
                float remainingHold = minHoldDuration - (Time.unscaledTime - holdStart);
                if (remainingHold > 0f) {
                    await UniTask.Delay((int)(remainingHold * 1000f), ignoreTimeScale: true);
                }

                // 3. SLIDE OUT: Trượt từ giữa (0) sang phải (+width) để mở scene mới
                await AnimateSlide(0f, GetCanvasWidth(), slideOutDuration, easeOut: false);
            }
            finally {
                ResetVisualState();
                _isTransitioning = false;
            }
        }

        private async UniTask AnimateSlide(float fromX, float toX, float duration, bool easeOut) {
            if (slidePanel == null) return;

            float elapsed = 0f;
            slidePanel.anchoredPosition = new Vector2(fromX, 0f);

            while (elapsed < duration) {
                await UniTask.Yield();
                // Giới hạn max deltaTime mỗi frame (0.05s) để nếu máy khựng nhẹ lúc load scene
                // thì animation vẫn trượt từng bước mượt chứ không nhảy cóc một phát hết luôn
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                elapsed += dt;

                float t = Mathf.Clamp01(elapsed / duration);
                float eased = easeOut
                    ? 1f - Mathf.Pow(1f - t, 3f)   // Trượt vào nhanh rồi phanh êm
                    : t * t * t;                     // Tăng tốc trượt ra dứt khoát

                slidePanel.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, eased), 0f);
            }

            slidePanel.anchoredPosition = new Vector2(toX, 0f);
        }

        private float GetCanvasWidth() {
            if (slidePanel != null && slidePanel.parent is RectTransform parentRect && parentRect.rect.width > 0f) {
                return parentRect.rect.width;
            }
            return Screen.width;
        }
    }
}