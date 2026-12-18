using System.Collections.Generic;
using UnityEngine;

namespace Caravan.LookTest
{
    // Endless dirt path through the woods. Tiles slide toward -Z under the still wagon and the one that falls off
    // the back moves to the front with freshly rolled props.
    public class Road : MonoBehaviour
    {
        const float TileLength = 12f, TileWidth = 44f;
        const int TileCount = 9;
        const float BackEdge = -30f;

        public Wagon wagon;
        public readonly List<GameObject> fireflies = new List<GameObject>();
        public readonly List<GameObject> butterflies = new List<GameObject>();
        public Material fireflyMaterial;

        readonly List<Transform> tiles = new List<Transform>();
        int nextSeed = 1;

        public static Road Build(Transform parent, Wagon wagon)
        {
            var r = new GameObject("Road").AddComponent<Road>();
            r.transform.SetParent(parent, false);
            r.wagon = wagon;
            r.fireflyMaterial = Look.Emissive(new Color(0.8f, 1f, 0.4f), new Color(2.5f, 4f, 1f));
            for (int i = 0; i < TileCount; i++)
            {
                var t = new GameObject("Tile").transform;
                t.SetParent(r.transform, false);
                t.localPosition = new Vector3(0, 0, BackEdge + i * TileLength);
                r.tiles.Add(t);
                r.Dress(t);
            }
            return r;
        }

        void Update()
        {
            float step = wagon.speed * Mathf.Min(Time.deltaTime, 0.05f);
            foreach (var t in tiles)
            {
                t.localPosition += Vector3.back * step;
                if (t.localPosition.z < BackEdge - TileLength)
                {
                    t.localPosition += Vector3.forward * TileLength * TileCount;
                    Dress(t);
                }
            }
        }

        void Dress(Transform tile)
        {
            for (int i = tile.childCount - 1; i >= 0; i--)
            {
                var child = tile.GetChild(i).gameObject;
                fireflies.Remove(child);
                butterflies.Remove(child);
                Destroy(child);
            }
            var rng = new System.Random(nextSeed++);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            Look.Box(tile, new Vector3(0, -0.05f, TileLength / 2), new Vector3(TileWidth, 0.1f, TileLength + 0.01f), Look.Meadow);
            // Path with a slight wander, in two overlapping slabs so the edge isn't ruler-straight.
            Look.Box(tile, new Vector3(R(-0.2f, 0.2f), 0.005f, TileLength / 2), new Vector3(3.2f, 0.02f, TileLength + 0.01f), Look.Dirt);
            Look.Box(tile, new Vector3(R(-0.6f, 0.6f), 0.008f, R(2, 10)), new Vector3(R(2.6f, 3.6f), 0.02f, R(2, 5)), Look.Dirt, R(-8, 8));

            int trees = rng.Next(9, 15);
            for (int i = 0; i < trees; i++)
            {
                var pos = new Vector3(Side(rng) * R(3.5f, 20f), 0, R(0, TileLength));
                if (rng.NextDouble() < 0.55) Fir(tile, pos, R(0.8f, 1.5f), rng);
                else Broadleaf(tile, pos, R(0.8f, 1.4f), rng);
            }
            for (int i = 0, n = rng.Next(4, 8); i < n; i++)
            {
                var bush = Look.Shape(tile, Look.Blob, new Vector3(Side(rng) * R(2.2f, 12f), 0.2f, R(0, TileLength)),
                    Look.Mat(rng.NextDouble() < 0.5 ? Look.Leaf : Look.Fir));
                bush.transform.localScale = new Vector3(R(0.5f, 0.9f), R(0.35f, 0.55f), R(0.5f, 0.9f));
            }
            for (int i = 0, n = rng.Next(2, 5); i < n; i++)
            {
                var rock = Look.Shape(tile, Look.Blob, new Vector3(Side(rng) * R(1.8f, 10f), 0.05f, R(0, TileLength)), Look.Mat(Look.Stone));
                rock.transform.localScale = new Vector3(R(0.2f, 0.5f), R(0.15f, 0.3f), R(0.2f, 0.5f));
                rock.transform.localRotation = Quaternion.Euler(0, R(0, 360), 0);
            }
            for (int i = 0, n = rng.Next(10, 18); i < n; i++)
            {
                var tuft = Look.Shape(tile, Look.Cone, new Vector3(Side(rng) * R(1.7f, 9f), 0, R(0, TileLength)),
                    Look.Mat(rng.NextDouble() < 0.5 ? Look.Leaf : Look.Meadow * 0.85f));
                tuft.transform.localScale = new Vector3(0.12f, R(0.2f, 0.35f), 0.12f);
            }
            if (rng.NextDouble() < 0.3) Sign(tile, new Vector3(Side(rng) * 2.1f, 0, R(1, TileLength - 1)), rng);

            if (rng.NextDouble() < 0.5)
            {
                var cluster = Look.Pivot("Butterflies", tile, new Vector3(Side(rng) * R(2f, 4f), 0.8f, R(1, TileLength - 1)));
                for (int i = 0; i < 3; i++) Butterfly(cluster, new Vector3(R(-0.6f, 0.6f), R(0, 0.5f), R(-0.6f, 0.6f)), rng);
                butterflies.Add(cluster.gameObject);
            }
            for (int c = 0, n = rng.Next(1, 4); c < n; c++)
            {
                var cluster = Look.Pivot("Fireflies", tile, new Vector3(Side(rng) * R(3f, 9f), R(1f, 2.5f), R(0, TileLength)));
                for (int i = 0; i < 6; i++)
                {
                    var fly = Look.Box(cluster, new Vector3(R(-1, 1), R(-0.5f, 0.5f), R(-1, 1)), Vector3.one * 0.05f, Color.white);
                    fly.GetComponent<Renderer>().sharedMaterial = fireflyMaterial;
                    fly.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    fly.AddComponent<Drift>().Init(rng, 0.25f, 0.6f);
                }
                fireflies.Add(cluster.gameObject);
            }
        }

