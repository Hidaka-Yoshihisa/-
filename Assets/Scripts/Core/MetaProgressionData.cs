using System;
using System.Collections.Generic;
using UnityEngine;

namespace RedHoodSurvivor
{
    public enum TrainingKind
    {
        IronFist = 0,
        GrannysStew = 1,
        WolfStep = 2,
        TribeInstinct = 3,
        AwakenedBlood = 4,
        HarvestBasket = 5
    }

    public enum StyleId
    {
        Apprentice = 0,
        Karate = 1,
        Shadow = 2,
        Maid = 3,
        Golden = 4
    }

    public enum OutfitId
    {
        ClassicRed = 0,
        KarateGi = 1,
        ShadowCloak = 2,
        BattleMaid = 3,
        GoldenChampion = 4
    }

    public enum HoodColorId
    {
        Crimson = 0,
        Midnight = 1,
        Sakura = 2,
        Snow = 3,
        RoyalGold = 4
    }

    public enum AccessoryId
    {
        WickerBasket = 0,
        TwinRibbons = 1,
        BackBaguette = 2,
        MasterHeadband = 3
    }

    [Serializable]
    public struct CosmeticLoadout : IEquatable<CosmeticLoadout>
    {
        public OutfitId Outfit;
        public HoodColorId HoodColor;
        public AccessoryId Accessory;

        public static CosmeticLoadout Default => new CosmeticLoadout
        {
            Outfit = OutfitId.ClassicRed,
            HoodColor = HoodColorId.Crimson,
            Accessory = AccessoryId.WickerBasket
        };

        public bool Equals(CosmeticLoadout other)
        {
            return Outfit == other.Outfit && HoodColor == other.HoodColor && Accessory == other.Accessory;
        }

