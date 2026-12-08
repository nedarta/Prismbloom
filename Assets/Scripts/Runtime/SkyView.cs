using UnityEngine;

namespace Prismbloom
{
    /// <summary>
    /// Full-screen gradient sky drawn in clip space, so it always covers the viewport
    /// regardless of camera orientation or aspect ratio. Replaces the stretched sprite.
    /// </summary>
    public sealed class SkyView : MonoBehaviour
    {
        public void Init(Material material)
        {
            var go = gameObject;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = SkyQuad();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static Mesh SkyQuad()
        {
            var mesh = new Mesh { name = "Sky Quad" };
            mesh.vertices = new[]
            {
                new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f),
                new Vector3(1f, 1f, 0f), new Vector3(-1f, 1f, 0f)
            };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
