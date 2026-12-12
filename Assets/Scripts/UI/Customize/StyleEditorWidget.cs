using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GunGunAZ.UI.Customize {
    public class StyleEditorWidget : MonoBehaviour {
        public Button btnFixedColor;
        public TMP_InputField inputItem;
        public HSVAdjustWidget hsvAdjustWidget;
        public string target;

        // bool cuối: true = đang kéo slider (cần throttle), false = đổi ngay lập tức
        public event Action<string, string, int, int, int, bool> StyleChanged;
        public event Action<string> StyleCommitted;

        private List<string> _items = new List<string>();
        private int _selectedItemIdx = 0;
        private int _h, _s, _v;

        public Tuple<string, int, int, int> Get() {
            return Tuple.Create(_items[_selectedItemIdx], _h, _s, _v);
        }

        public void Initialize(List<string> items, int selectedIdx, int h, int s, int v) {
            _items = items;
            _selectedItemIdx = selectedIdx;
            _h = h;
            _s = s;
            _v = v;

            inputItem.text = _items[_selectedItemIdx];
        }

        private void Awake() {
            EventTrigger eventTrigger = inputItem.gameObject.AddComponent<EventTrigger>();

            EventTrigger.Entry clickEntry = new EventTrigger.Entry {
                eventID = EventTriggerType.PointerClick
            };
            clickEntry.callback.AddListener(_ => ChangeIndex(1));
            eventTrigger.triggers.Add(clickEntry);

            btnFixedColor.onClick.AddListener(() => {
                Vector3 pos = btnFixedColor.gameObject.transform.position;
                hsvAdjustWidget.Show(target, _h, _s, _v, pos.x, pos.y - 100);
            });

            hsvAdjustWidget.ValueChanged += (t, h, s, v) => {
                if (t == target) {
                    _h = h;
                    _s = s;
                    _v = v;
                    StyleChanged?.Invoke(target, _items[_selectedItemIdx], h, s, v, true);
                }
            };

            hsvAdjustWidget.DragEnded += t => {
                if (t == target) {
                    StyleCommitted?.Invoke(target);
                }
            };
        }

        private void ChangeIndex(int delta) {
            if (_items.Count == 0) return;
            _selectedItemIdx = (_items.Count + _selectedItemIdx + delta) % _items.Count;

            inputItem.text = _items[_selectedItemIdx];
            StyleChanged?.Invoke(target, _items[_selectedItemIdx], _h, _s, _v, false);
        }
    }
}