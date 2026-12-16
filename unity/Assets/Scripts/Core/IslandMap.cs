using System;
using System.Collections.Generic;
using static Untitled.IslandNoise;

namespace Untitled
{
    public struct IslandPoint
    {
        public readonly float X;
        public readonly float Z;

        public IslandPoint(float x, float z)
        {
            X = x;
            Z = z;
        }

        public float DistanceSquared(IslandPoint other)
        {
            float x = X - other.X, z = Z - other.Z;
            return x * x + z * z;
        }

        public static IslandPoint Between(IslandPoint a, IslandPoint b, float t)
        {
            return new IslandPoint(Lerp(a.X, b.X, t), Lerp(a.Z, b.Z, t));
        }
    }

    public struct IslandObstacle
    {
        public readonly IslandPoint Center;
        public readonly float Radius;

        public IslandObstacle(IslandPoint center, float radius)
        {
            Center = center;
            Radius = radius;
        }
    }

    public sealed class IslandMap
    {
        public const int Segments = 192;
        public const float Size = 56f;
        public const float SeaFloor = -4.1f;
        public static readonly IslandPoint Spawn = new IslandPoint(2f, 6f);

        const int Samples = Segments + 1;
        const float CellSize = 0.5f;
        const int Extent = 24;
        const int GridWidth = 97;
        const int CellCount = GridWidth * GridWidth;
        const float MaxSlope = 0.93f;
        const float MinGround = 0.09f;
        const float Clearance = 0.22f;

        static readonly float[,] Peaks = {
            { -11.5f, -10f, 7.1f, 6.6f, 7.8f }, { -4.3f, -13.4f, 6.6f, 6.8f, 11.4f },
            { 2f, -12.6f, 8.2f, 6.7f, 8.8f }, { 9.2f, -9.8f, 7.5f, 6.5f, 7f }
        };

        readonly IslandNoise noise;
        readonly float[] elevations = new float[Samples * Samples];
        readonly List<IslandObstacle> obstacles = new List<IslandObstacle>();
        byte[] links;

        public IslandMap(int seed = 0)
        {
            noise = new IslandNoise(seed);
            for (int z = 0; z < Samples; z++)
            for (int x = 0; x < Samples; x++)
                elevations[z * Samples + x] = Generate(SampleCoordinate(x), SampleCoordinate(z));
        }

        public static float SampleCoordinate(int index) { return index * (Size / Segments) - Size / 2f; }
        public float HeightSample(int x, int z) { return elevations[z * Samples + x]; }

        static float Hypot(float x, float z) { return (float)Math.Sqrt(x * x + z * z); }

        public static float PondDistance(float x, float z)
        {
            return Hypot((x + 9.2f + 2.2f * (float)Math.Sin((z - 2f) * 0.44f)) / 3.25f, (z - 5f) / 5.6f);
        }

        float Generate(float x, float z)
        {
            double a = Math.Atan2(z, x);
            float edge = (float)(1.0 + 0.095 * Math.Sin(3 * a + 0.8) + 0.065 * Math.Cos(5 * a - 0.6)
                + 0.026 * Math.Sin(9 * a + 1.2));
            float coast = edge - Hypot(x / 21f, z / 19.3f) + (noise.Sample(x / 4.5f, z / 4.5f) - 0.5f) * 0.085f;
            float floor = Math.Max(SeaFloor, coast * (coast < 0f ? 13f : 8f) - 0.10f);
            float rolling = floor < 0f ? floor : Math.Min(floor, 2.2f) + Smooth(0.06f, 0.38f, coast)
                * (1.65f * noise.Sample(x * 0.13f + 4f, z * 0.15f) + 0.15f * noise.Sample(x * 0.6f, z * 0.55f));
            float ridge = 0f;
            if (z < -1f)
            {
                for (int i = 0; i < Peaks.GetLength(0); i++)
                {
                    float r = Hypot((x - Peaks[i, 0]) / Peaks[i, 2], (z - Peaks[i, 1]) / Peaks[i, 3]);
                    ridge = Math.Max(ridge, (1f - Smooth(0.01f, 1.25f, r)) * Peaks[i, 4]);
                }
            }
            float crags = (noise.Sample(x * 0.62f, z * 0.53f) - 0.5f) * 3f
                + (noise.Fbm(x * 1.4f, z * 1.1f, 2) - 0.5f) * 1.05f
                + (noise.Sample(x * 0.26f, z * 0.34f) - 0.5f) * 1.6f;
            float pond = PondDistance(x, z) + (noise.Sample(x * 0.64f, z * 0.56f) - 0.5f) * 0.20f;
            float basin = -1.42f + 4.9f * Smooth(0.24f, 1.5f, pond);
            return Math.Min(rolling + (ridge + crags * Smooth(0f, 3f, ridge)) * Smooth(-0.06f, 0.23f, coast),
                basin + 20f * Smooth(1.35f, 1.85f, pond));
        }

        public float Height(float x, float z)
        {
            float u = (x / Size + 0.5f) * Segments, v = (z / Size + 0.5f) * Segments;
            if (u < 0f || u >= Segments || v < 0f || v >= Segments) return SeaFloor;
            int a = (int)u, b = (int)v;
            float dx = u - a, dz = v - b;
            float p = HeightSample(a, b), q = HeightSample(a + 1, b);
            float r = HeightSample(a, b + 1), s = HeightSample(a + 1, b + 1);
            return dx + dz <= 1f ? p + dx * (q - p) + dz * (r - p)
                : s + (1f - dx) * (r - s) + (1f - dz) * (q - s);
        }

