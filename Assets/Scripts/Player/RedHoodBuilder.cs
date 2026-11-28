using UnityEngine;

namespace RedHoodSurvivor
{
    public sealed class RedHoodRig
    {
        public Transform Root;
        public Transform VisualBody;
        public Transform Head;
        public Transform HoodTail;
        public Transform Cape;
        public Transform LeftArm;
        public Transform RightArm;
        public Transform LeftLeg;
        public Transform RightLeg;
        public Transform Basket;
        public Transform AuraRing;
        public Renderer AuraRenderer;
    }

    /// <summary>
    /// Builds a stylized, chibi-proportioned 3D Little Red Hood from tapered primitives
    /// using the StorybookToon shader and Palette colors.
    /// </summary>
    public static class RedHoodBuilder
    {
        public static RedHoodRig BuildVisual(Transform parent)
        {
            var rig = new RedHoodRig { Root = parent };

            var redMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 2.4f, 0.25f);
            var creamMat = ToonMaterialFactory.CreateToon(Palette.RedHoodSecondary, 2.0f, 0.15f);
            var skinMat = ToonMaterialFactory.CreateToon(Palette.RedHoodSkin, 1.8f, 0.18f);
            var hairMat = ToonMaterialFactory.CreateToon(Palette.RedHoodHair, 2.0f, 0.12f);
            var darkMat = ToonMaterialFactory.CreateToon(Palette.Shadow, 1.6f, 0.08f);
            var basketMat = ToonMaterialFactory.CreateToon(Palette.RedHoodBasket, 2.0f, 0.15f);
            var auraMat = ToonMaterialFactory.CreateToon(Palette.AccentAura, 1.4f, 0.45f, Palette.AccentAura * 1.4f);

            // Visual body pivot (for gait bob, lean, and squash/stretch)
            var bodyPivot = new GameObject("VisualBody").transform;
            bodyPivot.SetParent(parent, false);
            bodyPivot.localPosition = new Vector3(0f, 0.68f, 0f);
            rig.VisualBody = bodyPivot;

            // Dress / torso (tapered capsule + flared skirt cone-like cylinder)
            CreatePart("Torso", PrimitiveType.Capsule, bodyPivot, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(0.42f, 0.34f, 0.38f), creamMat);
            CreatePart("Skirt", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, -0.14f, 0f), new Vector3(4f, 0f, 0f), new Vector3(0.64f, 0.18f, 0.60f), redMat);
            CreatePart("Apron", PrimitiveType.Cube, bodyPivot, new Vector3(0f, -0.12f, 0.23f), new Vector3(-8f, 0f, 0f), new Vector3(0.28f, 0.28f, 0.08f), creamMat);

            // Flowing rounded red cape at back
            var capePivot = new GameObject("CapePivot").transform;
            capePivot.SetParent(bodyPivot, false);
            capePivot.localPosition = new Vector3(0f, 0.26f, -0.14f);
            rig.Cape = capePivot;
            CreatePart("CapeMesh", PrimitiveType.Capsule, capePivot, new Vector3(0f, -0.24f, -0.11f), new Vector3(20f, 0f, 0f), new Vector3(0.50f, 0.34f, 0.14f), redMat);

            // Head (chibi large head for strong silhouette)
            var headPivot = new GameObject("Head").transform;
            headPivot.SetParent(bodyPivot, false);
            headPivot.localPosition = new Vector3(0f, 0.52f, 0.02f);
            rig.Head = headPivot;

