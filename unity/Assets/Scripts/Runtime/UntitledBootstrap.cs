using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Untitled.IslandNoise;

namespace Untitled
{
    public sealed class UntitledBootstrap : MonoBehaviour
    {
        [SerializeField] Camera islandCamera;
        [SerializeField] Light sun;
        [SerializeField] Shader terrainShader;
        [SerializeField] Shader waterShader;

        readonly List<Object> assets = new List<Object>();
        TopDownCamera view;
        GUIStyle title, eyebrow, subtitle, hint, button;

        internal T Keep<T>(T value) where T : Object
        {
            assets.Add(value);
            return value;
        }

        internal static Color Tint(uint rgb)
        {
            var color = new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
            return QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
        }

        internal Transform Group(string name, Transform parent)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        internal MeshRenderer Attach(Transform parent, Mesh mesh, Material material, bool shadow, bool receive = true)
        {
            parent.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = parent.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.receiveShadows = receive;
            return renderer;
        }

        internal MeshRenderer Draw(string name, IslandMesh mesh, Material material, bool shadow, bool normals = false)
        {
            return Attach(Group(name, transform), Keep(mesh.Build(name, normals)), material, shadow);
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 120f;
            QualitySettings.shadowResolution = Application.isMobilePlatform ? ShadowResolution.Medium : ShadowResolution.High;
            QualitySettings.shadowCascades = 0;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.56f, 0.60f, 0.64f);
            RenderSettings.sun = sun;

            var map = new IslandMap();
            var land = Keep(new Material(terrainShader) { name = "Island colors" });
            var meadow = Keep(new Material(terrainShader) { name = "Breeze" });
            meadow.SetFloat("_Wind", 1f);
            var sea = Keep(new Material(waterShader) { name = "Animated shallows" });
            MeshCollider ground = BuildTerrain(map, land, sea);
            Foliage.Build(this, map, land, meadow);
            map.PrepareRoutes();

            view = islandCamera.gameObject.AddComponent<TopDownCamera>();
            view.Initialize(islandCamera);
            var player = Group("Blob player", transform).gameObject.AddComponent<PlayerController>();
            player.Initialize(this, map, ground, view, land);
            view.Follow(player.transform);
        }

