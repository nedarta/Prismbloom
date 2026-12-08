using UnityEngine;

namespace Prismbloom
{
    /// <summary>Lazily created shared meshes for the 3D board.</summary>
    public static class VisualAssets3D
    {
        private static Mesh _floor;
        private static Mesh _mirrorBase;
        private static Mesh _mirrorBar;
        private static Mesh _mirrorGem;
        private static Mesh _prismBase;
        private static Mesh _prism;
        private static Mesh _emitterBase;
        private static Mesh _emitterCrystal;
        private static Mesh _budBase;
        private static Mesh _budCrystal;
        private static Mesh _petalRing;
        private static Mesh _filterBase;
        private static Mesh _filterRing;
        private static Mesh _block;
        private static Mesh _quad;
        private static Mesh _cone;

        public static Mesh Floor => _floor ??= MeshFactory.Slab(1f, 1f, 0.08f, 0.03f);
        public static Mesh MirrorBase => _mirrorBase ??= MeshFactory.Slab(0.74f, 0.74f, 0.08f, 0.03f);
        public static Mesh MirrorBar => _mirrorBar ??= MeshFactory.Slab(0.66f, 0.10f, 0.08f, 0.02f);
        public static Mesh MirrorGem => _mirrorGem ??= MeshFactory.Crystal(0.09f, 0.22f, 4, 0.5f);
        public static Mesh PrismBase => _prismBase ??= MeshFactory.Slab(0.62f, 0.62f, 0.06f, 0.02f);
        public static Mesh Prism => _prism ??= MeshFactory.TriangularPrism(0.30f, 0.34f);
        public static Mesh EmitterBase => _emitterBase ??= MeshFactory.Cylinder(0.28f, 0.12f, 12);
        public static Mesh EmitterCrystal => _emitterCrystal ??= MeshFactory.Crystal(0.17f, 0.50f, 6, 0.5f);
        public static Mesh BudBase => _budBase ??= MeshFactory.Cylinder(0.26f, 0.07f, 12);
        public static Mesh BudCrystal => _budCrystal ??= MeshFactory.Crystal(0.19f, 0.48f, 6, 0.38f);
        public static Mesh PetalRing => _petalRing ??= MeshFactory.Torus(0.23f, 0.028f, 20, 6);
        public static Mesh FilterBase => _filterBase ??= MeshFactory.Slab(0.60f, 0.60f, 0.06f, 0.02f);
        public static Mesh FilterRing => _filterRing ??= MeshFactory.Torus(0.19f, 0.05f, 20, 6);
        public static Mesh Block => _block ??= MeshFactory.Slab(0.90f, 0.90f, 0.62f, 0.06f);
        public static Mesh Quad => _quad ??= MeshFactory.Quad();
        public static Mesh Cone => _cone ??= MeshFactory.Cone(0.10f, 0.22f, 8);
    }
}
