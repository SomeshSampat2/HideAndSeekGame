using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public enum SeekerState
    {
        Patrol,
        Investigate,
        Chase,
        Aim,
        Return
    }

    public enum SeekerForm
    {
        Curator,
        Player
    }

    public class Seeker
    {
        public readonly CharacterRig Rig;
        public readonly PoseAnimator Animator;
        public readonly GameObject Root;
        public Vector3 Position;
        public float Yaw = Mathf.PI;
        public bool Active;
        public SeekerState State = SeekerState.Patrol;
        public float Suspicion;
        public float Danger;
        public float DistanceToPlayer = 99f;
        public float LastCamo;
        public SeekerForm Form = SeekerForm.Curator;
        public bool Aiming;
        public float AimPitch;
        public bool Reloading;

        public Action<float> OnFootstep;
        public Action OnAlert;
        public Action<Vector3, Vector3, bool> OnShot;
        public Action OnCaught;

        private readonly NavGrid nav;
        private readonly List<BoxCollider3D> colliders;
        private readonly WorldQuery query;
        private readonly List<Vector3> waypoints;
        private int waypointIndex = 1;
        private List<Vector2> path = new List<Vector2>();
        private int pathIndex;
        private Vector3 lastKnown;
        private float lastSeen = -99f;
        private float time;
        private float grace;
        private float speed;
        private float waitTimer;
        private float scanBase;
        private float aimTimer;
        private float repathTimer;
        private float camoTimer;
        private float stepAccum;
        private float shotCooldown;
        private float flashTimer;
        private float tracerTimer;
        private bool visibleNow;
        private float lastExposure;
        private bool lastAlertState;
        private readonly Camouflage camo = new Camouflage();
        private readonly Transform lantern;
        private readonly Transform gun;
        private readonly Transform gunPivot;
        private readonly Transform muzzle;
        private readonly Material[] curatorMaterials;
        private readonly Material[] playerMaterials;
        private readonly List<GameObject> dress = new List<GameObject>();
        private readonly Light spot;
        private readonly Transform spotTarget;
        private readonly Light muzzleLight;
        private readonly GameObject muzzleFlash;
        private readonly LineRenderer tracer;
        private readonly GameObject shadow;
        private readonly Transform armL;
        private readonly Transform armR;

        private static readonly Vector3 Down = Vector3.down;
        private const float ArmUpper = 0.25f;
        private const float ArmLower = 0.37f;

        public Seeker(Transform parent, NavGrid nav, List<BoxCollider3D> colliders, WorldQuery query, List<Vector3> waypoints,
            MaterialLibrary library)
        {
            this.nav = nav;
            this.colliders = colliders;
            this.query = query;
            this.waypoints = waypoints;

            Shader lit = Shaders.Lit;
            Material porcelain = Lit(lit, "porcelain", MathX.Hex("#e6e0d2"), 0.72f, 0f, library.WeaveNormal);
            Material coat = Lit(lit, "curator coat", MathX.Hex("#15171b"), 0.24f, 0f, null);
            Material trousers = Lit(lit, "trousers", MathX.Hex("#101114"), 0.16f, 0f, null);
            Material boots = Lit(lit, "boots", MathX.Hex("#0a0a0c"), 0.5f, 0.1f, null);
            Material velvet = Lit(lit, "curator velvet", MathX.Hex("#1e3a2a"), 0.28f, 0f, library.WeaveNormal);
            Material brass = Lit(lit, "brass", MathX.Hex("#b08a3e"), 0.72f, 1f, null);
            Material wood = Lit(lit, "gun wood", MathX.Hex("#5a3420"), 0.5f, 0f, null);
            Material iron = Lit(lit, "gun iron", MathX.Hex("#1c1c1f"), 0.62f, 0.9f, null);
            Material glass = Lit(lit, "lantern glass", new Color(1f, 0.85f, 0.62f, 0.25f), 0.9f, 0f, null);
            MakeTransparent(glass, 0.25f);
            Material glow = Unlit(MathX.Hex("#ffb45c") * 3.4f);
            Shader paintShader = Shader.Find("ChromaHide/CharacterPaint");
            System.Func<string, string, Material> playerSurface = (name, hex) =>
            {
                if (paintShader != null)
                {
                    Material mat = new Material(paintShader) { name = name };
                    mat.SetColor("_BaseColor", MathX.Hex(hex));
                    mat.SetFloat("_Shade", 0.36f);
                    mat.SetFloat("_Rim", 0.045f);
                    mat.SetColor("_ShadowTint", MathX.Hex("#536383"));
                    mat.SetColor("_LightTint", MathX.Hex("#FFE7C8"));
                    mat.SetColor("_RimColor", MathX.Hex("#FF7E8E"));
                    return mat;
                }
                return Lit(lit, name, MathX.Hex(hex), 0.45f, 0f, library.WeaveNormal);
            };
            Material playerSkin = playerSurface("hunter porcelain", "#D8CEC0");
            Material playerCoat = playerSurface("hunter burgundy coat", "#3A1620");
            Material playerTrousers = playerSurface("hunter trousers", "#151A24");
            Material playerBoots = playerSurface("hunter boots", "#090B10");
            Material flower = Lit(lit, "carnation", MathX.Hex("#8c1f24"), 0.35f, 0f, null);

            curatorMaterials = new[] { porcelain, coat, trousers, boots };
            playerMaterials = new[] { playerSkin, playerCoat, playerTrousers, playerBoots };

            Rig = new CharacterRig(curatorMaterials, GameConfig.CuratorCharacterScale, 1024, PartMaterial);
            Animator = new PoseAnimator(Rig);
            Root = Rig.Root;
            Root.SetActive(false);
            Root.transform.SetParent(parent, false);
            armL = Rig.Bone(4);
            armR = Rig.Bone(5);

            // top hat
            GameObject hat = new GameObject("Top Hat");
            hat.transform.SetParent(Rig.HeadPivot, false);
            Primitive(hat.transform, PrimitiveType.Cylinder, "brim", new Vector3(0f, 0.3f, 0f), new Vector3(0.58f, 0.009f, 0.58f), coat, Quaternion.identity);
            Primitive(hat.transform, PrimitiveType.Cylinder, "crown", new Vector3(0f, 0.445f, 0f), new Vector3(0.33f, 0.14f, 0.36f), coat, Quaternion.identity);
            Primitive(hat.transform, PrimitiveType.Cylinder, "band", new Vector3(0f, 0.34f, 0f), new Vector3(0.366f, 0.025f, 0.366f), velvet, Quaternion.identity);
            dress.Add(hat);

            GameObject skirt = new GameObject("Tailcoat");
            skirt.transform.SetParent(Rig.HipsPivot, false);
            Primitive(skirt.transform, PrimitiveType.Cylinder, "skirt", new Vector3(0f, -0.18f, 0f), new Vector3(0.68f, 0.31f, 0.68f), coat, Quaternion.identity);
            for (int s = -1; s <= 1; s += 2)
                Primitive(skirt.transform, PrimitiveType.Cube, "tail", new Vector3(s * 0.13f, -0.38f, -0.2f), new Vector3(0.15f, 0.55f, 0.035f), coat, Quaternion.Euler(0f, 0f, s * 3f));
            dress.Add(skirt);

            GameObject shirt = new GameObject("Shirt");
            shirt.transform.SetParent(Rig.Bone(2), false);
            Primitive(shirt.transform, PrimitiveType.Cube, "shirt", new Vector3(0f, 0.17f, 0.197f), new Vector3(0.15f, 0.32f, 0.02f), porcelain, Quaternion.identity);
            for (int s = -1; s <= 1; s += 2)
                Primitive(shirt.transform, PrimitiveType.Cube, "vest", new Vector3(s * 0.115f, 0.15f, 0.188f), new Vector3(0.13f, 0.38f, 0.02f), velvet, Quaternion.Euler(0f, 0f, s * 7f));
            Primitive(shirt.transform, PrimitiveType.Cube, "bow", new Vector3(0f, 0.35f, 0.205f), new Vector3(0.1f, 0.04f, 0.02f), coat, Quaternion.identity);
            Primitive(shirt.transform, PrimitiveType.Sphere, "carnation", new Vector3(0.13f, 0.28f, 0.205f), Vector3.one * 0.044f, flower, Quaternion.identity);
            dress.Add(shirt);

            // lantern in the left hand
            GameObject lanternGo = new GameObject("Lantern");
            lanternGo.transform.SetParent(armL, false);
            lanternGo.transform.localPosition = new Vector3(0f, -0.3f, 0.02f);
            Primitive(lanternGo.transform, PrimitiveType.Cylinder, "cage", new Vector3(0f, -0.12f, 0f), new Vector3(0.15f, 0.085f, 0.15f), brass, Quaternion.identity);
            Primitive(lanternGo.transform, PrimitiveType.Cylinder, "glass", new Vector3(0f, -0.12f, 0f), new Vector3(0.13f, 0.075f, 0.13f), glass, Quaternion.identity);
            Primitive(lanternGo.transform, PrimitiveType.Sphere, "core", new Vector3(0f, -0.12f, 0f), Vector3.one * 0.085f, glow, Quaternion.identity);
            Primitive(lanternGo.transform, PrimitiveType.Cylinder, "top", new Vector3(0f, -0.02f, 0f), new Vector3(0.18f, 0.035f, 0.18f), brass, Quaternion.identity);
            Primitive(lanternGo.transform, PrimitiveType.Cylinder, "bottom", new Vector3(0f, -0.21f, 0f), new Vector3(0.17f, 0.01f, 0.17f), brass, Quaternion.identity);
            dress.Add(lanternGo);
            lantern = lanternGo.transform;

            // rifle: a proper bolt-action silhouette, built as five material meshes
            Material lens = Lit(lit, "scope lens", MathX.Hex("#0d1620"), 0.95f, 0.25f, null);
            Material paintSmear = Lit(lit, "rifle paint", MathX.Hex("#7a2a2a"), 0.3f, 0f, null);
            GameObject gunGo = new GameObject("Rifle");
            gunGo.transform.SetParent(armR, false);
            gunGo.transform.localPosition = new Vector3(0f, -0.3f, 0f);
            gunGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            BuildRifle(gunGo.transform, wood, iron, brass, lens, paintSmear);
            gun = gunGo.transform;

            GameObject pivot = new GameObject("gunPivot");
            pivot.transform.SetParent(Rig.BodyRoot, false);
            pivot.transform.localPosition = new Vector3(0.22f, 1.22f, 0.28f);
            pivot.transform.localRotation = Quaternion.Euler(17f, 0f, 0f);
            gunPivot = pivot.transform;

            GameObject flash = new GameObject("Muzzle Flash");
            flash.transform.SetParent(gun, false);
            flash.transform.localPosition = new Vector3(0f, 0f, 0.7f);
            flash.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            MeshBuilder flashMesh = new MeshBuilder();
            flashMesh.Cone(Vector3.zero, 0.075f, 0.3f, 8, Color.white);
            flash.AddComponent<MeshFilter>().sharedMesh = flashMesh.Build("muzzle flash");
            MeshRenderer flashRenderer = flash.AddComponent<MeshRenderer>();
            flashRenderer.sharedMaterial = glow;
            flashRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flashRenderer.receiveShadows = false;
            muzzleFlash = flash;
            muzzleFlash.SetActive(false);
            muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(gun, false);
            muzzle.localPosition = new Vector3(0f, 0f, 0.7f);

            GameObject flashLightGo = new GameObject("Muzzle Light");
            flashLightGo.transform.SetParent(gun, false);
            flashLightGo.transform.localPosition = new Vector3(0f, 0f, 0.7f);
            muzzleLight = flashLightGo.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.color = new Color(1f, 0.75f, 0.35f);
            muzzleLight.range = 7f;
            muzzleLight.intensity = 0f;

            GameObject spotGo = new GameObject("Lantern Spot");
            spotGo.transform.SetParent(parent, false);
            spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.85f, 0.63f);
            spot.range = 15f;
            spot.spotAngle = 60f;
            spot.innerSpotAngle = 32f;
            spot.intensity = 7f;
            spot.shadows = LightShadows.None;
            spot.enabled = false;
            spotTarget = new GameObject("Lantern Target").transform;
            spotTarget.SetParent(parent, false);
            spot.transform.SetParent(parent, false);

            GameObject tracerGo = new GameObject("Tracer");
            tracerGo.transform.SetParent(parent, false);
            tracer = tracerGo.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.startWidth = 0.018f;
            tracer.endWidth = 0.006f;
            tracer.useWorldSpace = true;
            tracer.sharedMaterial = TracerMaterial();
            tracer.startColor = new Color(1f, 0.85f, 0.62f, 0.85f);
            tracer.endColor = new Color(1f, 0.85f, 0.62f, 0f);
            tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tracer.receiveShadows = false;
            tracer.enabled = false;

            GameObject shadowGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadowGo.name = "Blob Shadow";
            UnityEngine.Object.Destroy(shadowGo.GetComponent<Collider>());
            shadowGo.transform.SetParent(Root.transform, false);
            shadowGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shadowGo.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            shadowGo.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
            shadowGo.GetComponent<MeshRenderer>().sharedMaterial = BlobShadowMaterial();
            shadowGo.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            shadow = shadowGo;
        }

        private static int PartMaterial(string part)
        {
            if (part == "head" || part == "handL" || part == "handR") return 0;
            if (part == "legL" || part == "legR") return 2;
            if (part == "footL" || part == "footR") return 3;
            return 1;
        }

        private static Material Lit(Shader shader, string name, Color color, float smoothness, float metallic, Texture2D normal)
        {
            Material m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", 0.2f);
                m.EnableKeyword("_NORMALMAP");
            }
            return m;
        }

        private static Material Unlit(Color color)
        {
            Material m = new Material(Shaders.Unlit) { name = "glow" };
            m.SetColor("_BaseColor", color);
            return m;
        }

        private static void MakeTransparent(Material m, float alpha)
        {
            Color c = m.GetColor("_BaseColor");
            c.a = alpha;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
        }

        private static Material TracerMaterial()
        {
            Material m = new Material(Shaders.Unlit) { name = "tracer" };
            m.SetColor("_BaseColor", new Color(1f, 0.85f, 0.62f, 0.9f));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3100;
            return m;
        }

        private static Material BlobShadowMaterial()
        {
            Texture2D tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Mathf.Sqrt((x - 32f) * (x - 32f) + (y - 32f) * (y - 32f)) / 32f;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * 0.62f;
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, a));
            }
            tex.Apply();
            Material m = new Material(Shaders.Unlit) { name = "blob shadow" };
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0.6f));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            return m;
        }

        private static void Primitive(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, Quaternion rotation)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.Destroy(collider);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }

        /// <summary>
        /// A bolt-action rifle built from lofted boxes and cylinders: butt stock with cheek rest,
        /// receiver, bolt handle, magazine, trigger guard, tapered fore-end, barrel with muzzle
        /// brake and sights, and a brass scope with glass. Four merged meshes, four draw calls.
        /// </summary>
        private static void BuildRifle(Transform parent, Material wood, Material iron, Material brass, Material lens, Material paint)
        {
            MeshBuilder w = new MeshBuilder();
            MeshBuilder ir = new MeshBuilder();
            MeshBuilder br = new MeshBuilder();
            MeshBuilder gl = new MeshBuilder();
            MeshBuilder pt = new MeshBuilder();
            Color c = Color.white;

            // butt stock and cheek rest
            w.Box(new Vector3(0f, -0.012f, -0.33f), new Vector3(0.05f, 0.105f, 0.22f), 0.4f, c);
            w.Box(new Vector3(0f, 0.042f, -0.3f), new Vector3(0.044f, 0.032f, 0.16f), 0.4f, c);
            br.Box(new Vector3(0f, -0.012f, -0.448f), new Vector3(0.054f, 0.118f, 0.018f), 0.4f, c);
            // wrist and grip
            w.Box(new Vector3(0f, -0.045f, -0.172f), new Vector3(0.046f, 0.098f, 0.1f), 0.4f, c);
            // receiver, bolt shroud, bolt handle
            ir.Box(new Vector3(0f, 0.016f, -0.052f), new Vector3(0.058f, 0.084f, 0.215f), 0.4f, c);
            ir.CylinderBetween(new Vector3(-0.022f, 0.024f, -0.108f), new Vector3(-0.088f, -0.008f, -0.094f), 0.009f, 0.007f, 6, 0.4f, c);
            br.Sphere(new Vector3(-0.093f, -0.011f, -0.093f), 0.014f, 8, 6, c);
            // magazine
            ir.Box(new Vector3(0f, -0.058f, -0.06f), new Vector3(0.044f, 0.086f, 0.078f), 0.4f, c);
            // trigger guard and trigger
            ir.Box(new Vector3(0f, -0.072f, -0.132f), new Vector3(0.014f, 0.052f, 0.012f), 0.4f, c);
            ir.Box(new Vector3(0f, -0.092f, -0.098f), new Vector3(0.014f, 0.012f, 0.082f), 0.4f, c);
            ir.Box(new Vector3(0f, -0.076f, -0.062f), new Vector3(0.014f, 0.042f, 0.012f), 0.4f, c);
            br.Box(new Vector3(0f, -0.078f, -0.09f), new Vector3(0.007f, 0.03f, 0.009f), 0.4f, c);
            // fore-end with nose cap
            w.Box(new Vector3(0f, -0.004f, 0.15f), new Vector3(0.05f, 0.058f, 0.24f), 0.4f, c);
            w.Box(new Vector3(0f, -0.002f, 0.285f), new Vector3(0.046f, 0.05f, 0.06f), 0.4f, c);
            br.Box(new Vector3(0f, -0.003f, 0.318f), new Vector3(0.052f, 0.06f, 0.018f), 0.4f, c);
            // barrel, band, muzzle brake, sights
            ir.CylinderBetween(new Vector3(0f, 0.018f, 0.19f), new Vector3(0f, 0.018f, 0.655f), 0.013f, 0.0115f, 10, 0.4f, c);
            br.CylinderBetween(new Vector3(0f, 0.018f, 0.28f), new Vector3(0f, 0.018f, 0.294f), 0.017f, 0.017f, 10, 0.4f, c);
            ir.CylinderBetween(new Vector3(0f, 0.018f, 0.655f), new Vector3(0f, 0.018f, 0.695f), 0.02f, 0.017f, 10, 0.4f, c);
            ir.Box(new Vector3(0f, 0.04f, 0.628f), new Vector3(0.008f, 0.026f, 0.012f), 0.4f, c);
            ir.Box(new Vector3(0f, 0.062f, 0.02f), new Vector3(0.03f, 0.012f, 0.014f), 0.4f, c);
            // scope mounts and tube
            br.Box(new Vector3(0f, 0.06f, -0.1f), new Vector3(0.03f, 0.022f, 0.03f), 0.4f, c);
            br.Box(new Vector3(0f, 0.06f, 0.055f), new Vector3(0.03f, 0.022f, 0.03f), 0.4f, c);
            br.CylinderBetween(new Vector3(0f, 0.085f, -0.13f), new Vector3(0f, 0.085f, 0.12f), 0.021f, 0.021f, 12, 0.4f, c);
            br.CylinderBetween(new Vector3(0f, 0.085f, -0.168f), new Vector3(0f, 0.085f, -0.13f), 0.03f, 0.023f, 12, 0.4f, c);
            br.CylinderBetween(new Vector3(0f, 0.085f, 0.12f), new Vector3(0f, 0.085f, 0.162f), 0.023f, 0.035f, 12, 0.4f, c);
            br.CylinderBetween(new Vector3(0f, 0.105f, 0.0f), new Vector3(0f, 0.121f, 0.0f), 0.012f, 0.012f, 8, 0.4f, c);
            gl.CylinderBetween(new Vector3(0f, 0.085f, -0.171f), new Vector3(0f, 0.085f, -0.164f), 0.027f, 0.027f, 12, 0.4f, c);
            gl.CylinderBetween(new Vector3(0f, 0.085f, 0.163f), new Vector3(0f, 0.085f, 0.169f), 0.033f, 0.033f, 12, 0.4f, c);
            // paint smears on the stock, a nod to the house
            pt.Ellipsoid(new Vector3(0.026f, 0.02f, -0.3f), new Vector3(0.008f, 0.03f, 0.05f), 8, 5, c);
            pt.Ellipsoid(new Vector3(-0.026f, -0.02f, -0.24f), new Vector3(0.006f, 0.022f, 0.035f), 8, 5, c);
            pt.Ellipsoid(new Vector3(0.026f, 0.005f, 0.13f), new Vector3(0.006f, 0.02f, 0.04f), 8, 5, c);

            AttachRifleMesh(parent, "rifle wood", w, wood);
            AttachRifleMesh(parent, "rifle iron", ir, iron);
            AttachRifleMesh(parent, "rifle brass", br, brass);
            AttachRifleMesh(parent, "rifle lens", gl, lens);
            AttachRifleMesh(parent, "rifle paint", pt, paint);
        }

        private static void AttachRifleMesh(Transform parent, string name, MeshBuilder builder, Material material)
        {
            if (builder.VertexCount == 0) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = builder.Build(name);
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = false;
        }

        public void SetForm(SeekerForm form)
        {
            if (Form == form) return;
            Form = form;
            bool player = form == SeekerForm.Player;
            foreach (GameObject part in dress) part.SetActive(!player);
            Rig.Renderer.sharedMaterials = player ? playerMaterials : curatorMaterials;
            Rig.BodyRoot.localScale = Vector3.one * (player ? GameConfig.HunterCharacterScale : GameConfig.CuratorCharacterScale);
            shadow.SetActive(player);
            spot.enabled = !player && Active;

            if (player)
            {
                gun.SetParent(gunPivot, false);
                gun.localPosition = Vector3.zero;
                gun.localRotation = Quaternion.identity;
                gunPivot.localPosition = new Vector3(0.22f, 1.22f, 0.28f);
                gunPivot.localRotation = Quaternion.Euler(17f, 0f, 0f);
                Aiming = false;
                Reloading = false;
                Animator.SetPose(PoseName.Stand);
            }
            else
            {
                gun.SetParent(armR, false);
                gun.localPosition = new Vector3(0f, -0.3f, 0f);
                gun.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        public bool Climbing;
        private float climbWeight;

        public void SetClimbing(bool climbing)
        {
            Climbing = climbing;
            if (Form == SeekerForm.Player) Animator.SetPose(climbing ? PoseName.Climb : Aiming ? PoseName.Aim : PoseName.Stand);
        }

        public void SetAim(bool aiming, float pitch)
        {
            Aiming = aiming;
            AimPitch = pitch;
            if (Form == SeekerForm.Player) Animator.SetPose(Climbing ? PoseName.Climb : aiming ? PoseName.Aim : PoseName.Stand);
        }

        public void SetReloading(bool reloading)
        {
            Reloading = reloading;
        }

        public void SetRifleTarget(Vector3 target)
        {
            rifleTarget = target;
            hasRifleTarget = true;
        }

        public void Kick(float amount)
        {
            // visual kick handled in UpdatePlayerRig
            gunKick = Mathf.Min(0.1f, gunKick + amount);
            gunRaise = 0.22f;
        }

        private float gunKick;
        private float gunRaise;
        private float aimWeight;
        private float reloadWeight;
        private Vector3 rifleTarget;
        private bool hasRifleTarget;

        public void Start(Vector3 spawn, float yaw = Mathf.PI)
        {
            SetForm(SeekerForm.Curator);
            Position = spawn;
            Yaw = yaw;
            Active = true;
            Root.SetActive(true);
            spot.enabled = true;
            Suspicion = 0f;
            Danger = 0f;
            State = SeekerState.Patrol;
            waypointIndex = 1;
            path.Clear();
            pathIndex = 0;
            grace = 2.6f;
            aimTimer = 0f;
            lastSeen = -99f;
            Animator.SetPose(PoseName.Stand);
            Root.transform.position = Position;
            Root.transform.rotation = Quaternion.Euler(0f, Yaw * Mathf.Rad2Deg, 0f);
        }

        public void ForceAlert(Vector3 position)
        {
            Suspicion = 1f;
            lastKnown = position;
            lastSeen = time;
            State = SeekerState.Chase;
            repathTimer = 0f;
            SetPath(position.x, position.z);
        }

        public void Possess(Vector3 position, float yaw = 0f)
        {
            SetForm(SeekerForm.Player);
            Active = false;
            Root.SetActive(true);
            spot.enabled = false;
            Position = position;
            Yaw = yaw;
            Suspicion = 0f;
            Danger = 0f;
            speed = 0f;
            Aiming = false;
            Climbing = false;
            climbWeight = 0f;
            AimPitch = 0f;
            Reloading = false;
            aimWeight = 0f;
            reloadWeight = 0f;
            gunKick = 0f;
            gunRaise = 0f;
            Animator.SetPose(PoseName.Stand);
            flashTimer = 0f;
            tracerTimer = 0f;
            tracer.enabled = false;
            muzzleFlash.SetActive(false);
            muzzleLight.intensity = 0f;
            Root.transform.position = Position;
            Root.transform.rotation = Quaternion.Euler(0f, Yaw * Mathf.Rad2Deg, 0f);
            UpdatePlayerRig(0.016f);
        }

        public void Preview(Vector3 position, float yaw = 0f)
        {
            Possess(position, yaw);
        }

        public void Freeze()
        {
            Active = false;
            speed = 0f;
        }

        public Vector3 MuzzleWorld()
        {
            return muzzle.position;
        }

        public void ShotVisual(Vector3 endpoint)
        {
            flashTimer = 0.09f;
            tracerTimer = 0.12f;
            if (Form == SeekerForm.Player) UpdatePlayerRig(0.016f);
            Vector3 start = MuzzleWorld();
            tracer.SetPosition(0, start);
            tracer.SetPosition(1, endpoint);
            tracer.enabled = true;
            muzzleFlash.SetActive(true);
        }

        public void Stop()
        {
            Active = false;
            Root.SetActive(false);
            spot.enabled = false;
            tracer.enabled = false;
            muzzleFlash.SetActive(false);
            muzzleLight.intensity = 0f;
            Animator.SetPose(PoseName.Stand);
        }

        public void UpdateVisualOnly(float dt, float speedValue = 0f)
        {
            time += dt;
            flashTimer -= dt;
            tracerTimer -= dt;
            muzzleFlash.SetActive(flashTimer > 0f);
            muzzleLight.intensity = flashTimer > 0f ? 7f : 0f;
            tracer.enabled = tracerTimer > 0f;
            Animator.Update(dt, speedValue, time);
            Root.transform.position = Position;
            Root.transform.rotation = Quaternion.Euler(0f, Yaw * Mathf.Rad2Deg, 0f);
            if (Form == SeekerForm.Player) UpdatePlayerRig(dt);
            if (spot.enabled)
            {
                spot.transform.position = lantern.position;
                spotTarget.position = Position + new Vector3(Mathf.Sin(Yaw) * 9f, 1.1f, Mathf.Cos(Yaw) * 9f);
                spot.transform.rotation = Quaternion.LookRotation((spotTarget.position - spot.transform.position).normalized);
                spot.intensity = 7f + Mathf.Sin(time * 11.3f) * 0.6f;
            }
        }

        private void UpdatePlayerRig(float dt)
        {
            aimWeight = MathX.Damp(aimWeight, Aiming ? 1f : 0f, 14f, dt);
            reloadWeight = MathX.Damp(reloadWeight, Reloading ? 1f : 0f, 10f, dt);
            gunKick = MathX.Damp(gunKick, 0f, 18f, dt);
            gunRaise = Mathf.Max(0f, gunRaise - dt);

            float w = aimWeight;
            float raise = Mathf.Clamp01(gunRaise / 0.22f);
            float carryPitch = AimPitch + 0.3f;
            float basePitch = Mathf.Lerp(carryPitch, AimPitch, w);
            float pitch = Mathf.Lerp(basePitch, AimPitch, raise * 0.85f) + reloadWeight * 0.3f - gunKick * 2.2f;
            float yaw = Mathf.Lerp(0.1f, 0f, Mathf.Max(w, raise));
            Vector3 rest = new Vector3(0.22f, 1.22f, 0.28f);
            Vector3 aimed = new Vector3(0.22f, 1.28f, 0.34f);
            Vector3 pos = Vector3.Lerp(rest, aimed, w);
            pos.y -= reloadWeight * 0.09f;
            pos.z -= gunKick * 0.5f;
            gunPivot.localPosition = pos;
            float visualPitch = pitch;
            float visualYaw = yaw;
            if (hasRifleTarget)
            {
                Vector3 toTarget = rifleTarget - gunPivot.position;
                if (toTarget.sqrMagnitude > 0.001f)
                {
                    Vector3 localDir = Rig.BodyRoot.InverseTransformDirection(toTarget.normalized);
                    float horizontal = Mathf.Sqrt(localDir.x * localDir.x + localDir.z * localDir.z);
                    float targetPitch = Mathf.Atan2(-localDir.y, Mathf.Max(0.001f, horizontal));
                    float targetYaw = Mathf.Atan2(localDir.x, localDir.z);
                    float align = Mathf.Max(w, raise);
                    visualPitch = Mathf.Lerp(visualPitch, targetPitch, align);
                    visualYaw = Mathf.Lerp(visualYaw, targetYaw, align);
                }
            }
            gunPivot.localRotation = Quaternion.Euler(visualPitch * Mathf.Rad2Deg, visualYaw * Mathf.Rad2Deg, reloadWeight * 49f);

            climbWeight = MathX.Damp(climbWeight, Climbing ? 1f : 0f, 12f, dt);
            if (climbWeight > 0.001f)
            {
                // Sling the rifle across the back and let the climb animation use both hands.
                gunPivot.localPosition = Vector3.Lerp(gunPivot.localPosition, new Vector3(0.06f, 1.0f, -0.27f), climbWeight);
                gunPivot.localRotation = Quaternion.Slerp(gunPivot.localRotation, Quaternion.Euler(-72f, 0f, 8f), climbWeight);
                if (climbWeight > 0.55f) return;
            }

            // Two-bone IK: trigger hand on the grip, support hand on the fore-end, so the
            // rifle is actually held instead of floating beside the body.
            Vector3 grip = gunPivot.TransformPoint(new Vector3(0f, -0.05f, -0.115f));
            Vector3 fore = gunPivot.TransformPoint(new Vector3(0f, -0.02f, 0.1f));
            Vector3 poleRight = Rig.BodyRoot.TransformDirection(new Vector3(0.9f, -1f, -0.25f));
            Vector3 poleLeft = Rig.BodyRoot.TransformDirection(new Vector3(-0.9f, -1f, -0.25f));
            SolveArm(4, 5, grip, poleRight);
            SolveArm(6, 7, fore, poleLeft);
        }

        /// <summary>
        /// Analytic two-bone IK. Both arm bones rest pointing down their parent's -Y, so a
        /// FromToRotation from down to the solved direction gives the local rotations.
        /// </summary>
        private void SolveArm(int shoulderIndex, int elbowIndex, Vector3 targetWorld, Vector3 poleWorld)
        {
            Transform shoulder = Rig.Bone(shoulderIndex);
            Transform elbow = Rig.Bone(elbowIndex);
            Transform chest = Rig.Bone(2);
            float scale = Mathf.Max(0.001f, Rig.BodyRoot.lossyScale.y);
            float upper = ArmUpper * scale;
            float lower = ArmLower * scale;

            Vector3 shoulderPos = shoulder.position;
            Vector3 toTarget = targetWorld - shoulderPos;
            float distance = toTarget.magnitude;
            if (distance < 0.02f) return;
            float reach = Mathf.Clamp(distance, 0.08f, upper + lower - 0.002f);
            Vector3 dir = toTarget / distance;
            float cosA = Mathf.Clamp((upper * upper + reach * reach - lower * lower) / (2f * upper * reach), -1f, 1f);
            float angle = Mathf.Acos(cosA);
            Vector3 pole = poleWorld - dir * Vector3.Dot(poleWorld, dir);
            if (pole.sqrMagnitude < 0.0001f) pole = Vector3.down;
            pole.Normalize();
            Vector3 upperDir = dir * Mathf.Cos(angle) + pole * Mathf.Sin(angle);
            Vector3 elbowPos = shoulderPos + upperDir * upper;
            Vector3 lowerDir = (targetWorld - elbowPos).normalized;

            Vector3 chestUpper = Quaternion.Inverse(chest.rotation) * upperDir;
            shoulder.localRotation = Quaternion.FromToRotation(Vector3.down, chestUpper);
            Vector3 shoulderLower = Quaternion.Inverse(shoulder.rotation) * lowerDir;
            elbow.localRotation = Quaternion.FromToRotation(Vector3.down, shoulderLower);
        }

        public void Update(float dt, Vector3 playerPos, float playerSpeed, Character character, PaintSystem paint)
        {
            if (!Active) return;
            time += dt;
            grace -= dt;
            shotCooldown -= dt;
            flashTimer -= dt;
            tracerTimer -= dt;
            muzzleFlash.SetActive(flashTimer > 0f);
            muzzleLight.intensity = flashTimer > 0f ? 7f : 0f;
            tracer.enabled = tracerTimer > 0f;
            aimTimer = Mathf.Max(0f, aimTimer);

            Vector3 forward = new Vector3(Mathf.Sin(Yaw), 0f, Mathf.Cos(Yaw));
            Vector3 eye = Position + new Vector3(0f, GameConfig.SeekerEyeHeight, 0f) + forward * 0.12f;
            Vector3 toPlayer = playerPos - Position;
            toPlayer.y = 0f;
            DistanceToPlayer = toPlayer.magnitude;
            Vector3 dirToPlayer = DistanceToPlayer > 0.001f ? toPlayer / DistanceToPlayer : forward;
            float dot = Vector3.Dot(forward, dirToPlayer);
            bool inFov = dot > 0.6f;
            bool los = !query.Blocked(eye, playerPos + new Vector3(0f, GameConfig.PlayerChestHeight, 0f), 0.15f);
            visibleNow = inFov && los && grace <= 0f && DistanceToPlayer < GameConfig.VisionRange;

            if (visibleNow)
            {
                camoTimer -= dt;
                if (camoTimer <= 0f)
                {
                    camoTimer = 0.16f;
                    CamoResult result = camo.Evaluate(character, paint, eye, query);
                    LastCamo = result.Score;
                    float distFactor = Mathf.Clamp(1f - DistanceToPlayer / 18f, 0.12f, 1f);
                    float moveFactor = 1f + playerSpeed * 0.5f;
                    float proximity = 1f + Mathf.Clamp01(1f - DistanceToPlayer / 8f) * 0.55f;
                    float shape = (1f - result.PoseFactor) * 0.2f;
                    float moveNoise = playerSpeed > 0.45f ? 0.06f * moveFactor * distFactor : 0f;
                    PoseName pose = character.GetPose();
                    float presenceScale = pose == PoseName.Stand || pose == PoseName.Aim ? 0.85f
                        : pose == PoseName.Crouch || pose == PoseName.Sit ? 0.5f : 0.2f;
                    float presence = Mathf.Clamp01(1f - DistanceToPlayer / 4.6f) * presenceScale;
                    float exposure = Mathf.Clamp01((1f - result.Score) * distFactor * moveFactor * proximity + shape + moveNoise + presence);
                    lastExposure = exposure;
                    if (exposure > 0.015f)
                    {
                        lastKnown = playerPos;
                        lastSeen = time;
                    }
                }
                Suspicion += lastExposure * dt * 1.55f;
            }
            else
            {
                lastExposure = 0f;
                Suspicion -= dt * 0.2f;
            }

            if (grace <= 0f && playerSpeed > 0.8f && DistanceToPlayer < GameConfig.HearingRange)
            {
                Suspicion += dt * 0.055f * (1f - DistanceToPlayer / GameConfig.HearingRange);
                lastKnown = playerPos;
                lastSeen = Mathf.Max(lastSeen, time - 1f);
            }
            Suspicion = Mathf.Clamp01(Suspicion);

            if (Suspicion > 0.48f && !lastAlertState)
            {
                lastAlertState = true;
                OnAlert?.Invoke();
            }
            else if (Suspicion < 0.3f)
            {
                lastAlertState = false;
            }

            if (State != SeekerState.Aim)
            {
                if (Suspicion > 0.72f && time - lastSeen < 3.5f)
                {
                    State = SeekerState.Chase;
                }
                else if (Suspicion > 0.28f && State == SeekerState.Patrol)
                {
                    State = SeekerState.Investigate;
                    SetPath(lastKnown.x, lastKnown.z);
                }
                else if (State == SeekerState.Chase && (Suspicion < 0.34f || time - lastSeen > 5f))
                {
                    State = SeekerState.Investigate;
                    SetPath(lastKnown.x, lastKnown.z);
                }
                else if (State == SeekerState.Investigate && Suspicion < 0.1f && waitTimer <= 0f && pathIndex >= path.Count)
                {
                    State = SeekerState.Return;
                }
            }

            float moveSpeed = 0f;
            switch (State)
            {
                case SeekerState.Patrol: moveSpeed = UpdatePatrol(dt); break;
                case SeekerState.Investigate: moveSpeed = UpdateInvestigate(dt); break;
                case SeekerState.Chase: moveSpeed = UpdateChase(dt, playerPos); break;
                case SeekerState.Aim: UpdateAim(dt, playerPos, los); break;
                case SeekerState.Return: moveSpeed = UpdateReturn(dt); break;
            }

            if (State != SeekerState.Aim) Animator.SetPose(PoseName.Stand);
            speed = MathX.Damp(speed, moveSpeed, 8f, dt);
            Animator.Update(dt, speed, time);

            Root.transform.position = Position;
            Root.transform.rotation = Quaternion.Euler(0f, Yaw * Mathf.Rad2Deg, 0f);

            if (speed > 0.1f)
            {
                stepAccum += speed * dt;
                if (stepAccum > 0.82f)
                {
                    stepAccum = 0f;
                    OnFootstep?.Invoke(DistanceToPlayer);
                }
            }

            spot.transform.position = lantern.position;
            spotTarget.position = new Vector3(Position.x + Mathf.Sin(Yaw) * 9f, 1.1f, Position.z + Mathf.Cos(Yaw) * 9f);
            spot.transform.rotation = Quaternion.LookRotation((spotTarget.position - spot.transform.position).normalized);
            spot.intensity = 7f + Mathf.Sin(time * 11.3f) * 0.6f + Mathf.Sin(time * 6.1f) * 0.4f;

            Danger = Mathf.Clamp01(Suspicion * 0.8f + (visibleNow ? Mathf.Clamp01(1f - DistanceToPlayer / 14f) * 0.35f : 0f));
        }

        private float UpdatePatrol(float dt)
        {
            if (waitTimer > 0f)
            {
                waitTimer -= dt;
                Yaw = scanBase + Mathf.Sin(time * 1.5f) * 0.65f;
                return 0f;
            }
            if (pathIndex >= path.Count)
            {
                if (waypoints.Count == 0) return 0f;
                Vector3 wp = waypoints[waypointIndex % waypoints.Count];
                waypointIndex++;
                SetPath(wp.x, wp.z);
                if (path.Count == 0)
                {
                    waitTimer = 0.6f;
                    scanBase = Yaw;
                    return 0f;
                }
            }
            bool arrived = FollowPath(dt, 2.15f);
            if (arrived)
            {
                waitTimer = 1.35f;
                scanBase = Yaw;
            }
            return speed;
        }

        private float UpdateInvestigate(float dt)
        {
            if (waitTimer > 0f)
            {
                waitTimer -= dt;
                Yaw = scanBase + Mathf.Sin(time * 1.9f) * 0.9f;
                return 0f;
            }
            if (pathIndex >= path.Count)
            {
                waitTimer = 2.2f;
                scanBase = Yaw;
                return 0f;
            }
            bool arrived = FollowPath(dt, 2.3f);
            if (arrived)
            {
                waitTimer = 2.2f;
                scanBase = Yaw;
            }
            return speed;
        }

        private float UpdateChase(float dt, Vector3 playerPos)
        {
            repathTimer -= dt;
            if (repathTimer <= 0f)
            {
                repathTimer = 0.45f;
                SetPath(playerPos.x, playerPos.z);
            }
            if (visibleNow && DistanceToPlayer < 10.5f && shotCooldown <= 0f)
            {
                State = SeekerState.Aim;
                aimTimer = 0f;
                Animator.SetPose(PoseName.Aim);
                Yaw = Mathf.Atan2(playerPos.x - Position.x, playerPos.z - Position.z);
                return 0f;
            }
            bool arrived = FollowPath(dt, 2.85f);
            if (arrived) return 0f;
            return speed;
        }

        private void UpdateAim(float dt, Vector3 playerPos, bool los)
        {
            Animator.SetPose(PoseName.Aim);
            speed = 0f;
            Vector3 toPlayer = playerPos - Position;
            toPlayer.y = 0f;
            Yaw = MathX.DampAngle(Yaw, Mathf.Atan2(toPlayer.x, toPlayer.z), 14f, dt);
            if (!los || DistanceToPlayer > 13f)
            {
                State = SeekerState.Chase;
                aimTimer = 0f;
                return;
            }
            aimTimer += dt;
            if (aimTimer > GameConfig.AimDelay) Fire(playerPos);
        }

        private float UpdateReturn(float dt)
        {
            if (pathIndex >= path.Count)
            {
                if (waypoints.Count == 0) return 0f;
                int best = 0;
                float bestD = float.MaxValue;
                for (int i = 0; i < waypoints.Count; i++)
                {
                    float d = (waypoints[i] - Position).sqrMagnitude;
                    if (d < bestD)
                    {
                        bestD = d;
                        best = i;
                    }
                }
                waypointIndex = best;
                State = SeekerState.Patrol;
                waitTimer = 0.3f;
                return 0f;
            }
            bool arrived = FollowPath(dt, 2.1f);
            if (arrived)
            {
                State = SeekerState.Patrol;
                waitTimer = 0.4f;
            }
            return speed;
        }

        private void Fire(Vector3 playerPos)
        {
            aimTimer = 0f;
            shotCooldown = GameConfig.ShotCooldown;
            flashTimer = 0.09f;
            tracerTimer = 0.12f;
            Vector3 eye = Position + new Vector3(0f, GameConfig.SeekerEyeHeight, 0f) + new Vector3(Mathf.Sin(Yaw), 0f, Mathf.Cos(Yaw)) * 0.12f;
            Vector3 chest = playerPos + new Vector3(0f, GameConfig.PlayerChestHeight, 0f);
            bool los = !query.Blocked(eye, chest, 0.15f);
            bool hit = los && DistanceToPlayer < GameConfig.ShotRange;
            Vector3 target = hit
                ? chest
                : new Vector3(Position.x + Mathf.Sin(Yaw) * 12f, 1.1f, Position.z + Mathf.Cos(Yaw) * 12f);
            Vector3 start = MuzzleWorld();
            tracer.SetPosition(0, start);
            tracer.SetPosition(1, target);
            tracer.enabled = true;
            muzzleFlash.SetActive(true);
            OnShot?.Invoke(start, target, hit);
            if (hit)
            {
                OnCaught?.Invoke();
                State = SeekerState.Chase;
                Suspicion = 1f;
            }
            else
            {
                State = SeekerState.Chase;
            }
        }

        private bool FollowPath(float dt, float speedValue)
        {
            if (pathIndex >= path.Count) return true;
            Vector2 target = path[pathIndex];
            Vector3 delta = new Vector3(target.x - Position.x, 0f, target.y - Position.z);
            float dist = delta.magnitude;
            if (dist < 0.28f)
            {
                pathIndex++;
                return pathIndex >= path.Count;
            }
            delta /= dist;
            Yaw = MathX.DampAngle(Yaw, Mathf.Atan2(delta.x, delta.z), 10f, dt);
            MoveResult moved = Collision.MoveCapsule(Position.x, Position.z, delta.x * speedValue * dt, delta.z * speedValue * dt,
                0f, GameConfig.SeekerRadius, 1.5f, colliders);
            Position.x = moved.X;
            Position.z = moved.Z;
            speed = speedValue;
            if (moved.HitX || moved.HitZ)
            {
                pathIndex = Mathf.Min(path.Count, pathIndex + 1);
                repathTimer = 0f;
            }
            return false;
        }

        private void SetPath(float x, float z)
        {
            path = nav.FindPath(Position.x, Position.z, x, z);
            pathIndex = 0;
        }
    }
}
