using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace RedHoodSurvivor.Editor
{
    public static class VisualBaselineSetup
    {
        public const string ScenePath = "Assets/Scenes/MainGame.unity";
        public const string ProfilePath = "Assets/Settings/StorybookVolumeProfile.asset";
        public const string SkyboxMatPath = "Assets/Materials/StorybookSkyMat.mat";

        public static string ApplyAndVerify()
        {
            EnsureFolders();

            // 1. Import TMP Essential Resources if not yet present
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            }

            // 2. Quality tier -> highest desktop tier
            string[] names = QualitySettings.names;
            int targetTier = names.Length > 0 ? names.Length - 1 : 0;
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i].ToLowerInvariant().Contains("pc") || names[i].ToLowerInvariant().Contains("high") || names[i].ToLowerInvariant().Contains("ultra"))
                {
                    targetTier = i;
                }
            }
            QualitySettings.SetQualityLevel(targetTier, true);

            // Ensure HDR is enabled on active URP asset
            var urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urpAsset != null)
            {
                urpAsset.supportsHDR = true;
                urpAsset.shadowDistance = 65f;
                EditorUtility.SetDirty(urpAsset);
            }

            // 3. Open or create MainGame scene
            Scene scene;
            if (File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            }

            // 4. Skybox & Ambient & Fog (Palette-driven)
            Shader skyShader = Shader.Find("RedHood/StorybookSky");
            if (skyShader == null)
                throw new System.Exception("Shader 'RedHood/StorybookSky' not found or failed to compile.");

            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(SkyboxMatPath);
            if (skyMat == null)
            {
                skyMat = new Material(skyShader);
                AssetDatabase.CreateAsset(skyMat, SkyboxMatPath);
            }
            else
            {
                skyMat.shader = skyShader;
            }
            skyMat.SetColor("_TopColor", Palette.SkyTop);
            skyMat.SetColor("_HorizonColor", Palette.SkyHorizon);
            skyMat.SetColor("_BottomColor", Palette.SkyBottom);
            EditorUtility.SetDirty(skyMat);

            RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.AmbientSky;
            RenderSettings.ambientEquatorColor = Palette.AmbientEquator;
            RenderSettings.ambientGroundColor = Palette.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Palette.SkyBottom;
            RenderSettings.fogDensity = 0.014f;

            // 5. Key Directional Light
            Light mainLight = null;
            foreach (var l in Object.FindObjectsByType<Light>())
            {
                if (l.type == LightType.Directional) { mainLight = l; break; }
            }
            if (mainLight == null)
            {
                var go = new GameObject("Directional Light");
                mainLight = go.AddComponent<Light>();
                mainLight.type = LightType.Directional;
            }
            mainLight.color = Palette.SunDay;
            mainLight.intensity = 1.2f;
            mainLight.shadows = LightShadows.Soft;
            mainLight.transform.rotation = Quaternion.Euler(42f, 35f, 0f);

            // 6. Main Camera + PostProcessing
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            var camData = cam.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null) camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = ~0;
            cam.fieldOfView = 50f;

            // 7. Global Volume + Profile
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            profile.components.RemoveAll(c => c == null);

            if (!profile.TryGet<Tonemapping>(out var tonemapping))
                tonemapping = profile.Add<Tonemapping>(true);
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.Neutral;
            EnsureSubAsset(tonemapping, profile);

            if (!profile.TryGet<Bloom>(out var bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.1f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.35f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;
            EnsureSubAsset(bloom, profile);

            if (!profile.TryGet<Vignette>(out var vignette))
                vignette = profile.Add<Vignette>(true);
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.22f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.35f;
            vignette.color.overrideState = true;
            vignette.color.value = Palette.Shadow;
            EnsureSubAsset(vignette, profile);

            if (!profile.TryGet<ColorAdjustments>(out var colorAdj))
                colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 8f;
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 6f;
            EnsureSubAsset(colorAdj, profile);

            EditorUtility.SetDirty(profile);

            Volume globalVol = Object.FindAnyObjectByType<Volume>();
            if (globalVol == null)
            {
                var volGo = new GameObject("Global Volume");
                globalVol = volGo.AddComponent<Volume>();
            }
            globalVol.isGlobal = true;
            globalVol.priority = 1f;
            globalVol.sharedProfile = profile;

            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, ScenePath);

            // Register MainGame in EditorBuildSettings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            return $"Baseline OK | Tier={QualitySettings.GetQualityLevel()} ({names[QualitySettings.GetQualityLevel()]}) | HDR={urpAsset?.supportsHDR} | PostProc={camData.renderPostProcessing} | Volume={globalVol.sharedProfile != null} | VolOverrides={profile.components.Count} | RP={GraphicsSettings.currentRenderPipeline != null}";
        }

        static void EnsureSubAsset(VolumeComponent comp, VolumeProfile profile)
        {
            if (comp != null && !AssetDatabase.Contains(comp))
            {
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
        }

        public static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/Scenes",
                "Assets/Materials",
                "Assets/Settings",
                "Assets/Scripts",
                "Assets/Scripts/Core",
                "Assets/Scripts/Player",
                "Assets/Scripts/Combat",
                "Assets/Scripts/Enemies",
                "Assets/Scripts/Pickups",
                "Assets/Scripts/Effects",
                "Assets/Scripts/Audio",
                "Assets/Scripts/UI",
                "Assets/Scripts/World",
                "Assets/Shaders",
                "Assets/Editor"
            };
            foreach (string f in folders)
            {
                if (!AssetDatabase.IsValidFolder(f))
                {
                    string parent = Path.GetDirectoryName(f).Replace("\\", "/");
                    string name = Path.GetFileName(f);
                    AssetDatabase.CreateFolder(parent, name);
                }
            }
        }
    }
}
