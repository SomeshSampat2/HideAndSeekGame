using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public class PoseData
    {
        public float Height;
        public float BodyY;
        public float BodyRotX;
        public float BodyRotZ;
        public Vector3[] Joints;

        public PoseData(float height, float bodyY, float bodyRotX, float bodyRotZ)
        {
            Height = height;
            BodyY = bodyY;
            BodyRotX = bodyRotX;
            BodyRotZ = bodyRotZ;
            Joints = new Vector3[13];
        }
    }

    public static class Poses
    {
        public static readonly Dictionary<PoseName, PoseData> All = Build();

        private static Dictionary<PoseName, PoseData> Build()
        {
            Dictionary<PoseName, PoseData> d = new Dictionary<PoseName, PoseData>();

            PoseData stand = new PoseData(1.52f, 0f, 0f, 0f);
            stand.Joints[3] = new Vector3(0f, 0f, 0.09f);
            stand.Joints[5] = new Vector3(0f, 0f, -0.09f);
            stand.Joints[4] = new Vector3(-0.12f, 0f, 0f);
            stand.Joints[6] = new Vector3(-0.12f, 0f, 0f);
            stand.Joints[8] = new Vector3(0.04f, 0f, 0f);
            stand.Joints[11] = new Vector3(0.04f, 0f, 0f);
            d[PoseName.Stand] = stand;

            PoseData crouch = new PoseData(0.9f, -0.25f, 0.02f, 0f);
            crouch.Joints[0] = new Vector3(0.24f, 0f, 0f);
            crouch.Joints[1] = new Vector3(0.08f, 0f, 0f);
            crouch.Joints[2] = new Vector3(-0.22f, 0f, 0f);
            crouch.Joints[7] = new Vector3(-1.15f, 0f, 0.03f);
            crouch.Joints[10] = new Vector3(-1.15f, 0f, -0.03f);
            crouch.Joints[8] = new Vector3(1.72f, 0f, 0f);
            crouch.Joints[11] = new Vector3(1.72f, 0f, 0f);
            crouch.Joints[9] = new Vector3(-0.58f, 0f, 0f);
            crouch.Joints[12] = new Vector3(-0.58f, 0f, 0f);
            crouch.Joints[3] = new Vector3(-0.4f, 0f, 0.14f);
            crouch.Joints[5] = new Vector3(-0.4f, 0f, -0.14f);
            crouch.Joints[4] = new Vector3(-0.55f, 0f, 0f);
            crouch.Joints[6] = new Vector3(-0.55f, 0f, 0f);
            d[PoseName.Crouch] = crouch;

            PoseData curl = new PoseData(0.66f, -0.42f, 0.12f, 0f);
            curl.Joints[0] = new Vector3(1.15f, 0f, 0f);
            curl.Joints[1] = new Vector3(0.55f, 0f, 0f);
            curl.Joints[2] = new Vector3(0.65f, 0f, 0f);
            curl.Joints[7] = new Vector3(-2f, 0f, 0.08f);
            curl.Joints[10] = new Vector3(-2f, 0f, -0.08f);
            curl.Joints[8] = new Vector3(2.4f, 0f, 0f);
            curl.Joints[11] = new Vector3(2.4f, 0f, 0f);
            curl.Joints[9] = new Vector3(0.3f, 0f, 0f);
            curl.Joints[12] = new Vector3(0.3f, 0f, 0f);
            curl.Joints[3] = new Vector3(-1.6f, 0f, 0.18f);
            curl.Joints[5] = new Vector3(-1.6f, 0f, -0.18f);
            curl.Joints[4] = new Vector3(1.9f, 0f, 0f);
            curl.Joints[6] = new Vector3(1.9f, 0f, 0f);
            d[PoseName.Curl] = curl;

            PoseData lie = new PoseData(0.34f, 0.14f, Mathf.PI * 0.5f, 0f);
            lie.Joints[0] = new Vector3(0.04f, 0f, 0f);
            lie.Joints[1] = new Vector3(0.02f, 0f, 0f);
            lie.Joints[2] = new Vector3(0.1f, 0f, 0f);
            lie.Joints[7] = new Vector3(0.03f, 0f, 0.03f);
            lie.Joints[10] = new Vector3(0.03f, 0f, -0.03f);
            lie.Joints[8] = new Vector3(0.06f, 0f, 0f);
            lie.Joints[11] = new Vector3(0.06f, 0f, 0f);
            lie.Joints[9] = new Vector3(0.35f, 0f, 0f);
            lie.Joints[12] = new Vector3(0.35f, 0f, 0f);
            lie.Joints[3] = new Vector3(0f, 0f, 0.16f);
            lie.Joints[5] = new Vector3(0f, 0f, -0.16f);
            lie.Joints[4] = new Vector3(-0.1f, 0f, 0f);
            lie.Joints[6] = new Vector3(-0.1f, 0f, 0f);
            d[PoseName.Lie] = lie;

            PoseData sit = new PoseData(0.83f, -0.25f, 0f, 0f);
            sit.Joints[7] = new Vector3(-1.5f, 0f, 0.04f);
            sit.Joints[10] = new Vector3(-1.5f, 0f, -0.04f);
            sit.Joints[8] = new Vector3(1.6f, 0f, 0f);
            sit.Joints[11] = new Vector3(1.6f, 0f, 0f);
            sit.Joints[9] = new Vector3(-0.1f, 0f, 0f);
            sit.Joints[12] = new Vector3(-0.1f, 0f, 0f);
            sit.Joints[0] = new Vector3(0.1f, 0f, 0f);
            sit.Joints[3] = new Vector3(-0.55f, 0f, 0.12f);
            sit.Joints[5] = new Vector3(-0.55f, 0f, -0.12f);
            sit.Joints[4] = new Vector3(-0.85f, 0f, 0f);
            sit.Joints[6] = new Vector3(-0.85f, 0f, 0f);
            d[PoseName.Sit] = sit;

            PoseData aim = new PoseData(1.52f, 0f, 0f, 0f);
            aim.Joints[0] = new Vector3(0.04f, 0f, 0f);
            aim.Joints[1] = new Vector3(0.02f, 0f, 0f);
            aim.Joints[2] = new Vector3(-0.05f, 0f, 0f);
            aim.Joints[5] = new Vector3(-1.45f, 0f, -0.12f);
            aim.Joints[6] = new Vector3(-0.18f, 0f, 0f);
            aim.Joints[3] = new Vector3(-0.65f, 0f, 0.16f);
            aim.Joints[4] = new Vector3(-0.55f, 0f, 0f);
            aim.Joints[7] = new Vector3(0.02f, 0f, 0.03f);
            aim.Joints[10] = new Vector3(0.02f, 0f, -0.03f);
            aim.Joints[8] = new Vector3(0.04f, 0f, 0f);
            aim.Joints[11] = new Vector3(0.04f, 0f, 0f);
            d[PoseName.Aim] = aim;

            return d;
        }

        public static PoseData Get(PoseName name)
        {
            return All.TryGetValue(name, out PoseData p) ? p : All[PoseName.Stand];
        }

        public static float Height(PoseName name)
        {
            return Get(name).Height;
        }

        public static PoseName[] PlayerPoses = { PoseName.Stand, PoseName.Crouch, PoseName.Curl, PoseName.Lie, PoseName.Sit };

        public static string Label(PoseName name)
        {
            switch (name)
            {
                case PoseName.Stand: return "STAND";
                case PoseName.Crouch: return "CROUCH";
                case PoseName.Curl: return "CURL";
                case PoseName.Lie: return "LIE FLAT";
                case PoseName.Sit: return "SIT";
                default: return "AIM";
            }
        }
    }

    public class CharacterRig
    {
        public readonly GameObject Root;
        public readonly Transform BodyRoot;
        public readonly Transform[] Bones;
        public readonly SkinnedMeshRenderer Renderer;
        public readonly Transform HeadPivot;
        public readonly Transform HipsPivot;
        public readonly BodyMesh BodyData;
        public readonly Mesh Mesh;
        public readonly float Scale;

        public CharacterRig(Material[] materials, float scale, int atlas, System.Func<string, int> materialFor)
        {
            Scale = scale;
            Root = new GameObject("CharacterRig");
            BodyRoot = new GameObject("bodyRoot").transform;
            BodyRoot.SetParent(Root.transform, false);
            BodyRoot.localScale = Vector3.one * scale;

            HipsPivot = MakeBone("hips", BodyRoot, 0f, 0.72f, 0f);
            Transform spine = MakeBone("spine", HipsPivot, 0f, 0.1f, 0f);
            Transform chest = MakeBone("chest", spine, 0f, 0.42f, 0f);
            HeadPivot = MakeBone("head", chest, 0f, 0.14f, 0f);
            Transform shoulderL = MakeBone("shoulderL", chest, 0.208f, 0.1f, 0f);
            Transform elbowL = MakeBone("elbowL", shoulderL, 0f, -0.25f, 0f);
            Transform shoulderR = MakeBone("shoulderR", chest, -0.208f, 0.1f, 0f);
            Transform elbowR = MakeBone("elbowR", shoulderR, 0f, -0.25f, 0f);
            Transform hipL = MakeBone("hipL", HipsPivot, 0.118f, -0.02f, 0f);
            Transform kneeL = MakeBone("kneeL", hipL, 0f, -0.32f, 0f);
            Transform ankleL = MakeBone("ankleL", kneeL, 0f, -0.3f, 0f);
            Transform hipR = MakeBone("hipR", HipsPivot, -0.118f, -0.02f, 0f);
            Transform kneeR = MakeBone("kneeR", hipR, 0f, -0.32f, 0f);
            Transform ankleR = MakeBone("ankleR", kneeR, 0f, -0.3f, 0f);

            Bones = new[]
            {
                HipsPivot, spine, chest, HeadPivot,
                shoulderL, elbowL, shoulderR, elbowR,
                hipL, kneeL, ankleL, hipR, kneeR, ankleR
            };

            BodyData = new BodyMesh(atlas);
            BodyData.Build();
            Mesh = BodyData.Mesh;

            List<int>[] groups = new List<int>[materials.Length];
            for (int i = 0; i < groups.Length; i++) groups[i] = new List<int>();
            foreach (KeyValuePair<string, List<int>> pair in BodyData.PartTriangles)
            {
                int index = Mathf.Clamp(materialFor(pair.Key), 0, materials.Length - 1);
                groups[index].AddRange(pair.Value);
            }
            Mesh.subMeshCount = materials.Length;
            for (int i = 0; i < materials.Length; i++) Mesh.SetTriangles(groups[i], i, true);

            GameObject bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(BodyRoot, false);
            bodyGo.layer = GameConfig.CharacterLayer;
            Renderer = bodyGo.AddComponent<SkinnedMeshRenderer>();
            Renderer.sharedMesh = Mesh;
            Renderer.sharedMaterials = materials;
            Renderer.bones = Bones;
            Renderer.rootBone = HipsPivot;
            Renderer.quality = SkinQuality.Bone2;
            Renderer.updateWhenOffscreen = true;
            Renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Renderer.receiveShadows = false;

            Matrix4x4[] bindposes = new Matrix4x4[Bones.Length];
            for (int i = 0; i < Bones.Length; i++)
            {
                bindposes[i] = Bones[i].worldToLocalMatrix * bodyGo.transform.localToWorldMatrix;
            }
            Mesh.bindposes = bindposes;
        }

        private static Transform MakeBone(string name, Transform parent, float x, float y, float z)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, z);
            return go.transform;
        }

        public Transform Bone(int index)
        {
            return Bones[Mathf.Clamp(index, 0, Bones.Length - 1)];
        }

        public void SetLayer(int layer)
        {
            Root.layer = layer;
            foreach (Transform t in Root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }
    }

    public class PoseAnimator
    {
        public readonly CharacterRig Rig;
        public PoseName Pose = PoseName.Stand;
        private float phase;
        private float swing;
        private float posePulse;
        private float lastSpeed;
        private float accelPulse;

        public PoseAnimator(CharacterRig rig)
        {
            Rig = rig;
        }

        public void SetPose(PoseName pose)
        {
            if (Pose != pose) posePulse = 1f;
            Pose = pose;
        }

        public float Height => Poses.Height(Pose);

        public void Update(float dt, float speed, float elapsed)
        {
            PoseData pose = Poses.Get(Pose);
            float f = Mathf.Clamp01(speed / 2.6f);
            swing = MathX.Damp(swing, f, 8f, dt);
            phase += dt * (1.6f + speed * 2.6f);
            float s = swing;
            posePulse = Mathf.MoveTowards(posePulse, 0f, dt * 2.8f);
            float accel = dt > 0.0001f ? (speed - lastSpeed) / dt : 0f;
            lastSpeed = MathX.Damp(lastSpeed, speed, 14f, dt);
            accelPulse = MathX.Damp(accelPulse, Mathf.Clamp(accel * 0.012f, -0.05f, 0.06f), 7f, dt);

            bool walk = Pose == PoseName.Stand || Pose == PoseName.Crouch || Pose == PoseName.Sit || Pose == PoseName.Aim;
            float sin = Mathf.Sin(phase);
            float gaitRoll = Mathf.Sin(phase) * 0.032f * s;

            for (int i = 0; i < 13; i++)
            {
                Vector3 target = pose.Joints[i];
                if (walk && s > 0.01f)
                {
                    if (i == 7) target.x += sin * 0.5f * s;
                    if (i == 10) target.x += -sin * 0.5f * s;
                    if (i == 8) target.x += Mathf.Max(0f, -sin) * 0.55f * s;
                    if (i == 11) target.x += Mathf.Max(0f, sin) * 0.55f * s;
                    if (i == 9) target.x += Mathf.Max(0f, -sin) * 0.12f * s;
                    if (i == 12) target.x += Mathf.Max(0f, sin) * 0.12f * s;
                    if (i == 3) target.x += -sin * 0.32f * s;
                    if (i == 5) target.x += sin * 0.32f * s;
                    if (i == 4) target.x += Mathf.Max(0f, -sin) * 0.12f * s;
                    if (i == 6) target.x += Mathf.Max(0f, sin) * 0.12f * s;
                    if (i == 0) target.y += sin * 0.05f * s;
                    if (i == 1) target.y += sin * 0.035f * s;
                }
                if (Pose == PoseName.Lie && s > 0.01f)
                {
                    if (i == 3) target.x += sin * 0.22f * s;
                    if (i == 5) target.x += -sin * 0.22f * s;
                    if (i == 7) target.x += sin * 0.1f * s;
                    if (i == 10) target.x += -sin * 0.1f * s;
                }
                if (Pose == PoseName.Curl) target.z += Mathf.Sin(elapsed * 1.2f) * 0.012f;
                if (i == 2 && s < 0.25f)
                {
                    target.y += Mathf.Sin(elapsed * 0.34f) * 0.075f;
                    target.z += Mathf.Sin(elapsed * 0.47f + 0.8f) * 0.025f;
                }
                if ((i == 3 || i == 5) && s < 0.2f) target.x += Mathf.Sin(elapsed * 0.92f + i) * 0.025f;
                if (i == 1) target.z += gaitRoll * 0.55f;
                if (i == 2)
                {
                    target.z += Mathf.Sin(elapsed * 0.63f) * 0.02f - gaitRoll * 0.75f;
                    target.y += Mathf.Sin(elapsed * 0.41f) * 0.03f + sin * 0.025f * s;
                }

                Transform bone = Rig.Bone(i + 1);
                Quaternion wanted = Quaternion.Euler(target.x * Mathf.Rad2Deg, target.y * Mathf.Rad2Deg, target.z * Mathf.Rad2Deg);
                bone.localRotation = Quaternion.Slerp(bone.localRotation, wanted, 1f - Mathf.Exp(-12f * dt));
            }

            float bob = walk ? Mathf.Abs(Mathf.Sin(phase * 2f)) * 0.014f * s : 0f;
            float breathe = Mathf.Sin(elapsed * 1.35f) * 0.006f;
            Vector3 pos = Rig.BodyRoot.localPosition;
            pos.y = MathX.Damp(pos.y, pose.BodyY + bob + breathe, 11f, dt);
            Rig.BodyRoot.localPosition = pos;

            float forwardLean = walk ? 0.04f * s : 0f;
            float rotX = MathX.DampAngle(Rig.BodyRoot.localEulerAngles.x * Mathf.Deg2Rad, pose.BodyRotX + forwardLean, 10f, dt) * Mathf.Rad2Deg;
            float wobble = Pose == PoseName.Curl ? Mathf.Sin(elapsed * 1.1f) * 0.02f : 0f;
            float rotZ = MathX.DampAngle(Rig.BodyRoot.localEulerAngles.z * Mathf.Deg2Rad, pose.BodyRotZ + wobble + gaitRoll, 10f, dt) * Mathf.Rad2Deg;
            Rig.BodyRoot.localRotation = Quaternion.Euler(rotX, 0f, rotZ);

            float squash = Pose == PoseName.Lie ? 0.62f : Pose == PoseName.Curl ? 0.88f : 1f;
            float posePop = Mathf.Sin(posePulse * Mathf.PI) * 0.055f;
            float stretch = Mathf.Clamp(accelPulse + s * 0.018f, -0.035f, 0.052f);
            Vector3 scale = Rig.BodyRoot.localScale;
            scale.x = MathX.Damp(scale.x, Rig.Scale * (1f + posePop * 0.5f - stretch * 0.32f), 10f, dt);
            scale.y = MathX.Damp(scale.y, Rig.Scale * (1f - posePop + stretch), 10f, dt);
            scale.z = MathX.Damp(scale.z, Rig.Scale * squash * (1f + posePop * 0.5f - stretch * 0.18f), 10f, dt);
            Rig.BodyRoot.localScale = scale;

            Vector3 headPos = Rig.HeadPivot.localPosition;
            headPos.y = 0.14f + Mathf.Sin(elapsed * 1.35f) * 0.002f;
            Rig.HeadPivot.localPosition = headPos;
        }
    }

    public struct CamoSample
    {
        public Vector3 World;
        public string Part;
        public float U;
        public float V;

        public CamoSample(Vector3 world, string part, float u, float v)
        {
            World = world;
            Part = part;
            U = u;
            V = v;
        }
    }

    public class Character
    {
        public readonly CharacterRig Rig;
        public readonly PoseAnimator Animator;
        public readonly PaintSystem Paint;
        public readonly GameObject Root;
        public readonly int AtlasSize;
        public GameObject Shadow;
        private Material faceBackingMaterial;
        private Material faceInkMaterial;
        private Transform eyeL;
        private Transform eyeR;
        private float blinkOffset;

        public Character(int atlasSize, Texture2D weave, MaterialLibrary library, float scale = GameConfig.BaseCharacterScale)
        {
            AtlasSize = atlasSize;
            Paint = new PaintSystem(atlasSize, weave);
            Rig = new CharacterRig(new[] { Paint.Material }, scale, atlasSize, _ => 0);
            Animator = new PoseAnimator(Rig);
            Root = Rig.Root;
            CreateShadow();
            CreateFace();
        }

        private float HeightScale => Rig.Scale / GameConfig.BaseCharacterScale;

        private void CreateShadow()
        {
            Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Mathf.Sqrt((x - 32f) * (x - 32f) + (y - 32f) * (y - 32f)) / 32f;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * 0.82f;
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
            }
            tex.Apply();
            Material mat = new Material(Shaders.Unlit) { name = "character shadow" };
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0.72f));
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;

            Shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Shadow.name = "Blob Shadow";
            UnityEngine.Object.Destroy(Shadow.GetComponent<Collider>());
            Shadow.transform.SetParent(Root.transform, false);
            Shadow.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            Shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Shadow.transform.localScale = new Vector3(1.45f * HeightScale, 1.45f * HeightScale, 1f);
            MeshRenderer renderer = Shadow.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void CreateFace()
        {
            faceBackingMaterial = new Material(Shaders.Unlit) { name = "face backing" };
            faceInkMaterial = new Material(Shaders.Unlit) { name = "face ink" };
            faceBackingMaterial.SetColor("_BaseColor", MathX.Hex("#F3E9DC"));
            faceInkMaterial.SetColor("_BaseColor", MathX.Hex("#111018"));
            blinkOffset = UnityEngine.Random.Range(0f, 5f);

            eyeL = FacePart("eye backing L", PrimitiveType.Sphere, new Vector3(-0.056f, 0.13f, 0.154f), new Vector3(0.048f, 0.06f, 0.012f), faceBackingMaterial);
            FacePart("pupil L", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.019f, 0.027f, 0.007f), faceInkMaterial, eyeL);
            eyeR = FacePart("eye backing R", PrimitiveType.Sphere, new Vector3(0.056f, 0.13f, 0.154f), new Vector3(0.048f, 0.06f, 0.012f), faceBackingMaterial);
            FacePart("pupil R", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.019f, 0.027f, 0.007f), faceInkMaterial, eyeR);
            FacePart("mouth", PrimitiveType.Cube, new Vector3(0f, 0.066f, 0.151f), new Vector3(0.052f, 0.008f, 0.006f), faceInkMaterial);
        }

        private Transform FacePart(string name, PrimitiveType type, Vector3 localPosition, Vector3 localScale, Material material, Transform parentOverride = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            UnityEngine.Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parentOverride != null ? parentOverride : Rig.HeadPivot, false);
            if (parentOverride != null)
            {
                go.transform.localPosition = new Vector3(0f, 0f, 0.65f);
                go.transform.localScale = new Vector3(localScale.x / 0.048f, localScale.y / 0.06f, localScale.z / 0.012f);
            }
            else
            {
                go.transform.localPosition = localPosition;
                go.transform.localScale = localScale;
            }
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        public void SetPose(PoseName pose)
        {
            Animator.SetPose(pose);
            if (Shadow != null)
            {
                float scale = pose == PoseName.Lie ? 1.35f : pose == PoseName.Curl ? 0.9f : pose == PoseName.Crouch || pose == PoseName.Sit ? 1.08f : 1f;
                Shadow.transform.localScale = new Vector3(1.3f * scale * HeightScale, 1.3f * scale * HeightScale, 1f);
            }
        }

        public PoseName GetPose()
        {
            return Animator.Pose;
        }

        public float GetHeight()
        {
            return Animator.Height * HeightScale;
        }

        public void Update(float dt, float speed, float elapsed)
        {
            Animator.Update(dt, speed, elapsed);
            Paint.Update();
            if (faceBackingMaterial != null && faceInkMaterial != null)
            {
                Color head = Paint.SamplePart("head", 0.5f, 0.5f);
                Color backing = Color.Lerp(head, new Color(1f, 0.94f, 0.84f), 0.42f);
                faceBackingMaterial.SetColor("_BaseColor", backing);
                Color ink = Color.Lerp(new Color(0.035f, 0.028f, 0.04f), head, 0.18f);
                faceInkMaterial.SetColor("_BaseColor", ink);
                float cycle = Mathf.Repeat(elapsed + blinkOffset, 4.6f);
                float blink = cycle < 0.075f ? Mathf.Sin(cycle / 0.075f * Mathf.PI) : 0f;
                float poseClose = Animator.Pose == PoseName.Curl || Animator.Pose == PoseName.Lie ? 0.48f : Animator.Pose == PoseName.Crouch ? 0.28f : 0f;
                float close = Mathf.Max(blink, poseClose);
                Vector3 scaleL = eyeL.localScale;
                scaleL.y = 0.06f * (1f - close * 0.76f);
                eyeL.localScale = scaleL;
                Vector3 scaleR = eyeR.localScale;
                scaleR.y = 0.06f * (1f - close * 0.76f);
                eyeR.localScale = scaleR;
            }
        }

        public List<CamoSample> GetSamplePoints()
        {
            List<CamoSample> points = new List<CamoSample>(18);
            Transform head = Rig.Bone(3);
            points.Add(new CamoSample(head.TransformPoint(new Vector3(0f, 0.08f, 0f)), "head", 0.5f, 0.45f));
            Transform chest = Rig.Bone(2);
            points.Add(new CamoSample(chest.TransformPoint(new Vector3(0.12f, 0.04f, 0.02f)), "torso", 0.3f, 0.65f));
            points.Add(new CamoSample(chest.TransformPoint(new Vector3(-0.12f, 0.04f, 0.02f)), "torso", 0.7f, 0.65f));
            points.Add(new CamoSample(chest.TransformPoint(new Vector3(0f, -0.1f, 0.02f)), "torso", 0.5f, 0.45f));
            Transform hips = Rig.HipsPivot;
            points.Add(new CamoSample(hips.TransformPoint(new Vector3(0f, 0.05f, 0f)), "torso", 0.5f, 0.2f));
            points.Add(new CamoSample(Rig.Bone(4).TransformPoint(new Vector3(0f, -0.1f, 0f)), "armL", 0.5f, 0.45f));
            points.Add(new CamoSample(Rig.Bone(6).TransformPoint(new Vector3(0f, -0.1f, 0f)), "armR", 0.5f, 0.45f));
            points.Add(new CamoSample(Rig.Bone(5).TransformPoint(new Vector3(0f, -0.12f, 0f)), "armL", 0.5f, 0.8f));
            points.Add(new CamoSample(Rig.Bone(7).TransformPoint(new Vector3(0f, -0.12f, 0f)), "armR", 0.5f, 0.8f));
            points.Add(new CamoSample(Rig.Bone(8).TransformPoint(new Vector3(0f, -0.12f, 0f)), "legL", 0.5f, 0.2f));
            points.Add(new CamoSample(Rig.Bone(11).TransformPoint(new Vector3(0f, -0.12f, 0f)), "legR", 0.5f, 0.2f));
            points.Add(new CamoSample(Rig.Bone(9).TransformPoint(new Vector3(0f, 0f, 0f)), "legL", 0.5f, 0.55f));
            points.Add(new CamoSample(Rig.Bone(12).TransformPoint(new Vector3(0f, 0f, 0f)), "legR", 0.5f, 0.55f));
            points.Add(new CamoSample(Rig.Bone(10).TransformPoint(new Vector3(0f, 0f, 0f)), "footL", 0.5f, 0.5f));
            points.Add(new CamoSample(Rig.Bone(13).TransformPoint(new Vector3(0f, 0f, 0f)), "footR", 0.5f, 0.5f));
            return points;
        }
    }
}
