using System;
using System.Collections.Generic;

namespace TrackSmith.Studio
{
    [Serializable]
    public struct Knot
    {
        public double x, z;
        public Knot(double x, double z) { this.x = x; this.z = z; }
    }

    public sealed class CircuitReport
    {
        public Knot[] centre = new Knot[0], left = new Knot[0], right = new Knot[0];
        public int[] flag = new int[0]; // 0 clear, 1 advisory, 2 blocked
        public double outerWidth, length, minRadius = 1e6, maxTurn, markedMetres;
        public int status, focus = -1;
        public string message = "Ready for a test drive.";
    }

    public static class CircuitMath
    {
        public const int MaxKnots = 80;
        public const double MinGap = 5.0;
        public static double Dist(Knot a, Knot b)
        {
            double x = b.x - a.x, z = b.z - a.z;
            return Math.Sqrt(x * x + z * z);
        }

        static Knot Lerp(Knot a, Knot b, double u)
        {
            return new Knot(a.x + (b.x - a.x) * u, a.z + (b.z - a.z) * u);
        }

        // Centripetal spacing limits overshoot between unevenly spaced points B and C.
        static Knot Span(Knot a, Knot b, Knot c, Knot d, double u)
        {
            double t1 = Math.Sqrt(Dist(a, b));
            double t2 = t1 + Math.Sqrt(Dist(b, c));
            double t3 = t2 + Math.Sqrt(Dist(c, d));
            double t = t1 + (t2 - t1) * u;
            Knot p = Lerp(a, b, t / t1);
            Knot q = Lerp(b, c, (t - t1) / (t2 - t1));
            Knot r = Lerp(c, d, (t - t2) / (t3 - t2));
            Knot s = Lerp(p, q, t / t2);
            Knot v = Lerp(q, r, (t - t1) / (t3 - t1));
            return Lerp(s, v, u);
        }

        static void Sample(Knot[] knots, CircuitReport report)
        {
            int n = knots.Length;
            var dense = new List<Knot> { knots[0] };
            var arc = new List<double> { 0.0 };
            double length = 0;
            for (int i = 0; i < n; i++)
            {
                Knot a = knots[(i + n - 1) % n], b = knots[i];
                Knot c = knots[(i + 1) % n], d = knots[(i + 2) % n];
                int steps = Math.Max(16, (int)Math.Ceiling(Dist(b, c) * 2.5));
                for (int j = 1; j <= steps; j++)
                {
                    Knot p = Span(a, b, c, d, (double)j / steps);
                    length += Dist(dense[dense.Count - 1], p);
                    dense.Add(p);
                    arc.Add(length);
                }
            }
            report.length = length;
            if (length < 1 || length > 3200) return;
            int count = Math.Max(32, (int)Math.Ceiling(length));
            report.centre = new Knot[count];
            // Re-sample at roughly one metre so turn checks use distance, not mouse speed.
            int hi = 1;
            for (int i = 0; i < count; i++)
            {
                double s = length * i / count;
                while (hi < arc.Count - 1 && arc[hi] < s) hi++;
                double u = (s - arc[hi - 1]) / Math.Max(1e-10, arc[hi] - arc[hi - 1]);
                report.centre[i] = Lerp(dense[hi - 1], dense[hi], u);
            }
        }

        static double Up(Knot a, Knot b, Knot c)
        {
            return (b.z - a.z) * (c.x - a.x) - (b.x - a.x) * (c.z - a.z);
        }

        static bool Outside(Knot a, Knot b, Knot p, Knot q, Knot r, Knot s)
        {
            return Up(a,b,p) < 0 && Up(a,b,q) < 0 && Up(a,b,r) < 0 && Up(a,b,s) < 0;
        }

        // For a convex strip section, a separating edge rules out overlap.
        static bool Separated(Knot a, Knot b, Knot c, Knot d, Knot p, Knot q, Knot r, Knot s)
        {
            return Outside(a,b,p,q,r,s) || Outside(b,c,p,q,r,s) ||
                   Outside(c,d,p,q,r,s) || Outside(d,a,p,q,r,s);
        }

