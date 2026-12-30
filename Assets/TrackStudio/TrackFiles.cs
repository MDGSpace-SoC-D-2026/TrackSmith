using System;
using System.IO;
using UnityEngine;

namespace TrackSmith.Studio
{
    [Serializable]
    public sealed class Layout
    {
        public int version;
        public int width;
        public Knot[] points;
        public float roadThickness, barrierHeight, barrierThickness;

        public Layout(int width, Knot[] points, float depth, float height, float thickness)
        {
            version = 2;
            this.width = width;
            this.points = points;
            roadThickness = depth;
            barrierHeight = height;
            barrierThickness = thickness;
        }
    }

    public static class TrackFiles
    {
        public static string Folder => Path.Combine(Application.persistentDataPath, "TrackSmith", "Circuits");

        public static string[] ListFiles()
        {
            if (!Directory.Exists(Folder)) return Array.Empty<string>();
            string[] files = Directory.GetFiles(Folder, "track-*.json");
            Array.Sort(files, StringComparer.Ordinal);
            Array.Reverse(files);
            return files;
        }

        public static Layout Decode(string json)
        {
            Layout data = JsonUtility.FromJson<Layout>(json);
            if (data == null || (data.version != 1 && data.version != 2) || data.points == null ||
                data.points.Length < 4 || data.points.Length > CircuitMath.MaxKnots ||
                data.width < 8 || data.width > 20)
                throw new InvalidDataException("Unsupported or incomplete track file.");
            foreach (Knot p in data.points)
                if (!CircuitMath.InBounds(p)) throw new InvalidDataException("Invalid track coordinate.");

            // Old saves only have points and width. Apply the current Inspector values when loading them.
            if (data.version == 1) return data;
            if (!(data.roadThickness >= 0.1f && data.roadThickness <= 3f &&
                  data.barrierHeight >= 0.55f && data.barrierHeight <= 1.5f &&
                  data.barrierThickness >= 0.15f && data.barrierThickness <= 1f))
                throw new InvalidDataException("Invalid road or barrier dimensions.");
            return data;
        }

        public static Layout Read(string file)
        {
            if (new FileInfo(file).Length > 100000) throw new InvalidDataException("Unexpected file size.");
            return Decode(File.ReadAllText(file));
        }

        public static string Write(Layout layout)
        {
            string text = JsonUtility.ToJson(layout, true);
            Directory.CreateDirectory(Folder);
            string id = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff", System.Globalization.CultureInfo.InvariantCulture);
            string destination = Path.Combine(Folder, "track-" + id + "-" + Guid.NewGuid().ToString("N").Substring(0,6) + ".json");
            string temp = destination + ".part";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                using (var output = new StreamWriter(stream)) output.Write(text);
                Read(temp);
                File.Move(temp, destination);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
            Debug.Log("TrackSmith saved " + destination);
            return destination;
        }
    }
}
