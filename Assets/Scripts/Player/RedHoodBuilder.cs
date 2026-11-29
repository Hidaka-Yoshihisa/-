using UnityEngine;

namespace RedHoodSurvivor
{
    public sealed class RedHoodRig
    {
        public Transform Root;
        public Transform RigRoot;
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
    /// using the StorybookToon shader, Palette colors, and modular dress-up cosmetics.
    /// </summary>
    public static class RedHoodBuilder
    {
        public static RedHoodRig BuildVisual(Transform parent)
        {
            return BuildVisual(parent, CosmeticLoadout.Default);
        }

        public static RedHoodRig BuildVisual(Transform parent, CosmeticLoadout loadout)
        {
            var rig = new RedHoodRig { Root = parent };

            var rigRootGo = new GameObject("RigVisualRoot");
            rigRootGo.transform.SetParent(parent, false);
            rig.RigRoot = rigRootGo.transform;

            Color hoodCol = MetaProgressionDatabase.GetHoodColor(loadout.HoodColor).Color;
            var hoodMat = ToonMaterialFactory.CreateToon(hoodCol, 2.4f, 0.25f);
            var creamMat = ToonMaterialFactory.CreateToon(Palette.RedHoodSecondary, 2.0f, 0.15f);
            var skinMat = ToonMaterialFactory.CreateToon(Palette.RedHoodSkin, 1.8f, 0.18f);
            var hairMat = ToonMaterialFactory.CreateToon(Palette.RedHoodHair, 2.0f, 0.12f);
            var darkMat = ToonMaterialFactory.CreateToon(Palette.Shadow, 1.6f, 0.08f);
            var basketMat = ToonMaterialFactory.CreateToon(Palette.RedHoodBasket, 2.0f, 0.15f);
            var auraMat = ToonMaterialFactory.CreateToon(Palette.AccentAura, 1.4f, 0.45f, Palette.AccentAura * 1.4f);

            // Resolve outfit materials & accents
            Material torsoMat = creamMat;
            Material skirtMat = hoodMat;
            Material apronMat = creamMat;
            Material armUpperMat = creamMat;
            Material gauntletMat = hoodMat;
            Material bootMat = darkMat;
            Material capeMat = hoodMat;
            Material trimMat = creamMat;

            switch (loadout.Outfit)
            {
                case OutfitId.KarateGi:
                    torsoMat = ToonMaterialFactory.CreateToon(Palette.OutfitGiWhite, 2.0f, 0.15f);
                    skirtMat = ToonMaterialFactory.CreateToon(Palette.OutfitGiWhite, 2.0f, 0.15f);
                    apronMat = ToonMaterialFactory.CreateToon(Palette.OutfitBlackBelt, 1.8f, 0.10f);
                    armUpperMat = torsoMat;
                    gauntletMat = ToonMaterialFactory.CreateToon(Palette.OutfitGiWhite, 2.0f, 0.2f);
                    bootMat = ToonMaterialFactory.CreateToon(Palette.OutfitBlackBelt, 1.6f, 0.1f);
                    trimMat = apronMat;
                    break;

                case OutfitId.ShadowCloak:
                    torsoMat = ToonMaterialFactory.CreateToon(Palette.OutfitShadowIndigo, 2.0f, 0.15f);
                    skirtMat = ToonMaterialFactory.CreateToon(Palette.OutfitShadowIndigo, 2.0f, 0.15f);
                    apronMat = ToonMaterialFactory.CreateToon(Palette.OutfitShadowTrim, 1.8f, 0.35f, Palette.OutfitShadowTrim * 0.45f);
                    armUpperMat = torsoMat;
                    gauntletMat = ToonMaterialFactory.CreateToon(Palette.OutfitShadowTrim, 1.8f, 0.3f, Palette.OutfitShadowTrim * 0.3f);
                    capeMat = ToonMaterialFactory.CreateToon(Palette.OutfitShadowIndigo, 2.2f, 0.15f);
                    trimMat = apronMat;
                    break;

                case OutfitId.BattleMaid:
                    torsoMat = ToonMaterialFactory.CreateToon(Palette.OutfitMaidNavy, 2.0f, 0.15f);
                    skirtMat = ToonMaterialFactory.CreateToon(Palette.OutfitMaidNavy, 2.2f, 0.15f);
                    apronMat = ToonMaterialFactory.CreateToon(Palette.OutfitMaidLace, 2.0f, 0.20f);
                    armUpperMat = torsoMat;
                    gauntletMat = ToonMaterialFactory.CreateToon(Palette.OutfitMaidLace, 2.0f, 0.20f);
                    trimMat = apronMat;
                    break;

                case OutfitId.GoldenChampion:
                    torsoMat = hoodMat;
                    skirtMat = hoodMat;
                    trimMat = ToonMaterialFactory.CreateToon(Palette.OutfitGoldTrim, 2.2f, 0.45f, Palette.OutfitGoldTrim * 0.45f);
                    apronMat = trimMat;
                    armUpperMat = hoodMat;
                    gauntletMat = trimMat;
                    bootMat = trimMat;
                    break;
            }

            // Visual body pivot (for gait bob, lean, and squash/stretch)
            var bodyPivot = new GameObject("VisualBody").transform;
            bodyPivot.SetParent(rig.RigRoot, false);
            bodyPivot.localPosition = new Vector3(0f, 0.68f, 0f);
            rig.VisualBody = bodyPivot;

            // Dress / torso (tapered capsule + flared skirt cylinder)
            CreatePart("Torso", PrimitiveType.Capsule, bodyPivot, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(0.42f, 0.34f, 0.38f), torsoMat);
            CreatePart("Skirt", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, -0.14f, 0f), new Vector3(4f, 0f, 0f),
                loadout.Outfit == OutfitId.BattleMaid ? new Vector3(0.74f, 0.19f, 0.70f) : new Vector3(0.64f, 0.18f, 0.60f), skirtMat);

