using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class PopupManager : MonoBehaviour {
        class Popup {
            public TextMeshPro Label;
            public Transform Tf;
            public Vector3 WorldPos;
            public Color Color;
            public float Age;
            public float Life;
            public float Rise;
            public float Scale;
            public float Wobble;
            public bool Burst;
            public float Tilt;
        }

        public TextMeshPro prefab;
        public string sortingLayerName = "VFX";
        public int sortingOrder = 100;
        public float wobbleSpeed = 12f;
        public float fadeStart = 0.6f;
        public float aroundPadding = 0.3f;
        public float tiltRange = 15f;
        public float holdUntil = 0.6f;

        private float _lastAngle;

        readonly List<Popup> _active = new List<Popup>();
        readonly Stack<Popup> _pool = new Stack<Popup>();

        public void ShowAround(Vector3 center, Vector2 bodySize, string text, Color color, float duration = 0.7f, float scale = 1f) {
            _lastAngle = (_lastAngle + Random.Range(90f, 270f)) % 360f;
            float rad = _lastAngle * Mathf.Deg2Rad;
            float dist = Random.Range(1f, 1.5f);

            Vector3 offset = new Vector3(
                Mathf.Cos(rad) * (bodySize.x * 0.5f + aroundPadding) * dist,
                Mathf.Sin(rad) * (bodySize.y * 0.5f + aroundPadding) * dist,
                0f);

            float tilt = Random.Range(-tiltRange, tiltRange);
            Begin(center + offset, text, color, duration, 0f, scale, 0f, true, tilt);
        }

        void Begin(Vector3 worldPos, string text, Color color, float life, float rise, float scale, float wobble, bool burst = false, float tilt = 0f) {
            Popup p = Rent();
            p.WorldPos = worldPos;
            p.Color = color;
            p.Life = Mathf.Max(life, 0.01f);
            p.Rise = rise;
            p.Scale = scale;
            p.Wobble = wobble;
            p.Burst = burst;
            p.Tilt = tilt;
            p.Age = 0f;
            p.Label.text = text;
            p.Label.gameObject.SetActive(true);
            Apply(p);
        }

        void LateUpdate() {
            float dt = Time.deltaTime;

            for (int i = _active.Count - 1; i >= 0; i--) {
                Popup p = _active[i];
                p.Age += dt;

                if (p.Age < p.Life) {
                    Apply(p);
                    continue;
                }

                p.Label.gameObject.SetActive(false);
                _pool.Push(p);
                _active.RemoveAt(i);
            }
        }

        void Apply(Popup p) {
            float k = p.Age / p.Life;
            Vector3 pos = p.WorldPos + Vector3.up * (p.Rise * k);

            p.Tf.position = pos;

            if (p.Burst) {
                float s = k < holdUntil ? 1f : 1f - (k - holdUntil) / (1f - holdUntil);

                p.Tf.localScale = Vector3.one * p.Scale * s;
                p.Tf.rotation = Quaternion.Euler(0f, 0f, p.Tilt);
                p.Label.color = p.Color;
                return;
            }

            float punch = Mathf.Lerp(1.4f, 1f, Mathf.Clamp01(p.Age / 0.12f));
            p.Tf.localScale = Vector3.one * p.Scale * punch;

            float angle = p.Wobble > 0f ? Mathf.Sin(p.Age * wobbleSpeed) * p.Wobble : 0f;
            p.Tf.rotation = Quaternion.Euler(0f, 0f, angle);

            float alpha = k < fadeStart ? 1f : 1f - (k - fadeStart) / (1f - fadeStart);
            p.Label.color = new Color(p.Color.r, p.Color.g, p.Color.b, alpha);
        }

        Popup Rent() {
            Popup p;
            if (_pool.Count > 0) {
                p = _pool.Pop();
            } else {
                TextMeshPro label = Instantiate(prefab, transform);
                label.sortingLayerID = SortingLayer.NameToID(sortingLayerName);
                label.sortingOrder = sortingOrder;
                p = new Popup { Label = label, Tf = label.transform };
            }
            _active.Add(p);
            return p;
        }

        public void Clear() {
            foreach (Popup p in _active) {
                p.Label.gameObject.SetActive(false);
                _pool.Push(p);
            }
            _active.Clear();
        }
    }
}