            CreatePart("Face", PrimitiveType.Sphere, headPivot, Vector3.zero, new Vector3(4f, 0f, 0f), new Vector3(0.56f, 0.52f, 0.54f), skinMat);
            CreatePart("HairBangs", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.09f, 0.10f), Vector3.zero, new Vector3(0.54f, 0.42f, 0.46f), hairMat);
            CreatePart("EyeL", PrimitiveType.Sphere, headPivot, new Vector3(-0.11f, -0.02f, 0.24f), Vector3.zero, new Vector3(0.08f, 0.11f, 0.05f), darkMat);
            CreatePart("EyeR", PrimitiveType.Sphere, headPivot, new Vector3(0.11f, -0.02f, 0.24f), Vector3.zero, new Vector3(0.08f, 0.11f, 0.05f), darkMat);

            // Iconic Oversized Red Hood (+30% exaggerated silhouette)
            CreatePart("HoodShell", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.06f, -0.06f), new Vector3(-6f, 0f, 0f), new Vector3(0.70f, 0.66f, 0.68f), redMat);
            CreatePart("HoodBrim", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.03f, 0.08f), new Vector3(84f, 0f, 0f), new Vector3(0.72f, 0.12f, 0.68f), redMat);

            // Pointed hood tip / trailing tail (secondary motion)
            var hoodTail = new GameObject("HoodTail").transform;
            hoodTail.SetParent(headPivot, false);
            hoodTail.localPosition = new Vector3(0f, 0.24f, -0.26f);
            rig.HoodTail = hoodTail;
            CreatePart("HoodPointBase", PrimitiveType.Capsule, hoodTail, new Vector3(0f, 0.06f, -0.18f), new Vector3(58f, 0f, 0f), new Vector3(0.32f, 0.28f, 0.32f), redMat);
            CreatePart("HoodPointTip", PrimitiveType.Sphere, hoodTail, new Vector3(0f, -0.02f, -0.40f), Vector3.zero, new Vector3(0.18f, 0.18f, 0.22f), redMat);

            // Arms with battle-tribe gauntlets
            rig.LeftArm = CreateLimb("LeftArm", bodyPivot, new Vector3(-0.29f, 0.18f, 0.02f), new Vector3(0f, 0f, 16f), 0.24f, creamMat, redMat);
            rig.RightArm = CreateLimb("RightArm", bodyPivot, new Vector3(0.29f, 0.18f, 0.02f), new Vector3(0f, 0f, -16f), 0.24f, creamMat, redMat);

            // Legs with sturdy boots
            rig.LeftLeg = CreateLimb("LeftLeg", bodyPivot, new Vector3(-0.13f, -0.28f, 0f), new Vector3(0f, 0f, 4f), 0.24f, skinMat, darkMat);
            rig.RightLeg = CreateLimb("RightLeg", bodyPivot, new Vector3(0.13f, -0.28f, 0f), new Vector3(0f, 0f, -4f), 0.24f, skinMat, darkMat);

            // Basket on hip (storytelling prop)
            var basket = new GameObject("Basket").transform;
            basket.SetParent(bodyPivot, false);
            basket.localPosition = new Vector3(-0.34f, -0.10f, 0.06f);
            basket.localRotation = Quaternion.Euler(0f, 0f, 12f);
            rig.Basket = basket;
            CreatePart("BasketBody", PrimitiveType.Cylinder, basket, Vector3.zero, Vector3.zero, new Vector3(0.22f, 0.12f, 0.22f), basketMat);
            CreatePart("BasketCloth", PrimitiveType.Sphere, basket, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(0.20f, 0.08f, 0.20f), creamMat);

            // Ground aura ring (scales up during Awakening)
            var auraGo = CreatePart("AuraRing", PrimitiveType.Cylinder, parent, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(1.1f, 0.02f, 1.1f), auraMat);
            rig.AuraRing = auraGo.transform;
            rig.AuraRenderer = auraGo.GetComponent<Renderer>();
            auraGo.SetActive(false);

            return rig;
        }

        static Transform CreateLimb(string name, Transform parent, Vector3 localPos, Vector3 localEuler, float length, Material upperMat, Material tipMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPos;
            pivot.localRotation = Quaternion.Euler(localEuler);

            CreatePart(name + "_Shaft", PrimitiveType.Capsule, pivot, new Vector3(0f, -length * 0.45f, 0f), Vector3.zero, new Vector3(0.14f, length * 0.55f, 0.14f), upperMat);
            CreatePart(name + "_Tip", PrimitiveType.Sphere, pivot, new Vector3(0f, -length * 0.95f, 0.03f), Vector3.zero, new Vector3(0.17f, 0.16f, 0.19f), tipMat);
            return pivot;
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
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && mat != null)
            {
                renderer.sharedMaterial = mat;
            }
            return go;
        }
    }
}