        MeshCollider BuildTerrain(IslandMap map, Material land, Material sea)
        {
            var mesh = new IslandMesh();
            const int width = IslandMap.Segments + 1;
            var depth = new Color32[width * width];
            var noise = new IslandNoise(0);
            Color sand = Tint(0xe8ca8a), seabed = Tint(0x679f92), grass = Tint(0x57813a), lightGrass = Tint(0x99b950);
            Color rock = Tint(0x41454e), lightRock = Tint(0x7d7a75);
            for (int z = 0; z < width; z++)
            for (int x = 0; x < width; x++)
            {
                float px = IslandMap.SampleCoordinate(x), pz = IslandMap.SampleCoordinate(z), y = map.HeightSample(x, z);
                float detail = noise.Sample(px * 1.5f, pz * 1.5f), patch = noise.Sample(px * 0.22f, pz * 0.19f);
                float grassy = Smooth(0.45f, 1.35f, y + (detail - 0.5f) * 0.28f);
                float rocky = Smooth(4.1f, 7f, y + (patch - 0.5f) * 1.6f)
                    + (1 - Smooth(4.1f, 7f, y)) * Smooth(0.8f, 1.5f, map.Slope(px, pz)) * Smooth(2.4f, 4.5f, y) * 0.75f;
                float grain = 0.5f + 0.5f * Mathf.Sin(y * 3.9f + px * 0.57f + pz * 0.39f + patch * 3.2f);
                Color color = Color.Lerp(grass, lightGrass, 0.12f + patch * 0.85f + detail * 0.12f);
                color = Color.Lerp(sand, color, grassy);
                color = Color.Lerp(color, Color.Lerp(rock, lightRock, detail * 0.39f + grain * 0.36f), rocky);
                color = Color.Lerp(color, seabed, Smooth(0.05f, 3f, -y)) * (0.88f + detail * 0.22f);
                mesh.Vertex(IslandSpace.World(px, y, pz), Vector3.up, color);
                byte value = (byte)Mathf.RoundToInt(Mathf.Clamp01((y + 4.2f) / 8.4f) * 255f);
                depth[z * width + x] = new Color32(value, value, value, 255);
            }
            for (int z = 0; z < IslandMap.Segments; z++)
            for (int x = 0; x < IslandMap.Segments; x++)
            {
                int i = z * width + x;
                mesh.Triangle(i, i + 1, i + width);
                mesh.Triangle(i + 1, i + width + 1, i + width);
            }
            var landRenderer = Draw("Island terrain", mesh, land, true, true);
            var collider = landRenderer.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = landRenderer.GetComponent<MeshFilter>().sharedMesh;

            var texture = Keep(new Texture2D(width, width, TextureFormat.RGBA32, false, true) {
                name = "Island depth", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            });
            texture.SetPixels32(depth);
            texture.Apply(false, true);
            sea.SetTexture("_Heights", texture);
            sea.SetVector("_MapSize", new Vector4(IslandMap.Size, width, 0f, 0f));
            var water = new IslandMesh();
            water.Vertex(new Vector3(200, 0, -200), Vector3.up, Color.white);
            water.Vertex(new Vector3(-200, 0, -200), Vector3.up, Color.white);
            water.Vertex(new Vector3(200, 0, 200), Vector3.up, Color.white);
            water.Vertex(new Vector3(-200, 0, 200), Vector3.up, Color.white);
            water.Triangle(0, 1, 2);
            water.Triangle(1, 3, 2);
            Draw("Ocean and pond", water, sea, false).receiveShadows = false;
            return collider;
        }

        void OnGUI()
        {
            if (view == null) return;
            if (title == null)
            {
                Color ink = new Color(1f, 0.96f, 0.84f);
                title = Label(43, FontStyle.Normal, ink);
                eyebrow = Label(11, FontStyle.Bold, ink);
                subtitle = Label(13, FontStyle.Italic, ink);
                hint = Label(12, FontStyle.Normal, ink);
                button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
            }
            float scale = HudScale;
            Rect safe = Screen.safeArea;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.xMin, Screen.height - safe.yMax, 0), Quaternion.identity, Vector3.one * scale);
            float width = safe.width / scale, height = safe.height / scale;
            GUI.Label(new Rect(22, 17, 155, 18), "·  FIELD NOTES  01", eyebrow);
            GUI.Label(new Rect(20, 29, 180, 50), "planet", title);
            if (height >= 375) GUI.Label(new Rect(23, 83, 180, 20), "a small island to wander", subtitle);
            GUI.Label(new Rect(23, height - 43, Mathf.Max(0, width - 125), 25),
                Application.isMobilePlatform ? "Tap to walk   ·   Pinch to zoom" : "WASD / arrows   ·   Click to walk   ·   Scroll to zoom", hint);
            if (GUI.Button(new Rect(width - 88, height - 56, 68, 44), view.IsZoomed ? "Island" : "Zoom", button)) view.ToggleZoom();
            GUI.matrix = Matrix4x4.identity;
        }

        static float HudScale { get { return Mathf.Clamp(Screen.height / 680f, 0.8f, 2f); } }

        internal static bool OverZoomButton(Vector2 point)
        {
            Rect safe = Screen.safeArea;
            float scale = HudScale;
            return new Rect(safe.xMax - 88f * scale, safe.yMin + 12f * scale, 68f * scale, 44f * scale).Contains(point);
        }

        static GUIStyle Label(int size, FontStyle style, Color color)
        {
            var label = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = style };
            label.normal.textColor = color;
            return label;
        }

        void OnDestroy()
        {
            foreach (Object asset in assets) if (asset != null) Destroy(asset);
        }
    }
}
