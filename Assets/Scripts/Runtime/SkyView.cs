using UnityEngine;

namespace Prismbloom
{
    /// <summary>
    /// Stretches the generated sky sprite to fill the view and keeps it facing the
    /// camera. Works for the 2D camera (identity rotation) and the 3D isometric rig.
    /// </summary>
    public sealed class SkyView : MonoBehaviour
    {
        private Camera _camera;
        private SpriteRenderer _renderer;
        private Vector2 _baseSize;

        public void Init(Camera camera, Sprite sprite, Material material = null)
        {
            _camera = camera;
            _renderer = gameObject.AddComponent<SpriteRenderer>();
            _renderer.sprite = sprite;
            if (material != null) _renderer.sharedMaterial = material;
            _renderer.sortingOrder = -1000;
            _baseSize = sprite.bounds.size;
        }

        private void LateUpdate()
        {
            if (_camera == null || _renderer == null || _baseSize.x <= 0f) return;
            var height = _camera.orthographicSize * 2f;
            var width = height * _camera.aspect;
            transform.SetPositionAndRotation(
                _camera.transform.position + _camera.transform.forward * 30f,
                _camera.transform.rotation);
            transform.localScale = new Vector3(width / _baseSize.x, height / _baseSize.y, 1f);
        }
    }
}
