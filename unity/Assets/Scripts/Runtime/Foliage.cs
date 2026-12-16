using System;
using System.Collections.Generic;
using UnityEngine;

namespace Untitled
{
    static class Foliage
    {
        static readonly Color[] Leaves = Palette(0x315e36, 0x4c7537, 0x58883d, 0x689442, 0x7c9f40, 0xa7b94e);
        static readonly Color[] Shrubs = Palette(0x446e3b, 0x5f8839, 0x79953f, 0x8ca548);
        static readonly Color[] Grasses = Palette(0x6e953c, 0x8ba849, 0xaac05b, 0x5d8739, 0x3d6d35);
        static readonly Color[] Flowers = Palette(0xffffe8, 0xe9e9ba, 0xf4f2cc);
        static readonly Color[] PondFlowers = Palette(0xfa7b3d, 0xe6533d, 0xffd17a);
        static readonly Color[] Gravel = Palette(0xa98f6a, 0xc6b18f, 0x8f8b70, 0xd1c2a5);
        static readonly Color[] Boulders = Palette(0x46565b, 0x596b6c, 0x676a66, 0x424e54);

        static Color[] Palette(params uint[] values) { return Array.ConvertAll(values, UntitledBootstrap.Tint); }

        public static void Build(UntitledBootstrap game, IslandMap map, Material land, Material meadow)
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
                for (int j = 0; j < 8; j++)
                {
                    float angle = j * 2.4f, radius = j == 7 ? 0f : (0.53f + Rand() * 0.43f) * scale;
                    float size = (0.64f + Rand() * 0.48f) * scale;
                    Place(crowns, tree, x + Mathf.Cos(angle) * radius, y + (1.40f + j * 0.14f) * scale, z + Mathf.Sin(angle) * radius,
                        new Vector3(size, size * (0.77f + Rand() * 0.27f), size * (0.80f + Rand() * 0.3f)),
                        j == 7 ? Leaves[5] : Leaves[(j + random.Next(3)) % 5], 0.055f * size);
                }
            }

            for (int i = 0; i < 405; i++)
            {
                float x = (Rand() - 0.5f) * 40f, z = (Rand() - 0.5f) * 37f, y = map.Height(x, z);
                if (y < 1.03f || y > 4f || map.Slope(x, z) > 0.78f
                    || new IslandPoint(x, z).DistanceSquared(IslandMap.Spawn) < 5.76f
                    || noise.Sample(x * 0.33f, z * 0.34f) < 0.39f) continue;
                float size = 0.23f + Rand() * 0.26f;
                for (int j = 0; j < 3; j++)
                    Place(crowns, detail, x + (Rand() - 0.5f) * size * 1.9f, y + size * (0.48f + Rand() * 0.58f),
                        z + (Rand() - 0.5f) * size * 1.9f, new Vector3(size, size * 0.75f, size), Pick(Shrubs), 0.035f);
            }

            for (int i = 0; i < 11600; i++)
            {
                float x = (Rand() - 0.5f) * 43f, z = (Rand() - 0.5f) * 41f, y = map.Height(x, z);
                if (y < 0.84f || y > 4.65f || noise.Sample(x * 0.24f + 4f, z * 0.26f) < 0.27f || map.Slope(x, z) > 0.82f) continue;
                float size = 0.16f + Rand() * 0.22f;
                Place(grass, tuft, x, y - 0.018f, z, Vector3.one * size, Pick(Grasses), 0.10f * size);
                bool bank = IslandMap.PondDistance(x, z) < 1.32f;
                if (Rand() >= (bank ? 0.27f : 0.076f)) continue;
                float bloom = 0.035f + Rand() * 0.045f;
                Place(flowers, detail, x, y + size * 0.52f, z, new Vector3(bloom, 0.56f * bloom, bloom), Pick(bank ? PondFlowers : Flowers), 0.032f);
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
            game.Draw("Forest and shrubs", crowns, meadow, true);
            game.Draw("Meadow grass", grass, meadow, false);
            game.Draw("Wildflowers and cattails", flowers, meadow, false);
            game.Draw("Coastal rocks", shore, land, true);
            game.Draw("Beach pebbles", pebbles, land, false);
            ButterflyFlight.Build(game, map, land);
        }
    }
}
