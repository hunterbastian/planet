using System.Collections.Generic;
using UnityEngine;

namespace Untitled
{
    public sealed class PlayerController : MonoBehaviour
    {
        readonly List<IslandPoint> noPath = new List<IslandPoint>();
        IslandMap map;
        IslandPoint position;
        MeshCollider ground;
        TopDownCamera view;
        Transform blob, marker;
        MeshFilter markerFilter;
        UntitledBootstrap game;
        Material material;
        List<IslandPoint> path;
        int waypoint;
        float rollPhase, bounce, arrival;
        int finger = -1;
        bool tracking;
        Vector2 pointer;

        internal void Initialize(UntitledBootstrap host, IslandMap island, MeshCollider collider, TopDownCamera camera, Material palette)
        {
            game = host;
            map = island;
            ground = collider;
            view = camera;
            material = palette;
            path = noPath;
            position = IslandMap.Spawn;
            transform.position = IslandSpace.Ground(map, position);
            blob = host.Group("Squishy body", transform);
            blob.localRotation = Quaternion.Euler(0, -18f, 0);
            Part("Blob body", IslandMesh.Shape.Round(3, false), 0xffa387,
                new Vector3(0, 0.35f, 0), new Vector3(0.46f, 0.36f, 0.41f), true);
            var eye = IslandMesh.Shape.Round(1, false);
            var eyeSize = new Vector3(0.044f, 0.055f, 0.034f);
            Part("Left eye", eye, 0x26283a, new Vector3(-0.125f, 0.50f, 0.353f), eyeSize, false);
            Part("Right eye", eye, 0x26283a, new Vector3(0.125f, 0.50f, 0.353f), eyeSize, false);
            marker = host.Group("Walking destination", host.transform);
            RebuildMarker(position);
            marker.gameObject.SetActive(false);
        }

        void Part(string name, IslandMesh.Shape source, uint rgb, Vector3 center, Vector3 size, bool castsShadow)
        {
            var shape = new IslandMesh();
            shape.Stamp(source, center, Quaternion.identity, size, UntitledBootstrap.Tint(rgb));
            game.Attach(game.Group(name, blob), game.Keep(shape.Build(name)), material, castsShadow);
        }

        void RebuildMarker(IslandPoint destination)
        {
            const int sides = 40;
            var shape = new IslandMesh();
            Color color = UntitledBootstrap.Tint(0xffedb6);
            marker.position = IslandSpace.Ground(map, destination);
            for (int i = 0; i < sides; i++)
            {
                float turn = Mathf.PI * 2f * i / sides;
                for (int j = 0; j < 2; j++)
                {
                    float radius = j == 0 ? 0.36f : 0.42f;
                    var point = new IslandPoint(destination.X + Mathf.Cos(turn) * radius, destination.Z + Mathf.Sin(turn) * radius);
                    shape.Vertex(IslandSpace.Ground(map, point, 0.045f) - marker.position, Vector3.up, color);
                }
                int a = i * 2, b = ((i + 1) % sides) * 2;
                shape.Triangle(a, a + 1, b + 1);
                shape.Triangle(a, b + 1, b);
            }
            Mesh mesh = shape.Build("Ground ring");
            if (markerFilter == null)
            {
                game.Attach(marker, game.Keep(mesh), material, false, false);
                markerFilter = marker.GetComponent<MeshFilter>();
            }
            else
            {
                Mesh previous = markerFilter.sharedMesh;
                previous.Clear();
                previous.SetVertices(mesh.vertices);
                previous.SetTriangles(mesh.triangles, 0);
                previous.SetColors(mesh.colors);
                previous.SetNormals(mesh.normals);
                previous.RecalculateBounds();
                Destroy(mesh);
            }
        }

        void Tap(Vector2 point)
        {
            Ray ray = view.Camera.ScreenPointToRay(point);
            if (!ground.Raycast(ray, out RaycastHit hit, view.Camera.farClipPlane) || hit.point.y < 0) return;
            path = map.Route(position, IslandSpace.Point(hit.point));
            waypoint = 0;
            SetMarker(path.Count > 0);
            if (path.Count > 0) RebuildMarker(path[path.Count - 1]);
        }