        public override bool Equals(object obj) => obj is CosmeticLoadout other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = (int)Outfit;
                h = (h * 397) ^ (int)HoodColor;
                h = (h * 397) ^ (int)Accessory;
                return h;
            }
        }
    }

    public struct MetaBonuses
    {
        public float DamageMult;
        public float MaxHpBonus;
        public float MoveSpeedMult;
        public float GrazeBandMult;
        public float MikiriDamageMult;
        public float SpiritGainMult;
        public float StartingSpirit;
        public float AwakeningBonusSec;
        public float CooldownMult;
        public float AreaMult;
        public float MagnetMult;
        public float KnockbackMult;
        public float XpGainMult;
        public float PeltGainMult;
        public UpgradeKind StartWeaponA;
        public UpgradeKind StartWeaponB;

        public static MetaBonuses Default => new MetaBonuses
        {
            DamageMult = 1f,
            MaxHpBonus = 0f,
            MoveSpeedMult = 1f,
            GrazeBandMult = 1f,
            MikiriDamageMult = 1f,
            SpiritGainMult = 1.10f,
            StartingSpirit = 0f,
            AwakeningBonusSec = 0f,
            CooldownMult = 1f,
            AreaMult = 1f,
            MagnetMult = 1f,
            KnockbackMult = 1f,
            XpGainMult = 1f,
            PeltGainMult = 1f,
            StartWeaponA = UpgradeKind.WeaponPunch,
            StartWeaponB = UpgradeKind.WeaponHoodSweep
        };
    }

    public sealed class TrainingMeta
    {
        public TrainingKind Kind;
        public string Name;
        public string Description;
        public Color Accent;
    }

    public sealed class StyleMeta
    {
        public StyleId Id;
        public string Name;
        public string PerkLine;
        public int UnlockCost;
        public UpgradeKind WeaponA;
        public UpgradeKind WeaponB;
        public Color Accent;
    }

    public sealed class OutfitMeta
    {
        public OutfitId Id;
        public string Name;
        public int UnlockCost;
        public Color Accent;
    }

    public sealed class HoodColorMeta
    {
        public HoodColorId Id;
        public string Name;
        public Color Color;
    }

    public sealed class AccessoryMeta
    {
        public AccessoryId Id;
        public string Name;
        public int UnlockCost;
        public Color Accent;
    }

    /// <summary>
    /// Central database for Granny's House meta progression: 6 permanent training stats,
    /// 5 combat styles (gameplay only), and 3D dress-up cosmetics (outfits, hood colors, accessories).
    /// </summary>
    public static class MetaProgressionDatabase
    {
        public const int MaxTrainingLevel = 5;
        private static readonly int[] TrainingCosts = { 40, 80, 140, 220, 340 };

        public static readonly TrainingMeta[] AllTrainings =
        {
            new TrainingMeta { Kind = TrainingKind.IronFist, Name = "IRON FIST", Description = "+8% Base Damage / Lv", Accent = Palette.RedHoodPrimary },
            new TrainingMeta { Kind = TrainingKind.GrannysStew, Name = "GRANNY'S STEW", Description = "+15 Max HP / Lv", Accent = Palette.AccentHeal },
            new TrainingMeta { Kind = TrainingKind.WolfStep, Name = "WOLF STEP", Description = "+5% Move Speed / Lv", Accent = Palette.AccentWind },
            new TrainingMeta { Kind = TrainingKind.TribeInstinct, Name = "TRIBE INSTINCT", Description = "+10% Mikiri & +15% Counter", Accent = Palette.AccentMikiri },
            new TrainingMeta { Kind = TrainingKind.AwakenedBlood, Name = "AWAKENED BLOOD", Description = "+12% KI & +8 Start KI", Accent = Palette.AccentAura },
            new TrainingMeta { Kind = TrainingKind.HarvestBasket, Name = "HARVEST BASKET", Description = "+15% XP & Wolf Pelts", Accent = Palette.AccentXP }
        };

        public static readonly StyleMeta[] AllStyles =
        {
            new StyleMeta
            {
                Id = StyleId.Apprentice, Name = "APPRENTICE", UnlockCost = 0,
                WeaponA = UpgradeKind.WeaponPunch, WeaponB = UpgradeKind.WeaponHoodSweep,
                PerkLine = "FIST + HOOD  |  +10% Spirit Gain", Accent = Palette.RedHoodPrimary
            },
            new StyleMeta
            {
                Id = StyleId.Karate, Name = "KARATE", UnlockCost = 120,
                WeaponA = UpgradeKind.WeaponSpinKick, WeaponB = UpgradeKind.WeaponPunch,
                PerkLine = "KICK + FIST  |  +20% DMG & +25% Knockback", Accent = Palette.AccentAura
            },
            new StyleMeta
            {
                Id = StyleId.Shadow, Name = "SHADOW", UnlockCost = 180,
                WeaponA = UpgradeKind.WeaponHoodSweep, WeaponB = UpgradeKind.WeaponKiWave,
                PerkLine = "HOOD + KI WAVE  |  +15% Speed & +40% Mikiri DMG", Accent = Palette.OutfitShadowTrim
            },
            new StyleMeta
            {
                Id = StyleId.Maid, Name = "GIFT MAID", UnlockCost = 220,
                WeaponA = UpgradeKind.WeaponBasket, WeaponB = UpgradeKind.WeaponWine,
                PerkLine = "BASKET + WINE  |  +25% Area & +30% Magnet", Accent = Palette.AccentWine
            },
            new StyleMeta
            {
                Id = StyleId.Golden, Name = "GOLDEN", UnlockCost = 350,
                WeaponA = UpgradeKind.WeaponKiWave, WeaponB = UpgradeKind.WeaponAura,
                PerkLine = "KI WAVE + HAKI  |  +4s Awakening & +15% Atk Speed", Accent = Palette.AccentEvoGold
            }
        };

        public static readonly OutfitMeta[] AllOutfits =
        {
            new OutfitMeta { Id = OutfitId.ClassicRed, Name = "CLASSIC RED", UnlockCost = 0, Accent = Palette.RedHoodPrimary },
            new OutfitMeta { Id = OutfitId.BattleMaid, Name = "BATTLE MAID", UnlockCost = 0, Accent = Palette.OutfitMaidLace },
            new OutfitMeta { Id = OutfitId.KarateGi, Name = "KARATE GI", UnlockCost = 80, Accent = Palette.OutfitGiWhite },
            new OutfitMeta { Id = OutfitId.ShadowCloak, Name = "SHADOW CLOAK", UnlockCost = 100, Accent = Palette.OutfitShadowTrim },
            new OutfitMeta { Id = OutfitId.GoldenChampion, Name = "GOLD CHAMP", UnlockCost = 200, Accent = Palette.OutfitGoldTrim }
        };

        public static readonly HoodColorMeta[] AllHoodColors =
        {
            new HoodColorMeta { Id = HoodColorId.Crimson, Name = "CRIMSON", Color = Palette.HoodCrimson },
            new HoodColorMeta { Id = HoodColorId.Midnight, Name = "MIDNIGHT", Color = Palette.HoodMidnight },
            new HoodColorMeta { Id = HoodColorId.Sakura, Name = "SAKURA", Color = Palette.HoodSakura },
            new HoodColorMeta { Id = HoodColorId.Snow, Name = "SNOW", Color = Palette.HoodSnow },
            new HoodColorMeta { Id = HoodColorId.RoyalGold, Name = "ROYAL GOLD", Color = Palette.HoodRoyalGold }
        };

        public static readonly AccessoryMeta[] AllAccessories =
        {
            new AccessoryMeta { Id = AccessoryId.WickerBasket, Name = "BASKET", UnlockCost = 0, Accent = Palette.RedHoodBasket },
            new AccessoryMeta { Id = AccessoryId.TwinRibbons, Name = "RIBBONS", UnlockCost = 0, Accent = Palette.AccentDanger },
            new AccessoryMeta { Id = AccessoryId.BackBaguette, Name = "BAGUETTE", UnlockCost = 70, Accent = Palette.AccentBread },
            new AccessoryMeta { Id = AccessoryId.MasterHeadband, Name = "HEADBAND", UnlockCost = 90, Accent = Palette.OutfitGoldTrim }
        };

        public static int GetTrainingCost(int currentLevel)
        {
            if (currentLevel < 0 || currentLevel >= MaxTrainingLevel) return 0;
            return TrainingCosts[currentLevel];
        }

        public static TrainingMeta GetTraining(TrainingKind kind)
        {
            for (int i = 0; i < AllTrainings.Length; i++)
            {
                if (AllTrainings[i].Kind == kind) return AllTrainings[i];
            }
            return AllTrainings[0];
        }

        public static StyleMeta GetStyle(StyleId id)
        {
            for (int i = 0; i < AllStyles.Length; i++)
            {
                if (AllStyles[i].Id == id) return AllStyles[i];
            }
            return AllStyles[0];
        }

        public static OutfitMeta GetOutfit(OutfitId id)
        {
            for (int i = 0; i < AllOutfits.Length; i++)
            {
                if (AllOutfits[i].Id == id) return AllOutfits[i];
            }
            return AllOutfits[0];
        }

        public static HoodColorMeta GetHoodColor(HoodColorId id)
        {
            for (int i = 0; i < AllHoodColors.Length; i++)
            {
                if (AllHoodColors[i].Id == id) return AllHoodColors[i];
            }
            return AllHoodColors[0];
        }

        public static AccessoryMeta GetAccessory(AccessoryId id)
        {
            for (int i = 0; i < AllAccessories.Length; i++)
            {
                if (AllAccessories[i].Id == id) return AllAccessories[i];
            }
            return AllAccessories[0];
        }

        public static int CalculateRunPelts(int kills, int mikiri, int level, bool won, float peltGainMult)
        {
            if (kills <= 0 && level <= 1 && mikiri <= 0 && !won) return 0;
            int raw = kills * 2 + mikiri * 10 + level * 5 + (won ? 150 : 0);
            int scaled = Mathf.RoundToInt(raw * Mathf.Max(1f, peltGainMult));
            return Mathf.Max(10, scaled);
        }

        public static MetaBonuses ComputeBonuses(RedHoodProgressData data)
        {
            MetaBonuses b = MetaBonuses.Default;
            if (data == null) return b;

            int might = data.GetTrainingLevel(TrainingKind.IronFist);
            int vit = data.GetTrainingLevel(TrainingKind.GrannysStew);
            int agi = data.GetTrainingLevel(TrainingKind.WolfStep);
            int mikiri = data.GetTrainingLevel(TrainingKind.TribeInstinct);
            int spirit = data.GetTrainingLevel(TrainingKind.AwakenedBlood);
            int greed = data.GetTrainingLevel(TrainingKind.HarvestBasket);

            b.DamageMult = 1f + might * 0.08f;
            b.MaxHpBonus = vit * 15f;
            b.MoveSpeedMult = 1f + agi * 0.05f;
            b.GrazeBandMult = 1f + mikiri * 0.10f;
            b.MikiriDamageMult = 1f + mikiri * 0.15f;
            b.SpiritGainMult = 1f + spirit * 0.12f;
            b.StartingSpirit = spirit * 8f;
            b.AwakeningBonusSec = 0f;
            b.CooldownMult = 1f;
            b.AreaMult = 1f;
            b.MagnetMult = 1f;
            b.KnockbackMult = 1f;
            b.XpGainMult = 1f + greed * 0.15f;
            b.PeltGainMult = 1f + greed * 0.15f;

            StyleId style = (StyleId)data.selectedStyle;
            StyleMeta styleMeta = GetStyle(style);
            b.StartWeaponA = styleMeta.WeaponA;
            b.StartWeaponB = styleMeta.WeaponB;

            switch (style)
            {
                case StyleId.Apprentice:
                    b.SpiritGainMult *= 1.10f;
                    break;
                case StyleId.Karate:
                    b.DamageMult *= 1.20f;
                    b.KnockbackMult *= 1.25f;
                    break;
                case StyleId.Shadow:
                    b.MoveSpeedMult *= 1.15f;
                    b.MikiriDamageMult *= 1.40f;
                    break;
                case StyleId.Maid:
                    b.AreaMult *= 1.25f;
                    b.MagnetMult *= 1.30f;
                    break;
                case StyleId.Golden:
                    b.AwakeningBonusSec += 4f;
                    b.CooldownMult *= 0.85f;
                    break;
            }

            return b;
        }
    }
}
