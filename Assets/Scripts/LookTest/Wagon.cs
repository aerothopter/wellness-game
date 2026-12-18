using System.Collections.Generic;
using UnityEngine;

namespace Caravan.LookTest
{
    // The greenhouse vardo. It never moves; the road scrolls under it. The chassis bumps with the wheels and every
    // part above it chases its parent's tilt through a loose spring, so it lags a beat and overshoots.
    public class Wagon : MonoBehaviour
    {
        class Part
        {
            public Transform t;
            public Part parent;
            public float stiffnessHz, damping, follow;
            public float pitch, roll, pitchVel, rollVel; // world tilt in degrees

            public void Step(float dt)
            {
                float k = Mathf.Pow(2f * Mathf.PI * stiffnessHz, 2f);
                float c = 2f * damping * 2f * Mathf.PI * stiffnessHz;
                pitchVel += (k * (parent.pitch * follow - pitch) - c * pitchVel) * dt;
                rollVel += (k * (parent.roll * follow - roll) - c * rollVel) * dt;
                pitch += pitchVel * dt;
                roll += rollVel * dt;
                t.localRotation = Quaternion.Euler(pitch - parent.pitch, 0f, roll - parent.roll);
            }
        }

        public float speed = 1.2f; // metres per second, shared with the road
        public float distance;
        public readonly List<Renderer> glass = new List<Renderer>();
        public GameObject blobShadow;
        public Material lampMaterial;

        const float WheelRadius = 0.55f;
        readonly List<Transform> wheels = new List<Transform>();
        readonly List<Part> parts = new List<Part>();
        Part chassis;
        Transform chassisT;

        public static Wagon Build(Transform parent)
        {
            var w = new GameObject("Wagon").AddComponent<Wagon>();
            w.transform.SetParent(parent, false);
            w.Assemble();
            return w;
        }

        Part AddPart(string name, Part parent, Vector3 localPos, float hz, float damping, float follow = 1f)
        {
            var p = new Part
            {
                t = Look.Pivot(name, parent.t, localPos), parent = parent,
                stiffnessHz = hz, damping = damping, follow = follow,
            };
            parts.Add(p); // parents are always added first, so one pass updates in order
            return p;
        }

