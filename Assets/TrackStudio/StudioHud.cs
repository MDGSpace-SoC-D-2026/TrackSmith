using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TrackSmith.Studio
{
    public sealed class StudioHud
    {
        public float Scale => Mathf.Max(0.01f, Mathf.Min(Screen.width / 1240f, Screen.height / 720f));
        public float W => Screen.width / Scale;
        public float H => Screen.height / Scale;
        public Rect Map => new Rect(12, 78, W - 326, H - 142);

        static readonly string[] codes = {
            "new", "demo", "bend", "cross", "undo", "redo", "soften", "check",
            "less", "more", "save", "drive", "previous", "next", "load"
        };
        static readonly string[] captions = {
            "New  N", "Loop  B", "90 deg  T", "Cross  X", "Undo  Z", "Redo  Y", "Smooth  H", "Test  K",
            "-", "+", "Save JSON    P", "Save + Drive    Enter", "<", ">", "Load    L"
        };
        GUIStyle text, button, marker;

        Rect Button(int id)
        {
            float x = W - 284;
            if (id < 8) return new Rect(12 + id * 114, 16, 108, 38);
            switch (id)
            {
                case 8: return new Rect(x, 351, 48, 38);
                case 9: return new Rect(x + 218, 351, 48, 38);
                case 10: return new Rect(x, 420, 266, 40);
                case 11: return new Rect(x, 468, 266, 40);
                case 12: return new Rect(x, 622, 44, 38);
                case 13: return new Rect(x + 52, 622, 44, 38);
                default: return new Rect(x + 104, 622, 162, 38);
            }
        }

        public string Pick(Vector2 screen)
        {
            for (int i = 0; i < codes.Length; i++)
                if (Button(i).Contains(screen)) return codes[i];
            return null;
        }

        void Styles()
        {
            if (text != null) return;
            text = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true };
            text.normal.textColor = Color.white;
            button = new GUIStyle(GUI.skin.button) { fontSize = 16 };
            marker = new GUIStyle(text) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        }

        static void Panel(Rect rect)
        {
            Color old = GUI.color;
            GUI.color = new Color(0.09f, 0.09f, 0.09f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Mark(Camera camera, Knot point, string caption, float offset, float size)
        {
            Vector3 p = camera.WorldToScreenPoint(CircuitRoad.World(point));
            var rect = new Rect(p.x / Scale - size / 2, H - p.y / Scale + offset - 12, size, 24);
            Panel(rect);
            GUI.Label(rect, caption, marker);
        }

        public void Editing(Camera camera, CircuitReport r, List<Knot> knots, int width, int held,
            string[] files, int slot, string notice)
        {
            Styles();
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            for (int i = 0; i < knots.Count; i++)
                Mark(camera, knots[i], i == held ? "+" : (i + 1).ToString(), 0, 26);
            if (r.focus >= 0) Mark(camera, r.centre[r.focus], r.status == 2 ? "FIX" : "SLOW", -30, 60);

            Panel(new Rect(0, 0, W, 70));
            Panel(new Rect(W - 302, 0, 302, H));
            Panel(new Rect(0, H - 56, W - 302, 56));
            float x = W - 284;
            string state = knots.Count < 4 ? "DRAW" : r.status == 2 ? "BLOCKED" : r.status == 1 ? "REVIEW" : "READY";
            GUI.Label(new Rect(x, 20, 270, 32), "TrackSmith  /  " + state, text);
            GUI.Label(new Rect(x, 60, 266, 78), r.message, text);
            string radius = r.minRadius >= 1e5 ? "--" : r.minRadius.ToString("0.0") + " m";
            string stats = $"Points   {knots.Count} / 80\nLength   {r.length:0.0} m\nMin radius   {radius}\n" +
                           $"Turn over 20 m   {r.maxTurn:0.0} deg\nFlagged   {r.markedMetres:0.0} m";
            GUI.Label(new Rect(x, 143, 268, 136), stats, text);
            GUI.Label(new Rect(x, 282, 270, 60), "Clear driving width   [ ]\nIncluding walls   " +
                (r.outerWidth > 0 ? r.outerWidth.ToString("0.00") + " m" : "--"), text);
            GUI.Label(new Rect(x + 68, 351, 130, 38), width + " metres", marker);
            string file = files.Length == 0 ? "None yet" :
                Path.GetFileNameWithoutExtension(files[Mathf.Clamp(slot, 0, files.Length - 1)]);
            GUI.Label(new Rect(x, 534, 270, 84), $"Saved tracks   {files.Length}\n{file}", text);
            GUI.Label(new Rect(x, 674, 270, 34), "PgUp / PgDn to select", text);
            for (int i = 0; i < codes.Length; i++)
                GUI.Label(Button(i), captions[i], button);
            GUI.Label(new Rect(16, H - 47, W - 332, 46), notice.Length > 0 ? notice :
                "Click to add  /  Drag to draw or move  /  Right-click deletes  /  Point 1 is the start", text);
            GUI.matrix = old;
        }

        public void Driving(DriveSession car, string notice)
        {
            Styles();
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
            Panel(new Rect(0, 0, W, 48));
            string contact = car.RoadBelow ? "Road below" : "No road";
            GUI.Label(new Rect(16, 10, W - 32, 38),
                $"{car.Speed:0} km/h     {contact}     W / S + A / D     R reset     E edit       {notice}", text);
            GUI.matrix = old;
        }
    }
}
