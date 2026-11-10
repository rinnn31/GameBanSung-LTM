using UnityEngine;

namespace GunGunAZ.UI.Helpers {
    public class ParallaxController : MonoBehaviour {
        [System.Serializable]
        public class Layer {
            public SpriteRenderer sprite;
            public float speed;
        }

        public Layer[] layers;

        private MaterialPropertyBlock block;

        void Awake() {
            block = new MaterialPropertyBlock();

            foreach (Layer layer in layers) {
                layer.sprite.GetPropertyBlock(block);
                block.SetFloat("_ScrollSpeed", layer.speed);
                layer.sprite.SetPropertyBlock(block);
            }
        }
    }
}