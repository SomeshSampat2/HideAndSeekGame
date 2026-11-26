using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public class BoxCollider3D
    {
        public float MinX, MaxX, MinY, MaxY, MinZ, MaxZ;
        public string Tag;

        public BoxCollider3D(float minX, float maxX, float minY, float maxY, float minZ, float maxZ, string tag)
        {
            MinX = minX;
            MaxX = maxX;
            MinY = minY;
            MaxY = maxY;
            MinZ = minZ;
            MaxZ = maxZ;
            Tag = tag;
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
    }

    public static class Collision
    {
        public static bool CanStand(float px, float py, float pz, float radius, float height, List<BoxCollider3D> colliders)
        {
            for (int i = 0; i < colliders.Count; i++)
            {
                if (colliders[i].OverlapsCapsule(px, py, pz, radius, height)) return false;
            }
            return true;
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
                }
                result.Z = nz;
            }
            return result;
        }
    }

    public class Builder
    {
        public readonly Dictionary<Material, MeshBuilder> Batches = new Dictionary<Material, MeshBuilder>();
        public readonly List<BoxCollider3D> Colliders = new List<BoxCollider3D>();
        public readonly List<GameObject> Dynamic = new List<GameObject>();
        public readonly Transform Root;
        public readonly MaterialLibrary Materials;
        private readonly TransformState transform = new TransformState();

        public Builder(Transform root, MaterialLibrary materials)
        {
            Root = root;
            Materials = materials;
        }

        public MeshBuilder Batch(Material material)
        {
            if (!Batches.TryGetValue(material, out MeshBuilder builder))
            {
                builder = new MeshBuilder(transform);
                Batches[material] = builder;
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

        public List<GameObject> BuildStatic()
        {
            List<GameObject> created = new List<GameObject>();
            foreach (KeyValuePair<Material, MeshBuilder> pair in Batches)
            {
                if (pair.Value.VertexCount == 0) continue;
                Mesh mesh = pair.Value.Build("batch_" + pair.Key.name);
                GameObject go = new GameObject("Batch_" + pair.Key.name);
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
            }
            return created;
        }
    }
}
