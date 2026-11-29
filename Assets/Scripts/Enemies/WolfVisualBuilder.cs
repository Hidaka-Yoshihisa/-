using UnityEngine;

namespace RedHoodSurvivor
{
    public enum WolfKind
    {
        Hungry,
        Lunge,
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
    /// Builds stylized 3D toon wolves from sculpted procedural canine meshes,
    /// expressive fangs/ears/bonnets/manes, and StorybookVfx telegraph lanes.
    /// </summary>
    public static class WolfVisualBuilder
    {
        private static Material _hungryMat;
        private static Material _hungryBellyMat;
        private static Material _lungeMat;
        private static Material _scarfMat;
        private static Material _bossMat;
        private static Material _bonnetMat;
        private static Material _eyeMat;
        private static Material _fangMat;
        private static Material _telegraphMat;

        static void EnsureMaterials()
        {
            if (_hungryMat != null) return;
            _hungryMat = ToonMaterialFactory.CreateToon(Palette.WolfPrimary, 2.0f, 0.16f);
            _hungryBellyMat = ToonMaterialFactory.CreateToon(Palette.WolfSecondary, 1.8f, 0.12f);
            _lungeMat = ToonMaterialFactory.CreateToon(Palette.WolfPrimary * 0.85f, 2.2f, 0.22f);
            _scarfMat = ToonMaterialFactory.CreateToon(Palette.WolfScarf, 1.8f, 0.25f, Palette.WolfScarf * 0.35f);
            _bossMat = ToonMaterialFactory.CreateToon(Palette.BossPrimary, 2.6f, 0.28f);
            _bonnetMat = ToonMaterialFactory.CreateToon(Palette.BossBonnet, 1.8f, 0.12f);
            _eyeMat = ToonMaterialFactory.CreateToon(Palette.AccentDanger, 1.0f, 0.5f, Palette.AccentDanger * 1.4f);
            _fangMat = ToonMaterialFactory.CreateToon(Palette.WolfFang, 1.2f, 0.2f);
            _telegraphMat = ToonMaterialFactory.CreateVfx(Palette.AccentDanger, Palette.VfxCoreWhite, 5, 4.5f, 0.72f);
        }

