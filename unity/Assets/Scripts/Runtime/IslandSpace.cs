using UnityEngine;

namespace Untitled
{
    static class IslandSpace
    {
        public static Vector3 World(float x, float y, float z) { return new Vector3(-x, y, z); }
        public static IslandPoint Point(Vector3 world) { return new IslandPoint(-world.x, world.z); }
        public static Vector3 Ground(IslandMap map, IslandPoint point, float lift = 0f)
        {
            return World(point.X, map.Height(point.X, point.Z) + lift, point.Z);
        }
    }
}
