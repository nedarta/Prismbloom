using System.Collections.Generic;
using Prismbloom.Core;
using UnityEngine;

namespace Prismbloom
{
    /// <summary>
    /// Shared URP materials for the 3D board: a handful of pastel Lit materials,
    /// emissive crystals and additive beam/glow materials. Materials are cached by
    /// key so pieces batch, and disposed with the board.
    /// </summary>
    public sealed class MaterialLibrary3D : System.IDisposable
    {
        private readonly ArtLibrary _art;
        private readonly Shader _lit;
        private readonly Shader _additive;
        private readonly Dictionary<string, Material> _cache = new Dictionary<string, Material>();

        public static readonly Color FloorA = Palette.Hex("#FFF4E6");
        public static readonly Color FloorB = Palette.Hex("#EDE0D2");
        public static readonly Color MirrorBase = Palette.Hex("#9DB4F2");
        public static readonly Color MirrorFace = Palette.Hex("#EAF6FF");
        public static readonly Color PrismGlass = Palette.Hex("#8FD9C4");
        public static readonly Color EmitterBase = Palette.Hex("#F2C9C9");
        public static readonly Color BudBase = Palette.Hex("#E4D5F0");
        public static readonly Color FilterBase = Palette.Hex("#F1E4C8");
        public static readonly Color Stone = Palette.Hex("#CDBFE0");

        public MaterialLibrary3D(ArtLibrary art)
        {
            _art = art;
            // Custom lightweight lit shader: URP's Lit mega-shader produced 589,824
            // variants for Android, which is hours of shader compilation.
            _lit = Resources.Load<Shader>("Shaders/SoftLit");
            if (_lit == null) _lit = Shader.Find("Prismbloom/SoftLit");
            _additive = Resources.Load<Shader>("Shaders/AdditiveSprite");
            if (_lit == null) Debug.LogError("URP Lit shader not found");
            if (_additive == null) Debug.LogError("Additive shader not found");
        }

        public Material Lit(string key, Color color, float smoothness = 0.12f, float metallic = 0f, Color? emission = null)
        {
            Material mat;
            if (_cache.TryGetValue(key, out mat)) return mat;
            mat = new Material(_lit) { name = key };
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            _cache[key] = mat;
            return mat;
        }

        public Material Floor(int parity)
        {
            return parity == 0 ? Lit("FloorA", FloorA, 0.1f) : Lit("FloorB", FloorB, 0.1f);
        }

        public Material Crystal(BeamColor color, bool lit)
        {
            var key = "Crystal." + color + (lit ? ".lit" : ".dim");
            var c = Palette.Beam(color);
            var emission = Palette.Beam(color) * (lit ? 1.6f : 0.35f);
            return Lit(key, Color.Lerp(c, Color.white, 0.25f), 0.55f, 0.05f, emission);
        }

        public Material Emitter(BeamColor color)
        {
            return Lit("Emitter." + color, Color.Lerp(Palette.Beam(color), Color.white, 0.2f), 0.5f, 0f,
                Palette.Beam(color) * 1.4f);
        }

        public Material Filter(BeamColor color)
        {
            return Lit("Filter." + color, Color.Lerp(Palette.Beam(color), Color.white, 0.35f), 0.6f, 0.1f,
                Palette.Beam(color) * 0.9f);
        }

        public Material Prism()
        {
            return Lit("Prism", PrismGlass, 0.65f, 0.15f, PrismGlass * 0.45f);
        }

        public Material MirrorBar()
        {
            return Lit("MirrorBar", MirrorFace, 0.8f, 0.35f);
        }

        public Material BeamMaterial(BeamColor color, bool glow)
        {
            var key = "Beam." + color + (glow ? ".glow" : ".core");
            Material mat;
            if (_cache.TryGetValue(key, out mat)) return mat;

            mat = new Material(_additive) { name = key };
            mat.SetTexture("_MainTex", _art.Texture(glow ? "beam_glow" : "beam_core"));
            var c = Palette.Beam(color);
            mat.SetColor("_Color", new Color(c.r, c.g, c.b, glow ? 0.45f : 0.9f));
            _cache[key] = mat;
            return mat;
        }

        public Material Shadow()
        {
            Material mat;
            if (_cache.TryGetValue("BlobShadow", out mat)) return mat;
            var shader = Resources.Load<Shader>("Shaders/BlobShadow");
            if (shader == null) shader = Shader.Find("Prismbloom/BlobShadow");
            mat = new Material(shader) { name = "BlobShadow" };
            mat.SetTexture("_MainTex", _art.Texture("glow_soft"));
            mat.SetColor("_Color", new Color(0.04f, 0.02f, 0.09f, 0.5f));
            _cache["BlobShadow"] = mat;
            return mat;
        }

        public Material GlowPool(BeamColor color)
        {
            var key = "Glow." + color;
            Material mat;
            if (_cache.TryGetValue(key, out mat)) return mat;
            mat = new Material(_additive) { name = key };
            mat.SetTexture("_MainTex", _art.Texture("glow_soft"));
            var c = Palette.Beam(color);
            mat.SetColor("_Color", new Color(c.r, c.g, c.b, 0.5f));
            _cache[key] = mat;
            return mat;
        }

        public void Dispose()
        {
            foreach (var mat in _cache.Values)
            {
                if (mat == null) continue;
                if (Application.isPlaying) Object.Destroy(mat);
                else Object.DestroyImmediate(mat);
            }
            _cache.Clear();
        }
    }
}