            BuildOutfitAccents(loadout.Outfit, bodyPivot, torsoMat, apronMat, trimMat);

            // Flowing rounded cape at back
            var capePivot = new GameObject("CapePivot").transform;
            capePivot.SetParent(bodyPivot, false);
            capePivot.localPosition = new Vector3(0f, 0.26f, -0.14f);
            rig.Cape = capePivot;
            Vector3 capeScale = loadout.Outfit == OutfitId.ShadowCloak ? new Vector3(0.60f, 0.42f, 0.16f) : new Vector3(0.50f, 0.34f, 0.14f);
            CreatePart("CapeMesh", PrimitiveType.Capsule, capePivot, new Vector3(0f, -0.24f, -0.11f), new Vector3(20f, 0f, 0f), capeScale, capeMat);

            // Head (chibi large head for strong silhouette)
            var headPivot = new GameObject("Head").transform;
            headPivot.SetParent(bodyPivot, false);
            headPivot.localPosition = new Vector3(0f, 0.52f, 0.02f);
            rig.Head = headPivot;

            CreatePart("Face", PrimitiveType.Sphere, headPivot, Vector3.zero, new Vector3(4f, 0f, 0f), new Vector3(0.56f, 0.52f, 0.54f), skinMat);
            CreatePart("HairBangs", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.09f, 0.10f), Vector3.zero, new Vector3(0.54f, 0.42f, 0.46f), hairMat);
            CreatePart("EyeL", PrimitiveType.Sphere, headPivot, new Vector3(-0.11f, -0.02f, 0.24f), Vector3.zero, new Vector3(0.08f, 0.11f, 0.05f), darkMat);
            CreatePart("EyeR", PrimitiveType.Sphere, headPivot, new Vector3(0.11f, -0.02f, 0.24f), Vector3.zero, new Vector3(0.08f, 0.11f, 0.05f), darkMat);

