using UnityEngine;

namespace RedHoodSurvivor
{
    public enum WolfKind
    {
        Hungry,
        SwarmPup,
        Lunge,
        ArmoredBrute,
        ShadowStalker,
        HowlerShaman,
        GoldenTreasureWolf,
        GrannyMidBoss,
        AlphaBoss
    }

    public sealed class WolfRig
    {
        public Transform BodyPivot;
        public Transform Head;
        public Transform Tail;
        public Transform[] Legs;
        public Transform TelegraphLine;
        public Renderer[] BodyRenderers;
    }

    /// <summary>
    /// Builds stylized 3D toon wolves for all 9 enemy archetypes with distinct silhouettes,
    /// color-coded coats, armor/horns/scarves/crowns, and StorybookVfx telegraph lanes.
    /// </summary>
    public static class WolfVisualBuilder
    {
        private static Material _hungryMat;
        private static Material _hungryBellyMat;
        private static Material _pupMat;
        private static Material _lungeMat;
        private static Material _scarfMat;
        private static Material _bruteCoatMat;
        private static Material _ironArmorMat;
        private static Material _shadowCoatMat;
        private static Material _shadowTrimMat;
        private static Material _shamanCoatMat;
        private static Material _shamanHornMat;
        private static Material _goldCoatMat;
        private static Material _bossMat;
        private static Material _bonnetMat;
        private static Material _eyeMat;
        private static Material _cyanEyeMat;
        private static Material _fangMat;
        private static Material _telegraphMat;

        static void EnsureMaterials()
        {
            if (_hungryMat != null) return;
            _hungryMat = ToonMaterialFactory.CreateToon(Palette.WolfPrimary, 2.0f, 0.16f);
            _hungryBellyMat = ToonMaterialFactory.CreateToon(Palette.WolfSecondary, 1.8f, 0.12f);
            _pupMat = ToonMaterialFactory.CreateToon(new Color(0.62f, 0.42f, 0.30f), 1.8f, 0.18f);
            _lungeMat = ToonMaterialFactory.CreateToon(Palette.WolfPrimary * 0.85f, 2.2f, 0.22f);
            _scarfMat = ToonMaterialFactory.CreateToon(Palette.WolfScarf, 1.8f, 0.25f, Palette.WolfScarf * 0.35f);
            _bruteCoatMat = ToonMaterialFactory.CreateToon(new Color(0.28f, 0.31f, 0.36f), 2.4f, 0.18f);
            _ironArmorMat = ToonMaterialFactory.CreateToon(new Color(0.58f, 0.63f, 0.70f), 2.2f, 0.42f);
            _shadowCoatMat = ToonMaterialFactory.CreateToon(Palette.OutfitShadowIndigo, 2.0f, 0.26f);
            _shadowTrimMat = ToonMaterialFactory.CreateToon(Palette.OutfitShadowTrim, 1.8f, 0.35f, Palette.OutfitShadowTrim * 0.45f);
            _shamanCoatMat = ToonMaterialFactory.CreateToon(new Color(0.84f, 0.86f, 0.94f), 2.1f, 0.28f);
            _shamanHornMat = ToonMaterialFactory.CreateToon(Palette.AccentWine, 1.8f, 0.40f, Palette.AccentWine * 0.45f);
            _goldCoatMat = ToonMaterialFactory.CreateToon(Palette.AccentEvoGold, 2.2f, 0.48f, Palette.AccentEvoGold * 0.35f);
            _bossMat = ToonMaterialFactory.CreateToon(Palette.BossPrimary, 2.6f, 0.28f);
            _bonnetMat = ToonMaterialFactory.CreateToon(Palette.BossBonnet, 1.8f, 0.12f);
            _eyeMat = ToonMaterialFactory.CreateToon(Palette.AccentDanger, 1.0f, 0.5f, Palette.AccentDanger * 1.4f);
            _cyanEyeMat = ToonMaterialFactory.CreateToon(Palette.AccentMikiri, 1.0f, 0.5f, Palette.AccentMikiri * 1.4f);
            _fangMat = ToonMaterialFactory.CreateToon(Palette.WolfFang, 1.2f, 0.2f);
            _telegraphMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.VfxCoreWhite, 5, 4.5f, 0.72f);
        }

        public static float GetScaleForKind(WolfKind kind)
        {
            return kind switch
            {
                WolfKind.SwarmPup => 0.68f,
                WolfKind.Lunge => 1.05f,
                WolfKind.ArmoredBrute => 1.38f,
                WolfKind.ShadowStalker => 0.98f,
                WolfKind.HowlerShaman => 1.14f,
                WolfKind.GoldenTreasureWolf => 1.18f,
                WolfKind.GrannyMidBoss => 2.15f,
                WolfKind.AlphaBoss => 2.85f,
                _ => 0.90f
            };
        }

