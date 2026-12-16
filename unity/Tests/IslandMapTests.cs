using System;
using System.Collections.Generic;
using Untitled;

static class IslandMapTests
{
    static readonly IslandMap Map = new IslandMap();

    static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    static void Noise()
    {
        var first = new IslandNoise(17);
        var same = new IslandNoise(17);
        var different = new IslandNoise(18);
        float value = first.Fbm(3.47f, -2.8f, 4);
        Require(value >= 0 && value <= 1, "fBm stays normalized");
        Require(value == same.Fbm(3.47f, -2.8f, 4), "same seed repeats");
        Require(value != different.Fbm(3.47f, -2.8f, 4), "different seeds produce different noise");
        try { first.Fbm(0f, 0f, 0); }
        catch (ArgumentOutOfRangeException) { return; }
        throw new Exception("fBm should reject an empty octave count");
    }

    static void Terrain()
    {
        int minX = 28, minZ = 28, maxX = -28, maxZ = -28, land = 0;
        for (int z = -28; z <= 28; z++)
        for (int x = -28; x <= 28; x++)
        {
            if (Map.Height(x, z) <= 0f) continue;
            land++;
            minX = Math.Min(minX, x); minZ = Math.Min(minZ, z);
            maxX = Math.Max(maxX, x); maxZ = Math.Max(maxZ, z);
        }
        Require(land > 800 && maxX - minX <= 46 && maxZ - minZ <= 46, "island footprint is compact");
        Require(Map.Height(-4.3f, -13.4f) > 10f, "north ridge is tall");
        Require(Map.Height(-11, 5) < -0.5f, "west pond is submerged");
        Require(Map.Height(2, 6) > 1f && Map.CanStand(IslandMap.Spawn), "spawn is in the walkable meadow");
        Require(Map.Height(50, 50) == IslandMap.SeaFloor, "outside the map is open ocean");
        for (int i = 1; i < IslandMap.Segments; i += 12)
        {
            float x = IslandMap.SampleCoordinate(i), z = IslandMap.SampleCoordinate(IslandMap.Segments - i);
            Require(Math.Abs(Map.Height(x, z) - Map.HeightSample(i, IslandMap.Segments - i)) < 0.0001f,
                "sampling agrees with the terrain mesh");
        }
    }

    static void RouteMatches(IslandMap map, List<IslandPoint> route, IslandPoint target, int minWaypoints)
    {
        Require(route.Count >= minWaypoints, "route must include enough waypoints");
        Require(route[route.Count - 1].DistanceSquared(target) < 0.0001f, "route must reach its destination");
        IslandPoint previous = IslandMap.Spawn;
        foreach (IslandPoint point in route)
        {
            Require(map.CanStand(point) && map.CanCross(previous, point), "route must stay on safe ground");
            previous = point;
        }
    }

    static void Direct()
    {
        var target = new IslandPoint(4, 8);
        var route = Map.Route(IslandMap.Spawn, target);
        Require(route.Count == 1, "open ground takes a direct route");
        RouteMatches(Map, route, target, 1);
    }

    static void Pond()
    {
        var target = new IslandPoint(-16, 5);
        Require(Map.CanStand(target) && !Map.CanCross(IslandMap.Spawn, target), "pond crosses the direct line");
        RouteMatches(Map, Map.Route(IslandMap.Spawn, target), target, 2);
    }

    static void Blocked()
    {
        Require(Map.Route(IslandMap.Spawn, IslandMap.Spawn).Count == 0, "staying put requires no route");
        Require(Map.Route(IslandMap.Spawn, new IslandPoint(25, 25)).Count == 0, "ocean is unreachable");
        Require(Map.Route(IslandMap.Spawn, new IslandPoint(-11, 5)).Count == 0, "pond center is unreachable");
        Require(!Map.CanStand(new IslandPoint(-4, -9)), "steep cliffs are blocked");
    }

    static void Tree()
    {
        var map = new IslandMap();
        map.PrepareRoutes();
        var trunk = new IslandPoint(3, 7);
        map.AddObstacle(new IslandObstacle(trunk, 0.3f));
        var target = new IslandPoint(4, 8);
        Require(!map.CanStand(trunk) && !map.CanCross(IslandMap.Spawn, target), "tree blocks the direct route");
        RouteMatches(map, map.Route(IslandMap.Spawn, target), target, 2);
    }

    static int Main()
    {
        Action[] checks = { Noise, Terrain, Direct, Pond, Blocked, Tree };
        int passed = 0;
        foreach (Action check in checks)
        {
            try { check(); Console.WriteLine("PASS " + check.Method.Name); passed++; }
            catch (Exception error) { Console.Error.WriteLine("FAIL " + check.Method.Name + ": " + error.Message); }
        }
        Console.WriteLine("{0}/{1} Unity island core checks passed.", passed, checks.Length);
        return passed == checks.Length ? 0 : 1;
    }
}