            // Iconic Oversized Hood
            CreatePart("HoodShell", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.06f, -0.06f), new Vector3(-6f, 0f, 0f), new Vector3(0.70f, 0.66f, 0.68f), hoodMat);
            CreatePart("HoodBrim", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.03f, 0.08f), new Vector3(84f, 0f, 0f), new Vector3(0.72f, 0.12f, 0.68f), hoodMat);

            // Pointed hood tip / trailing tail
            var hoodTail = new GameObject("HoodTail").transform;
            hoodTail.SetParent(headPivot, false);
            hoodTail.localPosition = new Vector3(0f, 0.24f, -0.26f);
            rig.HoodTail = hoodTail;
            CreatePart("HoodPointBase", PrimitiveType.Capsule, hoodTail, new Vector3(0f, 0.06f, -0.18f), new Vector3(58f, 0f, 0f), new Vector3(0.32f, 0.28f, 0.32f), hoodMat);
            CreatePart("HoodPointTip", PrimitiveType.Sphere, hoodTail, new Vector3(0f, -0.02f, -0.40f), Vector3.zero, new Vector3(0.18f, 0.18f, 0.22f), hoodMat);

            // Arms with outfit gauntlets
            rig.LeftArm = CreateLimb("LeftArm", bodyPivot, new Vector3(-0.29f, 0.18f, 0.02f), new Vector3(0f, 0f, 16f), 0.24f, armUpperMat, gauntletMat);
            rig.RightArm = CreateLimb("RightArm", bodyPivot, new Vector3(0.29f, 0.18f, 0.02f), new Vector3(0f, 0f, -16f), 0.24f, armUpperMat, gauntletMat);

            // Legs with sturdy boots
            rig.LeftLeg = CreateLimb("LeftLeg", bodyPivot, new Vector3(-0.13f, -0.28f, 0f), new Vector3(0f, 0f, 4f), 0.24f, skinMat, bootMat);
            rig.RightLeg = CreateLimb("RightLeg", bodyPivot, new Vector3(0.13f, -0.28f, 0f), new Vector3(0f, 0f, -4f), 0.24f, skinMat, bootMat);

            // Modular Accessory
            BuildAccessory(loadout.Accessory, rig, bodyPivot, headPivot, basketMat, creamMat, trimMat);

            // Ground aura ring (scales up during Awakening)
            var auraGo = CreatePart("AuraRing", PrimitiveType.Cylinder, rig.RigRoot, new Vector3(0f, 0.04f, 0f), Vector3.zero, new Vector3(1.1f, 0.02f, 1.1f), auraMat);
            rig.AuraRing = auraGo.transform;
            rig.AuraRenderer = auraGo.GetComponent<Renderer>();
            auraGo.SetActive(false);

            return rig;
        }

        static void BuildOutfitAccents(OutfitId outfit, Transform bodyPivot, Material torsoMat, Material apronMat, Material trimMat)
        {
            switch (outfit)
            {
                case OutfitId.ClassicRed:
                    CreatePart("Apron", PrimitiveType.Cube, bodyPivot, new Vector3(0f, -0.11f, 0.28f), new Vector3(-12f, 0f, 0f), new Vector3(0.28f, 0.24f, 0.08f), apronMat);
                    break;

                case OutfitId.KarateGi:
                    // Black belt waist band + two front tails + wide chest lapels
                    CreatePart("GiLapelL", PrimitiveType.Cube, bodyPivot, new Vector3(-0.08f, 0.14f, 0.19f), new Vector3(0f, 0f, -20f), new Vector3(0.10f, 0.28f, 0.06f), torsoMat);
                    CreatePart("GiLapelR", PrimitiveType.Cube, bodyPivot, new Vector3(0.08f, 0.14f, 0.19f), new Vector3(0f, 0f, 20f), new Vector3(0.10f, 0.28f, 0.06f), torsoMat);
                    CreatePart("BlackBelt", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, -0.01f, 0f), Vector3.zero, new Vector3(0.47f, 0.055f, 0.43f), apronMat);
                    CreatePart("BeltTailL", PrimitiveType.Cube, bodyPivot, new Vector3(-0.07f, -0.12f, 0.30f), new Vector3(-16f, 0f, -10f), new Vector3(0.07f, 0.22f, 0.05f), apronMat);
                    CreatePart("BeltTailR", PrimitiveType.Cube, bodyPivot, new Vector3(0.07f, -0.12f, 0.30f), new Vector3(-16f, 0f, 10f), new Vector3(0.07f, 0.22f, 0.05f), apronMat);
                    break;

                case OutfitId.ShadowCloak:
                    // High glowing collar + shoulder pauldrons
                    CreatePart("ShadowCollar", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.30f, -0.06f), new Vector3(-15f, 0f, 0f), new Vector3(0.48f, 0.08f, 0.44f), trimMat);
                    CreatePart("ShadowPauldronL", PrimitiveType.Sphere, bodyPivot, new Vector3(-0.27f, 0.26f, 0f), Vector3.zero, new Vector3(0.22f, 0.16f, 0.24f), trimMat);
                    CreatePart("ShadowPauldronR", PrimitiveType.Sphere, bodyPivot, new Vector3(0.27f, 0.26f, 0f), Vector3.zero, new Vector3(0.22f, 0.16f, 0.24f), trimMat);
                    break;

                case OutfitId.BattleMaid:
                    // Wide white apron + shoulder frills
                    CreatePart("MaidApronFront", PrimitiveType.Cube, bodyPivot, new Vector3(0f, -0.11f, 0.33f), new Vector3(-12f, 0f, 0f), new Vector3(0.36f, 0.26f, 0.09f), apronMat);
                    CreatePart("MaidBib", PrimitiveType.Cube, bodyPivot, new Vector3(0f, 0.14f, 0.20f), Vector3.zero, new Vector3(0.26f, 0.22f, 0.06f), apronMat);
                    CreatePart("MaidFrillL", PrimitiveType.Sphere, bodyPivot, new Vector3(-0.25f, 0.26f, 0.02f), Vector3.zero, new Vector3(0.20f, 0.16f, 0.20f), apronMat);
                    CreatePart("MaidFrillR", PrimitiveType.Sphere, bodyPivot, new Vector3(0.25f, 0.26f, 0.02f), Vector3.zero, new Vector3(0.20f, 0.16f, 0.20f), apronMat);
                    break;

                case OutfitId.GoldenChampion:
                    // Golden shoulder pauldrons + chest emblem + sash
                    CreatePart("GoldPauldronL", PrimitiveType.Sphere, bodyPivot, new Vector3(-0.29f, 0.25f, 0.02f), Vector3.zero, new Vector3(0.25f, 0.19f, 0.26f), trimMat);
                    CreatePart("GoldPauldronR", PrimitiveType.Sphere, bodyPivot, new Vector3(0.29f, 0.25f, 0.02f), Vector3.zero, new Vector3(0.25f, 0.19f, 0.26f), trimMat);
                    CreatePart("GoldSash", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, -0.02f, 0f), Vector3.zero, new Vector3(0.49f, 0.06f, 0.45f), trimMat);
                    CreatePart("GoldCrest", PrimitiveType.Sphere, bodyPivot, new Vector3(0f, 0.15f, 0.20f), Vector3.zero, new Vector3(0.16f, 0.16f, 0.08f), trimMat);
                    break;
            }
        }

        static void BuildAccessory(AccessoryId accessory, RedHoodRig rig, Transform bodyPivot, Transform headPivot, Material basketMat, Material creamMat, Material trimMat)
        {
            switch (accessory)
            {
                case AccessoryId.WickerBasket:
                {
                    var basket = new GameObject("Basket").transform;
                    basket.SetParent(bodyPivot, false);
                    basket.localPosition = new Vector3(-0.34f, -0.10f, 0.06f);
                    basket.localRotation = Quaternion.Euler(0f, 0f, 12f);
                    rig.Basket = basket;
                    CreatePart("BasketBody", PrimitiveType.Cylinder, basket, Vector3.zero, Vector3.zero, new Vector3(0.22f, 0.12f, 0.22f), basketMat);
                    CreatePart("BasketCloth", PrimitiveType.Sphere, basket, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(0.20f, 0.08f, 0.20f), creamMat);
                    break;
                }

                case AccessoryId.TwinRibbons:
                {
                    var bowMat = ToonMaterialFactory.CreateToon(Palette.AccentDanger, 2.0f, 0.30f);
                    var knotMat = ToonMaterialFactory.CreateToon(Palette.AccentXP, 2.0f, 0.35f);
                    CreatePart("RibbonL_Wing1", PrimitiveType.Sphere, headPivot, new Vector3(-0.34f, 0.28f, -0.02f), new Vector3(0f, 0f, 25f), new Vector3(0.20f, 0.14f, 0.10f), bowMat);
                    CreatePart("RibbonL_Knot", PrimitiveType.Sphere, headPivot, new Vector3(-0.27f, 0.25f, 0.02f), Vector3.zero, new Vector3(0.10f, 0.10f, 0.10f), knotMat);
                    CreatePart("RibbonR_Wing1", PrimitiveType.Sphere, headPivot, new Vector3(0.34f, 0.28f, -0.02f), new Vector3(0f, 0f, -25f), new Vector3(0.20f, 0.14f, 0.10f), bowMat);
                    CreatePart("RibbonR_Knot", PrimitiveType.Sphere, headPivot, new Vector3(0.27f, 0.25f, 0.02f), Vector3.zero, new Vector3(0.10f, 0.10f, 0.10f), knotMat);
                    break;
                }

                case AccessoryId.BackBaguette:
                {
                    var breadMat = ToonMaterialFactory.CreateToon(Palette.AccentBread, 2.0f, 0.25f, Palette.AccentXP * 0.20f);
                    var strap = new GameObject("BackBaguette").transform;
                    strap.SetParent(bodyPivot, false);
                    strap.localPosition = new Vector3(0.06f, 0.18f, -0.28f);
                    strap.localRotation = Quaternion.Euler(0f, 0f, -34f);
                    CreatePart("IronBaguetteMesh", PrimitiveType.Capsule, strap, Vector3.zero, Vector3.zero, new Vector3(0.21f, 0.62f, 0.21f), breadMat);
                    CreatePart("BaguetteBand", PrimitiveType.Cylinder, strap, Vector3.zero, Vector3.zero, new Vector3(0.23f, 0.05f, 0.23f), trimMat);
                    break;
                }

                case AccessoryId.MasterHeadband:
                {
                    var bandMat = ToonMaterialFactory.CreateToon(Palette.AccentAura, 2.0f, 0.35f, Palette.AccentAura * 0.35f);
                    CreatePart("HeadbandFront", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.18f, 0.04f), new Vector3(6f, 0f, 0f), new Vector3(0.75f, 0.055f, 0.72f), bandMat);
                    CreatePart("HeadbandTailL", PrimitiveType.Cube, headPivot, new Vector3(-0.18f, 0.16f, -0.34f), new Vector3(24f, -18f, 0f), new Vector3(0.08f, 0.34f, 0.04f), bandMat);
                    CreatePart("HeadbandTailR", PrimitiveType.Cube, headPivot, new Vector3(0.18f, 0.16f, -0.34f), new Vector3(24f, 18f, 0f), new Vector3(0.08f, 0.34f, 0.04f), bandMat);
                    break;
                }
            }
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