        public static WolfRig BuildVisual(Transform parent, WolfKind kind)
        {
            EnsureMaterials();
            var rig = new WolfRig();
            float scale = GetScaleForKind(kind);

            Material coatMat = kind switch
            {
                WolfKind.SwarmPup => _pupMat,
                WolfKind.Lunge => _lungeMat,
                WolfKind.ArmoredBrute => _bruteCoatMat,
                WolfKind.ShadowStalker => _shadowCoatMat,
                WolfKind.HowlerShaman => _shamanCoatMat,
                WolfKind.GoldenTreasureWolf => _goldCoatMat,
                WolfKind.GrannyMidBoss => _bossMat,
                WolfKind.AlphaBoss => _bossMat,
                _ => _hungryMat
            };

            Material eyeUsed = (kind == WolfKind.ShadowStalker || kind == WolfKind.HowlerShaman) ? _cyanEyeMat : _eyeMat;

            var bodyPivot = new GameObject("WolfBody").transform;
            bodyPivot.SetParent(parent, false);
            bodyPivot.localPosition = new Vector3(0f, 0.45f * scale, 0f);
            bodyPivot.localScale = Vector3.one * scale;
            rig.BodyPivot = bodyPivot;

            var torsoGo = CreateMeshPart("Torso", ProceduralCharMeshes.GetWolfTorsoMesh(), bodyPivot, Vector3.zero, Vector3.zero, Vector3.one, coatMat);
            CreatePart("ChestTuft", PrimitiveType.Sphere, bodyPivot, new Vector3(0f, -0.02f, 0.26f), Vector3.zero, new Vector3(0.40f, 0.36f, 0.34f), _hungryBellyMat);

            var head = new GameObject("Head").transform;
            head.SetParent(bodyPivot, false);
            head.localPosition = new Vector3(0f, 0.25f, 0.40f);
            rig.Head = head;

            var skullGo = CreateMeshPart("Skull", ProceduralCharMeshes.GetWolfHeadMesh(), head, Vector3.zero, new Vector3(4f, 0f, 0f), Vector3.one, coatMat);
            CreatePart("Nose", PrimitiveType.Sphere, head, new Vector3(0f, -0.04f, 0.36f), Vector3.zero, new Vector3(0.085f, 0.075f, 0.085f), _bossMat);
            CreateMeshPart("EarL", ProceduralCharMeshes.GetWolfEarMesh(), head, new Vector3(-0.13f, 0.16f, -0.02f), new Vector3(-6f, 0f, 16f), Vector3.one, coatMat);
            CreateMeshPart("EarR", ProceduralCharMeshes.GetWolfEarMesh(), head, new Vector3(0.13f, 0.16f, -0.02f), new Vector3(-6f, 0f, -16f), Vector3.one, coatMat);
            CreatePart("EyeL", PrimitiveType.Sphere, head, new Vector3(-0.105f, 0.075f, 0.14f), Vector3.zero, new Vector3(0.07f, 0.07f, 0.05f), eyeUsed);
            CreatePart("EyeR", PrimitiveType.Sphere, head, new Vector3(0.105f, 0.075f, 0.14f), Vector3.zero, new Vector3(0.07f, 0.07f, 0.05f), eyeUsed);
            CreatePart("FangL", PrimitiveType.Cube, head, new Vector3(-0.055f, -0.10f, 0.24f), new Vector3(12f, 0f, 8f), new Vector3(0.035f, 0.07f, 0.035f), _fangMat);
            CreatePart("FangR", PrimitiveType.Cube, head, new Vector3(0.055f, -0.10f, 0.24f), new Vector3(12f, 0f, -8f), new Vector3(0.035f, 0.07f, 0.035f), _fangMat);

            // Archetype-specific silhouette props
            switch (kind)
            {
                case WolfKind.Lunge:
                    CreatePart("Scarf", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.16f, 0.28f), new Vector3(16f, 0f, 0f), new Vector3(0.46f, 0.09f, 0.46f), _scarfMat);
                    break;

                case WolfKind.ArmoredBrute:
                    CreatePart("IronHelm", PrimitiveType.Sphere, head, new Vector3(0f, 0.11f, 0.02f), Vector3.zero, new Vector3(0.36f, 0.22f, 0.38f), _ironArmorMat);
                    CreatePart("HelmCrest", PrimitiveType.Cube, head, new Vector3(0f, 0.22f, 0.00f), Vector3.zero, new Vector3(0.06f, 0.14f, 0.30f), _scarfMat);
                    CreatePart("PauldronL", PrimitiveType.Sphere, bodyPivot, new Vector3(-0.24f, 0.16f, 0.22f), Vector3.zero, new Vector3(0.24f, 0.20f, 0.28f), _ironArmorMat);
                    CreatePart("PauldronR", PrimitiveType.Sphere, bodyPivot, new Vector3(0.24f, 0.16f, 0.22f), Vector3.zero, new Vector3(0.24f, 0.20f, 0.28f), _ironArmorMat);
                    break;

                case WolfKind.ShadowStalker:
                    CreatePart("ShadowScarf", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.16f, 0.28f), new Vector3(16f, 0f, 0f), new Vector3(0.46f, 0.09f, 0.46f), _shadowTrimMat);
                    CreatePart("ShadowTailBlade", PrimitiveType.Cube, bodyPivot, new Vector3(0f, 0.20f, -0.46f), new Vector3(35f, 0f, 0f), new Vector3(0.06f, 0.24f, 0.14f), _shadowTrimMat);
                    break;

