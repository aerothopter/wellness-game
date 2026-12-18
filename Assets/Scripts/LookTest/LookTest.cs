using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Caravan.LookTest
{
    // Builds the whole look-test scene from code, runs the day cycle, and draws the runtime settings menu.
    // shortcut: IMGUI menu and code-built scene, swap for Zach's UI art and real prefabs after the look is approved.
    public class LookTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (SceneManager.GetActiveScene().name == "LookTest")
                new GameObject("LookTest").AddComponent<LookTest>();
        }

        struct Key
        {
            public float hour, intensity, elevation, night;
            public Color sun, ambient, sky;
            public Key(float hour, Color sun, float intensity, Color ambient, Color sky, float elevation, float night)
            {
                this.hour = hour; this.sun = sun; this.intensity = intensity; this.ambient = ambient;
                this.sky = sky; this.elevation = elevation; this.night = night;
            }
        }

        static readonly Key Night = new Key(0, new Color(0.55f, 0.65f, 1f), 0.35f, new Color(0.13f, 0.15f, 0.28f), new Color(0.07f, 0.09f, 0.2f), 40, 1);
        static readonly Key Day = new Key(0, new Color(1f, 0.96f, 0.88f), 1.25f, new Color(0.6f, 0.65f, 0.62f), new Color(0.7f, 0.85f, 0.9f), 50, 0);
        static readonly Key[] Keys =
        {
            At(0, Night), At(5, Night),
            new Key(6.5f, new Color(1f, 0.65f, 0.55f), 0.7f, new Color(0.55f, 0.45f, 0.55f), new Color(0.95f, 0.7f, 0.7f), 12, 0.3f), // dawn
            At(9, Day), At(16, Day),
            new Key(18.5f, new Color(1f, 0.75f, 0.45f), 1.1f, new Color(0.62f, 0.5f, 0.4f), new Color(1f, 0.8f, 0.55f), 18, 0), // golden hour
            new Key(19.75f, new Color(0.9f, 0.5f, 0.55f), 0.55f, new Color(0.35f, 0.28f, 0.4f), new Color(0.55f, 0.35f, 0.5f), 10, 0.6f), // dusk
            At(21, Night), At(24, Night),
        };

        static Key At(float hour, Key k) { k.hour = hour; return k; }

        Camera cam;
        Light sun;
        Wagon wagon;
        Road road;
        Bloom bloom;
        ColorAdjustments grading;

        // Settings
        bool menuOpen, glassOn = true, realShadows = true, bloomOn = true, gradingOn = true, fps60;
        float camPitch = 48f, camYaw = 145f, fov = 30f, bloomIntensity = 0.8f, fog;
        bool forceTime;
        float forcedHour = 12f, clockOffsetHours;

        void Start()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 30;

            cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 120f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            sun = new GameObject("Sun and moon").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fogMode = FogMode.Exponential;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 0.95f;
            bloom.scatter.value = 0.65f;
            grading = profile.Add<ColorAdjustments>(true);
            grading.saturation.value = 18f;
            grading.contrast.value = 8f;
            grading.postExposure.value = 0.1f;
            grading.colorFilter.value = new Color(1f, 0.97f, 0.92f);
            var volume = new GameObject("Post").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;

            wagon = Wagon.Build(transform);
            road = Road.Build(transform, wagon);
        }

        float Hour => forceTime ? forcedHour : Mathf.Repeat((float)DateTime.Now.TimeOfDay.TotalHours + clockOffsetHours, 24f);

        void Update()
        {
            Application.targetFrameRate = fps60 ? 60 : 30;

            var rot = Quaternion.Euler(camPitch, camYaw, 0);
            var target = new Vector3(0, 1.2f, 0);
            cam.fieldOfView = fov;
            cam.transform.SetPositionAndRotation(target - rot * Vector3.forward * (12f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * 0.5f), rot);

            // Continuous blend between the two keys around the current hour; never a hard switch.
            float h = Hour;
            int i = 0;
            while (i < Keys.Length - 2 && Keys[i + 1].hour <= h) i++;
            Key a = Keys[i], b = Keys[i + 1];
            float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.hour, b.hour, h));
            float night = Mathf.Lerp(a.night, b.night, t);
            sun.color = Color.Lerp(a.sun, b.sun, t);
            sun.intensity = Mathf.Lerp(a.intensity, b.intensity, t);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(a.elevation, b.elevation, t), h / 24f * 360f + 90f, 0);
            sun.shadows = realShadows ? LightShadows.Soft : LightShadows.None;
            sun.shadowStrength = Mathf.Lerp(0.75f, 0.4f, night);
            RenderSettings.ambientLight = Color.Lerp(a.ambient, b.ambient, t);
            var sky = Color.Lerp(a.sky, b.sky, t);
            cam.backgroundColor = sky;
            RenderSettings.fog = fog > 0.001f;
            RenderSettings.fogColor = sky;
            RenderSettings.fogDensity = fog * 0.04f;

            wagon.SetNight(night);
            wagon.blobShadow.SetActive(!realShadows);
            foreach (var g in wagon.glass) g.enabled = glassOn;
            road.fireflyMaterial.SetColor("_EmissionColor", new Color(2.5f, 4f, 1f) * night);
            foreach (var f in road.fireflies) f.SetActive(night > 0.05f);
            foreach (var bf in road.butterflies) bf.SetActive(night < 0.5f);

            bloom.active = bloomOn;
            bloom.intensity.value = bloomIntensity;
            grading.active = gradingOn;
        }

        void OnGUI()
        {
            float s = Mathf.Max(1f, Screen.height / 900f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float w = Screen.width / s;
            if (GUI.Button(new Rect(w - 90, 10, 80, 36), menuOpen ? "Close" : "Settings")) menuOpen = !menuOpen;
            if (!menuOpen) return;

            GUILayout.BeginArea(new Rect(10, 52, Mathf.Min(w - 20, 360), Screen.height / s - 62), GUI.skin.box);
            glassOn = GUILayout.Toggle(glassOn, " Glass (tinted, off = hidden)");
            realShadows = GUILayout.Toggle(realShadows, " Real-time shadows (off = painted)");
            bloomOn = GUILayout.Toggle(bloomOn, " Bloom");
            gradingOn = GUILayout.Toggle(gradingOn, " Colour grading");
            fps60 = GUILayout.Toggle(fps60, " 60 fps (off = 30)");
            camPitch = Slider("Camera angle", camPitch, 20f, 85f);
            camYaw = Slider("Camera turn", camYaw, 0f, 360f);
            fov = Slider("Field of view", fov, 15f, 60f);
            bloomIntensity = Slider("Bloom intensity", bloomIntensity, 0f, 3f);
            fog = Slider("Fog and haze", fog, 0f, 1f);
            GUILayout.Space(8);
            GUILayout.Label($"Debug · time {Hour:00.00}");
            forceTime = GUILayout.Toggle(forceTime, " Force time of day");
            if (forceTime) forcedHour = Slider("Hour", forcedHour, 0f, 24f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Clock +1 h")) clockOffsetHours += 1f;
            if (GUILayout.Button("Clock reset")) clockOffsetHours = 0f;
            if (GUILayout.Button("Reset save")) PlayerPrefs.DeleteAll();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        static float Slider(string label, float value, float min, float max)
        {
            GUILayout.Label($"{label}: {value:0.0}");
            return GUILayout.HorizontalSlider(value, min, max);
        }
    }
}
