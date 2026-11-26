using GunGunAZ.GameCore;
using GunGunAZ.UI.Views;
using System.Collections.Generic;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    [RequireComponent(typeof(Camera))]
    public class FollowCamera : MonoBehaviour {
        public float smoothTime = 0.12f;
        public float lookAheadX = 1.2f;
        public float lookAheadSmooth = 5f;
        public Vector2 baseOffset = new Vector2(0f, 0.5f);

        [Range(0f, 0.4f)]
        public float centerPullWeight = 0.15f;

        public Bounds ExpandedMapBounds { get; private set; }

        private Camera _cam;
        private PlayerController _localPlayer;
        private PlayerController _currentTarget;
        private IReadOnlyCollection<PlayerController> _allPlayers;
        private readonly List<PlayerController> _aliveCandidates = new List<PlayerController>();

        private SpriteRenderer _terrainRenderer;
        private Vector3 _velocity;
        private float _currentLookAheadX;
        private Vector3 _originPosition;

        private void Awake() {
            _cam = GetComponent<Camera>();
            _originPosition = transform.position;
        }

        public void Initialize(PlayerController localPlayer, IReadOnlyCollection<PlayerController> allPlayers, SpriteRenderer terrainRenderer) {
            _localPlayer = localPlayer;
            _allPlayers = allPlayers;
            _terrainRenderer = terrainRenderer;
            RecalculateMapBounds();

            if (_terrainRenderer != null && _terrainRenderer.sprite != null) {
                Vector3 center = _terrainRenderer.bounds.center;
                _originPosition = new Vector3(center.x, center.y, transform.position.z);
            } else {
                _originPosition = new Vector3(0f, 0f, transform.position.z);
            }

            _currentTarget = _localPlayer;

            if (_currentTarget != null && _currentTarget.gameObject.activeInHierarchy) {
                Vector3 startPos = CalculateTargetPosition(_currentTarget, true);
                transform.position = new Vector3(startPos.x, startPos.y, transform.position.z);
            } else {
                transform.position = _originPosition;
            }
        }

        public void RecalculateMapBounds() {
            if (_terrainRenderer == null || _terrainRenderer.sprite == null) return;

            Bounds rawBounds = _terrainRenderer.bounds;
            ExpandedMapBounds = new Bounds(rawBounds.center, rawBounds.size * GameConfig.MapSizeMultiplier);
        }

        private void LateUpdate() {
            if (_localPlayer == null) return;

            // 1. Nếu local player còn sống -> luôn ưu tiên bám theo local player
            if (_localPlayer.gameObject.activeInHierarchy) {
                _currentTarget = _localPlayer;
            }
            // 2. Nếu local player đã chết -> chọn ngẫu nhiên 1 người chơi khác đang sống
            else if (_currentTarget == null || _currentTarget == _localPlayer || !_currentTarget.gameObject.activeInHierarchy) {
                _currentTarget = PickRandomAlivePlayer();
            }

            // 3. Nếu không còn ai sống trên sân (ví dụ chơi 1 mình hoặc tất cả đều chết) -> đưa camera về gốc
            if (_currentTarget == null) {
                _currentLookAheadX = 0f;
                transform.position = Vector3.SmoothDamp(transform.position, _originPosition, ref _velocity, smoothTime);
                return;
            }

            Vector3 desiredPos = CalculateTargetPosition(_currentTarget, false);
            desiredPos.z = transform.position.z;

            transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref _velocity, smoothTime);
        }

        private PlayerController PickRandomAlivePlayer() {
            if (_allPlayers == null) return null;

            _aliveCandidates.Clear();
            foreach (PlayerController player in _allPlayers) {
                if (player != null && player != _localPlayer && player.gameObject.activeInHierarchy) {
                    _aliveCandidates.Add(player);
                }
            }

            if (_aliveCandidates.Count == 0) return null;
            return _aliveCandidates[Random.Range(0, _aliveCandidates.Count)];
        }

        private Vector3 CalculateTargetPosition(PlayerController target, bool instant) {
            float facingDir = target.character.Body.transform.localScale.x >= 0f ? 1f : -1f;
            float targetLookAhead = facingDir * lookAheadX;

            _currentLookAheadX = instant
                ? targetLookAhead
                : Mathf.Lerp(_currentLookAheadX, targetLookAhead, Time.deltaTime * lookAheadSmooth);

            Vector3 focusPos = target.transform.position + new Vector3(baseOffset.x + _currentLookAheadX, baseOffset.y, 0f);

            if (ExpandedMapBounds.size.sqrMagnitude > 0f) {
                focusPos = Vector3.Lerp(focusPos, ExpandedMapBounds.center, centerPullWeight);

                float camHalfH = _cam.orthographicSize;
                float camHalfW = camHalfH * _cam.aspect;

                float minX = ExpandedMapBounds.min.x + camHalfW;
                float maxX = ExpandedMapBounds.max.x - camHalfW;
                float minY = ExpandedMapBounds.min.y + camHalfH;
                float maxY = ExpandedMapBounds.max.y - camHalfH;

                focusPos.x = (minX > maxX) ? ExpandedMapBounds.center.x : Mathf.Clamp(focusPos.x, minX, maxX);
                focusPos.y = (minY > maxY) ? ExpandedMapBounds.center.y : Mathf.Clamp(focusPos.y, minY, maxY);
            }

            return focusPos;
        }

        private void OnDrawGizmosSelected() {
            if (_terrainRenderer == null || _terrainRenderer.sprite == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(_terrainRenderer.bounds.center, _terrainRenderer.bounds.size * GameConfig.MapSizeMultiplier);
        }
    }
}