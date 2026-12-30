using System;
using UnityEngine;

namespace TrackSmith.Studio
{
    public static class StudioChecks
    {
        static void Check(bool ok, string description)
        {
            if (!ok) throw new InvalidOperationException("Studio check failed: " + description);
        }

        public static void Run()
        {
            Knot[] knots = CircuitMath.Example(0);
            CircuitReport loop = CircuitMath.Analyse(knots, 14);
            Check(loop.status == 0 && Math.Abs(loop.length - 690.60) < 0.05, "reference length");
            Check(loop.centre.Length == 691, "sample count");
            for (int i = 0; i < loop.centre.Length; i++)
            {
                int j = (i + 1) % loop.centre.Length;
                Check(Math.Abs(CircuitMath.Dist(loop.left[i], loop.right[i]) - 15) < 0.001, "width with walls");
                Check(CircuitMath.Dist(loop.centre[i], loop.centre[j]) < 1.01, "seam");
                Vector3 l = CircuitRoad.World(loop.left[i]), r = CircuitRoad.World(loop.right[i]);
                Vector3 nextL = CircuitRoad.World(loop.left[j]), nextR = CircuitRoad.World(loop.right[j]);
                Check(Vector3.Cross(nextL - l, r - l).y > 0 && Vector3.Cross(nextL - r, nextR - r).y > 0,
                    "triangle orientation");
            }
            Knot[] corner = CircuitMath.Example(1);
            CircuitReport bend = CircuitMath.Analyse(corner, 14);
            Check(bend.status == 1 && bend.maxTurn > 80, "90 degree advisory");
            Knot[] eased = CircuitMath.Soften(CircuitMath.Soften(corner));
            Check(CircuitMath.Analyse(eased, 14).status == 0, "two smoothing passes");
            Check(CircuitMath.Analyse(corner, 16).status == 2, "road clearance");
            Check(CircuitMath.Analyse(corner, 14, 1).status == 2, "barrier clearance");
            Check(CircuitMath.Analyse(CircuitMath.Example(2), 14).status == 2, "intersection");
            Check(CircuitMath.Analyse(new Knot[3], 14).status == 2, "minimum points");
            Check(CircuitMath.Analyse(new Knot[4], 14).status == 2, "duplicate points");
            Check(CircuitMath.Analyse(knots, 7).status == 2, "invalid width");
            var saved = new Layout(14, knots, 0.8f, 0.7f, 0.35f);
            Layout copy = TrackFiles.Decode(JsonUtility.ToJson(saved));
            Check(copy.points.Length == knots.Length && copy.width == 14 && copy.version == 2 &&
                Mathf.Approximately(copy.roadThickness, saved.roadThickness) &&
                Mathf.Approximately(copy.barrierHeight, saved.barrierHeight) &&
                Mathf.Approximately(copy.barrierThickness, saved.barrierThickness), "JSON dimensions");
            for (int i = 0; i < knots.Length; i++)
                Check(CircuitMath.Dist(knots[i], copy.points[i]) < 0.001, "JSON coordinates");
            saved.version = 1;
            Check(TrackFiles.Decode(JsonUtility.ToJson(saved)).version == 1, "old track version");
            Array.Reverse(knots);
            Check(CircuitMath.Analyse(knots, 14).status == 0, "reversed points");
            Debug.Log("TrackSmith: reference geometry and JSON checks PASS.");
        }
    }
}
