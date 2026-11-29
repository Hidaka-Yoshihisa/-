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
        public Renderer FaceRenderer;
    }

    /// <summary>
    /// Builds a sculpted, chibi-proportioned 3D Little Red Hood from smooth custom meshes,
    /// expressive face texture, StorybookToon shader, and modular dress-up cosmetics.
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
            var hoodMat = ToonMaterialFactory.CreateToon(hoodCol, 2.3f, 0.24f);
            var creamMat = ToonMaterialFactory.CreateToon(Palette.RedHoodSecondary, 2.0f, 0.15f);
            var skinMat = ToonMaterialFactory.CreateToon(Palette.RedHoodSkin, 1.8f, 0.16f);
            var faceMat = ToonMaterialFactory.CreateToonTextured(Palette.FaceEyeHighlight, ProceduralCharMeshes.GetRedHoodFaceTexture(false), 2.0f, 0.14f);
            var hairMat = ToonMaterialFactory.CreateToon(Palette.RedHoodHair, 2.0f, 0.12f);
            var darkMat = ToonMaterialFactory.CreateToon(Palette.Shadow, 1.6f, 0.08f);
            var basketMat = ToonMaterialFactory.CreateToon(Palette.RedHoodBasket, 2.0f, 0.15f);
            var auraVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentAura, Palette.VfxCoreWhite, 1, 5.5f, 0.85f);

            // Resolve outfit materials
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

            // Sculpted dress bodice + pleated bell skirt
            CreateMeshPart("Torso", ProceduralCharMeshes.GetFittedBodiceMesh(), bodyPivot, new Vector3(0f, 0.04f, 0f), Vector3.zero, Vector3.one, torsoMat);
            Vector3 skirtScale = loadout.Outfit == OutfitId.BattleMaid ? new Vector3(1.14f, 1.04f, 1.12f) : Vector3.one;
            CreateMeshPart("Skirt", ProceduralCharMeshes.GetBellSkirtMesh(), bodyPivot, new Vector3(0f, -0.05f, 0f), Vector3.zero, skirtScale, skirtMat);

            BuildOutfitAccents(loadout.Outfit, bodyPivot, torsoMat, apronMat, trimMat);

            // Flowing sculpted cape at back
            var capePivot = new GameObject("CapePivot").transform;
            capePivot.SetParent(bodyPivot, false);
            capePivot.localPosition = new Vector3(0f, 0.28f, -0.08f);
            rig.Cape = capePivot;
            Vector3 capeScale = loadout.Outfit == OutfitId.ShadowCloak ? new Vector3(1.18f, 1.15f, 1.1f) : Vector3.one;
            CreateMeshPart("CapeMesh", ProceduralCharMeshes.GetFlowingCapeMesh(), capePivot, Vector3.zero, Vector3.zero, capeScale, capeMat);

            // Chibi Head + painted anime face texture + bangs + oversized sculpted hood
            var headPivot = new GameObject("Head").transform;
            headPivot.SetParent(bodyPivot, false);
            headPivot.localPosition = new Vector3(0f, 0.54f, 0.02f);
            rig.Head = headPivot;

            var faceGo = CreateMeshPart("Face", ProceduralCharMeshes.GetChibiHeadMesh(), headPivot, Vector3.zero, new Vector3(3f, 0f, 0f), Vector3.one, faceMat);
            rig.FaceRenderer = faceGo.GetComponent<Renderer>();

            CreateMeshPart("HairBangs", ProceduralCharMeshes.GetBangsHairMesh(), headPivot, Vector3.zero, Vector3.zero, Vector3.one, hairMat);
            CreateMeshPart("HoodShell", ProceduralCharMeshes.GetSculptedHoodMesh(), headPivot, Vector3.zero, new Vector3(-4f, 0f, 0f), Vector3.one, hoodMat);
            CreatePart("HoodNeckTrim", PrimitiveType.Cylinder, headPivot, new Vector3(0f, -0.23f, 0f), Vector3.zero, new Vector3(0.46f, 0.04f, 0.44f), hoodMat);

            // Curved drooping hood tail
            var hoodTail = new GameObject("HoodTail").transform;
            hoodTail.SetParent(headPivot, false);
            hoodTail.localPosition = new Vector3(0f, 0.20f, -0.24f);
            rig.HoodTail = hoodTail;
            CreateMeshPart("HoodTailMesh", ProceduralCharMeshes.GetHoodTailMesh(), hoodTail, Vector3.zero, Vector3.zero, Vector3.one, hoodMat);

            // Tapered limbs + sculpted gauntlets & cuffed boots
            rig.LeftArm = CreateArm("LeftArm", bodyPivot, new Vector3(-0.25f, 0.22f, 0.02f), new Vector3(0f, 0f, 18f), armUpperMat, gauntletMat);
            rig.RightArm = CreateArm("RightArm", bodyPivot, new Vector3(0.25f, 0.22f, 0.02f), new Vector3(0f, 0f, -18f), armUpperMat, gauntletMat);

            rig.LeftLeg = CreateLeg("LeftLeg", bodyPivot, new Vector3(-0.12f, -0.26f, 0f), new Vector3(0f, 0f, 4f), skinMat, bootMat);
            rig.RightLeg = CreateLeg("RightLeg", bodyPivot, new Vector3(0.12f, -0.26f, 0f), new Vector3(0f, 0f, -4f), skinMat, bootMat);

            // Modular Dress-Up Accessory
            BuildAccessory(loadout.Accessory, rig, bodyPivot, headPivot, basketMat, creamMat, trimMat);

            // Ground awakening VFX ring (StorybookVfx hollow ring)
            var auraGo = CreateMeshPart("AuraRing", ProceduralVfxMeshes.GetHollowRing(), rig.RigRoot, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(1.1f, 1f, 1.1f), auraVfxMat);
            rig.AuraRing = auraGo.transform;
            rig.AuraRenderer = auraGo.GetComponent<Renderer>();
            if (rig.AuraRenderer != null)
            {
                rig.AuraRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rig.AuraRenderer.receiveShadows = false;
            }
            auraGo.SetActive(false);

            return rig;
        }

        static void BuildOutfitAccents(OutfitId outfit, Transform bodyPivot, Material torsoMat, Material apronMat, Material trimMat)
        {
            switch (outfit)
            {
                case OutfitId.ClassicRed:
                    CreateMeshPart("Apron", ProceduralCharMeshes.GetCurvedApronMesh(), bodyPivot, new Vector3(0f, -0.05f, 0f), Vector3.zero, Vector3.one, apronMat);
                    break;

                case OutfitId.KarateGi:
                    CreatePart("GiLapelL", PrimitiveType.Cube, bodyPivot, new Vector3(-0.07f, 0.14f, 0.17f), new Vector3(0f, 0f, -20f), new Vector3(0.08f, 0.26f, 0.05f), torsoMat);
                    CreatePart("GiLapelR", PrimitiveType.Cube, bodyPivot, new Vector3(0.07f, 0.14f, 0.17f), new Vector3(0f, 0f, 20f), new Vector3(0.08f, 0.26f, 0.05f), torsoMat);
                    CreatePart("BlackBelt", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.0f, 0f), Vector3.zero, new Vector3(0.41f, 0.048f, 0.37f), apronMat);
                    CreatePart("BeltTailL", PrimitiveType.Cube, bodyPivot, new Vector3(-0.07f, -0.14f, 0.25f), new Vector3(-24f, 0f, -10f), new Vector3(0.06f, 0.22f, 0.04f), apronMat);
                    CreatePart("BeltTailR", PrimitiveType.Cube, bodyPivot, new Vector3(0.07f, -0.14f, 0.25f), new Vector3(-24f, 0f, 10f), new Vector3(0.06f, 0.22f, 0.04f), apronMat);
                    break;

                case OutfitId.ShadowCloak:
                    CreatePart("ShadowCollar", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.28f, -0.04f), new Vector3(-12f, 0f, 0f), new Vector3(0.45f, 0.075f, 0.42f), trimMat);
                    CreatePart("ShadowPauldronL", PrimitiveType.Sphere, bodyPivot, new Vector3(-0.24f, 0.25f, 0f), Vector3.zero, new Vector3(0.20f, 0.14f, 0.22f), trimMat);
                    CreatePart("ShadowPauldronR", PrimitiveType.Sphere, bodyPivot, new Vector3(0.24f, 0.25f, 0f), Vector3.zero, new Vector3(0.20f, 0.14f, 0.22f), trimMat);
                    break;

                case OutfitId.BattleMaid:
                    CreateMeshPart("MaidApronFront", ProceduralCharMeshes.GetCurvedApronMesh(), bodyPivot, new Vector3(0f, -0.05f, 0f), Vector3.zero, new Vector3(1.16f, 1.04f, 1.13f), apronMat);
                    CreatePart("MaidBib", PrimitiveType.Cube, bodyPivot, new Vector3(0f, 0.13f, 0.18f), Vector3.zero, new Vector3(0.22f, 0.20f, 0.05f), apronMat);
                    CreatePart("MaidFrillL", PrimitiveType.Sphere, bodyPivot, new Vector3(-0.22f, 0.25f, 0.02f), Vector3.zero, new Vector3(0.18f, 0.14f, 0.18f), apronMat);
                    CreatePart("MaidFrillR", PrimitiveType.Sphere, bodyPivot, new Vector3(0.22f, 0.25f, 0.02f), Vector3.zero, new Vector3(0.18f, 0.14f, 0.18f), apronMat);
                    break;

                case OutfitId.GoldenChampion:
                    CreatePart("GoldPauldronL", PrimitiveType.Sphere, bodyPivot, new Vector3(-0.26f, 0.24f, 0.02f), Vector3.zero, new Vector3(0.23f, 0.17f, 0.24f), trimMat);
                    CreatePart("GoldPauldronR", PrimitiveType.Sphere, bodyPivot, new Vector3(0.26f, 0.24f, 0.02f), Vector3.zero, new Vector3(0.23f, 0.17f, 0.24f), trimMat);
                    CreatePart("GoldSash", PrimitiveType.Cylinder, bodyPivot, new Vector3(0f, 0.0f, 0f), Vector3.zero, new Vector3(0.42f, 0.055f, 0.38f), trimMat);
                    CreatePart("GoldCrest", PrimitiveType.Sphere, bodyPivot, new Vector3(0f, 0.14f, 0.19f), Vector3.zero, new Vector3(0.14f, 0.14f, 0.07f), trimMat);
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
                    basket.localPosition = new Vector3(-0.34f, -0.06f, 0.06f);
                    basket.localRotation = Quaternion.Euler(0f, 0f, 14f);
                    rig.Basket = basket;
                    CreateMeshPart("BasketBody", ProceduralCharMeshes.GetWickerBasketMesh(), basket, Vector3.zero, Vector3.zero, Vector3.one, basketMat);
                    CreatePart("BasketCloth", PrimitiveType.Sphere, basket, new Vector3(0f, 0.08f, 0f), Vector3.zero, new Vector3(0.22f, 0.08f, 0.22f), creamMat);
                    break;
                }

                case AccessoryId.TwinRibbons:
                {
                    var bowMat = ToonMaterialFactory.CreateToon(Palette.AccentDanger, 2.0f, 0.30f);
                    var knotMat = ToonMaterialFactory.CreateToon(Palette.AccentXP, 2.0f, 0.35f);
                    CreateMeshPart("RibbonL", ProceduralCharMeshes.GetBowRibbonMesh(), headPivot, new Vector3(-0.32f, 0.26f, -0.02f), new Vector3(0f, 18f, 24f), Vector3.one, bowMat);
                    CreatePart("RibbonL_Knot", PrimitiveType.Sphere, headPivot, new Vector3(-0.32f, 0.26f, -0.01f), Vector3.zero, new Vector3(0.08f, 0.08f, 0.08f), knotMat);
                    CreateMeshPart("RibbonR", ProceduralCharMeshes.GetBowRibbonMesh(), headPivot, new Vector3(0.32f, 0.26f, -0.02f), new Vector3(0f, -18f, -24f), Vector3.one, bowMat);
                    CreatePart("RibbonR_Knot", PrimitiveType.Sphere, headPivot, new Vector3(0.32f, 0.26f, -0.01f), Vector3.zero, new Vector3(0.08f, 0.08f, 0.08f), knotMat);
                    break;
                }

                case AccessoryId.BackBaguette:
                {
                    var breadMat = ToonMaterialFactory.CreateToon(Palette.AccentBread, 2.0f, 0.25f, Palette.AccentXP * 0.20f);
                    var strap = new GameObject("BackBaguette").transform;
                    strap.SetParent(bodyPivot, false);
                    strap.localPosition = new Vector3(0.06f, 0.20f, -0.28f);
                    strap.localRotation = Quaternion.Euler(0f, 0f, -34f);
                    CreateMeshPart("IronBaguetteMesh", ProceduralCharMeshes.GetBaguetteMesh(), strap, Vector3.zero, Vector3.zero, Vector3.one, breadMat);
                    CreatePart("BaguetteBand", PrimitiveType.Cylinder, strap, Vector3.zero, Vector3.zero, new Vector3(0.24f, 0.04f, 0.24f), trimMat);
                    break;
                }

                case AccessoryId.MasterHeadband:
                {
                    var bandMat = ToonMaterialFactory.CreateToon(Palette.AccentAura, 2.0f, 0.35f, Palette.AccentAura * 0.35f);
                    CreatePart("HeadbandFront", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.19f, 0.02f), new Vector3(6f, 0f, 0f), new Vector3(0.74f, 0.055f, 0.72f), bandMat);
                    CreatePart("HeadbandTailL", PrimitiveType.Cube, headPivot, new Vector3(-0.18f, 0.16f, -0.36f), new Vector3(24f, -18f, 0f), new Vector3(0.08f, 0.34f, 0.04f), bandMat);
                    CreatePart("HeadbandTailR", PrimitiveType.Cube, headPivot, new Vector3(0.18f, 0.16f, -0.36f), new Vector3(24f, 18f, 0f), new Vector3(0.08f, 0.34f, 0.04f), bandMat);
                    break;
                }
            }
        }

        static Transform CreateArm(string name, Transform parent, Vector3 localPos, Vector3 localEuler, Material upperMat, Material gloveMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPos;
            pivot.localRotation = Quaternion.Euler(localEuler);

            CreateMeshPart(name + "_Shaft", ProceduralCharMeshes.GetTaperedLimbMesh(), pivot, Vector3.zero, Vector3.zero, new Vector3(1.0f, 0.95f, 1.0f), upperMat);
            CreateMeshPart(name + "_Glove", ProceduralCharMeshes.GetGauntletMesh(), pivot, new Vector3(0f, -0.22f, 0.02f), Vector3.zero, Vector3.one, gloveMat);
            return pivot;
        }

        static Transform CreateLeg(string name, Transform parent, Vector3 localPos, Vector3 localEuler, Material skinMat, Material bootMat)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPos;
            pivot.localRotation = Quaternion.Euler(localEuler);

            CreateMeshPart(name + "_Shaft", ProceduralCharMeshes.GetTaperedLimbMesh(), pivot, Vector3.zero, Vector3.zero, new Vector3(1.05f, 1.0f, 1.05f), skinMat);
            CreateMeshPart(name + "_Boot", ProceduralCharMeshes.GetChibiBootMesh(), pivot, new Vector3(0f, -0.23f, 0.03f), Vector3.zero, Vector3.one, bootMat);
            return pivot;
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
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null && mat != null)
            {
                renderer.sharedMaterial = mat;
            }
            return go;
        }
    }
}
