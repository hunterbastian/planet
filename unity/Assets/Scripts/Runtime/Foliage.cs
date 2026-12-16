using System;
using System.Collections.Generic;
using UnityEngine;

namespace Untitled
{
    static class Foliage
    {
        static readonly Color[] Leaves = Palette(0x49873a, 0x66a737, 0x8dbd43, 0x6b9e30, 0xa4c94d);
        static readonly Color[] Shrubs = Palette(0x2c6337, 0x43782f, 0x5a883a, 0x4a752d);
        static readonly Color[] Grasses = Palette(0x6e953c, 0x8ba849, 0xaac05b, 0x5d8739, 0x3d6d35);
        static readonly Color[] Flowers = Palette(0xffffe8, 0xe9e9ba, 0xf4f2cc);
        static readonly Color[] PondFlowers = Palette(0xfa7b3d, 0xe6533d, 0xffd17a);
        static readonly Color[] Gravel = Palette(0xa98f6a, 0xc6b18f, 0x8f8b70, 0xd1c2a5);
        static readonly Color[] Boulders = Palette(0x46565b, 0x596b6c, 0x676a66, 0x424e54);

        static Color[] Palette(params uint[] values) { return Array.ConvertAll(values, UntitledBootstrap.Tint); }

        public static void Build(UntitledBootstrap game, IslandMap map, Material land, Material meadow, Material canopy)
        {
            var random = new System.Random(49838);
            var noise = new IslandNoise(0);
            var forest = new List<IslandPoint>();
            var wood = new IslandMesh();
            var crowns = new IslandMesh();
            var grass = new IslandMesh();
            var flowers = new IslandMesh();
            var shore = new IslandMesh();
            var pebbles = new IslandMesh();
            var tree = IslandMesh.Shape.Round(1, false);
            var detail = IslandMesh.Shape.Round(0, false);
            var rock = IslandMesh.Shape.Round(0, true);
            var tuft = IslandMesh.Shape.Grass();

            float Rand() => (float)random.NextDouble();
            Quaternion Turn() => Quaternion.Euler(0f, 360f * Rand(), 0f);
            Color Pick(Color[] palette) => palette[random.Next(palette.Length)];
            void Place(IslandMesh mesh, IslandMesh.Shape shape, float x, float y, float z, Vector3 scale, Color tint, float wind = 0f)
            {
                mesh.Stamp(shape, IslandSpace.World(x, y, z), Turn(), scale, tint, wind);
            }

            void Cluster(float x, float y, float z, float size, Color tint, int cards)
            {
                Vector3 center = IslandSpace.World(x, y, z);
                float start = Rand() * Mathf.PI * 2f;
                for (int j = 0; j < cards; j++)
                {
                    float a = start + j * 2.4f;
                    var outwards = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 right = Vector3.Cross(outwards, Vector3.up);
                    Vector3 up = Vector3.up * (0.22f + Rand() * 0.41f) + outwards * 0.73f;
                    float width = size * (0.56f + Rand() * 0.32f);
                    crowns.LeafCard(center + outwards * size * 0.34f + Vector3.up * (Rand() - 0.5f) * size * 0.58f,
                        right * width, up * width, tint * 0.58f, tint, 0.085f * size);
                }
            }

            for (int i = 0; i < 920 && forest.Count < 62; i++)
            {
                float x = (Rand() - 0.5f) * 41f, z = (Rand() - 0.5f) * 39f, y = map.Height(x, z);
                var point = new IslandPoint(x, z);
                if (y < 1.1f || y > 4.8f || map.Slope(x, z) > 0.63f || point.DistanceSquared(IslandMap.Spawn) < 24.01f
                    || noise.Sample(x * 0.12f + 11f, z * 0.12f) < 0.43f) continue;
                bool crowded = false;
                foreach (IslandPoint other in forest)
                    if (point.DistanceSquared(other) < 5.0625f) { crowded = true; break; }
                if (crowded) continue;
                float scale = 0.67f + Rand() * 0.72f;
                forest.Add(point);
                map.AddObstacle(new IslandObstacle(point, 0.25f * scale));
                Place(wood, detail, x, y + 0.78f * scale, z, new Vector3(0.17f, 0.92f, 0.17f) * scale, UntitledBootstrap.Tint(0x795a39));
                for (int j = 0; j < 11; j++)
                {
                    float angle = j * 2.4f;
                    float radius = (0.92f - j * 0.065f + Rand() * 0.22f) * scale;
                    float size = (0.64f + Rand() * 0.47f) * scale;
                    Color color = Pick(Leaves) * Mathf.Lerp(0.61f, 1f, j / 10f);
                    Cluster(x + Mathf.Cos(angle) * radius, y + (1.23f + j * 0.128f) * scale,
                        z + Mathf.Sin(angle) * radius, size, color, 8);
                }
            }

            for (int i = 0; i < 405; i++)
            {
                float x = (Rand() - 0.5f) * 40f, z = (Rand() - 0.5f) * 37f, y = map.Height(x, z);
                if (y < 1.03f || y > 4f || map.Slope(x, z) > 0.78f
                    || new IslandPoint(x, z).DistanceSquared(IslandMap.Spawn) < 5.76f
                    || noise.Sample(x * 0.33f, z * 0.34f) < 0.39f) continue;
                float size = 0.23f + Rand() * 0.26f;
                for (int j = 0; j < 4; j++)
                    Cluster(x + (Rand() - 0.5f) * size * 1.65f, y + size * (0.37f + Rand() * 0.56f),
                        z + (Rand() - 0.5f) * size * 1.65f, size, Pick(Shrubs), 5);
                if (Rand() < 0.31f)
                    for (int j = 0; j < 6; j++)
                    {
                        Vector2 offset = new Vector2(Rand() - 0.5f, Rand() - 0.5f) * size * 1.85f;
                        Place(flowers, detail, x + offset.x, y + size * (0.73f + Rand() * 0.34f), z + offset.y,
                            Vector3.one * (0.024f + Rand() * 0.023f), Pick(PondFlowers), 0.03f);
                    }
            }

            for (int i = 0; i < 19500; i++)
            {
                float x = (Rand() - 0.5f) * 43f, z = (Rand() - 0.5f) * 41f, y = map.Height(x, z);
                float edge = noise.Sample(x * 0.79f + 4f, z * 0.84f);
                if (y < 0.92f - 0.47f * edge || y > 4.65f || noise.Sample(x * 0.24f + 4f, z * 0.26f) < 0.29f || map.Slope(x, z) > 0.82f) continue;
                float size = 0.16f + Rand() * 0.22f;
                Place(grass, tuft, x, y - 0.018f, z, Vector3.one * size, Pick(Grasses), 0.10f * size);
                bool bank = IslandMap.PondDistance(x, z) < 1.43f;
                float patch = noise.Sample(x * 0.67f, z * 0.63f);
                if (Rand() >= (bank ? 0.30f + patch * 0.32f : 0.06f + 0.55f * patch * patch)) continue;
                float bloom = 0.035f + Rand() * 0.045f;
                float h = y + size * 0.42f;
                Color petal = Pick(bank ? PondFlowers : Flowers);
                for (int j = 0; j < 5; j++)
                {
                    float a = j * Mathf.PI * 0.4f;
                    Place(flowers, detail, x + Mathf.Cos(a) * bloom * 0.47f, h, z + Mathf.Sin(a) * bloom * 0.47f,
                        new Vector3(bloom * 0.42f, bloom * 0.18f, bloom * 0.42f), petal, 0.018f);
                }
                Place(flowers, detail, x, h + bloom * 0.1f, z, Vector3.one * bloom * 0.26f, UntitledBootstrap.Tint(0xe8ba56), 0.018f);
            }

            for (int i = 0; i < 680; i++)
            {
                float x = -9.2f + (Rand() - 0.5f) * 13f, z = 5f + (Rand() - 0.5f) * 14f, y = map.Height(x, z);
                if (IslandMap.PondDistance(x, z) > 1.14f || y < -0.19f || y > 0.68f || noise.Sample(x * 0.58f, z * 0.49f) < 0.42f) continue;
                float h = 0.36f + Rand() * 0.42f;
                Place(flowers, detail, x, y + h * 0.5f, z, new Vector3(0.027f, h * 0.52f, 0.027f), UntitledBootstrap.Tint(0x64833b), 0.024f);
                Place(flowers, detail, x, y + h, z, new Vector3(0.046f, h * 0.145f, 0.046f), UntitledBootstrap.Tint(0x825636), 0.024f);
                Place(grass, tuft, x, y, z, new Vector3(0.5f, h, 0.5f), UntitledBootstrap.Tint(0x698f46), 0.04f);
            }

            for (int i = 0; i < 950; i++)
            {
                float x = (Rand() - 0.5f) * 48f, z = (Rand() - 0.5f) * 45f, y = map.Height(x, z);
                if (y < -0.92f || y > 1.15f || IslandMap.PondDistance(x, z) < 0.87f) continue;
                if (y < -0.20f && noise.Sample(x * 0.32f + 3f, z * 0.31f) > 0.55f && Rand() < 0.31f)
                {
                    float size = 0.30f + Rand() * 0.76f;
                    shore.Stamp(rock, IslandSpace.World(x, y + size * 0.64f, z),
                        Quaternion.Euler(Rand() * 50f, Rand() * 360f, Rand() * 45f),
                        new Vector3(size, size * 0.73f, size * 0.76f), Pick(Boulders));
                }
                else if (y > 0.12f && Rand() < 0.62f)
                {
                    float t = Rand(), size = 0.07f + t * t * 0.32f;
                    Place(pebbles, tree, x, y + size * 0.22f, z, new Vector3(size, size * 0.6f, size * 0.78f), Pick(Gravel));
                }
            }

            game.Draw("Tree trunks", wood, land, true);
            game.Draw("Forest and shrubs", crowns, canopy, true);
            game.Draw("Meadow grass", grass, meadow, false);
            game.Draw("Wildflowers and cattails", flowers, meadow, false);
            game.Draw("Coastal rocks", shore, land, true);
            game.Draw("Beach pebbles", pebbles, land, false);
            ButterflyFlight.Build(game, map, land);
        }

