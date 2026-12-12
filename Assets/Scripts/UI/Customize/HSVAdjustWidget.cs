using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GunGunAZ.UI.Customize {
    public class HSVAdjustWidget : MonoBehaviour {
        public Button btnBackground;
        public Slider sliderH;
        public Slider sliderS;
        public Slider sliderV;
        public GameObject realPopup;

        public string target = null;

        public event Action<string, int, int, int> ValueChanged;
        public event Action<string> DragEnded;

        private int _lastH, _lastS, _lastV;

        public void Show(string target, int h, int s, int v, float posX, float posY) {
            gameObject.SetActive(true);
            this.target = target;

            _lastH = Math.Clamp(h, -180, 180);
            _lastS = Math.Clamp(s, -100, 100);
            _lastV = Math.Clamp(v, -100, 100);

            if (sliderH != null) sliderH.SetValueWithoutNotify(_lastH);
            if (sliderS != null) sliderS.SetValueWithoutNotify(_lastS);
            if (sliderV != null) sliderV.SetValueWithoutNotify(_lastV);

            realPopup.transform.localPosition = new Vector3(posX, posY);
        }

        private void Start() {
            btnBackground.onClick.AddListener(() => {
                if (target != null) DragEnded?.Invoke(target);
                gameObject.SetActive(false);
            });

            sliderH.onValueChanged.AddListener(_ => NotifyIfChanged());
            sliderS.onValueChanged.AddListener(_ => NotifyIfChanged());
            sliderV.onValueChanged.AddListener(_ => NotifyIfChanged());

            RegisterPointerUp(sliderH);
            RegisterPointerUp(sliderS);
            RegisterPointerUp(sliderV);
        }

        private void NotifyIfChanged() {
            if (target == null) return;

            int h = (int)sliderH.value;
            int s = (int)sliderS.value;
            int v = (int)sliderV.value;

            if (h == _lastH && s == _lastS && v == _lastV) return;

            _lastH = h;
            _lastS = s;
            _lastV = v;
            ValueChanged?.Invoke(target, h, s, v);
        }

        private void RegisterPointerUp(Slider slider) {
            if (slider == null) return;
            var trigger = slider.gameObject.GetComponent<EventTrigger>() ?? slider.gameObject.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            entry.callback.AddListener(_ => {
                if (target != null) DragEnded?.Invoke(target);
            });
            trigger.triggers.Add(entry);
        }
    }
}