        static void Mark(CircuitReport r, int i, int severity, string text, int pad)
        {
            if (severity > r.status)
            {
                r.status = severity;
                r.message = text;
                r.focus = i;
            }
            int n = r.flag.Length;
            for (int j = -pad; j <= pad; j++)
            {
                int k = (i + j + n) % n;
                r.flag[k] = Math.Max(r.flag[k], severity);
            }
        }

        // Sort the full footprint including both walls. Only nearby sections need a detailed test.
        static void Crossings(CircuitReport r)
        {
            Knot[] l = r.left, h = r.right;
            int n = l.Length;
            var order = new int[n];
            var lo = new double[n];
            var hi = new double[n];
            var lowZ = new double[n];
            var highZ = new double[n];
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                order[i] = i;
                lo[i] = Math.Min(Math.Min(l[i].x,h[i].x), Math.Min(l[j].x,h[j].x));
                hi[i] = Math.Max(Math.Max(l[i].x,h[i].x), Math.Max(l[j].x,h[j].x));
                lowZ[i] = Math.Min(Math.Min(l[i].z,h[i].z), Math.Min(l[j].z,h[j].z));
                highZ[i] = Math.Max(Math.Max(l[i].z,h[i].z), Math.Max(l[j].z,h[j].z));
            }
            Array.Sort(order, (a, b) => lo[a].CompareTo(lo[b]));
            for (int u = 0; u < n; u++)
            {
                int i = order[u], a = (i + 1) % n;
                for (int v = u + 1; v < n; v++)
                {
                    int j = order[v], b = (j + 1) % n;
                    if (lo[j] > hi[i]) break;
                    if (a == j || b == i || lowZ[i] > highZ[j] || lowZ[j] > highZ[i]) continue;
                    if (!Separated(l[i],l[a],h[a],h[i], l[j],l[b],h[b],h[j]) &&
                        !Separated(l[j],l[b],h[b],h[j], l[i],l[a],h[a],h[i]))
                    {
                        Mark(r, i, 2, "Road or walls overlap. Separate the marked sections.", 5);
                        Mark(r, j, 2, "Road or walls overlap. Separate the marked sections.", 5);
                    }
                }
            }
        }

        static double HeadingChange(Knot a, Knot b, Knot c, Knot d)
        {
            double x = b.x - a.x, z = b.z - a.z;
            double u = d.x - c.x, v = d.z - c.z;
            return Math.Atan2(Math.Abs(x*v - z*u), x*u + z*v) * 180 / Math.PI;
        }

        static CircuitReport Stop(CircuitReport r, string reason)
        {
            r.status = 2;
            r.message = reason;
            return r;
        }

        public static bool InBounds(Knot p) => Math.Abs(p.x) <= 500 && Math.Abs(p.z) <= 500;