        public float Slope(float x, float z)
        {
            const float delta = 0.23f;
            return Hypot(Height(x + delta, z) - Height(x - delta, z), Height(x, z + delta) - Height(x, z - delta)) / (2f * delta);
        }

        public void AddObstacle(IslandObstacle obstacle)
        {
            obstacles.Add(obstacle);
            links = null;
        }

        public bool CanStand(IslandPoint p)
        {
            if (Math.Abs(p.X) > Extent || Math.Abs(p.Z) > Extent || Height(p.X, p.Z) < MinGround || Slope(p.X, p.Z) >= MaxSlope)
                return false;
            foreach (IslandObstacle obstacle in obstacles)
            {
                float radius = obstacle.Radius + Clearance;
                if (p.DistanceSquared(obstacle.Center) < radius * radius) return false;
            }
            return true;
        }

        public bool CanCross(IslandPoint from, IslandPoint to)
        {
            int samples = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(from.DistanceSquared(to)) / 0.16));
            for (int i = 1; i <= samples; i++)
                if (!CanStand(IslandPoint.Between(from, to, (float)i / samples))) return false;
            return true;
        }

        static IslandPoint CellPoint(int id)
        {
            return new IslandPoint(id % GridWidth * CellSize - Extent, id / GridWidth * CellSize - Extent);
        }

        static int Neighbor(int id, int direction)
        {
            int index = direction < 4 ? direction : direction + 1;
            int x = id % GridWidth + index % 3 - 1;
            int z = id / GridWidth + index / 3 - 1;
            return x < 0 || x >= GridWidth || z < 0 || z >= GridWidth ? -1 : z * GridWidth + x;
        }

        public void PrepareRoutes()
        {
            if (links != null) return;
            links = new byte[CellCount];
            var open = new bool[CellCount];
            for (int cell = 0; cell < CellCount; cell++) open[cell] = CanStand(CellPoint(cell));
            for (int cell = 0; cell < CellCount; cell++)
            {
                if (!open[cell]) continue;
                IslandPoint start = CellPoint(cell);
                for (int d = 4; d < 8; d++)
                {
                    int next = Neighbor(cell, d);
                    if (next >= 0 && open[next] && CanCross(start, CellPoint(next)))
                    {
                        links[cell] |= (byte)(1 << d);
                        links[next] |= (byte)(1 << (7 - d));
                    }
                }
            }
        }

        int Nearby(IslandPoint p, bool connect)
        {
            int ix = (int)Math.Round((p.X + Extent) / CellSize);
            int iz = (int)Math.Round((p.Z + Extent) / CellSize);
            int nearest = -1;
            float best = 0.94f * 0.94f;
            for (int z = Math.Max(0, iz - 2); z <= Math.Min(GridWidth - 1, iz + 2); z++)
            for (int x = Math.Max(0, ix - 2); x <= Math.Min(GridWidth - 1, ix + 2); x++)
            {
                int id = z * GridWidth + x;
                if (links[id] == 0) continue;
                IslandPoint candidate = CellPoint(id);
                float distance = p.DistanceSquared(candidate);
                if (distance >= best || (connect && !CanCross(p, candidate))) continue;
                nearest = id;
                best = distance;
            }
            return nearest;
        }

        public List<IslandPoint> Route(IslandPoint from, IslandPoint to)
        {
            var result = new List<IslandPoint>();
            if (from.DistanceSquared(to) < 0.05f * 0.05f || !CanStand(from)
                || Math.Abs(to.X) > Extent + 1 || Math.Abs(to.Z) > Extent + 1) return result;
            if (CanCross(from, to))
            {
                result.Add(to);
                return result;
            }
            PrepareRoutes();
            int start = Nearby(from, true), end = Nearby(to, false);
            if (start < 0 || end < 0) return result;
            var costs = new float[CellCount];
            var parents = new int[CellCount];
            for (int i = 0; i < CellCount; i++) costs[i] = float.PositiveInfinity;
            costs[start] = 0f;
            parents[start] = -1;
            var queue = new HashSet<int> { start };
            IslandPoint destination = CellPoint(end);
            while (queue.Count > 0)
            {
                int current = -1;
                float best = float.PositiveInfinity;
                foreach (int candidate in queue)
                {
                    float score = costs[candidate] + (float)Math.Sqrt(CellPoint(candidate).DistanceSquared(destination));
                    if (score >= best) continue;
                    current = candidate;
                    best = score;
                }
                if (current == end)
                {
                    var path = new List<IslandPoint>();
                    for (int i = end; i != -1; i = parents[i]) path.Add(CellPoint(i));
                    path.Reverse();
                    if (CanCross(destination, to)) path.Add(to);
                    IslandPoint previous = from;
                    for (int i = 0; i < path.Count;)
                    {
                        int j = path.Count - 1;
                        while (j > i && !CanCross(previous, path[j])) j--;
                        previous = path[j];
                        result.Add(previous);
                        i = j + 1;
                    }
                    return result;
                }
                queue.Remove(current);
                for (int d = 0; d < 8; d++)
                {
                    if ((links[current] & (1 << d)) == 0) continue;
                    int next = Neighbor(current, d);
                    float cost = costs[current] + ((d == 3 || d == 4 || d == 1 || d == 6) ? CellSize : CellSize * 1.41421356f);
                    if (cost + 0.00001f >= costs[next]) continue;
                    parents[next] = current;
                    costs[next] = cost;
                    queue.Add(next);
                }
            }
            return result;
        }
    }
}
