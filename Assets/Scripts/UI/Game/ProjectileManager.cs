using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class ProjectileManager : MonoBehaviour {
        public ProjectileView prefab;
        public Transform root;

        readonly Dictionary<uint, ProjectileView> _active = new Dictionary<uint, ProjectileView>();
        readonly Stack<ProjectileView> _pool = new Stack<ProjectileView>();
        readonly List<uint> _expired = new List<uint>();

        public void Spawn(uint id, Vector2 origin, Vector2 velocity, float maxDistance) {
            ProjectileView view = _pool.Count > 0 ? _pool.Pop() : Instantiate(prefab, root);
            view.Begin(origin, velocity, maxDistance);
            _active[id] = view;
        }

        public void Hit(uint id) {
            if (_active.Remove(id, out ProjectileView view)) {
                Release(view);
            }
        }

        void Update() {
            float dt = Time.deltaTime;
            _expired.Clear();

            foreach (KeyValuePair<uint, ProjectileView> pair in _active) {
                if (!pair.Value.Tick(dt)) {
                    _expired.Add(pair.Key);
                }
            }

            foreach (uint id in _expired) {
                Release(_active[id]);
                _active.Remove(id);
            }
        }

        void Release(ProjectileView view) {
            view.End();
            _pool.Push(view);
        }

        public void Clear() {
            foreach (KeyValuePair<uint, ProjectileView> pair in _active) {
                Release(pair.Value);
            }
            _active.Clear();
        }
    }
}