        public static CircuitReport Analyse(Knot[] k, double width, double wall = 0.5)
        {
            var r = new CircuitReport();
            if (k == null || k.Length < 4 || k.Length > MaxKnots)
                return Stop(r, "Draw a loop using 4 to 80 points.");
            if (!(width >= 8 && width <= 20)) return Stop(r, "Choose a width from 8 to 20 m.");
            if (!(wall >= 0.15 && wall <= 1)) return Stop(r, "Invalid barrier thickness.");
            r.outerWidth = width + 2 * wall;
            for (int i = 0; i < k.Length; i++)
            {
                if (!InBounds(k[i]))
                    return Stop(r, "Invalid point or outside the map.");
                for (int j = 0; j < i; j++)
                    if (Dist(k[i], k[j]) < MinGap) return Stop(r, "Keep all points at least 5 m apart.");
            }
            Sample(k, r);
            Knot[] m = r.centre;
            int n = m.Length;
            if (n == 0) return Stop(r, "Keep the loop under 3200 m.");
            r.left = new Knot[n];
            r.right = new Knot[n];
            r.flag = new int[n];
            if (r.length < 100) Stop(r, "Make a larger loop, at least 100 m long.");

            for (int i = 0; i < n; i++)
            {
                Knot a = m[(i + n - 1) % n], b = m[(i + 1) % n];
                double size = Dist(a,b);
                if (size < 0.001) Mark(r, i, 2, "Direction reverses. Open this bend.", 5);
                double scale = r.outerWidth * 0.5 / Math.Max(0.001, size);
                double dx = (b.z - a.z) * scale, dz = -(b.x - a.x) * scale;
                r.left[i] = new Knot(m[i].x - dx, m[i].z - dz);
                r.right[i] = new Knot(m[i].x + dx, m[i].z + dz);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                if (Up(r.left[i], r.left[j], r.right[i]) <= 0.001 ||
                    Up(r.right[i], r.left[j], r.right[j]) <= 0.001 ||
                    Up(r.left[i], r.left[j], r.right[j]) <= 0.001 ||
                    Up(r.left[i], r.right[j], r.right[i]) <= 0.001)
                    Mark(r, i, 2, "Road folds. Soften this bend or reduce width.", 6);

                // Circumradius from three points. The cross product is twice triangle area.
                Knot a = m[(i + n - 3) % n], b = m[i], c = m[(i + 3) % n];
                double cross = Math.Abs(Up(a,b,c));
                double radius = cross < 1e-8 ? 1e6 : Dist(a,b)*Dist(b,c)*Dist(c,a)/(2*cross);
                r.minRadius = Math.Min(r.minRadius, radius);
                // Compare the tangents 10 samples before and after this location.
                double angle = HeadingChange(m[(i+n-12)%n],m[(i+n-8)%n],m[(i+8)%n],m[(i+12)%n]);
                r.maxTurn = Math.Max(r.maxTurn, angle);
                if (radius <= r.outerWidth * 0.5 + 1)
                    Mark(r, i, 2, "Inside radius too small for road and walls. Widen the turn.", 5);
                else if (angle >= 75 || radius < Math.Max(20, 1.5 * r.outerWidth))
                    Mark(r, i, 1, "Sharp bend. Spread points out or slow down.", 3);
            }
            Crossings(r);
            // The spline can hide a tight corner in the original gesture.
            for (int i = 0; i < k.Length; i++)
            {
                Knot a = k[(i+k.Length-1)%k.Length], b = k[i], c = k[(i+1)%k.Length];
                if (HeadingChange(a,b,b,c) < 75 || Math.Min(Dist(a,b),Dist(b,c)) >= 1.75*r.outerWidth) continue;
                int near = 0;
                for (int j = 1; j < n; j++)
                    if (Dist(b,m[j]) < Dist(b,m[near])) near = j;
                Mark(r, near, 1, "Abrupt input corner. Give the turn more room.", 5);
            }
            for (int i = 0; i < n; i++)
                if (r.flag[i] > 0) r.markedMetres += r.length / n;
            return r;
        }

        // One simultaneous smoothing pass. Cap movement so undoable edits stay local.
        public static Knot[] Soften(Knot[] k)
        {
            int n = k.Length;
            var output = new Knot[n];
            for (int i = 0; i < n; i++)
            {
                Knot avg = Lerp(k[(i+n-1)%n],k[(i+1)%n],0.5);
                double weight = Math.Min(0.40,12 / Math.Max(0.001,Dist(k[i],avg)));
                output[i] = Lerp(k[i],avg,weight);
            }
            return output;
        }

        public static Knot[] Example(int choice)
        {
            if (choice == 2) return new Knot[] {
                new Knot(-105,-65), new Knot(105,65), new Knot(105,-65), new Knot(-105,65) };
            if (choice == 1) return new Knot[] {
                new Knot(-100,-36), new Knot(-100,17), new Knot(-100,61),
                new Knot(-56,61), new Knot(70,61), new Knot(108,20),
                new Knot(98,-48), new Knot(27,-75), new Knot(-56,-75) };
            return new Knot[] {
                new Knot(-118,-39), new Knot(-118,36), new Knot(-80,76),
                new Knot(-12,69), new Knot(68,83), new Knot(120,44),
                new Knot(113,-32), new Knot(65,-75), new Knot(-36,-78) };
        }
    }
}
