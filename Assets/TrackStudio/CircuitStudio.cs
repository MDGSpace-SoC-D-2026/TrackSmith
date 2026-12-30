using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrackSmith.Studio
{
    [RequireComponent(typeof(Camera))]
    public sealed class CircuitStudio : MonoBehaviour
    {
        [SerializeField] CarControlScript car;
        [SerializeField] Material surface;
        [SerializeField, Range(0.1f, 3f)] float roadThickness = 0.6f;
        [SerializeField, Range(0.55f, 1.5f)] float barrierHeight = 0.6f;
        [SerializeField, Range(0.15f, 1f)] float barrierThickness = 0.5f;
        Vector3 builtDimensions;
        Vector3 Dimensions => new Vector3(roadThickness, barrierHeight, barrierThickness);
        readonly List<Knot> points = new List<Knot>();
        readonly List<Layout> undo = new List<Layout>(), redo = new List<Layout>();
        readonly StudioHud hud = new StudioHud();
        CircuitRoad road;
        CircuitReport report;
        DriveSession drive;
        Camera view;
        int width = 14, slot, held = -1;
        bool driving, drawing, dragging, pendingEdit, dirty;
        string[] files = Array.Empty<string>();
        string message = "";
        string activeFile;
        float messageUntil, lastPreview;

        void Awake()
        {
            try
            {
                view = GetComponent<Camera>();
                int layer = LayerMask.NameToLayer("groundLayer");
                if (layer < 0 || car == null || car.sphereRB == null || surface == null ||
                    car.sphereRB.GetComponent<SphereCollider>() == null)
                    throw new InvalidOperationException("Check the team scene, Car, MotorSphere, surface and groundLayer.");
                int motorLayer = car.sphereRB.gameObject.layer;
                if ((car.groundLayer.value & (1 << layer)) == 0 ||
                    (car.groundLayer.value & (1 << CircuitRoad.WallLayer)) != 0 ||
                    Physics.GetIgnoreLayerCollision(motorLayer, layer) ||
                    Physics.GetIgnoreLayerCollision(motorLayer, CircuitRoad.WallLayer))
                    throw new InvalidOperationException("Check groundLayer, the car ground mask and the layer collision matrix.");
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = new Color(0.22f, 0.22f, 0.22f);
                road = new CircuitRoad(layer, surface);
                drive = new DriveSession(car, view, road);
                MapView();
                Apply(MakeLayout(14, CircuitMath.Example(0)));
                Notify("Drag a point or press N to start a new track.");
                try { files = TrackFiles.ListFiles(); }
                catch (Exception e) { Problem(e); }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                enabled = false;
            }
        }

        void MapView()
        {
            float w = hud.W, h = hud.H;
            view.orthographic = true;
            view.orthographicSize = Mathf.Max(117f * h / (h - 146), 155f * h / (w - 344));
            float units = 2f * view.orthographicSize / h;
            transform.SetPositionAndRotation(new Vector3(151 * units, 250, 10 * units), Quaternion.Euler(90, 0, 0));
        }

        Layout MakeLayout(int clearWidth, Knot[] knots)
        {
            return new Layout(clearWidth, knots, roadThickness, barrierHeight, barrierThickness);
        }

        Layout Snapshot() => MakeLayout(width, points.ToArray());

        void Remember(Layout previous = null)
        {
            undo.Add(previous ?? Snapshot());
            if (undo.Count > 48) undo.RemoveAt(0);
            redo.Clear();
        }

        void Apply(Layout layout)
        {
            EndGesture();
            points.Clear();
            points.AddRange(layout.points);
            width = layout.width;
            if (layout.version == 2)
            {
                roadThickness = layout.roadThickness;
                barrierHeight = layout.barrierHeight;
                barrierThickness = layout.barrierThickness;
            }
            Refresh();
        }

        void History(List<Layout> from, List<Layout> to)
        {
            if (from.Count == 0) return;
            to.Add(Snapshot());
            Layout prev = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            Apply(prev);
        }

        void Refresh()
        {
            report = CircuitMath.Analyse(points.ToArray(), width, barrierThickness);
            road.Preview(report, roadThickness, barrierHeight, barrierThickness);
            builtDimensions = Dimensions;
            dirty = false;
            lastPreview = Time.unscaledTime;
            activeFile = null;
            messageUntil = 0;
        }

        void Notify(string text)
        {
            message = text;
            messageUntil = Time.unscaledTime + 5f;
        }

        void Problem(Exception e)
        {
            Debug.LogError("TrackSmith: " + e.Message);
            Notify("Action failed. See the first red Console message.");
        }

        bool Spaced(Knot p, int except)
        {
            for (int i = 0; i < points.Count; i++)
                if (i != except && CircuitMath.Dist(points[i], p) < CircuitMath.MinGap) return false;
            return true;
        }

        int Pick(Vector2 pixel)
        {
            int index = -1;
            float radius = 13f * hud.Scale;
            for (int i = 0; i < points.Count; i++)
            {
                float d = Vector2.Distance(pixel, view.WorldToScreenPoint(CircuitRoad.World(points[i])));
                if (d < radius) { radius = d; index = i; }
            }
            return index;
        }

        void EndGesture()
        {
            held = -1;
            drawing = dragging = pendingEdit = false;
            if (dirty) Refresh();
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && road != null && report != null) EndGesture();
        }

        void Pointer(Mouse mouse)
        {
            Vector2 pixel = mouse.position.ReadValue();
            Vector2 screen = new Vector2(pixel.x, Screen.height - pixel.y) / hud.Scale;
            bool left = mouse.leftButton.isPressed;
            bool down = mouse.leftButton.wasPressedThisFrame;
            if (!left && !down) EndGesture();
            if (down)
            {
                string action = hud.Pick(screen);
                if (action != null) { Run(action); return; }
            }
            if (!hud.Map.Contains(screen)) return;
            Ray ray = view.ScreenPointToRay(pixel);
            if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance)) return;
            Vector3 pos = ray.GetPoint(distance);
            Knot p = new Knot(pos.x, pos.z);
            if (!CircuitMath.InBounds(p)) return;
            if (mouse.rightButton.wasPressedThisFrame && !left)
            {
                int del = Pick(pixel);
                if (del >= 0) { Remember(); points.RemoveAt(del); Refresh(); }
                return;
            }
            if (down)
            {
                EndGesture();
                held = Pick(pixel);
                if (held >= 0) { pendingEdit = true; return; }
                if (points.Count >= CircuitMath.MaxKnots) { Notify("80-point limit. Delete a point to continue."); return; }
                if (!Spaced(p, -1)) { Notify("Keep points 5 m apart."); return; }
                Remember();
                drawing = true;
                points.Add(p);
                Refresh();
                return;
            }
            if (!left || mouse.delta.ReadValue().sqrMagnitude < 0.001f) return;
            if (held >= 0 && Spaced(p, held))
            {
                if (pendingEdit) { Remember(); pendingEdit = false; }
                dragging = true;
                points[held] = p;
                dirty = true;
            }
            else if (drawing && points.Count > 0)
            {
                Knot last = points[points.Count - 1];
                while (points.Count < CircuitMath.MaxKnots && CircuitMath.Dist(last, p) >= 22)
                {
                    double t = 22 / CircuitMath.Dist(last, p);
                    Knot next = new Knot(last.x + (p.x - last.x) * t, last.z + (p.z - last.z) * t);
                    if (points.Count >= 4 && CircuitMath.Dist(points[0], next) < 14)
                    { drawing = false; break; }
                    if (!Spaced(next, -1)) break;
                    points.Add(next);
                    last = next;
                    dirty = true;
                }
            }
            // Limit costly mesh updates while the mouse is moving, then flush on release.
            if (dirty && Time.unscaledTime - lastPreview >= 0.05f) Refresh();
        }

        string SaveCurrent()
        {
            if (activeFile != null && File.Exists(activeFile))
            {
                slot = Mathf.Max(0, Array.IndexOf(files, activeFile));
                return activeFile;
            }
            activeFile = TrackFiles.Write(Snapshot());
            files = TrackFiles.ListFiles();
            slot = Mathf.Max(0, Array.IndexOf(files, activeFile));
            return activeFile;
        }

        void SaveAndDrive()
        {
            string file = SaveCurrent();
            Layout restored = TrackFiles.Read(file);
            Apply(restored);
            activeFile = file;
            if (report.status == 2) { Notify(report.message); return; }
            if (!VerifyContact()) { road.ReleaseColliders(); return; }
            drive.Begin(report);
            driving = true;
        }

        bool VerifyContact()
        {
            int rays = report.centre.Length * CircuitRoad.RaysPerSection;
            int hits = road.CheckSurface(report);
            bool ok = rays > 0 && hits == rays;
            string result = hits + "/" + rays + " road and wall rays | " + (ok ? "PASS" : "FAIL");
            Notify(result);
            if (ok) Debug.Log("TrackSmith: " + result);
            else Debug.LogError("TrackSmith: " + result + ". Check road and barrier meshes.");
            return ok;
        }

        void Run(string op)
        {
            EndGesture();
            try
            {
                if (op == "new")
                {
                    Remember();
                    points.Clear();
                    Refresh();
                    return;
                }
                if (op == "undo") { History(undo, redo); return; }
                if (op == "redo") { History(redo, undo); return; }
                if (op == "remove" && points.Count > 0)
                {
                    Remember();
                    points.RemoveAt(points.Count - 1);
                    Refresh();
                    return;
                }
                if (op == "demo" || op == "bend" || op == "cross")
                {
                    Remember();
                    int example = op == "demo" ? 0 : op == "bend" ? 1 : 2;
                    Apply(MakeLayout(14, CircuitMath.Example(example)));
                    return;
                }
                if (op == "soften" && points.Count >= 4)
                {
                    Knot[] nextPoints = CircuitMath.Soften(points.ToArray());
                    for (int i = 0; i < nextPoints.Length; i++)
                    for (int j = 0; j < i; j++)
                        if (CircuitMath.Dist(nextPoints[i], nextPoints[j]) < CircuitMath.MinGap)
                        { Notify("Points would be too close. Move or delete one first."); return; }
                    Remember();
                    Apply(MakeLayout(width, nextPoints));
                    Notify("Smoothed the loop. Check the new length. Z undoes this step.");
                    return;
                }
                if (op == "less" || op == "more")
                {
                    int next = Mathf.Clamp(width + (op == "more" ? 1 : -1), 8, 20);
                    if (next != width) { Remember(); width = next; Refresh(); }
                    return;
                }
                if (op == "previous" || op == "next" || op == "load")
                {
                    files = TrackFiles.ListFiles();
                    if (files.Length == 0) { Notify("No saved tracks yet. Press P to save a valid loop."); return; }
                    slot = Mathf.Clamp(slot, 0, files.Length - 1);
                    if (op != "load")
                    {
                        int step = op == "next" ? 1 : -1;
                        slot = (slot + step + files.Length) % files.Length;
                        return;
                    }
                    string file = files[slot];
                    Layout stored = TrackFiles.Read(file);
                    Remember();
                    Apply(stored);
                    if (stored.version == 2) activeFile = file;
                    Notify(report.status == 2 ? "Loaded for editing. Fix the layout before driving." :
                        "Loaded " + Path.GetFileName(file));
                    return;
                }
                if (op == "check")
                {
                    StudioChecks.Run();
                    if (report.status != 2)
                    {
                        try { VerifyContact(); }
                        finally { road.ReleaseColliders(); }
                    }
                    else Notify("Reference checks passed. Current layout blocked, contact test skipped.");
                    return;
                }
                if (report.status == 2) { Notify("Fix the layout first. " + report.message); return; }
                if (op == "save") Notify("Saved " + Path.GetFileName(SaveCurrent()));
                if (op == "drive") SaveAndDrive();
            }
            catch (Exception e) { Problem(e); }
        }

        static string Shortcut(Keyboard k)
        {
            if (k == null || k.ctrlKey.isPressed || k.altKey.isPressed) return null;
            if (k.nKey.wasPressedThisFrame) return "new";
            if (k.bKey.wasPressedThisFrame) return "demo";
            if (k.tKey.wasPressedThisFrame) return "bend";
            if (k.xKey.wasPressedThisFrame) return "cross";
            if (k.zKey.wasPressedThisFrame) return "undo";
            if (k.yKey.wasPressedThisFrame) return "redo";
            if (k.backspaceKey.wasPressedThisFrame) return "remove";
            if (k.leftBracketKey.wasPressedThisFrame) return "less";
            if (k.rightBracketKey.wasPressedThisFrame) return "more";
            if (k.pKey.wasPressedThisFrame) return "save";
            if (k.lKey.wasPressedThisFrame) return "load";
            if (k.pageUpKey.wasPressedThisFrame) return "previous";
            if (k.pageDownKey.wasPressedThisFrame) return "next";
            if (k.hKey.wasPressedThisFrame) return "soften";
            if (k.kKey.wasPressedThisFrame) return "check";
            if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) return "drive";
            return null;
        }

        void Update()
        {
            Keyboard key = Keyboard.current;
            if (driving)
            {
                if (key != null && key.eKey.wasPressedThisFrame)
                {
                    drive.Stop();
                    driving = false;
                    road.ReleaseColliders();
                    MapView();
                    Notify("Edit again. The saved copy stays on disk.");
                }
                else if (drive.Fallen || (key != null && key.rKey.wasPressedThisFrame)) drive.Reset();
                return;
            }
            if (!builtDimensions.Equals(Dimensions))
            {
                EndGesture();
                Remember(new Layout(width, points.ToArray(), builtDimensions.x, builtDimensions.y, builtDimensions.z));
                Refresh();
            }
            MapView();
            string op = Shortcut(key);
            if (op != null) Run(op);
            else if (Mouse.current != null) Pointer(Mouse.current);
        }

        void LateUpdate() { if (driving) drive.Follow(); }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || report == null) return;
            string notice = Time.unscaledTime < messageUntil ? message : "";
            if (driving) hud.Driving(drive, notice);
            else hud.Editing(view, report, points, width, dragging ? held : -1, files, slot, notice);
        }

        void OnDestroy() { if (road != null) road.Dispose(); }
    }
}
