using UnityEngine;

namespace Untitled
{
    public sealed class ButterflyFlight : MonoBehaviour
    {
        IslandMap map;
        IslandPoint center;
        int index;
        Transform left, right;

        internal static void Build(UntitledBootstrap game, IslandMap map, Material material)
        {
            var centers = new[] { new IslandPoint(-5.2f, 7.2f), new IslandPoint(-10, 10.3f), new IslandPoint(3.1f, 5),
                new IslandPoint(8.2f, 1), new IslandPoint(5.8f, 10.8f) };
            uint[] colors = { 0xffcb52, 0xfff2cf, 0xffa05d, 0xfcf1c6, 0xffce63 };
            for (int i = 0; i < centers.Length; i++)
            {
                var body = game.Group("Butterfly", game.transform);
                var flight = body.gameObject.AddComponent<ButterflyFlight>();
                flight.map = map;
                flight.center = centers[i];
                flight.index = i;
                flight.left = game.Group("Left wing", body);
                flight.right = game.Group("Right wing", body);
                game.Attach(flight.left, Wing(game, -1, colors[i]), material, false, false);
                game.Attach(flight.right, Wing(game, 1, colors[i]), material, false, false);
                flight.Update();
            }
        }

        static Mesh Wing(UntitledBootstrap game, int sign, uint tint)
        {
            var shape = new IslandMesh();
            Color color = UntitledBootstrap.Tint(tint);
            var outline = new[] { new Vector2(0, 0), new Vector2(0.16f, 0.17f), new Vector2(0.26f, 0.14f),
                new Vector2(0.24f, 0.045f), new Vector2(0.17f, 0.01f), new Vector2(0.21f, -0.093f),
                new Vector2(0.11f, -0.115f), new Vector2(0, -0.045f) };
            shape.Vertex(new Vector3(sign * 0.08f, 0, 0.015f), Vector3.up, color);
            foreach (Vector2 v in outline) shape.Vertex(new Vector3(sign * v.x, 0, v.y), Vector3.up, color);
            for (int i = 0; i < outline.Length; i++)
            {
                int a = i + 1, b = (i + 1) % outline.Length + 1;
                shape.Triangle(0, a, b);
                shape.Triangle(0, b, a);
            }
            return game.Keep(shape.Build("Butterfly wing"));
        }

        void Update()
        {
            if (map == null) return;
            float t = Time.time, phase = t * (0.68f + index * 0.1f) + index * 2.1f;
            float x = center.X + Mathf.Cos(phase) * 1.18f, z = center.Z + Mathf.Sin(phase * 1.4f) * 0.84f;
            transform.position = IslandSpace.World(x, Mathf.Max(0, map.Height(x, z)) + 0.8f + 0.34f * Mathf.Sin(phase * 2.6f), z);
            transform.rotation = Quaternion.Euler(11f, phase * Mathf.Rad2Deg, 0f);
            float flap = Mathf.Sin(t * 21f + index) * 50f;
            left.localRotation = Quaternion.Euler(0f, 0f, -flap);
            right.localRotation = Quaternion.Euler(0f, 0f, flap);
        }
    }
}
