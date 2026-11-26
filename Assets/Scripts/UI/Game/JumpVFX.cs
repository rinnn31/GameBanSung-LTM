using System.Collections;
using UnityEngine;

namespace GunGunAZ.UI.Game {
    public class JumpVFX : MonoBehaviour {
        public Color color = Color.white;
        public int sortingOrder = 10;

        public void Play(Vector3 footPos) {
            StartCoroutine(SpawnRing(footPos));
            for (int i = 0; i < 6; i++)
                StartCoroutine(SpawnPuff(footPos));
        }

        private IEnumerator SpawnRing(Vector3 pos) {
            var go = new GameObject("Ring");
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = 24;
            lr.widthMultiplier = 0.02f;
            lr.material = new Material(Shader.Find("Sprites/Default"));
            lr.sortingOrder = sortingOrder;
            go.transform.position = pos;

            for (float t = 0; t < 0.22f; t += Time.deltaTime) {
                float p = t / 0.22f;
                float rx = Mathf.Lerp(0.15f, 0.85f, 1f - (1f - p) * (1f - p));
                float ry = Mathf.Lerp(0.05f, 0.16f, p);
                for (int i = 0; i < 24; i++) {
                    float a = i * Mathf.PI * 2f / 24f;
                    lr.SetPosition(i, new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry, 0));
                }
                Color c = color; c.a = 1f - p;
                lr.startColor = lr.endColor = c;
                yield return null;
            }
            Destroy(go);
        }

        private IEnumerator SpawnPuff(Vector3 pos) {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            var mat = new Material(Shader.Find("Sprites/Default"));
            go.GetComponent<Renderer>().material = mat;
            go.GetComponent<Renderer>().sortingOrder = sortingOrder;
            go.transform.position = pos + new Vector3(Random.Range(-0.15f, 0.15f), 0, 0);

            Vector3 vel = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(0.2f, 1.2f), 0);
            float size = Random.Range(0.15f, 0.3f);

            for (float t = 0; t < 0.25f; t += Time.deltaTime) {
                float p = t / 0.25f;
                go.transform.position += vel * Time.deltaTime;
                go.transform.localScale = Vector3.one * (size * (1f - p));
                Color c = color; c.a = 1f - p;
                mat.color = c;
                yield return null;
            }
            Destroy(go);
        }
    }
}