        internal static Texture2D LeafTexture()
        {
            const int size = 192;
            var pixels = new Color32[size * size];
            var random = new System.Random(2713);
            float Rand() => (float)random.NextDouble();
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(183, 190, 153, 0);
            for (int i = 0; i < 122; i++)
            {
                float angle = Rand() * Mathf.PI * 2f, radius = Mathf.Sqrt(Rand()) * 72f;
                var center = new Vector2(size / 2f + radius * Mathf.Cos(angle), size / 2f + radius * 0.89f * Mathf.Sin(angle));
                float tilt = angle + (Rand() - 0.5f) * 3.6f;
                var forward = new Vector2(Mathf.Cos(tilt), Mathf.Sin(tilt));
                var side = new Vector2(-forward.y, forward.x);
                float length = 8f + Rand() * 13f, width = length * (0.31f + Rand() * 0.2f), tone = 0.56f + Rand() * 0.36f;
                for (int y = Mathf.Max(0, (int)(center.y - length)); y <= Mathf.Min(size - 1, (int)(center.y + length)); y++)
                for (int x = Mathf.Max(0, (int)(center.x - length)); x <= Mathf.Min(size - 1, (int)(center.x + length)); x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f) - center;
                    float u = Vector2.Dot(p, forward) / length, v = Vector2.Dot(p, side) / width;
                    float outline = Mathf.Pow(Mathf.Max(0f, 1f - u * u), 0.78f) * (0.89f + 0.11f * Mathf.Cos(u * 23f));
                    if (Mathf.Abs(v) >= outline) continue;
                    float value = tone + 0.11f * u - 0.12f * v + 0.09f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(v) * 11f));
                    byte shade = (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255);
                    pixels[y * size + x] = new Color32(shade, shade, (byte)(shade * 0.89f), 255);
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true) {
                name = "Leaf clusters", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