        static float Side(System.Random rng) => rng.NextDouble() < 0.5 ? -1f : 1f;

        static void Fir(Transform parent, Vector3 pos, float s, System.Random rng)
        {
            var tree = Look.Pivot("Fir", parent, pos);
            tree.localScale = Vector3.one * s;
            tree.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
            Look.Shape(tree, Look.Prism, Vector3.zero, Look.Mat(Look.DarkWood)).transform.localScale = new Vector3(0.15f, 0.8f, 0.15f);
            for (int i = 0; i < 3; i++)
                Look.Shape(tree, Look.Cone, new Vector3(0, 0.6f + i * 0.75f, 0), Look.Mat(Look.Fir))
                    .transform.localScale = new Vector3(1.1f - i * 0.28f, 1.3f, 1.1f - i * 0.28f);
        }

        static void Broadleaf(Transform parent, Vector3 pos, float s, System.Random rng)
        {
            var tree = Look.Pivot("Broadleaf", parent, pos);
            tree.localScale = Vector3.one * s;
            Look.Shape(tree, Look.Prism, Vector3.zero, Look.Mat(Look.Wood)).transform.localScale = new Vector3(0.14f, 1.4f, 0.14f);
            var leaf = rng.NextDouble() < 0.2 ? Look.Gold * 0.9f : Look.Leaf;
            for (int i = 0; i < 3; i++)
            {
                var crown = Look.Shape(tree, Look.Blob,
                    new Vector3(((float)rng.NextDouble() - 0.5f) * 0.7f, 1.7f + i * 0.3f, ((float)rng.NextDouble() - 0.5f) * 0.7f),
                    Look.Mat(leaf));
                crown.transform.localScale = Vector3.one * (0.75f - i * 0.12f);
                crown.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0);
            }
        }

        static void Sign(Transform parent, Vector3 pos, System.Random rng)
        {
            var sign = Look.Pivot("Sign", parent, pos);
            sign.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 30f - 15f, (float)rng.NextDouble() * 8f - 4f);
            Look.Box(sign, new Vector3(0, 0.6f, 0), new Vector3(0.1f, 1.2f, 0.1f), Look.Wood);
            Look.Box(sign, new Vector3(0, 1.05f, 0.25f), new Vector3(0.06f, 0.28f, 0.8f), Look.Cream);
            Look.Box(sign, new Vector3(0, 1.05f, 0.25f), new Vector3(0.07f, 0.06f, 0.6f), Look.Rose);
        }

        static void Butterfly(Transform parent, Vector3 pos, System.Random rng)
        {
            var b = Look.Pivot("Butterfly", parent, pos);
            var color = rng.NextDouble() < 0.5 ? Look.Pink : Look.Gold;
            var left = Look.Pivot("L", b, Vector3.zero);
            var right = Look.Pivot("R", b, Vector3.zero);
            Look.Box(left, new Vector3(-0.07f, 0, 0), new Vector3(0.14f, 0.005f, 0.12f), color);
            Look.Box(right, new Vector3(0.07f, 0, 0), new Vector3(0.14f, 0.005f, 0.12f), color);
            b.gameObject.AddComponent<Drift>().Init(rng, 0.35f, 0.4f);
            b.gameObject.AddComponent<Flap>().Init(left, right, (float)rng.NextDouble() * 10f);
        }
    }

    // Slow wander around a home point.
    public class Drift : MonoBehaviour
    {
        Vector3 home, phase;
        float radius, speed;

        public void Init(System.Random rng, float radius, float speed)
        {
            home = transform.localPosition;
            phase = new Vector3((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble()) * 10f;
            this.radius = radius;
            this.speed = speed;
        }

        void Update()
        {
            float t = Time.time * speed;
            transform.localPosition = home + radius * new Vector3(
                Mathf.Sin(t + phase.x), 0.5f * Mathf.Sin(t * 1.7f + phase.y), Mathf.Cos(t * 0.8f + phase.z));
        }
    }

    public class Flap : MonoBehaviour
    {
        Transform left, right;
        float phase;

        public void Init(Transform l, Transform r, float p) { left = l; right = r; phase = p; }

        void Update()
        {
            float a = 55f * Mathf.Sin(Time.time * 14f + phase);
            left.localRotation = Quaternion.Euler(0, 0, -a);
            right.localRotation = Quaternion.Euler(0, 0, a);
        }
    }
}
