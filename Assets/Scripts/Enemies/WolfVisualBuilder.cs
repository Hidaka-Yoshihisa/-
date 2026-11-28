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
    /// Builds stylized 3D toon wolves from tapered primitives using Palette colors.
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

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            _telegraphMat = new Material(unlit);
            _telegraphMat.SetColor("_BaseColor", new Color(Palette.AccentDanger.r, Palette.AccentDanger.g, Palette.AccentDanger.b, 0.75f));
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

            // Torso + chest
            var torso = CreatePart("Torso", PrimitiveType.Capsule, bodyPivot, Vector3.zero, new Vector3(88f, 0f, 0f), new Vector3(0.46f, 0.48f, 0.44f), coatMat);
            CreatePart("Chest", PrimitiveType.Sphere, bodyPivot, new Vector3(0f, 0.04f, 0.24f), Vector3.zero, new Vector3(0.42f, 0.38f, 0.34f), _hungryBellyMat);

            // Head + snout + exaggerated ears (+30% silhouette)
            var head = new GameObject("Head").transform;
            head.SetParent(bodyPivot, false);
            head.localPosition = new Vector3(0f, 0.24f, 0.42f);
            rig.Head = head;

            CreatePart("Skull", PrimitiveType.Sphere, head, Vector3.zero, new Vector3(6f, 0f, 0f), new Vector3(0.40f, 0.36f, 0.42f), coatMat);
            CreatePart("Snout", PrimitiveType.Cube, head, new Vector3(0f, -0.04f, 0.24f), new Vector3(4f, 0f, 0f), new Vector3(0.20f, 0.16f, 0.26f), _hungryBellyMat);
            CreatePart("Nose", PrimitiveType.Sphere, head, new Vector3(0f, -0.01f, 0.37f), Vector3.zero, new Vector3(0.08f, 0.07f, 0.08f), _bossMat);
            CreatePart("EarL", PrimitiveType.Cube, head, new Vector3(-0.14f, 0.24f, -0.02f), new Vector3(0f, 0f, 14f), new Vector3(0.11f, 0.24f, 0.06f), coatMat);
            CreatePart("EarR", PrimitiveType.Cube, head, new Vector3(0.14f, 0.24f, -0.02f), new Vector3(0f, 0f, -14f), new Vector3(0.11f, 0.24f, 0.06f), coatMat);
            CreatePart("EyeL", PrimitiveType.Sphere, head, new Vector3(-0.11f, 0.06f, 0.17f), Vector3.zero, new Vector3(0.07f, 0.07f, 0.05f), _eyeMat);
            CreatePart("EyeR", PrimitiveType.Sphere, head, new Vector3(0.11f, 0.06f, 0.17f), Vector3.zero, new Vector3(0.07f, 0.07f, 0.05f), _eyeMat);

            // Kind-specific storytelling props
            if (kind == WolfKind.Lunge)
            {
                CreatePart("Scarf", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.15f, 0.28f), new Vector3(14f, 0f, 0f), new Vector3(0.46f, 0.09f, 0.46f), _scarfMat);
            }
            else if (kind == WolfKind.GrannyMidBoss)
            {
                CreatePart("GrannyBonnet", PrimitiveType.Sphere, head, new Vector3(0f, 0.14f, -0.05f), new Vector3(-12f, 0f, 0f), new Vector3(0.46f, 0.32f, 0.44f), _bonnetMat);
                CreatePart("GrannyGlassesL", PrimitiveType.Cylinder, head, new Vector3(-0.11f, 0.06f, 0.21f), new Vector3(90f, 0f, 0f), new Vector3(0.13f, 0.02f, 0.13f), _scarfMat);
                CreatePart("GrannyGlassesR", PrimitiveType.Cylinder, head, new Vector3(0.11f, 0.06f, 0.21f), new Vector3(90f, 0f, 0f), new Vector3(0.13f, 0.02f, 0.13f), _scarfMat);
            }
            else if (kind == WolfKind.AlphaBoss)
            {
                CreatePart("AlphaMane", PrimitiveType.Sphere, bodyPivot, new Vector3(0f, 0.16f, 0.22f), Vector3.zero, new Vector3(0.64f, 0.54f, 0.52f), _scarfMat);
            }

            // 4 legs
            rig.Legs = new Transform[4];
            rig.Legs[0] = CreatePart("LegFL", PrimitiveType.Capsule, bodyPivot, new Vector3(-0.16f, -0.22f, 0.26f), new Vector3(0f, 0f, 4f), new Vector3(0.12f, 0.18f, 0.12f), coatMat).transform;
            rig.Legs[1] = CreatePart("LegFR", PrimitiveType.Capsule, bodyPivot, new Vector3(0.16f, -0.22f, 0.26f), new Vector3(0f, 0f, -4f), new Vector3(0.12f, 0.18f, 0.12f), coatMat).transform;
            rig.Legs[2] = CreatePart("LegBL", PrimitiveType.Capsule, bodyPivot, new Vector3(-0.16f, -0.22f, -0.26f), new Vector3(0f, 0f, 4f), new Vector3(0.12f, 0.18f, 0.12f), coatMat).transform;
            rig.Legs[3] = CreatePart("LegBR", PrimitiveType.Capsule, bodyPivot, new Vector3(0.16f, -0.22f, -0.26f), new Vector3(0f, 0f, -4f), new Vector3(0.12f, 0.18f, 0.12f), coatMat).transform;

            // Tail
            var tailGo = CreatePart("Tail", PrimitiveType.Capsule, bodyPivot, new Vector3(0f, 0.08f, -0.48f), new Vector3(55f, 0f, 0f), new Vector3(0.14f, 0.28f, 0.14f), coatMat);
            rig.Tail = tailGo.transform;

            // Ground telegraph line for LungeWolf / Bosses (points along +Z)
            var teleGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            teleGo.name = "TelegraphLine";
            var teleCol = teleGo.GetComponent<Collider>();
            if (teleCol != null)
            {
                if (Application.isPlaying) Object.Destroy(teleCol);
                else Object.DestroyImmediate(teleCol);
            }
            teleGo.transform.SetParent(parent, false);
            teleGo.transform.localPosition = new Vector3(0f, 0.03f, 4.5f);
            teleGo.transform.localScale = new Vector3(0.65f * scale, 0.02f, 9f);
            teleGo.GetComponent<Renderer>().sharedMaterial = _telegraphMat;
            teleGo.SetActive(false);
            rig.TelegraphLine = teleGo.transform;

            rig.BodyRenderers = new[] { torso.GetComponent<Renderer>() };
            return rig;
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
