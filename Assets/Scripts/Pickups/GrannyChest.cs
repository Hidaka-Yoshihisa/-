using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Dropped by defeated Mid-Bosses. Triggers weapon evolution or bonus chest rewards on pickup.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class GrannyChest : MonoBehaviour
    {
        public bool Collected { get; private set; }

        private Transform _visualPivot;
        private float _bobTime;

        void Awake()
        {
            var col = GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.15f;

            BuildVisual();
        }

        void BuildVisual()
        {
            var woodMat = ToonMaterialFactory.CreateToon(Palette.Bark, 2.0f, 0.2f);
            var goldMat = ToonMaterialFactory.CreateToon(Palette.AccentEvoGold, 1.8f, 0.45f, Palette.AccentEvoGold * 0.7f);
            var ribbonMat = ToonMaterialFactory.CreateToon(Palette.RedHoodPrimary, 1.8f, 0.35f, Palette.RedHoodPrimary * 0.45f);
            var beamMat = ToonMaterialFactory.CreateToon(Palette.AccentXP, 0f, 0.5f, Palette.AccentXP * 1.1f);

            _visualPivot = new GameObject("ChestVisual").transform;
            _visualPivot.SetParent(transform, false);
            _visualPivot.localPosition = new Vector3(0f, 0.45f, 0f);

            // Box body + lid
            CreatePart("Body", PrimitiveType.Cube, _visualPivot, new Vector3(0f, -0.08f, 0f), Vector3.zero, new Vector3(0.95f, 0.52f, 0.72f), woodMat);
            CreatePart("Lid", PrimitiveType.Cylinder, _visualPivot, new Vector3(0f, 0.20f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.72f, 0.48f, 0.72f), woodMat);

            // Gold trim + red ribbon
            CreatePart("GoldBandL", PrimitiveType.Cube, _visualPivot, new Vector3(-0.30f, 0.04f, 0f), Vector3.zero, new Vector3(0.10f, 0.66f, 0.76f), goldMat);
            CreatePart("GoldBandR", PrimitiveType.Cube, _visualPivot, new Vector3(0.30f, 0.04f, 0f), Vector3.zero, new Vector3(0.10f, 0.66f, 0.76f), goldMat);
            CreatePart("RibbonCenter", PrimitiveType.Cube, _visualPivot, new Vector3(0f, 0.06f, 0f), Vector3.zero, new Vector3(0.16f, 0.72f, 0.78f), ribbonMat);
            CreatePart("LockClasp", PrimitiveType.Sphere, _visualPivot, new Vector3(0f, 0.14f, 0.38f), Vector3.zero, new Vector3(0.22f, 0.22f, 0.14f), goldMat);

            // Beacon pillar
            CreatePart("Beacon", PrimitiveType.Cylinder, transform, new Vector3(0f, 2.2f, 0f), Vector3.zero, new Vector3(0.18f, 2.2f, 0.18f), beamMat);
        }

        void Update()
        {
            if (Collected || _visualPivot == null) return;
            _bobTime += Time.deltaTime;
            _visualPivot.Rotate(Vector3.up, 65f * Time.deltaTime, Space.World);
            _visualPivot.localPosition = new Vector3(0f, 0.48f + Mathf.Sin(_bobTime * 3.2f) * 0.12f, 0f);
        }

        public void Collect(RedHoodController player)
        {
            if (Collected) return;
            Collected = true;

            if (FeelAndVfxManager.Instance != null)
            {
                FeelAndVfxManager.Instance.PlayLevelUpConfetti(transform.position);
            }
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.OpenGrannyChest();
            }
            Destroy(gameObject);
        }

        static void CreatePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
        }
    }
}
