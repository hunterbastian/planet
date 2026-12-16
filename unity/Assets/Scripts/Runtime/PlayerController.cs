using System.Collections.Generic;
using UnityEngine;

namespace Untitled
{
    public sealed class PlayerController : MonoBehaviour
    {
        readonly List<IslandPoint> noPath = new List<IslandPoint>();
        readonly Transform[] shoes = new Transform[2], arms = new Transform[2], hands = new Transform[2];
        IslandMap map;
        IslandPoint position;
        MeshCollider ground;
        TopDownCamera view;
        Transform figure, torso, marker;
        MeshFilter markerFilter;
        IslandMesh.Shape body;
        UntitledBootstrap game;
        Material material;
        List<IslandPoint> path;
        int waypoint;
        float walked, arrival;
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
            body = IslandMesh.Shape.Round(1, false);
            path = noPath;
            position = IslandMap.Spawn;
            transform.position = IslandSpace.Ground(map, position);
            figure = host.Group("Explorer figure", transform);
            figure.localRotation = Quaternion.Euler(0, -30f, 0);
            torso = host.Group("Body and hat", figure);
            const uint moss = 0x285a52, skin = 0xf2b687, hat = 0xedb86b, trim = 0xb55341, boot = 0x362d3b;
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -0.14f : 0.14f;
                shoes[i] = Part(figure, "Boot", boot, x, 0.11f, 0.036f, 0.097f, 0.11f, 0.15f);
                arms[i] = Part(figure, "Sleeve", moss, x * 1.9f, 0.45f, 0f, 0.08f, 0.18f, 0.08f);
                hands[i] = Part(figure, "Hand", skin, x * 2.02f, 0.31f, 0f, 0.054f, 0.061f, 0.055f);
            }
            Part(torso, "Jacket", moss, 0, 0.43f, 0, 0.23f, 0.31f, 0.16f);
            Part(torso, "Backpack", 0xb86b45, 0, 0.44f, -0.185f, 0.17f, 0.22f, 0.12f);
            Part(torso, "Head", skin, 0, 0.78f, 0.035f, 0.178f, 0.18f, 0.17f);
            Part(torso, "Eye", boot, -0.061f, 0.79f, 0.187f, 0.016f, 0.019f, 0.012f);
            Part(torso, "Eye", boot, 0.061f, 0.79f, 0.187f, 0.016f, 0.019f, 0.012f);
            Part(torso, "Hat brim", hat, 0, 0.894f, 0.028f, 0.29f, 0.046f, 0.26f);
            Part(torso, "Hat band", trim, 0, 0.935f, 0.028f, 0.184f, 0.057f, 0.174f);
            Part(torso, "Hat crown", hat, 0, 0.99f, 0.028f, 0.172f, 0.102f, 0.165f);
            marker = host.Group("Walking destination", host.transform);
            RebuildMarker(position);
            marker.gameObject.SetActive(false);
        }

        Transform Part(Transform parent, string name, uint rgb, float x, float y, float z, float w, float h, float d)
        {
            var shape = new IslandMesh();
            shape.Stamp(body, Vector3.zero, Quaternion.identity, new Vector3(w, h, d), UntitledBootstrap.Tint(rgb));
            var part = game.Group(name, parent);
            part.localPosition = new Vector3(x, y, z);
            game.Attach(part, game.Keep(shape.Build(name)), material, true);
            return part;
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
            if (moved > 0.0001f)
            {
                walked += moved * 4.35f;
                var direction = new Vector3(before.X - position.X, 0, position.Z - before.Z);
                figure.localRotation = Quaternion.Slerp(figure.localRotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-dt * 16f));
            }
            float sway = moved > 0.0001f ? Mathf.Sin(walked) : 0f;
            for (int i = 0; i < 2; i++)
            {
                float swing = i == 0 ? sway : -sway;
                float x = i == 0 ? -0.14f : 0.14f;
                shoes[i].localPosition = new Vector3(x, 0.11f + Mathf.Max(0f, swing) * 0.10f, 0.036f + swing * 0.15f);
                arms[i].localPosition = new Vector3(x * 1.9f, 0.45f, -swing * 0.08f);
                hands[i].localPosition = new Vector3(x * 2.02f, 0.31f, -swing * 0.13f);
            }
            torso.localPosition = Vector3.up * (Mathf.Abs(sway) * 0.06f);
        }
    }
}
