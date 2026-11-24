using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class ProjectileView : MonoBehaviour {
        [SerializeField] TrailRenderer trail;

        Vector2 _velocity;
        float _distanceLeft;

        public void Begin(Vector2 origin, Vector2 velocity, float maxDistance) {
            trail.emitting = false;
            transform.position = origin;
            transform.right = velocity;
            _velocity = velocity;
            _distanceLeft = maxDistance;
            gameObject.SetActive(true);
            trail.Clear();
            trail.emitting = true;
        }

        public bool Tick(float dt) {
            Vector2 step = _velocity * dt;
            transform.position += (Vector3)step;

            if (_distanceLeft == -1) {
                return Mathf.Abs(transform.position.x) < 50f;
            }

            _distanceLeft -= step.magnitude;
            _distanceLeft = Mathf.Max(0f, _distanceLeft);
            return _distanceLeft > 0f;
        }

        public void End() {
            gameObject.SetActive(false);
        }
    }
}