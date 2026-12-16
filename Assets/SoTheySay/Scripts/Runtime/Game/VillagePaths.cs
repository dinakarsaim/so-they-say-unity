using System.Collections.Generic;
using UnityEngine;

namespace SoTheySay.Game
{
    /// <summary>
    /// The walking routes villagers use: a small hand-placed graph of points through the village.
    /// A path goes from where you are to the nearest point, along the graph, then to the goal.
    /// </summary>
    public class VillagePaths : MonoBehaviour
    {
        public Vector3[] nodes = new Vector3[0];
        /// <summary>Pairs of node indices that are directly walkable.</summary>
        public Vector2Int[] edges = new Vector2Int[0];

        public List<Vector3> Path(Vector3 from, Vector3 to)
        {
            var path = new List<Vector3>();
            int a = Nearest(from), b = Nearest(to);
            if (a < 0 || b < 0 || Vector3.Distance(from, to) < Vector3.Distance(from, nodes[a]))
            {
                path.Add(to);
                return path;
            }
            foreach (int i in Route(a, b)) path.Add(nodes[i]);
            path.Add(to);
            return path;
        }

        int Nearest(Vector3 p)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < nodes.Length; i++)
            {
                float d = (nodes[i] - p).sqrMagnitude;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>Shortest route between two nodes (Dijkstra; the graph is tiny).</summary>
        List<int> Route(int start, int goal)
        {
            int n = nodes.Length;
            var dist = new float[n];
            var prev = new int[n];
            var done = new bool[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            dist[start] = 0;
            for (int step = 0; step < n; step++)
            {
                int u = -1;
                for (int i = 0; i < n; i++)
                    if (!done[i] && (u < 0 || dist[i] < dist[u])) u = i;
                if (u < 0 || dist[u] == float.MaxValue) break;
                done[u] = true;
                if (u == goal) break;
                foreach (Vector2Int e in edges)
                {
                    int v = e.x == u ? e.y : e.y == u ? e.x : -1;
                    if (v < 0) continue;
                    float d = dist[u] + Vector3.Distance(nodes[u], nodes[v]);
                    if (d < dist[v]) { dist[v] = d; prev[v] = u; }
                }
            }
            var route = new List<int>();
            for (int at = goal; at >= 0; at = prev[at]) route.Insert(0, at);
            if (route.Count == 0 || route[0] != start) { route.Clear(); route.Add(goal); }
            return route;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f);
            foreach (Vector2Int e in edges)
                if (e.x < nodes.Length && e.y < nodes.Length) Gizmos.DrawLine(nodes[e.x] + Vector3.up * 0.1f, nodes[e.y] + Vector3.up * 0.1f);
            foreach (Vector3 p in nodes) Gizmos.DrawSphere(p + Vector3.up * 0.1f, 0.15f);
        }
    }
}