        void Assemble()
        {
            // Wheels sit on the root: they only spin.
            foreach (var z in new[] { -0.95f, 0.95f })
            foreach (var x in new[] { -0.9f, 0.9f })
            {
                var hub = Look.Pivot("Wheel", transform, new Vector3(x, WheelRadius, z));
                var rim = Look.Shape(hub, Look.Wheel, Vector3.zero, Look.Mat(Look.Rose));
                rim.transform.localRotation = Quaternion.Euler(0, 0, 90);
                rim.transform.localScale = new Vector3(WheelRadius, 0.1f, WheelRadius);
                for (int s = 0; s < 3; s++) // spokes, so the spin reads
                    Look.Box(hub, Vector3.zero, new Vector3(0.12f, WheelRadius * 1.9f, 0.06f), Look.Gold)
                        .transform.localRotation = Quaternion.Euler(s * 60f, 0, 0);
                wheels.Add(hub);
            }

            chassisT = Look.Pivot("Chassis", transform, new Vector3(0, WheelRadius, 0));
            chassis = new Part { t = chassisT };
            Look.Box(chassisT, new Vector3(0, 0.05f, 0), new Vector3(1.5f, 0.15f, 2.6f), Look.DarkWood);
            Look.Box(chassisT, new Vector3(-0.9f, 0, 0), new Vector3(0.08f, 0.08f, 2.2f), Look.DarkWood);
            Look.Box(chassisT, new Vector3(0.9f, 0, 0), new Vector3(0.08f, 0.08f, 2.2f), Look.DarkWood);

            // Body: painted wooden base with a glass house on top, eight pots inside.
            var body = AddPart("Body", chassis, new Vector3(0, 0.12f, -0.1f), 2.2f, 0.32f);
            Look.Box(body.t, new Vector3(0, 0.35f, 0), new Vector3(1.7f, 0.7f, 2.4f), Look.Pink);
            Look.Box(body.t, new Vector3(0, 0.72f, 0), new Vector3(1.78f, 0.08f, 2.48f), Look.Gold);
            Look.Box(body.t, new Vector3(0, 0.05f, 0), new Vector3(1.76f, 0.08f, 2.46f), Look.Gold);
            for (int i = 0; i < 3; i++) // folk-art panels on the sides
                foreach (var x in new[] { -0.86f, 0.86f })
                    Look.Box(body.t, new Vector3(x, 0.38f, -0.75f + i * 0.75f), new Vector3(0.03f, 0.4f, 0.55f),
                        i == 1 ? Look.Gold : Look.Cream);
            var glassMat = Look.Transparent(new Color(0.75f, 0.92f, 0.88f, 0.28f));
            var house = Look.Box(body.t, new Vector3(0, 1.2f, 0), new Vector3(1.6f, 0.9f, 2.3f), Color.white);
            house.GetComponent<Renderer>().sharedMaterial = glassMat;
            glass.Add(house.GetComponent<Renderer>());
            foreach (var x in new[] { -0.8f, 0.8f })
            foreach (var z in new[] { -1.15f, -0.38f, 0.38f, 1.15f })
                Look.Box(body.t, new Vector3(x, 1.2f, z), new Vector3(0.06f, 0.92f, 0.06f), Look.Gold);
            var flowerColors = new[] { Look.Rose, Look.Gold, Look.Cream, Look.Pink };
            for (int i = 0; i < 8; i++)
            {
                var pos = new Vector3(i < 4 ? -0.45f : 0.45f, 0.9f, -0.9f + (i % 4) * 0.6f);
                var pot = Look.Shape(body.t, Look.Prism, pos, Look.Mat(new Color(0.75f, 0.4f, 0.25f)));
                pot.transform.localScale = new Vector3(0.17f, 0.2f, 0.17f);
                Look.Box(body.t, pos + new Vector3(0, 0.3f, 0), new Vector3(0.03f, 0.25f, 0.03f), Look.Leaf);
                var bloom = Look.Shape(body.t, Look.Blob, pos + new Vector3(0, 0.45f, 0), Look.Mat(flowerColors[i % 4]));
                bloom.transform.localScale = Vector3.one * 0.12f;
            }

            // Roof: a pitched glass roof on a gold ridge. Lags the body a little more.
            var roof = AddPart("Roof", body, new Vector3(0, 1.65f, 0), 2.6f, 0.28f);
            foreach (var side in new[] { -1f, 1f })
            {
                var pane = Look.Box(roof.t, new Vector3(side * 0.42f, 0.22f, 0), new Vector3(0.95f, 0.04f, 2.45f), Color.white);
                pane.transform.localRotation = Quaternion.Euler(0, 0, -side * 28f);
                pane.GetComponent<Renderer>().sharedMaterial = glassMat;
                glass.Add(pane.GetComponent<Renderer>());
                Look.Box(roof.t, new Vector3(side * 0.84f, 0.0f, 0), new Vector3(0.08f, 0.08f, 2.5f), Look.Rose);
            }
            Look.Box(roof.t, new Vector3(0, 0.45f, 0), new Vector3(0.1f, 0.1f, 2.55f), Look.Gold);
            foreach (var z in new[] { -1.2f, 1.2f })
            {
                var finial = Look.Shape(roof.t, Look.Cone, new Vector3(0, 0.5f, z), Look.Mat(Look.Gold));
                finial.transform.localScale = new Vector3(0.08f, 0.22f, 0.08f);
            }

            // Driver's bench up front, empty.
            var bench = AddPart("Bench", chassis, new Vector3(0, 0.12f, 1.35f), 3f, 0.35f);
            Look.Box(bench.t, new Vector3(0, 0.45f, 0), new Vector3(1.3f, 0.08f, 0.4f), Look.Wood);
            Look.Box(bench.t, new Vector3(0, 0.7f, -0.18f), new Vector3(1.3f, 0.4f, 0.06f), Look.Rose);
            foreach (var x in new[] { -0.55f, 0.55f })
                Look.Box(bench.t, new Vector3(x, 0.22f, 0), new Vector3(0.08f, 0.45f, 0.08f), Look.Wood);

            // Buckets hang from hooks on each side and swing against the body.
            foreach (var x in new[] { -0.95f, 0.95f })
            {
                var bucket = AddPart("Bucket", body, new Vector3(x, 0.65f, 0.6f), 1.1f, 0.12f, -0.6f);
                Look.Box(bucket.t, new Vector3(0, -0.15f, 0), new Vector3(0.02f, 0.3f, 0.02f), Look.DarkWood);
                var pail = Look.Shape(bucket.t, Look.Prism, new Vector3(0, -0.5f, 0), Look.Mat(Look.Stone));
                pail.transform.localScale = new Vector3(0.14f, 0.22f, 0.14f);
            }

            // Lamp on a crook at the front corner. Its glow is emission + bloom, never a real light.
            var crook = AddPart("Crook", body, new Vector3(0.8f, 0.7f, 1.15f), 1.8f, 0.25f);
            Look.Box(crook.t, new Vector3(0, 0.6f, 0), new Vector3(0.05f, 1.2f, 0.05f), Look.DarkWood);
            Look.Box(crook.t, new Vector3(0, 1.2f, 0.18f), new Vector3(0.05f, 0.05f, 0.4f), Look.DarkWood);
            var lamp = AddPart("Lamp", crook, new Vector3(0, 1.17f, 0.36f), 1.3f, 0.15f, -0.4f);
            lampMaterial = Look.Emissive(Look.Gold, Color.black);
            var glow = Look.Box(lamp.t, new Vector3(0, -0.15f, 0), new Vector3(0.14f, 0.2f, 0.14f), Look.Gold);
            glow.GetComponent<Renderer>().sharedMaterial = lampMaterial;
            Look.Box(lamp.t, new Vector3(0, -0.03f, 0), new Vector3(0.18f, 0.04f, 0.18f), Look.DarkWood);

            // Painted shadow option: a soft dark disc instead of a real-time sun shadow.
            blobShadow = Look.Shape(transform, Look.Prism, new Vector3(0, 0.02f, -0.05f),
                Look.Transparent(new Color(0.1f, 0.12f, 0.05f, 0.35f)));
            blobShadow.transform.localScale = new Vector3(1.6f, 0.001f, 2.0f);
            blobShadow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void SetNight(float night)
        {
            lampMaterial.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.3f) * (night * 6f));
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            distance += speed * dt;

            float spin = distance / WheelRadius * Mathf.Rad2Deg;
            foreach (var w in wheels) w.localRotation = Quaternion.Euler(spin, 0, 0);

            // Bumps: left and right wheels hit ruts out of step, so the chassis rolls and nods.
            chassis.roll = 2.2f * Mathf.Sin(distance * Mathf.PI * 2f / 2.3f);
            chassis.pitch = 1.0f * Mathf.Sin(distance * Mathf.PI * 2f / 1.7f + 1f);
            chassisT.localPosition = new Vector3(0, WheelRadius + 0.035f * Mathf.Abs(Mathf.Sin(distance * Mathf.PI / 1.1f)), 0);
            chassisT.localRotation = Quaternion.Euler(chassis.pitch, 0, chassis.roll);

            // Two substeps keep the springs stable at 30 fps.
            for (int i = 0; i < 2; i++)
                foreach (var p in parts) p.Step(dt * 0.5f);
        }
    }
}