        public static WolfRig BuildVisual(Transform parent, WolfKind kind)
        {
            EnsureMaterials();
            var rig = new WolfRig();

            float scale = kind switch
            {
                WolfKind.Lunge => 1.05f,
                WolfKind.GrannyMidBoss => 2.15f,
                WolfKind.AlphaBoss => 2.85f,
                _ => 0.92f
            };

            Material coatMat = kind switch
            {
                WolfKind.Lunge => _lungeMat,
                WolfKind.GrannyMidBoss => _bossMat,
                WolfKind.AlphaBoss => _bossMat,
                _ => _hungryMat
            };

            var bodyPivot = new GameObject("WolfBody").transform;
            bodyPivot.SetParent(parent, false);
            bodyPivot.localPosition = new Vector3(0f, 0.45f * scale, 0f);
            bodyPivot.localScale = Vector3.one * scale;
            rig.BodyPivot = bodyPivot;

            // Sculpted arched torso + chest tuft
            var torsoGo = CreateMeshPart("Torso", ProceduralCharMeshes.GetWolfTorsoMesh(), bodyPivot, Vector3.zero, Vector3.zero, Vector3.one, coatMat);
            CreatePart("ChestTuft", PrimitiveType.Sphere, bodyPivot, new Vector3(0f, -0.02f, 0.26f), Vector3.zero, new Vector3(0.40f, 0.36f, 0.34f), _hungryBellyMat);

            // Sculpted wolf head with tapered muzzle, pointed ears, glowing eyes, & white fangs
            var head = new GameObject("Head").transform;
            head.SetParent(bodyPivot, false);
            head.localPosition = new Vector3(0f, 0.25f, 0.40f);
            rig.Head = head;

            var skullGo = CreateMeshPart("Skull", ProceduralCharMeshes.GetWolfHeadMesh(), head, Vector3.zero, new Vector3(4f, 0f, 0f), Vector3.one, coatMat);
            CreatePart("Nose", PrimitiveType.Sphere, head, new Vector3(0f, -0.04f, 0.36f), Vector3.zero, new Vector3(0.085f, 0.075f, 0.085f), _bossMat);
            CreateMeshPart("EarL", ProceduralCharMeshes.GetWolfEarMesh(), head, new Vector3(-0.13f, 0.16f, -0.02f), new Vector3(-6f, 0f, 16f), Vector3.one, coatMat);
            CreateMeshPart("EarR", ProceduralCharMeshes.GetWolfEarMesh(), head, new Vector3(0.13f, 0.16f, -0.02f), new Vector3(-6f, 0f, -16f), Vector3.one, coatMat);
            CreatePart("EyeL", PrimitiveType.Sphere, head, new Vector3(-0.105f, 0.075f, 0.14f), Vector3.zero, new Vector3(0.07f, 0.07f, 0.05f), _eyeMat);
            CreatePart("EyeR", PrimitiveType.Sphere, head, new Vector3(0.105f, 0.075f, 0.14f), Vector3.zero, new Vector3(0.07f, 0.07f, 0.05f), _eyeMat);
            CreatePart("FangL", PrimitiveType.Cube, head, new Vector3(-0.055f, -0.10f, 0.24f), new Vector3(12f, 0f, 8f), new Vector3(0.035f, 0.07f, 0.035f), _fangMat);
            CreatePart("FangR", PrimitiveType.Cube, head, new Vector3(0.055f, -0.10f, 0.24f), new Vector3(12f, 0f, -8f), new Vector3(0.035f, 0.07f, 0.035f), _fangMat);

            // Kind-specific storytelling props
            if (kind == WolfKind.Lunge)
            {
                CreatePart("Scarf", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.16f, 0.28f), new Vector3(16f, 0f, 0f), new Vector3(0.46f, 0.09f, 0.46f), _scarfMat);
            }
            else if (kind == WolfKind.GrannyMidBoss)
            {
                CreateMeshPart("GrannyBonnet", ProceduralCharMeshes.GetGrannyBonnetMesh(), head, new Vector3(0f, 0.14f, -0.04f), new Vector3(-12f, 0f, 0f), Vector3.one, _bonnetMat);
                CreatePart("GrannyGlassesL", PrimitiveType.Cylinder, head, new Vector3(-0.105f, 0.075f, 0.18f), new Vector3(90f, 0f, 0f), new Vector3(0.13f, 0.02f, 0.13f), _scarfMat);
                CreatePart("GrannyGlassesR", PrimitiveType.Cylinder, head, new Vector3(0.105f, 0.075f, 0.18f), new Vector3(90f, 0f, 0f), new Vector3(0.13f, 0.02f, 0.13f), _scarfMat);
            }
            else if (kind == WolfKind.AlphaBoss)
            {
                CreateMeshPart("AlphaMane", ProceduralCharMeshes.GetAlphaManeMesh(), bodyPivot, new Vector3(0f, 0.15f, 0.24f), new Vector3(72f, 0f, 0f), Vector3.one, _scarfMat);
            }

            // 4 sculpted legs
            rig.Legs = new Transform[4];
            rig.Legs[0] = CreateMeshPart("LegFL", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(-0.16f, -0.22f, 0.24f), new Vector3(0f, 0f, 4f), Vector3.one, coatMat).transform;
            rig.Legs[1] = CreateMeshPart("LegFR", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(0.16f, -0.22f, 0.24f), new Vector3(0f, 0f, -4f), Vector3.one, coatMat).transform;
            rig.Legs[2] = CreateMeshPart("LegBL", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(-0.16f, -0.22f, -0.26f), new Vector3(0f, 0f, 4f), Vector3.one, coatMat).transform;
            rig.Legs[3] = CreateMeshPart("LegBR", ProceduralCharMeshes.GetWolfLegMesh(), bodyPivot, new Vector3(0.16f, -0.22f, -0.26f), new Vector3(0f, 0f, -4f), Vector3.one, coatMat).transform;

            // Bushy sculpted tail
            var tailGo = CreateMeshPart("Tail", ProceduralCharMeshes.GetBushyTailMesh(), bodyPivot, new Vector3(0f, 0.06f, -0.44f), Vector3.zero, Vector3.one, coatMat);
            rig.Tail = tailGo.transform;

            // Animated StorybookVfx telegraph lane (points along +Z)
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
