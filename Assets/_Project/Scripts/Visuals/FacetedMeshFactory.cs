using System.Collections.Generic;
using UnityEngine;

namespace Outstander.Visuals
{
    /// <summary>
    /// Pure static procedural flat-shaded (unshared-vertex faceted) mesh generator
    /// for Outstander's Vibrant Faceted Low-Poly Mediterranean Art Bible.
    /// Every mesh carries a unique meaningful name so scene asset persistence saves cleanly.
    /// </summary>
    public static class FacetedMeshFactory
    {
        private static readonly Dictionary<string, Mesh> MeshCache = new Dictionary<string, Mesh>();

        public static void ClearCache()
        {
            MeshCache.Clear();
        }

        /// <summary>
        /// Creates a flat-shaded tapered prism centered at Y=0 spanning [-height/2, +height/2].
        /// </summary>
        public static Mesh CreateTaperedPrism(
            string name,
            int sides,
            float bottomRadiusX,
            float bottomRadiusZ,
            float topRadiusX,
            float topRadiusZ,
            float height)
        {
            sides = Mathf.Max(3, sides);
            string cacheKey = $"Prism_{name}_{sides}_{bottomRadiusX:F3}_{bottomRadiusZ:F3}_{topRadiusX:F3}_{topRadiusZ:F3}_{height:F3}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>(sides * 12);
            var tris = new List<int>(sides * 12);

            float halfH = height * 0.5f;
            Vector3 topCenter = new Vector3(0f, halfH, 0f);
            Vector3 botCenter = new Vector3(0f, -halfH, 0f);

            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;

                float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                Vector3 b0 = new Vector3(c0 * bottomRadiusX, -halfH, s0 * bottomRadiusZ);
                Vector3 b1 = new Vector3(c1 * bottomRadiusX, -halfH, s1 * bottomRadiusZ);
                Vector3 t0 = new Vector3(c0 * topRadiusX, halfH, s0 * topRadiusZ);
                Vector3 t1 = new Vector3(c1 * topRadiusX, halfH, s1 * topRadiusZ);

                // Side quad split into 2 outward-facing flat triangles
                AddFlatQuad(verts, tris, b0, t0, t1, b1);

                // Top cap triangle (outward +Y)
                AddFlatTri(verts, tris, topCenter, t1, t0);

                // Bottom cap triangle (outward -Y)
                AddFlatTri(verts, tris, botCenter, b0, b1);
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates a classic French hexagonal tapered coffin with raised beveled lid.
        /// Oriented lengthwise along the X axis (~2.18m long, ~0.78m shoulder width, ~0.54m tall), bottom at Y=0.
        /// </summary>
        public static Mesh CreateBeveledCoffinMesh(string name)
        {
            string cacheKey = $"Coffin_{name}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            // 6-point French coffin perimeter (clockwise when viewed from +Y)
            Vector2[] baseRing =
            {
                new Vector2(-1.08f, -0.22f), // Head left
                new Vector2(-1.08f,  0.22f), // Head right
                new Vector2(-0.36f,  0.41f), // Shoulder right (widest)
                new Vector2( 1.08f,  0.20f), // Foot right
                new Vector2( 1.08f, -0.20f), // Foot left
                new Vector2(-0.36f, -0.41f), // Shoulder left (widest)
            };

            Vector3[] bot = new Vector3[6];
            Vector3[] mid = new Vector3[6];
            Vector3[] lidEdge = new Vector3[6];
            Vector3[] lidTop = new Vector3[6];

            for (int i = 0; i < 6; i++)
            {
                bot[i] = new Vector3(baseRing[i].x * 0.92f, 0.0f, baseRing[i].y * 0.88f);
                mid[i] = new Vector3(baseRing[i].x * 1.00f, 0.38f, baseRing[i].y * 1.00f);
                lidEdge[i] = new Vector3(baseRing[i].x * 1.03f, 0.43f, baseRing[i].y * 1.04f);
                lidTop[i] = new Vector3(baseRing[i].x * 0.78f, 0.54f, baseRing[i].y * 0.66f);
            }

            Vector3 botCenter = new Vector3(0f, 0.0f, 0f);
            Vector3 topCenter = new Vector3(0f, 0.55f, 0f);

            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                // Bottom face
                AddFlatTri(verts, tris, botCenter, bot[next], bot[i]);
                // Lower flared body sides
                AddFlatQuad(verts, tris, bot[i], bot[next], mid[next], mid[i]);
                // Lid lip overhang
                AddFlatQuad(verts, tris, mid[i], mid[next], lidEdge[next], lidEdge[i]);
                // Beveled lid slopes
                AddFlatQuad(verts, tris, lidEdge[i], lidEdge[next], lidTop[next], lidTop[i]);
                // Top flat lid crown
                AddFlatTri(verts, tris, topCenter, lidTop[i], lidTop[next]);
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates a sculpted faceted Mediterranean ocean wave grid centered at XZ=(0,0).
        /// </summary>
        public static Mesh CreateFacetedOceanGrid(string name, int segX, int segZ, float width, float depth, float waveHeight)
        {
            segX = Mathf.Max(2, segX);
            segZ = Mathf.Max(2, segZ);
            string cacheKey = $"Ocean_{name}_{segX}_{segZ}_{width:F1}_{depth:F1}_{waveHeight:F2}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var grid = new Vector3[segX + 1, segZ + 1];
            for (int ix = 0; ix <= segX; ix++)
            {
                float u = ix / (float)segX;
                float x = (u - 0.5f) * width;
                for (int iz = 0; iz <= segZ; iz++)
                {
                    float v = iz / (float)segZ;
                    float z = (v - 0.5f) * depth;

                    float swell1 = Mathf.Sin(x * 0.58f + z * 0.24f) * waveHeight;
                    float swell2 = Mathf.Cos(z * 0.42f - x * 0.31f) * (waveHeight * 0.55f);
                    float chop = Mathf.Sin((x + z) * 1.15f) * (waveHeight * 0.25f);
                    grid[ix, iz] = new Vector3(x, swell1 + swell2 + chop, z);
                }
            }

            var verts = new List<Vector3>(segX * segZ * 6);
            var tris = new List<int>(segX * segZ * 6);
            for (int ix = 0; ix < segX; ix++)
            {
                for (int iz = 0; iz < segZ; iz++)
                {
                    Vector3 p00 = grid[ix, iz];
                    Vector3 p10 = grid[ix + 1, iz];
                    Vector3 p01 = grid[ix, iz + 1];
                    Vector3 p11 = grid[ix + 1, iz + 1];

                    if (((ix + iz) & 1) == 0)
                    {
                        AddFlatTri(verts, tris, p00, p01, p11);
                        AddFlatTri(verts, tris, p00, p11, p10);
                    }
                    else
                    {
                        AddFlatTri(verts, tris, p00, p01, p10);
                        AddFlatTri(verts, tris, p10, p01, p11);
                    }
                }
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates an undulating faceted golden sand dune terrain centered at XZ=(0,0).
        /// Keeps the central walking path gentle so the player traverses smoothly while outer dunes sculpt dramatically.
        /// </summary>
        public static Mesh CreateFacetedTerrainDune(string name, int segX, int segZ, float width, float depth, float amp)
        {
            segX = Mathf.Max(2, segX);
            segZ = Mathf.Max(2, segZ);
            string cacheKey = $"Dune_{name}_{segX}_{segZ}_{width:F1}_{depth:F1}_{amp:F2}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var grid = new Vector3[segX + 1, segZ + 1];
            for (int ix = 0; ix <= segX; ix++)
            {
                float u = ix / (float)segX;
                float x = (u - 0.5f) * width;
                for (int iz = 0; iz <= segZ; iz++)
                {
                    float v = iz / (float)segZ;
                    float z = (v - 0.5f) * depth;

                    // Keep central walk lane (around x=0) flat enough for crisp grounding
                    float pathDist = Mathf.Abs(x) / (width * 0.25f);
                    float edgeBoost = Mathf.SmoothStep(0.18f, 1.35f, pathDist);
                    float wave = Mathf.Sin(x * 0.22f + z * 0.16f) * 0.6f + Mathf.Cos(z * 0.27f - x * 0.14f) * 0.4f;
                    float rightSlope = x > 3.5f ? (x - 3.5f) * 0.08f : 0f;
                    float leftDip = x < -4.5f ? (x + 4.5f) * 0.04f : 0f;
                    float y = wave * amp * edgeBoost + rightSlope + leftDip;
                    grid[ix, iz] = new Vector3(x, y, z);
                }
            }

            var verts = new List<Vector3>(segX * segZ * 6);
            var tris = new List<int>(segX * segZ * 6);
            for (int ix = 0; ix < segX; ix++)
            {
                for (int iz = 0; iz < segZ; iz++)
                {
                    Vector3 p00 = grid[ix, iz];
                    Vector3 p10 = grid[ix + 1, iz];
                    Vector3 p01 = grid[ix, iz + 1];
                    Vector3 p11 = grid[ix + 1, iz + 1];

                    if (((ix + iz) & 1) == 0)
                    {
                        AddFlatTri(verts, tris, p00, p01, p11);
                        AddFlatTri(verts, tris, p00, p11, p10);
                    }
                    else
                    {
                        AddFlatTri(verts, tris, p00, p01, p10);
                        AddFlatTri(verts, tris, p10, p01, p11);
                    }
                }
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates a Mediterranean semicircular arched doorway / window frame resting on Y=0,
        /// centered on X=0 and spanning [-depth/2, +depth/2] on Z.
        /// </summary>
        public static Mesh CreateArchFrameMesh(string name, float width, float height, float depth, float thickness)
        {
            string cacheKey = $"Arch_{name}_{width:F2}_{height:F2}_{depth:F2}_{thickness:F2}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            float innerHalfW = Mathf.Max(0.15f, width * 0.5f - thickness);
            float outerHalfW = width * 0.5f;
            float archSpringY = Mathf.Max(thickness, height - outerHalfW);
            float halfD = depth * 0.5f;

            // Left jamb pillar
            AppendBox(verts, tris,
                new Vector3(-(innerHalfW + thickness * 0.5f), archSpringY * 0.5f, 0f),
                new Vector3(thickness, archSpringY, depth));

            // Right jamb pillar
            AppendBox(verts, tris,
                new Vector3(innerHalfW + thickness * 0.5f, archSpringY * 0.5f, 0f),
                new Vector3(thickness, archSpringY, depth));

            // Faceted semicircular arch voussoirs (8 crisp segments)
            const int segs = 8;
            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.PI * (i / (float)segs);
                float a1 = Mathf.PI * ((i + 1) / (float)segs);

                Vector2 in0 = new Vector2(-Mathf.Cos(a0) * innerHalfW, archSpringY + Mathf.Sin(a0) * innerHalfW);
                Vector2 in1 = new Vector2(-Mathf.Cos(a1) * innerHalfW, archSpringY + Mathf.Sin(a1) * innerHalfW);
                Vector2 out0 = new Vector2(-Mathf.Cos(a0) * outerHalfW, archSpringY + Mathf.Sin(a0) * outerHalfW);
                Vector2 out1 = new Vector2(-Mathf.Cos(a1) * outerHalfW, archSpringY + Mathf.Sin(a1) * outerHalfW);

                Vector3 fi0 = new Vector3(in0.x, in0.y, -halfD);
                Vector3 fi1 = new Vector3(in1.x, in1.y, -halfD);
                Vector3 fo0 = new Vector3(out0.x, out0.y, -halfD);
                Vector3 fo1 = new Vector3(out1.x, out1.y, -halfD);

                Vector3 bi0 = new Vector3(in0.x, in0.y, halfD);
                Vector3 bi1 = new Vector3(in1.x, in1.y, halfD);
                Vector3 bo0 = new Vector3(out0.x, out0.y, halfD);
                Vector3 bo1 = new Vector3(out1.x, out1.y, halfD);

                // Front face (-Z)
                AddFlatQuad(verts, tris, fi0, fo0, fo1, fi1);
                // Back face (+Z)
                AddFlatQuad(verts, tris, bi1, bo1, bo0, bi0);
                // Outer arch rim
                AddFlatQuad(verts, tris, fo0, bo0, bo1, fo1);
                // Inner arch soffit
                AddFlatQuad(verts, tris, bi0, fi0, fi1, bi1);
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates a solid semicircular arched wall backing panel matching CreateArchFrameMesh's inner opening
        /// (rests on Y=0, width along X, total height along Y, zero protruding top corners!).
        /// </summary>
        public static Mesh CreateArchPanelMesh(string name, float width, float height, float depth)
        {
            string cacheKey = $"ArchPanel_{name}_{width:F2}_{height:F2}_{depth:F2}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            float halfW = width * 0.5f;
            float archSpringY = Mathf.Max(0.05f, height - halfW);
            float halfD = depth * 0.5f;

            // Rectangular lower portion [0, archSpringY]
            AppendBox(verts, tris, new Vector3(0f, archSpringY * 0.5f, 0f), new Vector3(width, archSpringY, depth));

            // Semicircular upper dome fan [archSpringY, height] matching CreateArchFrameMesh's 8 segments
            const int segs = 8;
            Vector3 frontCenter = new Vector3(0f, archSpringY, -halfD);
            Vector3 backCenter = new Vector3(0f, archSpringY, halfD);

            for (int i = 0; i < segs; i++)
            {
                float a0 = Mathf.PI * (i / (float)segs);
                float a1 = Mathf.PI * ((i + 1) / (float)segs);

                Vector3 f0 = new Vector3(-Mathf.Cos(a0) * halfW, archSpringY + Mathf.Sin(a0) * halfW, -halfD);
                Vector3 f1 = new Vector3(-Mathf.Cos(a1) * halfW, archSpringY + Mathf.Sin(a1) * halfW, -halfD);
                Vector3 b0 = new Vector3(f0.x, f0.y, halfD);
                Vector3 b1 = new Vector3(f1.x, f1.y, halfD);

                // Front face (-Z)
                AddFlatTri(verts, tris, frontCenter, f0, f1);
                // Back face (+Z)
                AddFlatTri(verts, tris, backCenter, b1, b0);
                // Outer arched rim
                AddFlatQuad(verts, tris, f0, b0, b1, f1);
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }
        public static Mesh CreateRevolverMesh(string name = "FacetedRevolver")
        {
            string cacheKey = $"Revolver_{name}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Barrel (+Z)
            AppendBox(verts, tris, new Vector3(0f, 0.042f, 0.13f), new Vector3(0.022f, 0.024f, 0.14f));
            // Front sight blade
            AppendBox(verts, tris, new Vector3(0f, 0.060f, 0.19f), new Vector3(0.008f, 0.015f, 0.016f));
            // Under-barrel ejector rod
            AppendBox(verts, tris, new Vector3(0f, 0.024f, 0.115f), new Vector3(0.012f, 0.012f, 0.095f));
            // Upper receiver frame
            AppendBox(verts, tris, new Vector3(0f, 0.036f, 0.022f), new Vector3(0.028f, 0.046f, 0.092f));
            // Fluted 6-sided cylinder
            AppendPrismAlongZ(verts, tris, new Vector3(0f, 0.032f, 0.032f), 6, 0.024f, 0.048f);
            // Hammer spur
            AppendRotatedBox(verts, tris, new Vector3(0f, 0.056f, -0.026f), new Vector3(0.014f, 0.022f, 0.022f), Quaternion.Euler(-32f, 0f, 0f));
            // Trigger guard
            AppendBox(verts, tris, new Vector3(0f, -0.006f, 0.018f), new Vector3(0.014f, 0.008f, 0.046f));
            AppendBox(verts, tris, new Vector3(0f, 0.006f, 0.039f), new Vector3(0.014f, 0.026f, 0.008f));
            // Angled grip frame
            AppendRotatedBox(verts, tris, new Vector3(0f, -0.040f, -0.036f), new Vector3(0.030f, 0.098f, 0.042f), Quaternion.Euler(22f, 0f, 0f));

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates an arched multi-segment faceted palm frond blade extending along +Z and drooping smoothly.
        /// </summary>
        public static Mesh CreatePalmFrondMesh(string name, float length = 2.3f, float width = 0.56f, float droop = 0.72f)
        {
            string cacheKey = $"PalmFrond_{name}_{length:F2}_{width:F2}_{droop:F2}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            const int segs = 5;
            Vector3 prevSpine = Vector3.zero;
            Vector3 prevLeft = new Vector3(-width * 0.14f, -0.02f, 0f);
            Vector3 prevRight = new Vector3(width * 0.14f, -0.02f, 0f);

            for (int i = 1; i <= segs; i++)
            {
                float t = i / (float)segs;
                float z = t * length;
                float y = Mathf.Sin(t * Mathf.PI * 0.72f) * (droop * 0.35f) - (t * t) * droop;
                float w = Mathf.Sin(Mathf.Pow(t, 0.7f) * Mathf.PI) * (width * 0.5f);
                if (i == segs) w = 0.02f;

                Vector3 spine = new Vector3(0f, y, z);
                Vector3 left = new Vector3(-w, y - w * 0.28f, z);
                Vector3 right = new Vector3(w, y - w * 0.28f, z);

                // Top surfaces (left & right wing facets)
                AddFlatQuad(verts, tris, prevLeft, left, spine, prevSpine);
                AddFlatQuad(verts, tris, prevSpine, spine, right, prevRight);
                // Underside surfaces so looking up from street/balcony never culls the frond!
                AddFlatQuad(verts, tris, prevSpine, spine, left, prevLeft);
                AddFlatQuad(verts, tris, prevRight, right, spine, prevSpine);

                prevSpine = spine;
                prevLeft = left;
                prevRight = right;
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates a chiseled art-school mannequin head (distinct brow plane, cheekbones, tapered jaw, cranium dome).
        /// Unit-normalized around height ~1.0 centered at origin.
        /// </summary>
        public static Mesh CreateChiseledHeadMesh(string name = "ChiseledFacelessHead")
        {
            string cacheKey = $"Head_{name}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Loft 5 sculpted horizontal octagonal cross-sections from chin (-0.50) to crown (+0.50)
            float[] ys = { -0.50f, -0.26f, 0.04f, 0.30f, 0.50f };
            float[] rx = { 0.18f, 0.34f, 0.44f, 0.42f, 0.16f };
            float[] rzFront = { 0.22f, 0.38f, 0.48f, 0.44f, 0.18f };
            float[] rzBack = { 0.16f, 0.32f, 0.44f, 0.46f, 0.18f };

            const int sides = 8;
            var rings = new Vector3[ys.Length, sides];
            for (int r = 0; r < ys.Length; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    float a = (s / (float)sides) * Mathf.PI * 2f;
                    float cosA = Mathf.Cos(a);
                    float sinA = Mathf.Sin(a);
                    float rz = sinA >= 0f ? rzFront[r] : rzBack[r];
                    // Slight nose-plane forward ridge on front face (+Z)
                    float ridge = (r == 2 && sinA > 0.7f) ? 0.04f : 0f;
                    rings[r, s] = new Vector3(cosA * rx[r], ys[r], sinA * rz + ridge);
                }
            }

            for (int r = 0; r < ys.Length - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    AddFlatQuad(verts, tris, rings[r, s], rings[r + 1, s], rings[r + 1, next], rings[r, next]);
                }
            }

            Vector3 chinPt = new Vector3(0f, -0.52f, 0.04f);
            Vector3 crownPt = new Vector3(0f, 0.53f, -0.02f);
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                AddFlatTri(verts, tris, chinPt, rings[0, s], rings[0, next]);
                AddFlatTri(verts, tris, crownPt, rings[ys.Length - 1, next], rings[ys.Length - 1, s]);
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates a deterministic angular faceted coastal rock/cliff formation.
        /// </summary>
        public static Mesh CreateFacetedRockMesh(string name, int seed, float radiusX, float radiusY, float radiusZ)
        {
            string cacheKey = $"Rock_{name}_{seed}_{radiusX:F2}_{radiusY:F2}_{radiusZ:F2}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            float phi = (1f + Mathf.Sqrt(5f)) * 0.5f;
            Vector3[] raw =
            {
                new Vector3(-1, phi, 0), new Vector3(1, phi, 0), new Vector3(-1, -phi, 0), new Vector3(1, -phi, 0),
                new Vector3(0, -1, phi), new Vector3(0, 1, phi), new Vector3(0, -1, -phi), new Vector3(0, 1, -phi),
                new Vector3(phi, 0, -1), new Vector3(phi, 0, 1), new Vector3(-phi, 0, -1), new Vector3(-phi, 0, 1)
            };

            for (int i = 0; i < raw.Length; i++)
            {
                Vector3 n = raw[i].normalized;
                float jitter = 0.78f + 0.42f * Mathf.Abs(Mathf.Sin((i + 1) * 12.9898f + seed * 78.233f));
                // Flatten bottom slightly so cliffs sit solidly in sand
                float yScale = n.y < 0f ? radiusY * 0.65f : radiusY;
                raw[i] = new Vector3(n.x * radiusX * jitter, n.y * yScale * jitter, n.z * radiusZ * jitter);
            }

            int[] faces =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11,
                1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9,
                4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };

            var verts = new List<Vector3>(faces.Length);
            var tris = new List<int>(faces.Length);
            for (int i = 0; i < faces.Length; i += 3)
            {
                AddFlatTri(verts, tris, raw[faces[i]], raw[faces[i + 1]], raw[faces[i + 2]]);
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates a solid grounded wooden chair whose seat top sits cleanly at Y=0.45m (matching seated actor pelvisY=0.48m).
        /// Facing +Z.
        /// </summary>
        public static Mesh CreateWoodenChairMesh(string name = "WoodenChair")
        {
            string cacheKey = $"Chair_{name}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            // Seat plank (top at y = 0.45f)
            AppendBox(verts, tris, new Vector3(0f, 0.425f, 0.02f), new Vector3(0.46f, 0.05f, 0.44f));

            // 4 legs down to y = 0.0
            AppendBox(verts, tris, new Vector3(-0.19f, 0.21f, 0.19f), new Vector3(0.05f, 0.42f, 0.05f));
            AppendBox(verts, tris, new Vector3( 0.19f, 0.21f, 0.19f), new Vector3(0.05f, 0.42f, 0.05f));
            AppendBox(verts, tris, new Vector3(-0.19f, 0.47f, -0.18f), new Vector3(0.05f, 0.94f, 0.05f));
            AppendBox(verts, tris, new Vector3( 0.19f, 0.47f, -0.18f), new Vector3(0.05f, 0.94f, 0.05f));

            // Backrest horizontal slats
            AppendBox(verts, tris, new Vector3(0f, 0.87f, -0.18f), new Vector3(0.42f, 0.09f, 0.04f));
            AppendBox(verts, tris, new Vector3(0f, 0.68f, -0.18f), new Vector3(0.40f, 0.07f, 0.035f));

            // Side stretchers
            AppendBox(verts, tris, new Vector3(-0.19f, 0.16f, 0.005f), new Vector3(0.035f, 0.035f, 0.36f));
            AppendBox(verts, tris, new Vector3( 0.19f, 0.16f, 0.005f), new Vector3(0.035f, 0.035f, 0.36f));

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates a grounded courtroom gallery pew/bench along X (length) with seat top at Y=0.45m, facing +Z.
        /// </summary>
        public static Mesh CreateBenchMesh(string name, float length)
        {
            string cacheKey = $"Bench_{name}_{length:F2}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            float halfL = length * 0.5f;
            // Seat slab (top at y = 0.45)
            AppendBox(verts, tris, new Vector3(0f, 0.42f, 0.02f), new Vector3(length, 0.06f, 0.48f));
            // Angled backrest
            AppendRotatedBox(verts, tris, new Vector3(0f, 0.74f, -0.22f), new Vector3(length, 0.48f, 0.06f), Quaternion.Euler(-8f, 0f, 0f));
            // Top rail molding
            AppendBox(verts, tris, new Vector3(0f, 0.99f, -0.25f), new Vector3(length + 0.06f, 0.07f, 0.09f));

            // End side panels + center support
            AppendBox(verts, tris, new Vector3(-halfL + 0.05f, 0.36f, -0.02f), new Vector3(0.08f, 0.72f, 0.54f));
            AppendBox(verts, tris, new Vector3( halfL - 0.05f, 0.36f, -0.02f), new Vector3(0.08f, 0.72f, 0.54f));
            if (length > 2.2f)
            {
                AppendBox(verts, tris, new Vector3(0f, 0.21f, 0.02f), new Vector3(0.08f, 0.42f, 0.44f));
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates a louvered Mediterranean wooden shutter with real angled horizontal slats.
        /// Centered at origin, width along X, height along Y, depth along Z.
        /// </summary>
        public static Mesh CreateLouveredShutterMesh(string name, float width, float height, int slatCount = 10)
        {
            slatCount = Mathf.Max(4, slatCount);
            string cacheKey = $"Shutter_{name}_{width:F2}_{height:F2}_{slatCount}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            float frameT = 0.08f;
            float depth = 0.07f;
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;

            // Outer rails & stiles
            AppendBox(verts, tris, new Vector3(-halfW + frameT * 0.5f, 0f, 0f), new Vector3(frameT, height, depth));
            AppendBox(verts, tris, new Vector3( halfW - frameT * 0.5f, 0f, 0f), new Vector3(frameT, height, depth));
            AppendBox(verts, tris, new Vector3(0f,  halfH - frameT * 0.5f, 0f), new Vector3(width, frameT, depth));
            AppendBox(verts, tris, new Vector3(0f, -halfH + frameT * 0.5f, 0f), new Vector3(width, frameT, depth));
            AppendBox(verts, tris, new Vector3(0f, 0f, 0f), new Vector3(width - frameT, frameT * 0.75f, depth));

            // Angled slats
            float innerW = Mathf.Max(0.1f, width - frameT * 2f);
            float innerH = Mathf.Max(0.2f, height - frameT * 2.2f);
            float stepY = innerH / slatCount;
            Quaternion slatRot = Quaternion.Euler(34f, 0f, 0f);

            for (int i = 0; i < slatCount; i++)
            {
                float y = -innerH * 0.5f + (i + 0.5f) * stepY;
                if (Mathf.Abs(y) < frameT * 0.5f) continue;
                AppendRotatedBox(verts, tris, new Vector3(0f, y, 0f), new Vector3(innerW, stepY * 0.58f, depth * 0.92f), slatRot);
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates a 3D faceted 6-point octahedral star crystal (for starry sky & blade glint starburst).
        /// </summary>
        public static Mesh CreateFacetedStarMesh(string name, float outerRadius = 0.25f, float innerRadius = 0.06f)
        {
            string cacheKey = $"Star_{name}_{outerRadius:F3}_{innerRadius:F3}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>();
            var tris = new List<int>();

            Vector3[] tips =
            {
                new Vector3( outerRadius, 0f, 0f),
                new Vector3(-outerRadius, 0f, 0f),
                new Vector3(0f,  outerRadius, 0f),
                new Vector3(0f, -outerRadius, 0f),
                new Vector3(0f, 0f,  outerRadius),
                new Vector3(0f, 0f, -outerRadius)
            };

            // Build 6 sharp pyramids around a tiny core cube
            for (int t = 0; t < tips.Length; t++)
            {
                Vector3 dir = tips[t].normalized;
                Vector3 up = Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up;
                Vector3 right = Vector3.Cross(up, dir).normalized * innerRadius;
                Vector3 fwd = Vector3.Cross(dir, right).normalized * innerRadius;

                Vector3 c0 = right + fwd;
                Vector3 c1 = -right + fwd;
                Vector3 c2 = -right - fwd;
                Vector3 c3 = right - fwd;

                AddFlatTri(verts, tris, tips[t], c0, c1);
                AddFlatTri(verts, tris, tips[t], c1, c2);
                AddFlatTri(verts, tris, tips[t], c2, c3);
                AddFlatTri(verts, tris, tips[t], c3, c0);
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        /// <summary>
        /// Creates a sharp P5-style faceted diamond bipyramid marker centered at origin.
        /// </summary>
        public static Mesh CreateFacetedDiamondMesh(string name = "P5DiamondMarker", float radius = 0.14f, float height = 0.36f)
        {
            string cacheKey = $"Diamond_{name}_{radius:F3}_{height:F3}";
            if (TryGetCached(cacheKey, out Mesh cached)) return cached;

            var verts = new List<Vector3>(24);
            var tris = new List<int>(24);

            float halfH = height * 0.5f;
            Vector3 top = new Vector3(0f, halfH, 0f);
            Vector3 bot = new Vector3(0f, -halfH, 0f);
            Vector3[] eq =
            {
                new Vector3( radius, 0f, 0f),
                new Vector3( 0f, 0f, radius),
                new Vector3(-radius, 0f, 0f),
                new Vector3( 0f, 0f, -radius)
            };

            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                AddFlatTri(verts, tris, top, eq[next], eq[i]);
                AddFlatTri(verts, tris, bot, eq[i], eq[next]);
            }

            return BuildAndCache(cacheKey, name, verts, tris);
        }

        private static bool TryGetCached(string key, out Mesh mesh)
        {
            if (MeshCache.TryGetValue(key, out mesh) && mesh != null)
            {
                return true;
            }
            mesh = null;
            return false;
        }

        private static Mesh BuildAndCache(string cacheKey, string meshName, List<Vector3> verts, List<int> tris)
        {
            var mesh = new Mesh { name = string.IsNullOrEmpty(meshName) ? cacheKey : meshName };
            if (verts.Count > 65000)
            {
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            MeshCache[cacheKey] = mesh;
            return mesh;
        }

        private static void AddFlatTri(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c)
        {
            int idx = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
        }

        private static void AddFlatQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            AddFlatTri(verts, tris, a, b, c);
            AddFlatTri(verts, tris, a, c, d);
        }

        private static void AppendBox(List<Vector3> verts, List<int> tris, Vector3 center, Vector3 size)
        {
            AppendRotatedBox(verts, tris, center, size, Quaternion.identity);
        }

        private static void AppendRotatedBox(List<Vector3> verts, List<int> tris, Vector3 center, Vector3 size, Quaternion rot)
        {
            Vector3 h = size * 0.5f;
            Vector3[] c =
            {
                center + rot * new Vector3(-h.x, -h.y, -h.z), // 0
                center + rot * new Vector3( h.x, -h.y, -h.z), // 1
                center + rot * new Vector3( h.x,  h.y, -h.z), // 2
                center + rot * new Vector3(-h.x,  h.y, -h.z), // 3
                center + rot * new Vector3(-h.x, -h.y,  h.z), // 4
                center + rot * new Vector3( h.x, -h.y,  h.z), // 5
                center + rot * new Vector3( h.x,  h.y,  h.z), // 6
                center + rot * new Vector3(-h.x,  h.y,  h.z), // 7
            };

            AddFlatQuad(verts, tris, c[0], c[3], c[2], c[1]); // Front (-Z)
            AddFlatQuad(verts, tris, c[5], c[6], c[7], c[4]); // Back (+Z)
            AddFlatQuad(verts, tris, c[4], c[7], c[3], c[0]); // Left (-X)
            AddFlatQuad(verts, tris, c[1], c[2], c[6], c[5]); // Right (+X)
            AddFlatQuad(verts, tris, c[3], c[7], c[6], c[2]); // Top (+Y)
            AddFlatQuad(verts, tris, c[4], c[0], c[1], c[5]); // Bottom (-Y)
        }

        private static void AppendPrismAlongZ(List<Vector3> verts, List<int> tris, Vector3 center, int sides, float radius, float length)
        {
            float halfL = length * 0.5f;
            Vector3 fCenter = center + new Vector3(0f, 0f, halfL);
            Vector3 bCenter = center + new Vector3(0f, 0f, -halfL);

            for (int i = 0; i < sides; i++)
            {
                float a0 = (i / (float)sides) * Mathf.PI * 2f;
                float a1 = ((i + 1) / (float)sides) * Mathf.PI * 2f;

                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius, 0f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius, 0f);

                Vector3 f0 = fCenter + p0;
                Vector3 f1 = fCenter + p1;
                Vector3 b0 = bCenter + p0;
                Vector3 b1 = bCenter + p1;

                AddFlatQuad(verts, tris, b0, b1, f1, f0);
                AddFlatTri(verts, tris, fCenter, f0, f1);
                AddFlatTri(verts, tris, bCenter, b1, b0);
            }
        }
    }
}
