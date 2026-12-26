using System; using System.Collections.Generic; using System.Linq; using System.Text;
using Overdrive.Game; using Overdrive.Sim; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;

namespace Overdrive.EditorTools
{
    /// <summary>Measures what the simulation tests can't see: whether the visible road is where the cars are put, and whether the drawn cars stand on it, face forward and turn the right way.</summary>
    public static class Contact
    {
        /// <summary>The road's mesh against the height cars are placed at, every 6 m and across the whole width.</summary>
        public static string Road(string id)
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/Tracks/{id}.unity"); var t = new Track(Tracks.ById(id).Points); var added = Ground(t); Physics.SyncTransforms();
            var gaps = new List<(float gap, string at)>(); int missing = 0; string on = "";
            for (double u = 0; u < t.Length; u += 6)
            {
                t.At(u, out Sample s);
                for (float k = -0.9f; k <= 0.91f; k += 0.3f)
                {
                    Vector3 p = SimSpace.Beside(s, k * SimSpace.Half(s)); if (!Down(p, added, out RaycastHit h)) { missing++; continue; }
                    gaps.Add((h.point.y - p.y, $"u {u:0} side {k:0.0} on {h.collider.name}"));
                }
            }
            foreach (MeshCollider c in added) UnityEngine.Object.DestroyImmediate(c); if (gaps.Count == 0) return $"{id}: NO ROAD FOUND";
            var hi = gaps.OrderByDescending(g => g.gap).First(); var lo = gaps.OrderBy(g => g.gap).First(); return $"{id}: {gaps.Count} points, {missing} without road, highest {hi.gap * 1000:0} mm ({hi.at}), lowest {lo.gap * 1000:0} mm ({lo.at}){on}";
        }
        /// <summary>Where the first thing you can see beside the road stands, against the wall the simulation stops you at. Rays go from the centreline outwards at bumper height.</summary>
        public static string Edges(string id)
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/Tracks/{id}.unity"); var t = new Track(Tracks.ById(id).Points); var on = new List<MeshCollider>();
            foreach (MeshRenderer r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh || f.sharedMesh.vertexCount < 3 || r.name.StartsWith("Road_") || r.name.StartsWith("Ground") || r.name.StartsWith("Horizon")) continue;
                LODGroup g = r.GetComponentInParent<LODGroup>(); if (g && Array.IndexOf(g.GetLODs()[0].renderers, r) < 0) continue;
                Bounds b = r.bounds; double near = 1e9; for (int i = 0; i < t.N; i += 3) near = Math.Min(near, Math.Sqrt(b.SqrDistance(SimSpace.Centre(t.Samples[i]) + Vector3.up * 0.5f)) - SimSpace.Half(t.Samples[i])); if (near > 2.5) continue;
                var c = r.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; on.Add(c);
            }
            Physics.SyncTransforms(); var gaps = new List<(double gap, string at)>(); int open = 0;
            for (double u = 0; u < t.Length; u += 5) foreach (int side in new[] { -1, 1 })
            {
                t.At(u / t.Ds, out Sample s); double half = SimSpace.Half(s); Vector3 dir = SimSpace.Right(s) * side; float best = 1e9f; string what = "";
                foreach (float y in new[] { 0.35f, 0.55f, 0.7f }) if (Physics.Raycast(SimSpace.Centre(s) + Vector3.up * y, dir, out RaycastHit h, (float)half + 4, ~0, QueryTriggerInteraction.Ignore) && h.distance < best) { best = h.distance; what = h.collider.name; }
                if (best > 1e8f) open++; else gaps.Add((best - half, $"u {u:0} side {side} {what}"));
            }
            foreach (MeshCollider c in on) UnityEngine.Object.DestroyImmediate(c); if (gaps.Count == 0) return $"{id}: nothing found"; gaps.Sort((a, b) => a.gap.CompareTo(b.gap)); (double gap, string at) lo = gaps[0], hi = gaps[gaps.Count - 1];
            return $"{id}: {gaps.Count} rays, {open} open; barrier minus wall: middle {gaps[gaps.Count / 2].gap:0.00} m, nearest {lo.gap:0.00} ({lo.at}), furthest {hi.gap:0.00} ({hi.at}), more than 0.6 m off: {gaps.Count(g => Math.Abs(g.gap) > 0.6)}";
        }
        private static List<MeshCollider> Ground(Track t)
        {
            var l = new List<MeshCollider>();
            foreach (MeshRenderer r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (r.GetComponentInParent<CarView>() || !r.sharedMaterial || r.sharedMaterial.name.IndexOf("road", StringComparison.OrdinalIgnoreCase) < 0 && r.name.IndexOf("road", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; var c = r.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; l.Add(c);
            }
            return l;
        }
        private static bool Down(Vector3 p, List<MeshCollider> on, out RaycastHit best)
        {
            best = default; bool any = false; var ray = new Ray(p + Vector3.up * 0.6f, Vector3.down);
            foreach (MeshCollider c in on) if (c.bounds.IntersectRay(ray) && c.Raycast(ray, out RaycastHit h, 1.5f) && (!any || h.distance < best.distance)) { best = h; any = true; }
            return any;
        }
        /// <summary>In play mode, frozen or not: each drawn tyre's lowest vertex against the visible road, and which way the car faces.</summary>
        public static string Wheels()
        {
            RaceRunner run = App.I.Runner; var road = Ground(run.Race.Track); Physics.SyncTransforms(); var o = new StringBuilder();
            foreach (CarView v in run.Views)
            {
                o.Append(v.id).Append(':');
                for (int i = 0; i < 4; i++)
                {
                    Vector3 low = Vector3.up * 1e9f; foreach (MeshFilter f in v.steer[i].GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh && f.sharedMesh.isReadable) foreach (Vector3 p in f.sharedMesh.vertices) { Vector3 w = f.transform.TransformPoint(p); if (w.y < low.y) low = w; }
                    o.Append(low.y > 1e8f ? " unreadable" : Down(low, road, out RaycastHit h) ? $" {(low.y - h.point.y) * 1000:0}" : " none");
                }
                o.Append($" mm, nose along travel {Vector3.Dot(v.transform.forward, v.Velocity.normalized):0.00}; ");
            }
            foreach (MeshCollider c in road) UnityEngine.Object.Destroy(c); return o.ToString();
        }
    }
}
