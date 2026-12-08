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

        // True rectangle, not a chamfered slab: adjacent tops leave no dark gaps.
        public static Mesh Floor => _floor ??= MeshFactory.Box(1f, 1f, 0.10f);
        public static Mesh MirrorBase => _mirrorBase ??= MeshFactory.Slab(0.88f, 0.88f, 0.10f, 0.02f);
        public static Mesh MirrorBar => _mirrorBar ??= MeshFactory.Slab(0.80f, 0.13f, 0.10f, 0.02f);
        public static Mesh MirrorGem => _mirrorGem ??= MeshFactory.Crystal(0.11f, 0.26f, 4, 0.5f);
        public static Mesh PrismBase => _prismBase ??= MeshFactory.Slab(0.76f, 0.76f, 0.08f, 0.02f);
        public static Mesh Prism => _prism ??= MeshFactory.TriangularPrism(0.38f, 0.44f);
        public static Mesh EmitterBase => _emitterBase ??= MeshFactory.Cylinder(0.34f, 0.14f, 12);
        public static Mesh EmitterCrystal => _emitterCrystal ??= MeshFactory.Crystal(0.21f, 0.60f, 6, 0.5f);
        public static Mesh BudBase => _budBase ??= MeshFactory.Cylinder(0.32f, 0.08f, 12);
        public static Mesh BudCrystal => _budCrystal ??= MeshFactory.Crystal(0.24f, 0.60f, 6, 0.38f);
        public static Mesh PetalRing => _petalRing ??= MeshFactory.Torus(0.29f, 0.035f, 20, 6);
        public static Mesh FilterBase => _filterBase ??= MeshFactory.Slab(0.74f, 0.74f, 0.08f, 0.02f);
        public static Mesh FilterRing => _filterRing ??= MeshFactory.Torus(0.24f, 0.06f, 20, 6);
        public static Mesh Block => _block ??= MeshFactory.Slab(0.96f, 0.96f, 0.70f, 0.05f);
        public static Mesh Quad => _quad ??= MeshFactory.Quad();
        public static Mesh Cone => _cone ??= MeshFactory.Cone(0.13f, 0.26f, 8);
    }
}
