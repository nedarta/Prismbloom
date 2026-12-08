using System.Collections.Generic;
using UnityEngine;

namespace Prismbloom
{
    /// <summary>
    /// Loads the generated PNGs from Resources/Art as point-filtered sprites.
    /// Everything is code-created; no Unity sprite assets are needed.
    /// </summary>
    public sealed class ArtLibrary
    {
        public const float PixelsPerUnit = 16f;

        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite> _sliced = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();

        public Material AdditiveMaterial { get; private set; }
        public Material SpriteMaterial { get; private set; }

        private Material _particleMaterial;

        /// <summary>Additive material with the soft dot texture, for ParticleSystems.</summary>
        public Material ParticleMaterial
        {
            get
            {
                if (_particleMaterial == null)
                {
                    _particleMaterial = new Material(AdditiveMaterial) { name = "Prismbloom Particles" };
                    _particleMaterial.SetTexture("_MainTex", Texture("particle_dot"));
                }
                return _particleMaterial;
            }
        }

        public static ArtLibrary Load()
        {
            var lib = new ArtLibrary();
            var shader = Resources.Load<Shader>("Shaders/AdditiveSprite");
            if (shader != null)
            {
                lib.AdditiveMaterial = new Material(shader) { name = "Prismbloom Additive" };
            }
            else
            {
                Debug.LogWarning("Additive shader not found; falling back to sprites default.");
                lib.AdditiveMaterial = new Material(Shader.Find("Sprites/Default"));
            }

            var spriteTemplate = Resources.Load<Material>("Materials/SpriteUnlitTemplate");
            var spriteShader = spriteTemplate != null
                ? spriteTemplate.shader
                : Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
            if (spriteShader != null) lib.SpriteMaterial = new Material(spriteShader) { name = "Prismbloom Sprite" };

            return lib;
        }

        public Texture2D Texture(string name)
        {
            Texture2D tex;
            if (_textures.TryGetValue(name, out tex)) return tex;
            tex = Resources.Load<Texture2D>("Art/" + name);
            if (tex == null)
            {
                Debug.LogError("Missing generated art: " + name);
                tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                tex.SetPixel(0, 0, Color.magenta);
                tex.Apply();
            }
            else
            {
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.anisoLevel = 0;
            }
            _textures[name] = tex;
            return tex;
        }

        public Sprite Get(string name)
        {
            Sprite sprite;
            if (_sprites.TryGetValue(name, out sprite)) return sprite;
            var tex = Texture(name);
            sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            _sprites[name] = sprite;
            return sprite;
        }

        /// <summary>Nine-sliced UI sprite with an 8px border.</summary>
        public Sprite GetSliced(string name)
        {
            Sprite sprite;
            if (_sliced.TryGetValue(name, out sprite)) return sprite;
            var tex = Texture(name);
            // The border must cover the rounded corners of the kit (radius ~26px),
            // otherwise 9-slicing stretches part of the curve into a lozenge.
            sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f),
                PixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(44, 44, 44, 44));
            sprite.name = name + "_9slice";
            _sliced[name] = sprite;
            return sprite;
        }

        public SpriteRenderer NewSprite(Transform parent, string name, string art, int sortingOrder, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Get(art);
            if (SpriteMaterial != null) sr.sharedMaterial = SpriteMaterial;
            sr.sortingOrder = sortingOrder;
            sr.color = color;
            return sr;
        }
    }
}
