using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Manual portal culling for the procedural levels. Only the room the camera is in, plus the rooms
    /// reachable through up to two open archways, keep their meshes enabled. Colliders stay active, so
    /// raycasts, line of sight and the camera arm are unaffected. While the hunter waits in the holding
    /// room nothing but that room is drawn.
    /// </summary>
    public class RoomCulling
    {
        public const string HoldingChunk = "holding";

        private readonly Dictionary<string, List<Renderer>> renderers = new Dictionary<string, List<Renderer>>();
        private readonly Dictionary<string, HashSet<string>> links = new Dictionary<string, HashSet<string>>();
        private readonly Func<float, float, string> roomAt;
        private string current = "";

        public RoomCulling(Dictionary<string, List<GameObject>> chunks, Func<float, float, string> roomAt)
        {
            this.roomAt = roomAt;
            foreach (KeyValuePair<string, List<GameObject>> pair in chunks)
            {
                List<Renderer> list = new List<Renderer>(pair.Value.Count);
                foreach (GameObject go in pair.Value)
                {
                    Renderer r = go != null ? go.GetComponent<Renderer>() : null;
                    if (r != null) list.Add(r);
                }
                renderers[pair.Key] = list;
            }
        }

        public void Link(string a, string b)
        {
            if (!links.TryGetValue(a, out HashSet<string> setA)) links[a] = setA = new HashSet<string>();
            if (!links.TryGetValue(b, out HashSet<string> setB)) links[b] = setB = new HashSet<string>();
            setA.Add(b);
            setB.Add(a);
        }

        public void Update(Vector3 viewer)
        {
            string room = roomAt(viewer.x, viewer.z);
            if (room == null && viewer.x > 100f) room = HoldingChunk;
            if (room == null || room == current) return;
            current = room;

            HashSet<string> visible = new HashSet<string> { room };
            if (links.TryGetValue(room, out HashSet<string> first))
            {
                foreach (string a in first)
                {
                    visible.Add(a);
                    if (links.TryGetValue(a, out HashSet<string> second))
                        foreach (string b in second) visible.Add(b);
                }
            }
            foreach (KeyValuePair<string, List<Renderer>> pair in renderers)
            {
                bool on = visible.Contains(pair.Key);
                List<Renderer> list = pair.Value;
                for (int i = 0; i < list.Count; i++)
                    if (list[i] != null && list[i].enabled != on) list[i].enabled = on;
            }
        }
    }
}