        void SetMarker(bool visible)
        {
            marker.gameObject.SetActive(visible);
            arrival = visible ? 0.50f : 0f;
        }

        void ReadPointer()
        {
            if (Input.touchCount > 0)
            {
                if (Input.touchCount != 1) { finger = -1; tracking = false; return; }
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    finger = touch.fingerId;
                    tracking = !UntitledBootstrap.OverZoomButton(touch.position);
                    pointer = touch.position;
                }
                if (touch.fingerId != finger) return;
                if ((touch.position - pointer).sqrMagnitude > 144f) tracking = false;
                if (touch.phase == TouchPhase.Ended && tracking && !UntitledBootstrap.OverZoomButton(touch.position)) Tap(touch.position);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) { tracking = false; finger = -1; }
                return;
            }
            if (Application.isMobilePlatform) return;
            Vector2 mouse = Input.mousePosition;
            if (Input.GetMouseButtonDown(0))
            {
                tracking = !UntitledBootstrap.OverZoomButton(mouse);
                pointer = mouse;
            }
            if ((mouse - pointer).sqrMagnitude > 64f) tracking = false;
            if (Input.GetMouseButtonUp(0))
            {
                if (tracking && !UntitledBootstrap.OverZoomButton(mouse)) Tap(mouse);
                tracking = false;
            }
        }

        void Update()
        {
            if (map == null) return;
            ReadPointer();
            float dt = Mathf.Min(Time.deltaTime, 0.05f), speed = 5.35f * dt;
            IslandPoint before = position;
            float dx = Key(KeyCode.D, KeyCode.RightArrow) - Key(KeyCode.A, KeyCode.LeftArrow);
            float dz = Key(KeyCode.S, KeyCode.DownArrow) - Key(KeyCode.W, KeyCode.UpArrow);
            if (dx != 0 || dz != 0)
            {
                path = noPath;
                waypoint = 0;
                SetMarker(false);
                float gain = speed / Mathf.Sqrt(dx * dx + dz * dz);
                var next = new IslandPoint(position.X + dx * gain, position.Z + dz * gain);
                if (map.CanCross(position, next)) position = next;
                else
                {
                    var horizontal = new IslandPoint(next.X, position.Z);
                    var vertical = new IslandPoint(position.X, next.Z);
                    if (map.CanCross(position, horizontal)) position = horizontal;
                    else if (map.CanCross(position, vertical)) position = vertical;
                }
            }
            else
            {
                while (waypoint < path.Count && speed > 0f)
                {
                    IslandPoint next = path[waypoint];
                    float length = Mathf.Sqrt(position.DistanceSquared(next));
                    if (length <= speed)
                    {
                        position = next;
                        speed -= length;
                        waypoint++;
                    }
                    else
                    {
                        position = IslandPoint.Between(position, next, speed / length);
                        speed = 0f;
                    }
                }
                if (waypoint == path.Count && arrival > 0f)
                {
                    arrival -= dt;
                    if (arrival <= 0f) SetMarker(false);
                }
            }
            transform.position = IslandSpace.Ground(map, position);
            Animate(before, dt);
        }

        static int Key(KeyCode a, KeyCode b) { return Input.GetKey(a) || Input.GetKey(b) ? 1 : 0; }

        void Animate(IslandPoint before, float dt)
        {
            float moved = Mathf.Sqrt(before.DistanceSquared(position));
            bool moving = moved > 0.0001f;
            if (moving)
            {
                rollPhase = Mathf.Repeat(rollPhase + moved * 4.35f, Mathf.PI * 2f);
                var direction = new Vector3(before.X - position.X, 0, position.Z - before.Z);
                blob.localRotation = Quaternion.Slerp(blob.localRotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-dt * 16f));
            }
            bounce = Mathf.Lerp(bounce, moving ? 1f : 0f, 1f - Mathf.Exp(-dt * 13f));
            float lift = (0.5f - 0.5f * Mathf.Cos(rollPhase)) * bounce;
            float stretch = 1f + lift * 0.16f - bounce * 0.08f;
            float spread = 1f / Mathf.Sqrt(stretch);
            blob.localScale = new Vector3(spread, stretch, spread);
            blob.localPosition = Vector3.up * (lift * 0.085f);
        }
    }
}
