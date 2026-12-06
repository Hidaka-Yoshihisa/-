using System.Collections.Generic;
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
        public Transform AuraRing;
        public Renderer AuraRenderer;
        public Renderer FaceRenderer;

        // Skinned Blender model rig extensions
        public bool UsesSkinnedModel;
        public Transform ModelRoot;
        public SkinnedMeshRenderer BodySmr;
        public int BlinkShapeIdx = -1;
        public int SmileShapeIdx = -1;
        public int AngryShapeIdx = -1;
        public int SadShapeIdx = -1;
        public Material FaceMaterial;
        public Texture2D NormalFaceTex;
        public Texture2D AwakenedFaceTex;
        public Material EyeIrisMaterial;
        public Texture2D NormalEyeIrisTex;
        public Texture2D AwakenedEyeIrisTex;

        public Transform Hips;
        public Transform Spine;
        public Transform Chest;
        public Transform Neck;
        public Transform HoodBack;
        public Transform HairSideL;
        public Transform HairSideR;
        public Transform ShoulderL;
        public Transform ShoulderR;
        public Transform UpperArmL;
        public Transform UpperArmR;
        public Transform ForearmL;
        public Transform ForearmR;
        public Transform HandL;
        public Transform HandR;
        public Transform ThighL;
        public Transform ThighR;
        public Transform ShinL;
        public Transform ShinR;
        public Transform FootL;
        public Transform FootR;
        public Transform ToeL;
        public Transform ToeR;
        public Transform CapeBack01;
        public Transform CapeBack02;
        public Transform CapeBack03;
        public Transform CapeSide01L;
        public Transform CapeSide02L;
        public Transform CapeSide01R;
        public Transform CapeSide02R;
        public Transform SkirtF;
        public Transform SkirtFL;
        public Transform SkirtFR;
        public Transform SkirtB;
        public Transform Katana;
    }

    /// <summary>
    /// Builds Little Red Hood from the rigged 3D model (Resources/Models/RedHood_Rossi.fbx)
    /// in pure, untinted fidelity with StorybookToon / StorybookToonTextured shaders.
    /// Falls back cleanly to a minimal procedural rig only if the FBX resource is absent.
    /// </summary>
    public static class RedHoodBuilder
    {
        public static RedHoodRig BuildVisual(Transform parent)
        {
            GameObject modelPrefab = Resources.Load<GameObject>("Models/RedHood_Rossi");
            if (modelPrefab != null)
            {
                return BuildFromSkinnedModel(parent, modelPrefab);
            }

            return BuildProceduralFallback(parent);
        }

        static RedHoodRig BuildFromSkinnedModel(Transform parent, GameObject modelPrefab)
        {
            var rig = new RedHoodRig { Root = parent, UsesSkinnedModel = true };

            var rigRootGo = new GameObject("RigVisualRoot");
            rigRootGo.transform.SetParent(parent, false);
            rig.RigRoot = rigRootGo.transform;

            var bodyPivot = new GameObject("VisualBody").transform;
            bodyPivot.SetParent(rig.RigRoot, false);
            bodyPivot.localPosition = Vector3.zero;
            rig.VisualBody = bodyPivot;

            var modelGo = Object.Instantiate(modelPrefab, bodyPivot, false);
            modelGo.name = "RedHood_Rossi_Model";
            modelGo.transform.localPosition = Vector3.zero;
            modelGo.transform.localRotation = Quaternion.identity;
            modelGo.transform.localScale = Vector3.one * 1.04f;
            rig.ModelRoot = modelGo.transform;

            Texture2D normalFace = Resources.Load<Texture2D>("Models/RedHood_FaceTex") ?? ProceduralCharMeshes.GetRedHoodFaceTexture(false);
            Texture2D awakenedFace = Resources.Load<Texture2D>("Models/RedHood_FaceTex_Awakened") ?? normalFace;
            rig.NormalFaceTex = normalFace;
            rig.AwakenedFaceTex = awakenedFace;

            Texture2D normalIris = Resources.Load<Texture2D>("Models/RedHood_EyeIris");
            Texture2D awakeIris = Resources.Load<Texture2D>("Models/RedHood_EyeIris_Awakened") ?? normalIris;
            rig.NormalEyeIrisTex = normalIris;
            rig.AwakenedEyeIrisTex = awakeIris;

            var faceMat = ToonMaterialFactory.CreateToonTextured(Color.white, normalFace, 0.0f, 0.10f);
            rig.FaceMaterial = faceMat;

            var eyeIrisMat = normalIris != null
                ? ToonMaterialFactory.CreateToonTextured(Color.white, normalIris, 0.0f, 0.08f)
                : ToonMaterialFactory.CreateToon(new Color(0.88f, 0.62f, 0.18f), 0.0f, 0.08f);
            rig.EyeIrisMaterial = eyeIrisMat;

            Texture2D charTex = Resources.Load<Texture2D>("Models/RedHood_CharTex");
            Texture2D hairTex = Resources.Load<Texture2D>("Models/RedHood_HairTex");
            Texture2D capeTex = Resources.Load<Texture2D>("Models/RedHood_CapeTex");
            Texture2D skirtTex = Resources.Load<Texture2D>("Models/RedHood_SkirtTex");

            Material charFaceMat = charTex != null
                ? ToonMaterialFactory.CreateToonTextured(Color.white, charTex, 0.0f, 0.08f)
                : faceMat;
            if (charFaceMat != null)
            {
                charFaceMat.SetColor("_ShadowTint", new Color(0.45f, 0.38f, 0.42f, 1f));
            }

            Material charBodyMat = charTex != null
                ? ToonMaterialFactory.CreateToonTextured(Color.white, charTex, 0.35f, 0.14f)
                : ToonMaterialFactory.CreateToon(new Color(0.96f, 0.96f, 0.99f), 0.25f, 0.15f);
            if (charBodyMat != null)
            {
                charBodyMat.SetColor("_ShadowTint", new Color(0.35f, 0.33f, 0.42f, 1f));
            }

            Material hairMat = hairTex != null
                ? ToonMaterialFactory.CreateToonTextured(Color.white, hairTex, 0.10f, 0.14f)
                : ToonMaterialFactory.CreateToon(new Color(0.84f, 0.63f, 0.31f), 0.10f, 0.14f);

            Material capeMat = capeTex != null
                ? ToonMaterialFactory.CreateToonTextured(Color.white, capeTex, 0.38f, 0.18f)
                : ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 0.38f, 0.18f);
            if (capeMat != null)
            {
                capeMat.SetColor("_ShadowTint", new Color(0.34f, 0.26f, 0.34f, 1f));
            }

            Material skirtMat = skirtTex != null
                ? ToonMaterialFactory.CreateToonTextured(Color.white, skirtTex, 0.16f, 0.14f)
                : ToonMaterialFactory.CreateToon(Color.white, 0.16f, 0.14f);

            var matMap = new Dictionary<string, Material>
            {
                { "Mat_CharFace", charFaceMat },
                { "Mat_CharBody", charBodyMat },
                { "BakedMaterial", charBodyMat },
                { "Material_0.001", capeMat },
                { "Mat_Skin", ToonMaterialFactory.CreateToon(new Color(0.968f, 0.835f, 0.742f), 0.45f, 0.12f) },
                { "Mat_Face", faceMat },
                { "Mat_EyeWhite", ToonMaterialFactory.CreateToon(new Color(0.98f, 0.98f, 1.0f), 0.0f, 0.05f) },
                { "Mat_EyeIris", eyeIrisMat },
                { "Mat_EyeHighlight", ToonMaterialFactory.CreateToon(Color.white, 0.0f, 0.0f, new Color(0.28f, 0.28f, 0.28f, 1f)) },
                { "Mat_Eyelash", ToonMaterialFactory.CreateToon(new Color(0.12f, 0.07f, 0.06f), 0.0f, 0.04f) },
                { "Mat_Eyebrow", ToonMaterialFactory.CreateToon(new Color(0.42f, 0.25f, 0.11f), 0.0f, 0.04f) },
                { "Mat_Hair", hairMat },
                { "Mat_HoodRed", capeMat },
                { "Mat_HoodInner", ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary * 0.32f, 0.0f, 0.06f) },
                { "Mat_WhiteCloth", ToonMaterialFactory.CreateToon(new Color(0.96f, 0.96f, 0.99f), 0.25f, 0.15f) },
                { "Mat_Skirt", skirtMat },
                { "Mat_DarkLeather", ToonMaterialFactory.CreateToon(new Color(0.18f, 0.14f, 0.135f), 0.60f, 0.18f) },
                { "Mat_MetalSilver", ToonMaterialFactory.CreateToon(new Color(0.76f, 0.65f, 0.46f), 0.35f, 0.38f) },
                { "Mat_BootRedTrim", ToonMaterialFactory.CreateToon(new Color(0.62f, 0.10f, 0.14f), 0.45f, 0.22f) },
                { "Mat_DarkCharcoal", ToonMaterialFactory.CreateToon(new Color(0.24f, 0.165f, 0.148f), 0.50f, 0.20f) },
                { "Mat_BlackSole", ToonMaterialFactory.CreateToon(new Color(0.11f, 0.095f, 0.10f), 0.55f, 0.18f) },
            };

            foreach (var rend in modelGo.GetComponentsInChildren<Renderer>(true))
            {
                if (rend is SkinnedMeshRenderer smr)
                {
                    smr.updateWhenOffscreen = true;
                    if (smr.sharedMesh != null && smr.sharedMesh.blendShapeCount > 0)
                    {
                        rig.BodySmr = smr;
                        rig.BlinkShapeIdx = smr.sharedMesh.GetBlendShapeIndex("Blink");
                        rig.SmileShapeIdx = smr.sharedMesh.GetBlendShapeIndex("Smile");
                        rig.AngryShapeIdx = smr.sharedMesh.GetBlendShapeIndex("Angry");
                        rig.SadShapeIdx = smr.sharedMesh.GetBlendShapeIndex("Sad");
                    }
                }

                Material[] orig = rend.sharedMaterials;
                Material[] mapped = new Material[orig.Length];
                for (int i = 0; i < orig.Length; i++)
                {
                    string matName = orig[i] != null ? orig[i].name.Replace(" (Instance)", "").Trim() : "";
                    if (matMap.TryGetValue(matName, out var replacement))
                    {
                        mapped[i] = replacement;
                        if (matName == "Mat_Face" || matName == "Mat_CharFace")
                        {
                            rig.FaceRenderer = rend;
                            if (matName == "Mat_CharFace") rig.FaceMaterial = null;
                        }
                    }
                    else
                    {
                        mapped[i] = matMap["Mat_HoodRed"];
                    }
                }
                rend.sharedMaterials = mapped;
            }

            // Bind humanoid + secondary bone transforms from FBX hierarchy
            rig.Hips = FindDeepChild(modelGo.transform, "Hips");
            rig.Spine = FindDeepChild(modelGo.transform, "Spine");
            rig.Chest = FindDeepChild(modelGo.transform, "Chest");
            rig.Neck = FindDeepChild(modelGo.transform, "Neck");
            rig.Head = FindDeepChild(modelGo.transform, "Head");
            rig.HoodBack = FindDeepChild(modelGo.transform, "Hood_Back");
            rig.HairSideL = FindDeepChild(modelGo.transform, "Hair_Side.L");
            rig.HairSideR = FindDeepChild(modelGo.transform, "Hair_Side.R");

            rig.ShoulderL = FindDeepChild(modelGo.transform, "Shoulder.L");
            rig.ShoulderR = FindDeepChild(modelGo.transform, "Shoulder.R");
            rig.UpperArmL = FindDeepChild(modelGo.transform, "UpperArm.L");
            rig.UpperArmR = FindDeepChild(modelGo.transform, "UpperArm.R");
            rig.ForearmL = FindDeepChild(modelGo.transform, "Forearm.L") ?? FindDeepChild(modelGo.transform, "LowerArm.L");
            rig.ForearmR = FindDeepChild(modelGo.transform, "Forearm.R") ?? FindDeepChild(modelGo.transform, "LowerArm.R");
            rig.HandL = FindDeepChild(modelGo.transform, "Hand.L");
            rig.HandR = FindDeepChild(modelGo.transform, "Hand.R");

            rig.ThighL = FindDeepChild(modelGo.transform, "Thigh.L") ?? FindDeepChild(modelGo.transform, "UpperLeg.L");
            rig.ThighR = FindDeepChild(modelGo.transform, "Thigh.R") ?? FindDeepChild(modelGo.transform, "UpperLeg.R");
            rig.ShinL = FindDeepChild(modelGo.transform, "Shin.L") ?? FindDeepChild(modelGo.transform, "LowerLeg.L");
            rig.ShinR = FindDeepChild(modelGo.transform, "Shin.R") ?? FindDeepChild(modelGo.transform, "LowerLeg.R");
            rig.FootL = FindDeepChild(modelGo.transform, "Foot.L");
            rig.FootR = FindDeepChild(modelGo.transform, "Foot.R");
            rig.ToeL = FindDeepChild(modelGo.transform, "Toe.L");
            rig.ToeR = FindDeepChild(modelGo.transform, "Toe.R");

            rig.CapeBack01 = FindDeepChild(modelGo.transform, "Cape_Back_01");
            rig.CapeBack02 = FindDeepChild(modelGo.transform, "Cape_Back_02");
            rig.CapeBack03 = FindDeepChild(modelGo.transform, "Cape_Back_03");
            rig.CapeSide01L = FindDeepChild(modelGo.transform, "Cape_Side_01.L");
            rig.CapeSide02L = FindDeepChild(modelGo.transform, "Cape_Side_02.L");
            rig.CapeSide01R = FindDeepChild(modelGo.transform, "Cape_Side_01.R");
            rig.CapeSide02R = FindDeepChild(modelGo.transform, "Cape_Side_02.R");

            rig.SkirtF = FindDeepChild(modelGo.transform, "Skirt_F");
            rig.SkirtFL = FindDeepChild(modelGo.transform, "Skirt_FL");
            rig.SkirtFR = FindDeepChild(modelGo.transform, "Skirt_FR");
            rig.SkirtB = FindDeepChild(modelGo.transform, "Skirt_B");
            rig.Katana = FindDeepChild(modelGo.transform, "Katana");

            rig.LeftArm = rig.UpperArmL;
            rig.RightArm = rig.UpperArmR;
            rig.LeftLeg = rig.ThighL;
            rig.RightLeg = rig.ThighR;
            rig.Cape = rig.CapeBack01;
            rig.HoodTail = rig.HoodBack;

            // Ground awakening VFX ring (pure visual aura when Spirit reaches 100%)
            var auraVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentAura, Palette.VfxCoreWhite, 1, 5.5f, 0.85f);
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

        static Transform FindDeepChild(Transform root, string exactName)
        {
            if (root == null) return null;
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindDeepChild(root.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
        }

        static RedHoodRig BuildProceduralFallback(Transform parent)
        {
            var rig = new RedHoodRig { Root = parent, UsesSkinnedModel = false };
            var rigRootGo = new GameObject("RigVisualRoot");
            rigRootGo.transform.SetParent(parent, false);
            rig.RigRoot = rigRootGo.transform;

            var hoodMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 2.3f, 0.24f);
            var creamMat = ToonMaterialFactory.CreateToon(Palette.RedHoodSecondary, 2.0f, 0.15f);
            var skinMat = ToonMaterialFactory.CreateToon(Palette.RedHoodSkin, 1.8f, 0.16f);
            var faceMat = ToonMaterialFactory.CreateToonTextured(Palette.FaceEyeHighlight, ProceduralCharMeshes.GetRedHoodFaceTexture(false), 2.0f, 0.14f);
            var hairMat = ToonMaterialFactory.CreateToon(Palette.RedHoodHair, 2.0f, 0.12f);
            var darkMat = ToonMaterialFactory.CreateToon(Palette.Shadow, 1.6f, 0.08f);
            var auraVfxMat = ToonMaterialFactory.CreateVfx(Palette.AccentAura, Palette.VfxCoreWhite, 1, 5.5f, 0.85f);

            var bodyPivot = new GameObject("VisualBody").transform;
            bodyPivot.SetParent(rig.RigRoot, false);
            bodyPivot.localPosition = new Vector3(0f, 0.68f, 0f);
            rig.VisualBody = bodyPivot;

            CreateMeshPart("Torso", ProceduralCharMeshes.GetFittedBodiceMesh(), bodyPivot, new Vector3(0f, 0.04f, 0f), Vector3.zero, Vector3.one, creamMat);
            CreateMeshPart("Skirt", ProceduralCharMeshes.GetBellSkirtMesh(), bodyPivot, new Vector3(0f, -0.05f, 0f), Vector3.zero, Vector3.one, hoodMat);
            CreateMeshPart("Apron", ProceduralCharMeshes.GetCurvedApronMesh(), bodyPivot, new Vector3(0f, -0.05f, 0f), Vector3.zero, Vector3.one, creamMat);

            var capePivot = new GameObject("CapePivot").transform;
            capePivot.SetParent(bodyPivot, false);
            capePivot.localPosition = new Vector3(0f, 0.28f, -0.08f);
            rig.Cape = capePivot;
            CreateMeshPart("CapeMesh", ProceduralCharMeshes.GetFlowingCapeMesh(), capePivot, Vector3.zero, Vector3.zero, Vector3.one, hoodMat);

            var headPivot = new GameObject("Head").transform;
            headPivot.SetParent(bodyPivot, false);
            headPivot.localPosition = new Vector3(0f, 0.54f, 0.02f);
            rig.Head = headPivot;

            var faceGo = CreateMeshPart("Face", ProceduralCharMeshes.GetChibiHeadMesh(), headPivot, Vector3.zero, new Vector3(3f, 0f, 0f), Vector3.one, faceMat);
            rig.FaceRenderer = faceGo.GetComponent<Renderer>();
            CreateMeshPart("HairBangs", ProceduralCharMeshes.GetBangsHairMesh(), headPivot, Vector3.zero, Vector3.zero, Vector3.one, hairMat);
            CreateMeshPart("HoodShell", ProceduralCharMeshes.GetSculptedHoodMesh(), headPivot, Vector3.zero, new Vector3(-4f, 0f, 0f), Vector3.one, hoodMat);

            rig.LeftArm = CreateMeshPart("LeftArm", ProceduralCharMeshes.GetTaperedLimbMesh(), bodyPivot, new Vector3(-0.25f, 0.22f, 0.02f), new Vector3(0f, 0f, 18f), Vector3.one, creamMat).transform;
            rig.RightArm = CreateMeshPart("RightArm", ProceduralCharMeshes.GetTaperedLimbMesh(), bodyPivot, new Vector3(0.25f, 0.22f, 0.02f), new Vector3(0f, 0f, -18f), Vector3.one, creamMat).transform;
            rig.LeftLeg = CreateMeshPart("LeftLeg", ProceduralCharMeshes.GetTaperedLimbMesh(), bodyPivot, new Vector3(-0.12f, -0.26f, 0f), new Vector3(0f, 0f, 4f), Vector3.one, skinMat).transform;
            rig.RightLeg = CreateMeshPart("RightLeg", ProceduralCharMeshes.GetTaperedLimbMesh(), bodyPivot, new Vector3(0.12f, -0.26f, 0f), new Vector3(0f, 0f, -4f), Vector3.one, darkMat).transform;

            var auraGo = CreateMeshPart("AuraRing", ProceduralVfxMeshes.GetHollowRing(), rig.RigRoot, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(1.1f, 1f, 1.1f), auraVfxMat);
            rig.AuraRing = auraGo.transform;
            rig.AuraRenderer = auraGo.GetComponent<Renderer>();
            auraGo.SetActive(false);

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
    }
}
