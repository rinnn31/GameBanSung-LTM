using GunGunAZ.GameCore.Data;
using GunGunAZ.GameCore.Match;
using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class MineViewManager : MonoBehaviour {
        public MineView prefab;
        public Transform root;
        public GameObject explosionVfxPrefab;

        private readonly Dictionary<uint, MineView> _active = new Dictionary<uint, MineView>();
        private WalkMask _walkMask;

        public void Initialize(Texture2D walkableMask) {
            _walkMask = WalkMask.FromTexture(walkableMask);
        }

        public void Spawn(Mine mine) {
            if (_active.TryGetValue(mine.Id, out MineView existing)) {
                existing.Begin(mine, _walkMask);
                return;
            }

            MineView view = Instantiate(prefab, root);
            view.Begin(mine, _walkMask);
            _active[mine.Id] = view;
        }

        public bool Explode(uint id, out Vector2 explosionPos) {
            explosionPos = Vector2.zero;

            if (!_active.Remove(id, out MineView view) || view == null) {
                return false;
            }

            explosionPos = view.transform.localPosition;
            Destroy(view.gameObject);

            if (explosionVfxPrefab != null) {
                Instantiate(explosionVfxPrefab, new Vector3(explosionPos.x, explosionPos.y, 0f), Quaternion.identity, root);
            }

            return true;
        }

        public void Clear() {
            foreach (MineView view in _active.Values) {
                if (view != null) {
                    Destroy(view.gameObject);
                }
            }
            _active.Clear();
        }

        private void Update() {
            float dt = Time.deltaTime;
            foreach (MineView view in _active.Values) {
                view.Tick(dt);
            }
        }
    }
}