using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public class BoxCollider3D
    {
        public float MinX, MaxX, MinY, MaxY, MinZ, MaxZ;
        public string Tag;
        public bool Climbable;

        public BoxCollider3D(float minX, float maxX, float minY, float maxY, float minZ, float maxZ, string tag)
        {
            MinX = minX;
            MaxX = maxX;
            MinY = minY;
            MaxY = maxY;
            MinZ = minZ;
            MaxZ = maxZ;
            Tag = tag;
            Climbable = tag != "player-barrier" && tag != "hider" && tag != "ceiling" && tag != "glass";
        }

        public bool OverlapsXZ(float px, float pz, float radius)
        {
            return px + radius > MinX && px - radius < MaxX && pz + radius > MinZ && pz - radius < MaxZ;
        }

        public bool OverlapsCapsule(float px, float py, float pz, float radius, float height)
        {
            return OverlapsXZ(px, pz, radius) && py < MaxY - 0.001f && py + height > MinY + 0.001f;
        }
    }

    public struct MoveResult
    {
        public float X;
        public float Z;
        public bool HitX;
        public bool HitZ;
        public BoxCollider3D BlockerX;
        public BoxCollider3D BlockerZ;
    }

    public static class Collision
    {
        /// <summary>Playable footprints (arena, holding rooms). Movement can never leave them.</summary>
        public static readonly List<Rect> Zones = new List<Rect>();

        public static void ClampToZone(Vector3 previous, ref float x, ref float z)
        {
            if (Zones.Count == 0) return;
            Rect home = Zones[0];
            bool found = false;
            for (int i = 0; i < Zones.Count; i++)
            {
                if (Zones[i].Contains(new Vector2(previous.x, previous.z)))
                {
                    home = Zones[i];
                    found = true;
                    break;
                }
            }
            if (!found) return;
            x = Mathf.Clamp(x, home.xMin, home.xMax);
            z = Mathf.Clamp(z, home.yMin, home.yMax);
        }

        public static bool CanStand(float px, float py, float pz, float radius, float height, List<BoxCollider3D> colliders, BoxCollider3D ignore = null)
        {
            for (int i = 0; i < colliders.Count; i++)
            {
                if (colliders[i] == ignore) continue;
                if (colliders[i].OverlapsCapsule(px, py, pz, radius, height)) return false;
            }
            return true;
        }

        /// <summary>Highest walkable top at or below yLimit under the capsule footprint (ground is 0).</summary>
        public static float FloorUnder(float x, float z, float yLimit, float radius, List<BoxCollider3D> colliders)
        {
            float floor = 0f;
            for (int i = 0; i < colliders.Count; i++)
            {
                BoxCollider3D c = colliders[i];
                if (!c.Climbable || c.MaxY > yLimit + 0.001f || c.MaxY <= floor) continue;
                if (c.OverlapsXZ(x, z, radius * 0.7f)) floor = c.MaxY;
            }
            return floor;
        }

        /// <summary>Lowest underside above the head within the footprint (infinity when open).</summary>
        public static float HeadLimit(float x, float z, float feetY, float height, float radius, List<BoxCollider3D> colliders)
        {
            float limit = float.PositiveInfinity;
            for (int i = 0; i < colliders.Count; i++)
            {
                BoxCollider3D c = colliders[i];
                if (c.MinY < feetY + height * 0.5f || c.MinY >= limit) continue;
                if (c.OverlapsXZ(x, z, radius * 0.8f)) limit = c.MinY;
            }
            return limit;
        }

        /// <summary>
        /// Nearest climbable face within reach along one world axis (dx or dz is +-1). Returns the gap
        /// between the capsule edge and the face, or a negative value when nothing is in reach.
        /// </summary>
        public static float ProbeFace(float x, float y, float z, float dirX, float dirZ, float radius, float height, float reach,
            List<BoxCollider3D> colliders, out BoxCollider3D hit)
        {
            hit = null;
            float best = reach + 1f;
            for (int i = 0; i < colliders.Count; i++)
            {
                BoxCollider3D c = colliders[i];
                if (!c.Climbable) continue;
                if (y + height * 0.9f <= c.MinY || y + 0.08f >= c.MaxY) continue;
                float gap;
                if (dirX > 0.5f)
                {
                    if (z + radius * 0.9f <= c.MinZ || z - radius * 0.9f >= c.MaxZ) continue;
                    gap = c.MinX - (x + radius);
                }
                else if (dirX < -0.5f)
                {
                    if (z + radius * 0.9f <= c.MinZ || z - radius * 0.9f >= c.MaxZ) continue;
                    gap = (x - radius) - c.MaxX;
                }
                else if (dirZ > 0.5f)
                {
                    if (x + radius * 0.9f <= c.MinX || x - radius * 0.9f >= c.MaxX) continue;
                    gap = c.MinZ - (z + radius);
                }
                else
                {
                    if (x + radius * 0.9f <= c.MinX || x - radius * 0.9f >= c.MaxX) continue;
                    gap = (z - radius) - c.MaxZ;
                }
                if (gap < -0.05f || gap > reach || gap >= best) continue;
                best = gap;
                hit = c;
            }
            return hit != null ? Mathf.Max(0f, best) : -1f;
        }

        public static MoveResult MoveCapsule(float x, float z, float dx, float dz, float py, float radius, float height,
            List<BoxCollider3D> colliders)
        {
            MoveResult result = new MoveResult { X = x, Z = z };
            if (dx != 0f)
            {
                float nx = x + dx;
                for (int i = 0; i < colliders.Count; i++)
                {
                    BoxCollider3D c = colliders[i];
                    if (!c.OverlapsCapsule(nx, py, z, radius, height)) continue;
                    nx = dx > 0f ? c.MinX - radius - 0.001f : c.MaxX + radius + 0.001f;
                    result.HitX = true;
                    result.BlockerX = c;
                }
                result.X = nx;
            }
            if (dz != 0f)
            {
                float nz = z + dz;
                for (int i = 0; i < colliders.Count; i++)
                {
                    BoxCollider3D c = colliders[i];
                    if (!c.OverlapsCapsule(result.X, py, nz, radius, height)) continue;
                    nz = dz > 0f ? c.MinZ - radius - 0.001f : c.MaxZ + radius + 0.001f;
                    result.HitZ = true;
                    result.BlockerZ = c;
                }
                result.Z = nz;
            }
            return result;
        }
    }

    public class Builder
    {
        /// <summary>
        /// Geometry is merged per material and per chunk (a room or zone). Separate chunks keep tight
        /// bounds, so unseen rooms are frustum-culled and every room picks its own nearest lights.
        /// </summary>
        public string Chunk = "world";
        public readonly Dictionary<string, List<GameObject>> ChunkObjects = new Dictionary<string, List<GameObject>>();
        public readonly List<BoxCollider3D> Colliders = new List<BoxCollider3D>();
        public readonly List<GameObject> Dynamic = new List<GameObject>();
        public readonly Transform Root;
        public readonly MaterialLibrary Materials;
        private readonly Dictionary<string, Dictionary<Material, MeshBuilder>> chunks = new Dictionary<string, Dictionary<Material, MeshBuilder>>();
        private readonly TransformState transform = new TransformState();

        public Builder(Transform root, MaterialLibrary materials)
        {
            Root = root;
            Materials = materials;
        }

        public MeshBuilder Batch(Material material)
        {
            if (!chunks.TryGetValue(Chunk, out Dictionary<Material, MeshBuilder> batches))
            {
                batches = new Dictionary<Material, MeshBuilder>();
                chunks[Chunk] = batches;
            }
            if (!batches.TryGetValue(material, out MeshBuilder builder))
            {
                builder = new MeshBuilder(transform);
                batches[material] = builder;
            }
            return builder;
        }

        public void Push(Vector3 position, Quaternion rotation)
        {
            transform.Push(Matrix4x4.TRS(position, rotation, Vector3.one));
        }

        public void Pop()
        {
            transform.Pop();
        }

        public void Box(Material material, Vector3 center, Vector3 size, float uvScale = 1f)
        {
            Batch(material).Box(center, size, uvScale, Materials.BaseColor(material));
        }

        public void Box(Material material, Vector3 center, Vector3 size, Quaternion rotation, float uvScale = 1f)
        {
            Batch(material).Box(center, size, rotation, uvScale, Materials.BaseColor(material));
        }

        public void AddCollider(float minX, float maxX, float minY, float maxY, float minZ, float maxZ, string tag)
        {
            Colliders.Add(new BoxCollider3D(minX, maxX, minY, maxY, minZ, maxZ, tag));
        }

        public void AddColliderCentered(float x, float z, float width, float depth, float height, string tag, float y = 0f)
        {
            AddCollider(x - width * 0.5f, x + width * 0.5f, y, y + height, z - depth * 0.5f, z + depth * 0.5f, tag);
        }

        private static bool Structural(string tag)
        {
            return tag == "wall" || tag == "ceiling" || tag == "glass" || tag == "window sill" || tag == "player-barrier" || tag == "hider";
        }

        /// <summary>
        /// Development check: logs furniture that intersects other furniture or pokes through a wall,
        /// which is what shows up in game as objects glitching into each other.
        /// </summary>
        public void ReportOverlaps(string label)
        {
            if (!Debug.isDebugBuild) return;
            int reported = 0;
            for (int i = 0; i < Colliders.Count && reported < 60; i++)
            {
                BoxCollider3D a = Colliders[i];
                if (a.Tag == "ceiling" || a.Tag == "glass") continue;
                for (int j = i + 1; j < Colliders.Count && reported < 60; j++)
                {
                    BoxCollider3D c = Colliders[j];
                    if (c.Tag == "ceiling" || c.Tag == "glass") continue;
                    if (Structural(a.Tag) && Structural(c.Tag)) continue;
                    if (a.Tag == "player-barrier" || c.Tag == "player-barrier") continue;
                    if (a.Tag == "stair" && c.Tag == "stair") continue;
                    float ox = Mathf.Min(a.MaxX, c.MaxX) - Mathf.Max(a.MinX, c.MinX);
                    float oy = Mathf.Min(a.MaxY, c.MaxY) - Mathf.Max(a.MinY, c.MinY);
                    float oz = Mathf.Min(a.MaxZ, c.MaxZ) - Mathf.Max(a.MinZ, c.MinZ);
                    if (ox > 0.06f && oy > 0.06f && oz > 0.06f)
                    {
                        reported++;
                        Debug.LogWarning("[ChromaHide] " + label + " overlap: " + a.Tag + " / " + c.Tag + " near (" +
                            ((Mathf.Max(a.MinX, c.MinX) + Mathf.Min(a.MaxX, c.MaxX)) * 0.5f).ToString("0.0") + ", " +
                            ((Mathf.Max(a.MinZ, c.MinZ) + Mathf.Min(a.MaxZ, c.MaxZ)) * 0.5f).ToString("0.0") + ") by " +
                            ox.ToString("0.00") + " x " + oz.ToString("0.00"));
                    }
                }
            }
        }

        public List<GameObject> BuildStatic()
        {
            List<GameObject> created = new List<GameObject>();
            int vertices = 0;
            int triangles = 0;
            foreach (KeyValuePair<string, Dictionary<Material, MeshBuilder>> chunk in chunks)
            {
                foreach (KeyValuePair<Material, MeshBuilder> pair in chunk.Value)
                {
                    if (pair.Value.VertexCount == 0) continue;
                    string label = chunk.Key + "_" + pair.Key.name;
                    Mesh mesh = pair.Value.Build("batch_" + label);
                    vertices += pair.Value.VertexCount;
                    triangles += pair.Value.Triangles.Count / 3;
                    GameObject go = new GameObject("Batch_" + label);
                    go.layer = GameConfig.WorldLayer;
                    go.transform.SetParent(Root, false);
                    MeshFilter filter = go.AddComponent<MeshFilter>();
                    filter.sharedMesh = mesh;
                    MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = pair.Key;
                    renderer.shadowCastingMode = pair.Key.renderQueue >= 3000
                        ? UnityEngine.Rendering.ShadowCastingMode.Off
                        : UnityEngine.Rendering.ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                    MeshCollider collider = go.AddComponent<MeshCollider>();
                    collider.sharedMesh = mesh;
                    created.Add(go);
                    if (!ChunkObjects.TryGetValue(chunk.Key, out List<GameObject> members)) ChunkObjects[chunk.Key] = members = new List<GameObject>();
                    members.Add(go);
                }
            }
            Debug.Log("[ChromaHide] static world: chunks=" + chunks.Count + " draws=" + created.Count + " verts=" + vertices + " tris=" + triangles + " colliders=" + Colliders.Count);
            foreach (KeyValuePair<string, Dictionary<Material, MeshBuilder>> chunk in chunks)
            {
                int chunkVerts = 0;
                foreach (KeyValuePair<Material, MeshBuilder> pair in chunk.Value) chunkVerts += pair.Value.VertexCount;
                Debug.Log("[ChromaHide] chunk " + chunk.Key + " verts=" + chunkVerts);
            }
            return created;
        }
    }
}
