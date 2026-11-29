using UnityEngine;

namespace RedHoodSurvivor
{
    /// <summary>
    /// Single source of truth for the Storybook Battle-Tribe Red Hood art bible palette.
    /// Every material, light, fog, particle, and UI element reads from here.
    /// </summary>
    public static class Palette
    {
        // Environment
        public static readonly Color Floor = Hex("#2D4739");
        public static readonly Color FloorAccent = Hex("#3A5A47");
        public static readonly Color Bark = Hex("#5A4638");
        public static readonly Color Foliage = Hex("#3F624C");
        public static readonly Color FoliageHighlight = Hex("#537B5C");
        public static readonly Color Stone = Hex("#4B5563");

        // Hero: Little Red Hood
        public static readonly Color RedHoodPrimary = Hex("#D92B3A");
        public static readonly Color RedHoodSecondary = Hex("#F5E9D6");
        public static readonly Color RedHoodHair = Hex("#4A2C2A");
        public static readonly Color RedHoodSkin = Hex("#FCE1CE");
        public static readonly Color RedHoodBasket = Hex("#B9834F");
        public static readonly Color FaceBlush = Hex("#F59AA8");
        public static readonly Color FaceMouth = Hex("#C85A66");
        public static readonly Color FaceEyeHighlight = Hex("#FFFDF8");
        public static readonly Color VfxCoreWhite = Hex("#FFF9E8");
        public static readonly Color WolfInnerEar = Hex("#C98A92");
        public static readonly Color WolfFang = Hex("#F4EFE6");

        // Dress-Up Cosmetics
        public static readonly Color HoodCrimson = RedHoodPrimary;
        public static readonly Color HoodMidnight = Hex("#2D3A5C");
        public static readonly Color HoodSakura = Hex("#F284A5");
        public static readonly Color HoodSnow = Hex("#ECEFF4");
        public static readonly Color HoodRoyalGold = Hex("#E5A93C");
        public static readonly Color OutfitGiWhite = Hex("#F3EFE6");
        public static readonly Color OutfitBlackBelt = Hex("#23222E");
        public static readonly Color OutfitShadowIndigo = Hex("#2B2D45");
        public static readonly Color OutfitShadowTrim = Hex("#8C6BFF");
        public static readonly Color OutfitMaidNavy = Hex("#2A2C46");
        public static readonly Color OutfitMaidLace = Hex("#FFF7EE");
        public static readonly Color OutfitGoldTrim = Hex("#F6C445");

        // Enemies: Wolves
        public static readonly Color WolfPrimary = Hex("#5B6478");
        public static readonly Color WolfSecondary = Hex("#8D99AE");
        public static readonly Color WolfScarf = Hex("#E04556");
        public static readonly Color BossPrimary = Hex("#3A2E4D");
        public static readonly Color BossBonnet = Hex("#EADBC8");

        // Shadows & Outlines (never pure black)
        public static readonly Color Shadow = Hex("#1E2436");
        public static readonly Color Outline = Hex("#1A1826");
        public static readonly Color NoEmission = new Color(0f, 0f, 0f, 1f);

        // Gameplay Accents
        public static readonly Color AccentXP = Hex("#F6C945");
        public static readonly Color AccentDanger = Hex("#FF4D5A");
        public static readonly Color AccentAura = Hex("#FF9F1C");
        public static readonly Color AccentMikiri = Hex("#4DE3E8");
        public static readonly Color AccentHeal = Hex("#6EEB83");
        public static readonly Color AccentBread = Hex("#E9B44C");
        public static readonly Color AccentWine = Hex("#9B3DF5");
        public static readonly Color AccentHellfire = Hex("#C77DFF");
        public static readonly Color AccentWind = Hex("#72EFDD");
        public static readonly Color AccentChest = Hex("#D99A3B");
        public static readonly Color AccentEvoGold = Hex("#FFD166");

        // Sky & Lighting
        public static readonly Color SkyTop = Hex("#2B3B54");
        public static readonly Color SkyHorizon = Hex("#6D8299");
        public static readonly Color SkyBottom = Hex("#26383A");
        public static readonly Color SunDay = Hex("#FFE4B8");
        public static readonly Color SunDusk = Hex("#FF9E70");
        public static readonly Color MoonNight = Hex("#9EC5FF");
        public static readonly Color AmbientSky = Hex("#7D93B2");
        public static readonly Color AmbientEquator = Hex("#4A5D5E");
        public static readonly Color AmbientGround = Hex("#2E2623");
        public static readonly Color LanternWarm = Hex("#FFB85C");

        // UI
        public static readonly Color UiPanel = Hex("#201B29", 0.95f);
        public static readonly Color UiPanelLight = Hex("#322A42", 0.96f);
        public static readonly Color UiBorder = Hex("#6F5E85");
        public static readonly Color UiText = Hex("#FAF3E6");
        public static readonly Color UiTextMuted = Hex("#C6BED4");

        public static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                c.a = alpha;
                return c;
            }
            return new Color(0.85f, 0.2f, 0.25f, alpha);
        }
    }
}
