using UnityEngine;

namespace Prismbloom
{
    /// <summary>
    /// Keeps one art pixel mapped to an integer number of screen pixels.
    /// The board chooses the integer scale that fits the level, the camera follows.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PixelPerfectCamera2D : MonoBehaviour
    {
        public int PixelsPerUnit = 16;
        public int ArtScale = 1;

        private Camera _camera;
        private int _appliedScreenHeight;
        private int _appliedScale;

        public float TargetOrthographicSize
        {
            get { return Screen.height / (2f * PixelsPerUnit * Mathf.Max(1, ArtScale)); }
        }

        public void SetArtScale(int scale)
        {
            ArtScale = Mathf.Clamp(scale, 1, 16);
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            Apply();
        }

        private void LateUpdate()
        {
            if (Screen.height != _appliedScreenHeight || ArtScale != _appliedScale) Apply();
        }

        private void Apply()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = TargetOrthographicSize;
            _appliedScreenHeight = Screen.height;
            _appliedScale = ArtScale;
        }
    }
}
