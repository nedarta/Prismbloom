using UnityEngine;

namespace Prismbloom
{
    /// <summary>Stretches the posterized sky sprite to fill the orthographic camera.</summary>
    public sealed class SkyView : MonoBehaviour
    {
        private Camera _camera;
        private SpriteRenderer _renderer;
        private Vector2 _baseSize;

        public void Init(Camera camera, Sprite sprite)
        {
            _camera = camera;
            _renderer = gameObject.AddComponent<SpriteRenderer>();
            _renderer.sprite = sprite;
            _renderer.sortingOrder = -1000;
            _baseSize = sprite.bounds.size;
        }

        private void LateUpdate()
        {
            if (_camera == null || _renderer == null || _baseSize.x <= 0f) return;
            var height = _camera.orthographicSize * 2f;
            var width = height * _camera.aspect;
            transform.position = new Vector3(_camera.transform.position.x, _camera.transform.position.y, 0f);
            transform.localScale = new Vector3(width / _baseSize.x, height / _baseSize.y, 1f);
        }
    }
}
