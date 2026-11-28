using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Builds the stylized Storybook Forest arena (moss floor, toon trees, stumps,
    /// red mushrooms, warm lanterns) and configures the Cinemachine 3.x camera rig.
    /// </summary>
    public static class ForestArenaBuilder
    {
        public static void BuildArena(Transform arenaRoot)
        {
            // Clear existing children so rebuilds are idempotent
            for (int i = arenaRoot.childCount - 1; i >= 0; i--)
            {
                if (Application.isPlaying) Object.Destroy(arenaRoot.GetChild(i).gameObject);
                else Object.DestroyImmediate(arenaRoot.GetChild(i).gameObject);
            }

            // 1. Procedural subtle moss ground texture (12% value variation, crisp toon feel)
            Texture2D mossTex = CreateMossTexture(64);
            Material floorMat = ToonMaterialFactory.CreateSurface(Palette.Floor, mossTex, new Vector2(18f, 18f));
            Material ringMat = ToonMaterialFactory.CreateSurface(Palette.FloorAccent, mossTex, new Vector2(5f, 5f));
            Material barkMat = ToonMaterialFactory.CreateToon(Palette.Bark, 2.0f, 0.12f);
            Material foliageMat = ToonMaterialFactory.CreateToon(Palette.Foliage, 2.2f, 0.18f);
            Material foliageHiMat = ToonMaterialFactory.CreateToon(Palette.FoliageHighlight, 2.2f, 0.22f);
            Material capMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.8f, 0.24f);
            Material stemMat = ToonMaterialFactory.CreateToon(Palette.RedHoodSecondary, 1.6f, 0.12f);
            Material stoneMat = ToonMaterialFactory.CreateToon(Palette.Stone, 2.0f, 0.14f);
            Material lanternGlowMat = ToonMaterialFactory.CreateToon(Palette.LanternWarm, 1.4f, 0.4f, Palette.LanternWarm * 1.45f);

            // Ground plane (scaled cylinder or cube so no bare untextured plane)
            var floor = CreateProp("ForestFloor", PrimitiveType.Cylinder, arenaRoot, new Vector3(0f, -0.25f, 0f), Vector3.zero, new Vector3(72f, 0.25f, 72f), floorMat, false);
            floor.layer = 0;

            // Subtle clearing ring at center
            CreateProp("ClearingRing", PrimitiveType.Cylinder, arenaRoot, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(11f, 0.01f, 11f), ringMat, false);

            // Perimeter forest wall of trees (radius 30..37)
            var rng = new System.Random(1594);
            const int perimeterTrees = 42;
            for (int i = 0; i < perimeterTrees; i++)
            {
                float angle = (i / (float)perimeterTrees) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.10 - 0.05);
                float dist = 30.0f + (float)rng.NextDouble() * 6.5f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                float h = 0.95f + (float)rng.NextDouble() * 0.65f;
                CreateTree(arenaRoot, $"PerimeterTree_{i}", pos, h, barkMat, i % 2 == 0 ? foliageMat : foliageHiMat);
            }

            // Mid-ring shrubs, bushes, and red mushrooms (radius 18..28) for forest depth
            for (int i = 0; i < 24; i++)
            {
                float angle = (i / 24f) * Mathf.PI * 2f + (float)(rng.NextDouble() * 0.2);
                float dist = 18f + (float)rng.NextDouble() * 10f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                CreateProp($"Shrub_{i}", PrimitiveType.Sphere, arenaRoot, pos + new Vector3(0f, 0.45f, 0f), Vector3.zero, new Vector3(1.5f, 0.95f, 1.5f), i % 2 == 0 ? foliageMat : foliageHiMat, false);
                if (i % 3 == 0)
                {
                    CreateMushroom(arenaRoot, $"MidMushroom_{i}", pos + new Vector3(0.85f, 0f, 0.4f), capMat, stemMat);
                }
            }

            // Scattered inner-clearing props (stumps, stones, mushrooms, warm lanterns)
            Vector3[] lanternPositions =
            {
                new Vector3(9f, 0f, 8f),
                new Vector3(-11f, 0f, 9f),
                new Vector3(10f, 0f, -10f),
                new Vector3(-9f, 0f, -9f),
                new Vector3(0f, 0f, 16f),
                new Vector3(0f, 0f, -16f)
            };

            for (int i = 0; i < lanternPositions.Length; i++)
            {
                CreateLantern(arenaRoot, $"Lantern_{i}", lanternPositions[i], barkMat, stoneMat, lanternGlowMat);
            }

            for (int i = 0; i < 14; i++)
            {
                float angle = (i / 14f) * Mathf.PI * 2f + 0.25f;
                float dist = 12f + (float)rng.NextDouble() * 16f;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
                if (i % 3 == 0)
                {
                    CreateProp($"Stump_{i}", PrimitiveType.Cylinder, arenaRoot, pos + new Vector3(0f, 0.22f, 0f), new Vector3(0f, (float)rng.NextDouble() * 360f, 3f), new Vector3(0.85f, 0.22f, 0.85f), barkMat, false);
                    CreateMushroom(arenaRoot, $"Mushroom_{i}", pos + new Vector3(0.55f, 0f, 0.25f), capMat, stemMat);
                }
                else
                {
                    CreateProp($"Rock_{i}", PrimitiveType.Sphere, arenaRoot, pos + new Vector3(0f, 0.2f, 0f), new Vector3(8f, (float)rng.NextDouble() * 360f, 5f), new Vector3(1.1f, 0.58f, 0.9f), stoneMat, false);
                }
            }
        }

        public static CameraRigController SetupCameraRig(Transform playerTransform)
        {
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.fieldOfView = 50f;
            var brain = mainCam.GetComponent<CinemachineBrain>();
            if (brain == null) brain = mainCam.gameObject.AddComponent<CinemachineBrain>();

            var rigGo = GameObject.Find("RedHoodVCam");
            if (rigGo == null) rigGo = new GameObject("RedHoodVCam");

            var vcam = rigGo.GetComponent<CinemachineCamera>();
            if (vcam == null) vcam = rigGo.AddComponent<CinemachineCamera>();
            vcam.Target.TrackingTarget = playerTransform;
            vcam.Target.LookAtTarget = playerTransform;
            vcam.Lens.FieldOfView = 50f;

            var follow = rigGo.GetComponent<CinemachineFollow>();
            if (follow == null) follow = rigGo.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 13.5f, -10.5f);
            follow.TrackerSettings = new TrackerSettings
            {
                BindingMode = BindingMode.WorldSpace,
                PositionDamping = new Vector3(0.55f, 0.55f, 0.55f)
            };

            var composer = rigGo.GetComponent<CinemachineRotationComposer>();
            if (composer == null) composer = rigGo.AddComponent<CinemachineRotationComposer>();
            composer.TargetOffset = new Vector3(0f, 0.7f, 0f);
            composer.Damping = new Vector2(0.35f, 0.35f);

            var listener = rigGo.GetComponent<CinemachineImpulseListener>();
            if (listener == null) listener = rigGo.AddComponent<CinemachineImpulseListener>();

            var controller = rigGo.GetComponent<CameraRigController>();
            if (controller == null) controller = rigGo.AddComponent<CameraRigController>();
            controller.Target = playerTransform;
            controller.VCam = vcam;
            controller.FollowComponent = follow;

            // Snap initial transform cleanly
            rigGo.transform.position = playerTransform.position + follow.FollowOffset;
            rigGo.transform.LookAt(playerTransform.position + composer.TargetOffset);
            mainCam.transform.SetPositionAndRotation(rigGo.transform.position, rigGo.transform.rotation);

            return controller;
        }

        static void CreateTree(Transform parent, string name, Vector3 pos, float scale, Material barkMat, Material foliageMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.localScale = Vector3.one * scale;

            CreateProp("Trunk", PrimitiveType.Cylinder, root, new Vector3(0f, 1.1f, 0f), new Vector3(2f, 0f, -2f), new Vector3(0.82f, 1.1f, 0.82f), barkMat, false);
            CreateProp("CrownLow", PrimitiveType.Sphere, root, new Vector3(0f, 2.2f, 0f), Vector3.zero, new Vector3(3.6f, 2.5f, 3.6f), foliageMat, false);
            CreateProp("CrownHigh", PrimitiveType.Sphere, root, new Vector3(0.15f, 3.5f, -0.1f), Vector3.zero, new Vector3(2.6f, 2.1f, 2.6f), foliageMat, false);
        }

        static void CreateLantern(Transform parent, string name, Vector3 pos, Material barkMat, Material stoneMat, Material glowMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            CreateProp("Base", PrimitiveType.Cylinder, root, new Vector3(0f, 0.15f, 0f), Vector3.zero, new Vector3(0.55f, 0.15f, 0.55f), stoneMat, false);
            CreateProp("Post", PrimitiveType.Cylinder, root, new Vector3(0f, 1.15f, 0f), Vector3.zero, new Vector3(0.16f, 1.0f, 0.16f), barkMat, false);
            CreateProp("Lamp", PrimitiveType.Cube, root, new Vector3(0f, 2.15f, 0f), Vector3.zero, new Vector3(0.36f, 0.42f, 0.36f), glowMat, false);
            CreateProp("Cap", PrimitiveType.Cylinder, root, new Vector3(0f, 2.45f, 0f), Vector3.zero, new Vector3(0.52f, 0.08f, 0.52f), stoneMat, false);

            var lightGo = new GameObject("LanternLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, 2.1f, 0f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Palette.LanternWarm;
            pt.intensity = 3.2f;
            pt.range = 8.5f;
        }

        static void CreateMushroom(Transform parent, string name, Vector3 pos, Material capMat, Material stemMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            CreateProp("Stem", PrimitiveType.Cylinder, root, new Vector3(0f, 0.12f, 0f), Vector3.zero, new Vector3(0.12f, 0.12f, 0.12f), stemMat, false);
            CreateProp("Cap", PrimitiveType.Sphere, root, new Vector3(0f, 0.25f, 0f), Vector3.zero, new Vector3(0.32f, 0.16f, 0.32f), capMat, false);
        }

        static GameObject CreateProp(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat, bool keepCollider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null)
                {
                    if (Application.isPlaying) Object.Destroy(c);
                    else Object.DestroyImmediate(c);
                }
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        static Texture2D CreateMossTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Point;
            var rng = new System.Random(77);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = (float)rng.NextDouble();
                    float v = 0.88f + n * 0.20f;
                    if ((x + y * 3) % 19 == 0) v = 1.08f;
                    tex.SetPixel(x, y, new Color(v, v, v, 1f));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
