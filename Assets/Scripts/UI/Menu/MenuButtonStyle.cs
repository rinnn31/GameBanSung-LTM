using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GunGunAZ.UI.Menu {
    [RequireComponent(typeof(Button), typeof(Image))]
    public class HoverButtonStyle : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler {
        public Color normalBgColor = new Color(1f, 1f, 1f, 0f);
        public Color hoverBgColor = new Color(1f, 0.55f, 0.1f, 1f);
        public Color pressedBgColor = new Color(0.85f, 0.4f, 0.05f, 1f);

        public Color normalTextColor = Color.white;
        public Color hoverTextColor = Color.black;

        private Button _button;
        private Image _bgImage;
        private TMP_Text _label;
        private bool _isHovered;

        private void Awake() {
            _button = GetComponent<Button>();
            _bgImage = GetComponent<Image>();
            _label = GetComponentInChildren<TMP_Text>(true);
            ApplyNormalState();
        }

        private void OnEnable() {
            _isHovered = false;
            ApplyNormalState();
        }

        public void OnPointerEnter(PointerEventData eventData) {
            if (!_button.interactable) return;
            _isHovered = true;
            _bgImage.color = hoverBgColor;
            if (_label != null) _label.color = hoverTextColor;
        }

        public void OnPointerExit(PointerEventData eventData) {
            _isHovered = false;
            ApplyNormalState();
        }

        public void OnPointerDown(PointerEventData eventData) {
            if (!_button.interactable) return;
            _bgImage.color = pressedBgColor;
        }

        public void OnPointerUp(PointerEventData eventData) {
            if (!_button.interactable) return;
            _bgImage.color = _isHovered ? hoverBgColor : normalBgColor;
        }

        private void ApplyNormalState() {
            if (_bgImage != null) _bgImage.color = normalBgColor;
            if (_label != null) _label.color = normalTextColor;
        }
    }
}