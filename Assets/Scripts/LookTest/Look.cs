using System.Collections.Generic;
using UnityEngine;

namespace Caravan.LookTest
{
    // Placeholder geometry and materials for the look test. Zach's models replace the wagon parts later.
    public static class Look
    {
        // Bavarian folk-art palette (pinks, greens, yellows, golds).
        public static readonly Color Pink = new Color(0.93f, 0.45f, 0.58f);
        public static readonly Color Rose = new Color(0.80f, 0.25f, 0.38f);
        public static readonly Color Gold = new Color(0.95f, 0.75f, 0.25f);
        public static readonly Color Cream = new Color(0.98f, 0.92f, 0.78f);
        public static readonly Color Wood = new Color(0.45f, 0.28f, 0.18f);
        public static readonly Color DarkWood = new Color(0.28f, 0.17f, 0.11f);
        public static readonly Color Leaf = new Color(0.36f, 0.62f, 0.30f);
        public static readonly Color Fir = new Color(0.16f, 0.38f, 0.26f);
        public static readonly Color Meadow = new Color(0.52f, 0.72f, 0.34f);
        public static readonly Color Dirt = new Color(0.72f, 0.55f, 0.36f);
        public static readonly Color Stone = new Color(0.62f, 0.62f, 0.58f);

        static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();
        static Shader lit;

        static Shader Lit => lit != null ? lit : (lit = Shader.Find("Universal Render Pipeline/Lit"));

        public static Material Mat(Color c)
        {
            if (cache.TryGetValue(c, out var m)) return m;
            m = new Material(Lit);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.05f);
            m.enableInstancing = true;
            return cache[c] = m;
        }

        public static Material Emissive(Color baseColor, Color hdrEmission)
        {
            var m = new Material(Lit);
            m.SetColor("_BaseColor", baseColor);
            m.SetColor("_EmissionColor", hdrEmission);
            m.EnableKeyword("_EMISSION");
            return m;
        }

        public static Material Transparent(Color c)
        {
            var m = new Material(Lit);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.8f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return m;
        }

        public static GameObject Box(Transform parent, Vector3 pos, Vector3 size, Color c, float yaw = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = Mat(c);
            return go;
        }

        public static GameObject Shape(Transform parent, Mesh mesh, Vector3 pos, Material mat)
        {
            var go = new GameObject(mesh.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public static Transform Pivot(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        // Low-poly meshes, built once and shared.
        public static readonly Mesh Cone = Lathe("Cone", 7, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1));
        public static readonly Mesh Prism = Lathe("Prism", 7, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
        public static readonly Mesh Wheel = Lathe("Wheel", 10, new Vector2(0, -0.5f), new Vector2(1, -0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f));
        public static readonly Mesh Blob = Lathe("Blob", 6,
            new Vector2(0, -1), new Vector2(0.7f, -0.7f), new Vector2(1, 0), new Vector2(0.7f, 0.7f), new Vector2(0, 1));

        // Surface of revolution around Y from a (radius, height) profile, bottom to top.
        // Vertices are not shared, so normals come out flat-shaded.
        public static Mesh Lathe(string name, int sides, params Vector2[] profile)
        {
            var v = new List<Vector3>();
            for (int p = 0; p < profile.Length - 1; p++)
            {
                Vector2 lo = profile[p], hi = profile[p + 1];
                for (int s = 0; s < sides; s++)
                {
                    float a0 = s * Mathf.PI * 2f / sides, a1 = (s + 1) * Mathf.PI * 2f / sides;
                    Vector3 a = Ring(lo, a0), b = Ring(lo, a1), c = Ring(hi, a1), d = Ring(hi, a0);
                    if (hi.x > 0f) { v.Add(a); v.Add(d); v.Add(c); } // skip degenerate tris at the axis
                    if (lo.x > 0f) { v.Add(a); v.Add(c); v.Add(b); }
                }
            }
            var tris = new int[v.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 Ring(Vector2 p, float a) => new Vector3(p.x * Mathf.Cos(a), p.y, p.x * Mathf.Sin(a));
    }
}