                case WolfKind.HowlerShaman:
                    CreatePart("HornL", PrimitiveType.Cylinder, head, new Vector3(-0.09f, 0.24f, 0.04f), new Vector3(-18f, 0f, 22f), new Vector3(0.05f, 0.16f, 0.05f), _shamanHornMat);
                    CreatePart("HornR", PrimitiveType.Cylinder, head, new Vector3(0.09f, 0.24f, 0.04f), new Vector3(-18f, 0f, -22f), new Vector3(0.05f, 0.16f, 0.05f), _shamanHornMat);
                    CreateMeshPart("ShamanMane", ProceduralCharMeshes.GetAlphaManeMesh(), bodyPivot, new Vector3(0f, 0.14f, 0.24f), new Vector3(72f, 0f, 0f), Vector3.one * 0.85f, _shamanHornMat);
                    break;

                case WolfKind.GoldenTreasureWolf:
                    CreateMeshPart("GoldMane", ProceduralCharMeshes.GetAlphaManeMesh(), bodyPivot, new Vector3(0f, 0.15f, 0.24f), new Vector3(72f, 0f, 0f), Vector3.one * 0.90f, _scarfMat);
                    CreatePart("GoldCrown", PrimitiveType.Cylinder, head, new Vector3(0f, 0.21f, 0.02f), Vector3.zero, new Vector3(0.20f, 0.06f, 0.20f), _scarfMat);
                    break;

                case WolfKind.GrannyMidBoss:
                    CreateMeshPart("GrannyBonnet", ProceduralCharMeshes.GetGrannyBonnetMesh(), head, new Vector3(0f, 0.14f, -0.04f), new Vector3(-12f, 0f, 0f), Vector3.one, _bonnetMat);
                    CreatePart("GrannyGlassesL", PrimitiveType.Cylinder, head, new Vector3(-0.105f, 0.075f, 0.18f), new Vector3(90f, 0f, 0f), new Vector3(0.13f, 0.02f, 0.13f), _scarfMat);
                    CreatePart("GrannyGlassesR", PrimitiveType.Cylinder, head, new Vector3(0.105f, 0.075f, 0.18f), new Vector3(90f, 0f, 0f), new Vector3(0.13f, 0.02f, 0.13f), _scarfMat);
                    break;

                case WolfKind.AlphaBoss:
                    CreateMeshPart("AlphaMane", ProceduralCharMeshes.GetAlphaManeMesh(), bodyPivot, new Vector3(0f, 0.15f, 0.24f), new Vector3(72f, 0f, 0f), Vector3.one, _scarfMat);
                    break;
            }

            rig.Legs = new Transform[4];
            rig.Legs[0] = CreateMeshPart("LegFL", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(-0.16f, -0.22f, 0.24f), new Vector3(0f, 0f, 4f), Vector3.one, coatMat).transform;
            rig.Legs[1] = CreateMeshPart("LegFR", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(0.16f, -0.22f, 0.24f), new Vector3(0f, 0f, -4f), Vector3.one, coatMat).transform;
            rig.Legs[2] = CreateMeshPart("LegBL", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(-0.16f, -0.22f, -0.26f), new Vector3(0f, 0f, 4f), Vector3.one, coatMat).transform;
            rig.Legs[3] = CreateMeshPart("LegBR", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(0.16f, -0.22f, -0.26f), new Vector3(0f, 0f, -4f), Vector3.one, coatMat).transform;

            var tailGo = CreateMeshPart("Tail", ProceduralCharMeshes.GetBushyTailMesh(), bodyPivot, new Vector3(0f, 0.06f, -0.44f), Vector3.zero, Vector3.one, coatMat);
            rig.Tail = tailGo.transform;

            var teleGo = new GameObject("TelegraphLine");
            teleGo.transform.SetParent(parent, false);
            teleGo.transform.localPosition = new Vector3(0f, 0.04f, 4.5f);
            teleGo.transform.localScale = new Vector3(0.65f * scale, 1f, 9f);
            var teleFilter = teleGo.AddComponent<MeshFilter>();
            teleFilter.sharedMesh = ProceduralVfxMeshes.GetTelegraphQuad();
            var teleRend = teleGo.AddComponent<MeshRenderer>();
            teleRend.sharedMaterial = _telegraphMat;
            teleRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            teleRend.receiveShadows = false;
            teleGo.SetActive(false);
            rig.TelegraphLine = teleGo.transform;

            rig.BodyRenderers = new[] { torsoGo.GetComponent<Renderer>(), skullGo.GetComponent<Renderer>() };
            return rig;
        }

        static GameObject CreateMeshPart(string name, Mesh mesh, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            return go;
        }

        static GameObject CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }
    }
}
