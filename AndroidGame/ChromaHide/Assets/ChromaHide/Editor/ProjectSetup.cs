using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ChromaHide.EditorTools
{
    public static class ProjectSetup
    {
        private const string SettingsFolder = "Assets/ChromaHide/Settings";
        private const string ScenePath = "Assets/ChromaHide/Scenes/Boot.unity";
        private const string VersionName = "1.2.0";
        private const int VersionCode = 120;

        [MenuItem("Chroma Hide/Setup Project")]
        public static void SetupAll()
        {
            EnsureFolders();
            SetupPipeline();
            SetupPlayer();
            SetupAds();
            SetupIcons();
            GenerateTextures();
            CreateShaderProxies();
            ApplyTextureSettings();
            CreateNetworkPrefabs();
            CreateBootScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Chroma Hide project setup complete.");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/ChromaHide/Settings")) AssetDatabase.CreateFolder("Assets/ChromaHide", "Settings");
            if (!AssetDatabase.IsValidFolder("Assets/ChromaHide/Scenes")) AssetDatabase.CreateFolder("Assets/ChromaHide", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/Resources/Generated")) AssetDatabase.CreateFolder("Assets/Resources", "Generated");
        }

        private static void SetupPipeline()
        {
            string rendererPath = SettingsFolder + "/URP-Renderer.asset";
            string pipelinePath = SettingsFolder + "/URP-Asset.asset";

            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, rendererPath);
            }

            rendererData.renderingMode = RenderingMode.ForwardPlus;

            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }

            pipeline.supportsHDR = true;
            pipeline.renderScale = 1f;
            pipeline.msaaSampleCount = 2;
            pipeline.mainLightShadowmapResolution = 1024;
            pipeline.additionalLightsShadowmapResolution = 2048;
            pipeline.shadowDistance = 26f;
            pipeline.shadowCascadeCount = 3;
            pipeline.supportsCameraDepthTexture = true;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.maxAdditionalLightsCount = 8;

            SerializedObject pipelineObject = new SerializedObject(pipeline);
            SetBool(pipelineObject, "m_MainLightShadowsSupported", true);
            SetBool(pipelineObject, "m_AdditionalLightShadowsSupported", true);
            SetBool(pipelineObject, "m_AnyShadowsSupported", true);
            SetBool(pipelineObject, "m_SoftShadowsSupported", true);
            SerializedProperty softQuality = pipelineObject.FindProperty("m_SoftShadowQuality");
            if (softQuality != null) softQuality.intValue = 2;
            pipelineObject.ApplyModifiedPropertiesWithoutUndo();

            EnsureAmbientOcclusionFeature(rendererData);
            EditorUtility.SetDirty(pipeline);
            EditorUtility.SetDirty(rendererData);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int levels = QualitySettings.names.Length;
            for (int i = 0; i < levels; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(Mathf.Min(2, levels - 1), false);
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 4;
        }

        private static void SetBool(SerializedObject serialized, string property, bool value)
        {
            SerializedProperty prop = serialized.FindProperty(property);
            if (prop != null) prop.boolValue = value;
        }

        private static void SetBool(SerializedProperty parent, string property, bool value)
        {
            SerializedProperty prop = parent.FindPropertyRelative(property);
            if (prop != null) prop.boolValue = value;
        }

        private static void SetFloat(SerializedProperty parent, string property, float value)
        {
            SerializedProperty prop = parent.FindPropertyRelative(property);
            if (prop != null) prop.floatValue = value;
        }

        private static void SetInt(SerializedProperty parent, string property, int value)
        {
            SerializedProperty prop = parent.FindPropertyRelative(property);
            if (prop != null) prop.intValue = value;
        }

        private static void EnsureAmbientOcclusionFeature(UniversalRendererData rendererData)
        {
            ScreenSpaceAmbientOcclusion ssao = null;
            int index = -1;
            for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
            {
                ssao = rendererData.rendererFeatures[i] as ScreenSpaceAmbientOcclusion;
                if (ssao != null)
                {
                    index = i;
                    break;
                }
            }
            if (ssao == null)
            {
                ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ssao.name = "Screen Space Ambient Occlusion";
                AssetDatabase.AddObjectToAsset(ssao, rendererData);
                rendererData.rendererFeatures.Add(ssao);
                index = rendererData.rendererFeatures.Count - 1;
            }
            ssao.SetActive(true);

            SerializedObject ssaoObject = new SerializedObject(ssao);
            SerializedProperty settings = ssaoObject.FindProperty("m_Settings");
            if (settings != null)
            {
                SetFloat(settings, "Intensity", 0.58f);
                SetFloat(settings, "DirectLightingStrength", 0.12f);
                SetFloat(settings, "Radius", 0.16f);
                SetFloat(settings, "Falloff", 4f);
                SetInt(settings, "Samples", 1);
                SetInt(settings, "BlurQuality", 1);
                SetInt(settings, "NormalSamples", 1);
                SetInt(settings, "Source", 1);
                SetBool(settings, "Downsample", true);
                SetBool(settings, "AfterOpaque", false);
            }
            ssaoObject.ApplyModifiedPropertiesWithoutUndo();

            FieldInfo mapField = typeof(ScriptableRendererData).GetField("m_RendererFeatureMap", BindingFlags.NonPublic | BindingFlags.Instance);
            if (mapField != null)
            {
                List<long> map = mapField.GetValue(rendererData) as List<long>;
                if (map != null)
                {
                    while (map.Count < rendererData.rendererFeatures.Count) map.Add(0L);
                    if (index >= 0 && index < map.Count && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out _, out long localId)) map[index] = localId;
                }
            }
            EditorUtility.SetDirty(ssao);
        }

        private static void SetupPlayer()
        {
            PlayerSettings.productName = "Chroma Hide";
            PlayerSettings.companyName = "Innovate Labs";
            PlayerSettings.bundleVersion = VersionName;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.use32BitDisplayBuffer = true;
            PlayerSettings.preserveFramebufferAlpha = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.androidIsGame = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel37;
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.Android.keystoreName = "";
            PlayerSettings.Android.keyaliasName = "";
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.Android.blitType = AndroidBlitType.Always;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.innovatelabs.chromahide");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.Android.minifyRelease = false;
            PlayerSettings.Android.minifyDebug = false;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        }

        /// <summary>
        /// Mirrors AdConfig.AndroidAppId into the Google Mobile Ads plugin's settings asset, which
        /// the plugin reads at build time to stamp the AdMob app ID into the Android manifest.
        /// The plugin's settings type is internal, so it is reached through reflection.
        /// </summary>
        private static void SetupAds()
        {
            Type settingsType = null;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                settingsType = assembly.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings", false);
                if (settingsType != null) break;
            }
            if (settingsType == null)
            {
                Debug.LogWarning("Google Mobile Ads plugin is not loaded; skipped AdMob settings.");
                return;
            }
            MethodInfo load = settingsType.GetMethod("LoadInstance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            UnityEngine.Object settings = load != null ? load.Invoke(null, null) as UnityEngine.Object : null;
            PropertyInfo androidId = settingsType.GetProperty("GoogleMobileAdsAndroidAppId");
            if (settings == null || androidId == null || !androidId.CanWrite)
            {
                Debug.LogWarning("Google Mobile Ads settings could not be loaded; skipped AdMob settings.");
                return;
            }
            androidId.SetValue(settings, AdConfig.AndroidAppId);
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            SyncAdMobManifest();
            Debug.Log("AdMob Android app ID synced from AdConfig: " + AdConfig.AndroidAppId);
        }

        /// <summary>
        /// Writes the APPLICATION_ID meta-data into the plugin's Android library manifest directly.
        /// The plugin's own ManifestProcessor only compiles when Android is the active build target,
        /// so a build that switched platforms in the same Editor session would otherwise ship
        /// without the app ID and crash on launch.
        /// </summary>
        private static void SyncAdMobManifest()
        {
            UnityEditor.PackageManager.PackageInfo package = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.google.ads.mobile");
            if (package == null)
            {
                Debug.LogWarning("Google Mobile Ads package not found; skipped manifest sync.");
                return;
            }
            string manifestPath = Path.Combine(package.resolvedPath, "Plugins/Android/GoogleMobileAdsPlugin.androidlib/AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning("Google Mobile Ads Android manifest not found; skipped manifest sync.");
                return;
            }
            XNamespace ns = "http://schemas.android.com/apk/res/android";
            XDocument manifest = XDocument.Load(manifestPath);
            XElement application = manifest.Element("manifest")?.Element("application");
            if (application == null) return;
            XElement meta = application.Elements("meta-data")
                .FirstOrDefault(e => (string)e.Attribute(ns + "name") == "com.google.android.gms.ads.APPLICATION_ID");
            if (meta == null)
            {
                meta = new XElement("meta-data", new XAttribute(ns + "name", "com.google.android.gms.ads.APPLICATION_ID"));
                application.Add(meta);
            }
            if ((string)meta.Attribute(ns + "value") == AdConfig.AndroidAppId) return;
            meta.SetAttributeValue(ns + "value", AdConfig.AndroidAppId);
            manifest.Save(manifestPath);
            AssetDatabase.Refresh();
        }

        private static void SetupIcons()
        {
            ConfigurePlatformIcons(AndroidPlatformIconKind.Adaptive, "adaptive_background_", "adaptive_foreground_");
        }

        private static void ConfigurePlatformIcons(PlatformIconKind kind, string firstPrefix, string secondPrefix)
        {
            PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (PlatformIcon icon in icons)
            {
                Texture2D first = ConfigureIconTexture("Assets/ChromaHide/Icons/" + firstPrefix + icon.width + ".png");
                if (secondPrefix != null)
                {
                    Texture2D second = ConfigureIconTexture("Assets/ChromaHide/Icons/" + secondPrefix + icon.width + ".png");
                    if (first != null && second != null) icon.SetTextures(new[] { first, second });
                }
                else if (first != null) icon.SetTexture(first, 0);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }

        private static Texture2D ConfigureIconTexture(string path)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (texture == null || importer == null)
            {
                Debug.LogError("Missing launcher icon texture: " + path);
                return null;
            }
            bool changed = false;
            if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; changed = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (importer.crunchedCompression) { importer.crunchedCompression = false; changed = true; }
            if (importer.npotScale != TextureImporterNPOTScale.None) { importer.npotScale = TextureImporterNPOTScale.None; changed = true; }
            if (!importer.sRGBTexture) { importer.sRGBTexture = true; changed = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
            if (changed) importer.SaveAndReimport();
            return texture;
        }

        private static void GenerateTextures()
        {
            string folder = "Assets/Resources/Generated";
            TextureFactory.GenerateAll(folder);
            AssetDatabase.Refresh();
        }

        private static void CreateShaderProxies()
        {
            string folder = "Assets/Resources/Shaders";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Resources", "Shaders");

            Texture2D weave = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Generated/weave_normal.png");
            string glossPath = folder + "/Gloss.asset";
            Texture2D gloss = AssetDatabase.LoadAssetAtPath<Texture2D>(glossPath);
            if (gloss == null)
            {
                gloss = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color32[] pixels = new Color32[16];
                for (int i = 0; i < 16; i++) pixels[i] = new Color32(0, 0, 0, 140);
                gloss.SetPixels32(pixels);
                gloss.Apply();
                AssetDatabase.CreateAsset(gloss, glossPath);
            }

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            Shader vertexShader = Shader.Find("ChromaHide/VertexLit");

            Material lit = AssetDatabase.LoadAssetAtPath<Material>(folder + "/Lit.mat");
            if (lit == null)
            {
                lit = new Material(litShader) { name = "URP Lit Proxy" };
                AssetDatabase.CreateAsset(lit, folder + "/Lit.mat");
            }
            lit.shader = litShader;
            lit.SetTexture("_BumpMap", weave);
            lit.EnableKeyword("_NORMALMAP");
            lit.SetTexture("_MetallicGlossMap", gloss);
            lit.EnableKeyword("_METALLICSPECGLOSSMAP");
            lit.SetFloat("_Smoothness", 1f);
            lit.SetFloat("_Metallic", 1f);
            EditorUtility.SetDirty(lit);

            Material litTransparent = AssetDatabase.LoadAssetAtPath<Material>(folder + "/LitTransparent.mat");
            if (litTransparent == null)
            {
                litTransparent = new Material(litShader) { name = "URP Lit Transparent Proxy" };
                AssetDatabase.CreateAsset(litTransparent, folder + "/LitTransparent.mat");
            }
            litTransparent.shader = litShader;
            litTransparent.SetTexture("_BumpMap", weave);
            litTransparent.EnableKeyword("_NORMALMAP");
            litTransparent.SetTexture("_MetallicGlossMap", gloss);
            litTransparent.EnableKeyword("_METALLICSPECGLOSSMAP");
            litTransparent.SetFloat("_Surface", 1f);
            litTransparent.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            litTransparent.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            litTransparent.SetFloat("_ZWrite", 0f);
            litTransparent.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(litTransparent);

            Material unlit = AssetDatabase.LoadAssetAtPath<Material>(folder + "/Unlit.mat");
            if (unlit == null)
            {
                unlit = new Material(unlitShader) { name = "URP Unlit Proxy" };
                AssetDatabase.CreateAsset(unlit, folder + "/Unlit.mat");
            }
            unlit.shader = unlitShader;
            EditorUtility.SetDirty(unlit);

            Material unlitTransparent = AssetDatabase.LoadAssetAtPath<Material>(folder + "/UnlitTransparent.mat");
            if (unlitTransparent == null)
            {
                unlitTransparent = new Material(unlitShader) { name = "URP Unlit Transparent Proxy" };
                AssetDatabase.CreateAsset(unlitTransparent, folder + "/UnlitTransparent.mat");
            }
            unlitTransparent.shader = unlitShader;
            unlitTransparent.SetFloat("_Surface", 1f);
            unlitTransparent.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            unlitTransparent.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            unlitTransparent.SetFloat("_ZWrite", 0f);
            unlitTransparent.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            EditorUtility.SetDirty(unlitTransparent);

            Material vertex = AssetDatabase.LoadAssetAtPath<Material>(folder + "/Vertex.mat");
            if (vertex == null)
            {
                vertex = new Material(vertexShader) { name = "Vertex Lit Proxy" };
                AssetDatabase.CreateAsset(vertex, folder + "/Vertex.mat");
            }
            vertex.shader = vertexShader;
            EditorUtility.SetDirty(vertex);

            Shader shaftShader = Shader.Find("ChromaHide/Shaft");
            if (shaftShader != null)
            {
                Material shaft = AssetDatabase.LoadAssetAtPath<Material>(folder + "/Shaft.mat");
                if (shaft == null)
                {
                    shaft = new Material(shaftShader) { name = "Shaft Proxy" };
                    AssetDatabase.CreateAsset(shaft, folder + "/Shaft.mat");
                }
                shaft.shader = shaftShader;
                shaft.SetColor("_BaseColor", new Color(1f, 0.9f, 0.7f, 0.3f));
                EditorUtility.SetDirty(shaft);
            }

            UnityEngine.Object global = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("Assets/UniversalRenderPipelineGlobalSettings.asset");
            if (global != null)
            {
                SerializedObject so = new SerializedObject(global);
                SerializedProperty urpStrip = so.FindProperty("m_URPShaderStrippingSetting.m_StripUnusedVariants");
                if (urpStrip != null) urpStrip.intValue = 0;
                SerializedProperty strip = so.FindProperty("m_StripUnusedVariants");
                if (strip != null) strip.intValue = 0;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(global);
            }
        }

        private static void ApplyTextureSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                if (!TextureImportRules.Configure(importer, path)) continue;
                importer.SaveAndReimport();
            }
        }

        private static void CreateNetworkPrefabs()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources/NetworkPrefabs"))
                AssetDatabase.CreateFolder("Assets/Resources", "NetworkPrefabs");
            CreateNetworkPrefab<PlayerAvatar>("Assets/Resources/NetworkPrefabs/PlayerAvatar.prefab", "PlayerAvatar");
            CreateNetworkPrefab<RoundState>("Assets/Resources/NetworkPrefabs/RoundState.prefab", "RoundState");
        }

        private static void CreateNetworkPrefab<T>(string path, string objectName) where T : Component
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing == null)
            {
                GameObject instance = new GameObject(objectName);
                instance.AddComponent<Unity.Netcode.NetworkObject>();
                instance.AddComponent<T>();
                PrefabUtility.SaveAsPrefabAsset(instance, path);
                UnityEngine.Object.DestroyImmediate(instance);
                existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            EnsureNetworkObjectHash(existing, path);
        }

        private static void EnsureNetworkObjectHash(GameObject prefab, string path)
        {
            if (prefab == null) return;
            uint hash = 2166136261;
            string key = AssetDatabase.AssetPathToGUID(path) + ":" + prefab.name;
            foreach (byte b in Encoding.UTF8.GetBytes(key))
            {
                hash ^= b;
                hash *= 16777619;
            }
            if (hash == 0) hash = 1;

            GameObject contents = PrefabUtility.LoadPrefabContents(path);
            Unity.Netcode.NetworkObject networkObject = contents.GetComponent<Unity.Netcode.NetworkObject>();
            if (networkObject != null)
            {
                FieldInfo field = typeof(Unity.Netcode.NetworkObject).GetField("GlobalObjectIdHash", BindingFlags.Instance | BindingFlags.NonPublic);
                uint current = field != null ? (uint)field.GetValue(networkObject) : 0u;
                if (current == 0)
                {
                    if (field != null) field.SetValue(networkObject, hash);
                    SerializedObject serialized = new SerializedObject(networkObject);
                    SerializedProperty hashProperty = serialized.FindProperty("GlobalObjectIdHash");
                    if (hashProperty != null)
                    {
                        hashProperty.longValue = hash;
                        serialized.ApplyModifiedPropertiesWithoutUndo();
                    }
                    PrefabUtility.SaveAsPrefabAsset(contents, path);
                }
            }
            PrefabUtility.UnloadPrefabContents(contents);
        }

        private static void CreateBootScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject game = new GameObject("Game");
            game.AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>
        /// Android-only editor hooks (Google Mobile Ads' manifest and Gradle preprocessors) are
        /// compiled behind UNITY_ANDROID, which follows the active build target. Switching here
        /// keeps the documented build commands working even when the last build was desktop.
        /// </summary>
        private static bool EnsureActiveBuildTarget(BuildTargetGroup group, BuildTarget target)
        {
            if (EditorUserBuildSettings.activeBuildTarget == target) return true;
            Debug.Log("Switching active build target to " + target + ".");
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
            if (!switched) Debug.LogError("Could not switch active build target to " + target + ".");
            return switched;
        }

        [MenuItem("Chroma Hide/Build Desktop Test")]
        public static void BuildDesktop()
        {
            if (!EnsureActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX)) return;
            SetupAll();
            Directory.CreateDirectory("Builds");
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/ChromaHide.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.Development
            };
            UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Desktop build result: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("Chroma Hide/Build Desktop Release")]
        public static void BuildDesktopRelease()
        {
            if (!EnsureActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX)) return;
            SetupAll();
            Directory.CreateDirectory("Builds");
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/ChromaHide-Release.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };
            UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Desktop release build result: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("Chroma Hide/Build Android APK (Mono)")]
        public static void BuildAndroidMono()
        {
            if (!EnsureActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android)) return;
            SetupAll();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.Mono2x);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            Directory.CreateDirectory("Builds");
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/ChromaHide-mono.apk",
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };
            UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Android Mono build result: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [MenuItem("Chroma Hide/Build Android APK")]
        public static void BuildAndroid()
        {
            if (!EnsureActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android)) return;
            SetupAll();
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Disabled;
            Directory.CreateDirectory("Builds");
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/ChromaHide.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            UnityEditor.Build.Reporting.BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("Build result: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Chroma Hide/Build Android Bundle (AAB)")]
        public static void BuildAndroidBundle()
        {
            if (!EnsureActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android)) return;
            string keystorePath = Environment.GetEnvironmentVariable("CHROMAHIDE_KEYSTORE_PATH");
            string keystorePass = Environment.GetEnvironmentVariable("CHROMAHIDE_KEYSTORE_PASS");
            string keyAlias = Environment.GetEnvironmentVariable("CHROMAHIDE_KEY_ALIAS");
            string keyPass = Environment.GetEnvironmentVariable("CHROMAHIDE_KEY_PASS");
            List<string> missing = new List<string>();
            if (string.IsNullOrEmpty(keystorePath)) missing.Add("CHROMAHIDE_KEYSTORE_PATH");
            if (string.IsNullOrEmpty(keystorePass)) missing.Add("CHROMAHIDE_KEYSTORE_PASS");
            if (string.IsNullOrEmpty(keyAlias)) missing.Add("CHROMAHIDE_KEY_ALIAS");
            if (string.IsNullOrEmpty(keyPass)) missing.Add("CHROMAHIDE_KEY_PASS");
            bool fileMissing = !string.IsNullOrEmpty(keystorePath) && !File.Exists(keystorePath);
            if (missing.Count > 0 || fileMissing)
            {
                string message = "Android bundle signing is not configured.";
                if (missing.Count > 0) message += " Missing environment variables: " + string.Join(", ", missing) + ".";
                if (fileMissing) message += " Keystore file does not exist.";
                Debug.LogError(message);
                EditorApplication.Exit(1);
                return;
            }

            UnityEditor.Build.Reporting.BuildReport report = null;
            try
            {
                SetupAll();
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystorePath;
                PlayerSettings.Android.keystorePass = keystorePass;
                PlayerSettings.Android.keyaliasName = keyAlias;
                PlayerSettings.Android.keyaliasPass = keyPass;
                EditorUserBuildSettings.buildAppBundle = true;
                EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;
                Directory.CreateDirectory("Builds");
                BuildPlayerOptions options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = "Builds/ChromaHide.aab",
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                };
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Disabled;
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.keystoreName = "";
                PlayerSettings.Android.keystorePass = "";
                PlayerSettings.Android.keyaliasName = "";
                PlayerSettings.Android.keyaliasPass = "";
                AssetDatabase.SaveAssets();
            }

            if (report == null)
            {
                Debug.LogError("Android bundle result: Failed no build report");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log("Android bundle result: " + report.summary.result + " size=" + report.summary.totalSize);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
