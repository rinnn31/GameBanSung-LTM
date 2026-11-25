using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class CrateViewManager : MonoBehaviour {
        public CrateView prefab;
        public Transform root;

        private readonly Dictionary<uint, CrateView> _active = new Dictionary<uint, CrateView>();

        public void Spawn(uint id, Vector2 origin, float landY) {
            if (_active.TryGetValue(id, out CrateView existing)) {
                existing.Begin(origin, landY);
                return;
            }

            CrateView view = Instantiate(prefab, root);
            view.Begin(origin, landY);
            _active[id] = view;
        }

        public void Collect(uint id) {
            if (_active.Remove(id, out CrateView view) && view != null) {
                Destroy(view.gameObject);
            }
        }

        public void Clear() {
            foreach (CrateView view in _active.Values) {
                if (view != null) {
                    Destroy(view.gameObject);
                }
            }
            _active.Clear();
        }

        private void Update() {
            float dt = Time.deltaTime;
            foreach (CrateView view in _active.Values) {
                view.Tick(dt);
            }
        }
    }
}