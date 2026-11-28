using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Generates crisp procedural 64px UI sprites and rounded/solid panel sprites
    /// so Image.Type.Filled bars and uGUI panels never render with default skin or null sprite.
    /// </summary>
    public static class UiSpriteFactory
    {
        private static Sprite _whiteSolid;
        private static Sprite _roundedPanel;
        private static Sprite _fistIcon;
        private static Sprite _hoodIcon;
        private static Sprite _starIcon;

        public static Sprite Solid()
        {
            if (_whiteSolid != null) return _whiteSolid;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var cols = new Color32[16];
            for (int i = 0; i < 16; i++) cols[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(cols);
            tex.Apply();
            _whiteSolid = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            return _whiteSolid;
        }

        public static Sprite RoundedPanel()
        {
            if (_roundedPanel != null) return _roundedPanel;
            const int size = 32;
            const int radius = 6;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = x < radius ? radius - x : (x >= size - radius ? x - (size - radius - 1) : 0);
                    int dy = y < radius ? radius - y : (y >= size - radius ? y - (size - radius - 1) : 0);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = d <= radius ? 1f : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _roundedPanel = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            return _roundedPanel;
        }

        public static Sprite FistGlyph()
        {
            if (_fistIcon != null) return _fistIcon;
            _fistIcon = DrawIcon(64, (x, y) =>
            {
                float nx = (x - 32f) / 22f;
                float ny = (y - 30f) / 20f;
                bool palm = Mathf.Abs(nx) < 0.72f && ny > -0.8f && ny < 0.45f;
                bool knuckles = Mathf.Abs(nx) < 0.78f && ny >= 0.35f && ny < 0.80f;
                return palm || knuckles;
            });
            return _fistIcon;
        }

        public static Sprite HoodGlyph()
        {
            if (_hoodIcon != null) return _hoodIcon;
            _hoodIcon = DrawIcon(64, (x, y) =>
            {
                float nx = (x - 32f) / 24f;
                float ny = (y - 26f) / 24f;
                bool cone = ny > -0.7f && ny < 0.95f && Mathf.Abs(nx) < (1f - (ny + 0.7f) * 0.52f);
                return cone;
            });
            return _hoodIcon;
        }

        public static Sprite StarGlyph()
        {
            if (_starIcon != null) return _starIcon;
            _starIcon = DrawIcon(64, (x, y) =>
            {
                float dx = x - 32f;
                float dy = y - 32f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                float limit = 16f + 9f * Mathf.Cos(a * 4f);
                return r <= limit;
            });
            return _starIcon;
        }

        static Sprite DrawIcon(int size, System.Func<int, int, bool> inside)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool hit = inside(x, y);
                    tex.SetPixel(x, y, hit ? new Color(1f, 1f, 1f, 1f) : new Color(0f, 0f, 0f, 0f));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
