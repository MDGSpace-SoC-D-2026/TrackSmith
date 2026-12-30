using System;
using UnityEngine;

namespace TrackSmith.Studio
{
    public sealed class CircuitRoad : IDisposable
    {
        public const int WallLayer = 2;
        public const int RaysPerSection = 12;
        readonly GameObject root = new GameObject("Generated track");
        readonly Strip slab, left, right;
        float depth, height, thickness;

        public static Vector3 World(Knot p) => new Vector3((float)p.x, 0, (float)p.z);

        public CircuitRoad(int groundLayer, Material material)
        {
            slab = new Strip(root, "Road", groundLayer, material);
            left = new Strip(root, "Left barrier", WallLayer, material);
            right = new Strip(root, "Right barrier", WallLayer, material);
        }

        sealed class Strip
        {
            readonly Mesh visual = new Mesh();
            readonly Mesh solid = new Mesh();
            public readonly MeshCollider collider;
            public Vector3[] corners;

            public Strip(GameObject parent, string name, int layer, Material material)
            {
                var part = new GameObject(name);
                part.transform.SetParent(parent.transform, false);
                part.layer = layer;
                visual.name = name;
                solid.name = name + " collision";
                part.AddComponent<MeshFilter>().sharedMesh = visual;
                part.AddComponent<MeshRenderer>().sharedMaterial = material;
                collider = part.AddComponent<MeshCollider>();
                collider.convex = false;
                collider.isTrigger = false;
            }

            public void Prepare(int count)
            {
                collider.sharedMesh = null;
                if (corners == null || corners.Length != 4 * count)
                    corners = new Vector3[4 * count];
            }

            public void Section(int i, Vector3 a, Vector3 b, Vector3 down)
            {
                int k = 4 * i;
                corners[k] = a;
                corners[k+1] = b;
                corners[k+2] = b + down;
                corners[k+3] = a + down;
            }

            public void Build(bool physics)
            {
                Mesh mesh = physics ? solid : visual;
                int count = corners.Length / 4;
                mesh.Clear();
                if (count == 0) return;

                // Physics shares the four corners. Rendering splits them for flat top and side normals.
                int stride = physics ? 4 : 8;
                var vertices = physics ? corners : new Vector3[count * stride];
                var indices = new int[24 * count];
                int k = 0;
                for (int i = 0; i < count; i++)
                {
                    int next = (i + 1) % count;
                    for (int face = 0; face < 4; face++)
                    {
                        int start = physics ? face : 2 * face;
                        int end = physics ? (face + 1) % 4 : start + 1;
                        int a = stride * i + start, b = stride * next + start;
                        int c = stride * i + end, d = stride * next + end;
                        if (!physics)
                        {
                            vertices[a] = corners[4*i + face];
                            vertices[c] = corners[4*i + (face + 1) % 4];
                        }
                        indices[k++] = a;
                        indices[k++] = b;
                        indices[k++] = c;
                        indices[k++] = c;
                        indices[k++] = b;
                        indices[k++] = d;
                    }
                }
                mesh.vertices = vertices;
                mesh.triangles = indices;
                if (physics) collider.sharedMesh = mesh;
                else mesh.RecalculateNormals();
            }

            public void Release()
            {
                UnityEngine.Object.Destroy(visual);
                UnityEngine.Object.Destroy(solid);
            }
        }

        public void Preview(CircuitReport report, float roadDepth, float wallHeight, float wallThickness)
        {
            depth = roadDepth;
            height = wallHeight;
            thickness = wallThickness;
            int n = report.centre.Length;
            slab.Prepare(n);
            left.Prepare(n);
            right.Prepare(n);
            Vector3 up = Vector3.up * height;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = World(report.left[i]), b = World(report.right[i]);
                Vector3 inset = (b - a).normalized * thickness;
                slab.Section(i, a, b, Vector3.down * depth);
                left.Section(i, a + up, a + inset + up, -up);
                right.Section(i, b - inset + up, b + up, -up);
            }
            slab.Build(false);
            left.Build(false);
            right.Build(false);
        }

        public bool IsRoad(Collider hit) => hit == slab.collider;

        public void ReleaseColliders()
        {
            slab.collider.sharedMesh = null;
            left.collider.sharedMesh = null;
            right.collider.sharedMesh = null;
        }

        static int Hit(Strip part, Vector3 origin, Vector3 direction, float distance)
        {
            bool hit = part.collider.Raycast(new Ray(origin, direction), out RaycastHit info, distance + 0.04f);
            return hit && Mathf.Abs(info.distance - distance) < 0.04f &&
                   Vector3.Dot(info.normal, -direction) > 0.9f ? 1 : 0;
        }

        int CheckSide(Strip wall, Vector3 edge, Vector3 outward, float span)
        {
            Vector3 top = edge - outward * (span * 0.5f) + Vector3.up * (height + 0.5f);
            Vector3 side = edge + Vector3.up * (height * 0.5f);
            return Hit(slab, edge + outward * 0.5f - Vector3.up * (depth * 0.5f), -outward, 0.5f)
                 + Hit(wall, top, Vector3.down, 0.5f)
                 + Hit(wall, side + outward * 0.5f, -outward, 0.5f)
                 + Hit(wall, side - outward * (span + 0.5f), outward, 0.5f);
        }

        public int CheckSurface(CircuitReport report)
        {
            if (report.status == 2 || report.centre.Length == 0) return -1;
            ReleaseColliders();
            slab.Build(true);
            left.Build(true);
            right.Build(true);
            Physics.SyncTransforms();
            int passed = 0;
            int n = report.centre.Length;
            for (int i = 0; i < n; i++)
            {
                int j = (i+1) % n;
                Vector3 a = Vector3.Lerp(World(report.left[i]), World(report.left[j]), 0.43f);
                Vector3 b = Vector3.Lerp(World(report.right[i]), World(report.right[j]), 0.43f);
                Vector3 centre = (a + b) * 0.5f;
                Vector3 across = (b - a).normalized;
                float span = (b - a).magnitude * thickness / (float)report.outerWidth;
                for (int lane = -1; lane <= 1; lane++)
                {
                    Vector3 p = centre + (b - a) * (lane * 0.30f);
                    passed += Hit(slab, p + Vector3.up * 0.75f, Vector3.down, 0.75f);
                }
                passed += Hit(slab, centre - Vector3.up * (depth + 0.5f), Vector3.up, 0.5f);
                passed += CheckSide(left, a, -across, span);
                passed += CheckSide(right, b, across, span);
            }
            return passed;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(root);
            slab.Release();
            left.Release();
            right.Release();
        }
    }
}
