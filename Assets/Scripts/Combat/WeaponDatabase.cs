using System.Collections.Generic;
using UnityEngine;

namespace RedHoodSurvivor
{
    public enum UpgradeKind
    {
        // 8 Weapons
        WeaponPunch,
        WeaponSpinKick,
        WeaponKiWave,
        WeaponAura,
        WeaponBaguette,
        WeaponWine,
        WeaponBasket,
        WeaponHoodSweep,

        // 8 Passives
        PassiveMight,
        PassiveAgility,
        PassiveMikiri,
        PassiveSpirit,
        PassiveHaste,
        PassiveArea,
        PassiveArmor,
        PassiveMagnet
    }

    public sealed class UpgradeMeta
    {
        public UpgradeKind Kind;
        public bool IsWeapon;
        public string Name;
        public string ShortTag;
        public string Description;
        public Color Accent;
        public UpgradeKind SynergyPartner;
        public string EvolvedName;
        public string EvolvedDesc;
    }

    /// <summary>
    /// Central catalog for all 8 weapons, 8 passives, and 8 evolution recipes.
    /// </summary>
    public static class WeaponDatabase
    {
        public const int MaxWeaponLevel = 5;
        public const int MaxPassiveLevel = 5;
        public const int MaxWeaponSlots = 6;
        public const int MaxPassiveSlots = 6;

        public static readonly UpgradeKind[] AllWeapons =
        {
            UpgradeKind.WeaponPunch,
            UpgradeKind.WeaponSpinKick,
            UpgradeKind.WeaponKiWave,
            UpgradeKind.WeaponAura,
            UpgradeKind.WeaponBaguette,
            UpgradeKind.WeaponWine,
            UpgradeKind.WeaponBasket,
            UpgradeKind.WeaponHoodSweep
        };

        public static readonly UpgradeKind[] AllPassives =
        {
            UpgradeKind.PassiveMight,
            UpgradeKind.PassiveAgility,
            UpgradeKind.PassiveMikiri,
            UpgradeKind.PassiveSpirit,
            UpgradeKind.PassiveHaste,
            UpgradeKind.PassiveArea,
            UpgradeKind.PassiveArmor,
            UpgradeKind.PassiveMagnet
        };

        private static readonly Dictionary<UpgradeKind, UpgradeMeta> _metas = new Dictionary<UpgradeKind, UpgradeMeta>
        {
            // Weapons
            [UpgradeKind.WeaponPunch] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponPunch, IsWeapon = true,
                Name = "HUNDRED FISTS", ShortTag = "FIST",
                Description = "Rapid forward punch shockwaves",
                Accent = Palette.RedHoodPrimary,
                SynergyPartner = UpgradeKind.PassiveHaste,
                EvolvedName = "METEOR THOUSAND FISTS",
                EvolvedDesc = "5-way meteor punch barrage with chain explosions!"
            },
            [UpgradeKind.WeaponSpinKick] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponSpinKick, IsWeapon = true,
                Name = "CYCLONE KICK", ShortTag = "KICK",
                Description = "Whirlwind kick sweeping nearby wolves",
                Accent = Palette.AccentWind,
                SynergyPartner = UpgradeKind.PassiveAgility,
                EvolvedName = "TEMPEST TORNADO",
                EvolvedDesc = "Relentless giant azure gale around Red Hood!"
            },
            [UpgradeKind.WeaponKiWave] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponKiWave, IsWeapon = true,
                Name = "KI PALM WAVE", ShortTag = "KI-WV",
                Description = "Piercing spirit orb aimed at nearest wolf",
                Accent = Palette.AccentMikiri,
                SynergyPartner = UpgradeKind.PassiveSpirit,
                EvolvedName = "CRIMSON WOLF BEAM",
                EvolvedDesc = "Massive piercing crimson beam annihilating lines!"
            },
            [UpgradeKind.WeaponAura] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponAura, IsWeapon = true,
                Name = "TRIBE HAKI", ShortTag = "HAKI",
                Description = "Continuous battle-aura damaging close foes",
                Accent = Palette.AccentAura,
                SynergyPartner = UpgradeKind.PassiveArmor,
                EvolvedName = "INFERNO DOMINANCE",
                EvolvedDesc = "Blazing crimson field burning & slowing crowds!"
            },
            [UpgradeKind.WeaponBaguette] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponBaguette, IsWeapon = true,
                Name = "IRON BAGUETTE", ShortTag = "BREAD",
                Description = "Giant bread cleave with heavy knockback",
                Accent = Palette.AccentBread,
                SynergyPartner = UpgradeKind.PassiveMight,
                EvolvedName = "EXCALIBAGUETTE",
                EvolvedDesc = "Sacred twin golden cleave shattering packs!"
            },
            [UpgradeKind.WeaponWine] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponWine, IsWeapon = true,
                Name = "GRANNY'S WINE", ShortTag = "WINE",
                Description = "Lobs wine bottles leaving burning zones",
                Accent = Palette.AccentWine,
                SynergyPartner = UpgradeKind.PassiveArea,
                EvolvedName = "VINTAGE HELLFIRE",
                EvolvedDesc = "Triple violet hellfire pools roasting wolves!"
            },
            [UpgradeKind.WeaponBasket] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponBasket, IsWeapon = true,
                Name = "GIFT BASKET", ShortTag = "BSKT",
                Description = "Ricocheting basket bouncing between wolves",
                Accent = Palette.RedHoodBasket,
                SynergyPartner = UpgradeKind.PassiveMagnet,
                EvolvedName = "ENDLESS GIFT BARRAGE",
                EvolvedDesc = "Explosive ricochet barrage pulling XP gems!"
            },
            [UpgradeKind.WeaponHoodSweep] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponHoodSweep, IsWeapon = true,
                Name = "CRIMSON HOOD WHIP", ShortTag = "HOOD",
                Description = "360-degree crimson hood ribbon sweep",
                Accent = Palette.AccentDanger,
                SynergyPartner = UpgradeKind.PassiveMikiri,
                EvolvedName = "EIGHTFOLD CRIMSON DANCE",
                EvolvedDesc = "8-blade crimson dance slicing all around!"
            },

            // Passives
            [UpgradeKind.PassiveMight] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveMight, IsWeapon = false,
                Name = "WARRIOR MIGHT", ShortTag = "MGT",
                Description = "All attack damage +20%",
                Accent = Palette.AccentAura,
                SynergyPartner = UpgradeKind.WeaponBaguette
            },
            [UpgradeKind.PassiveAgility] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveAgility, IsWeapon = false,
                Name = "FOREST SPRINT", ShortTag = "SPD",
                Description = "Move speed +12%",
                Accent = Palette.AccentHeal,
                SynergyPartner = UpgradeKind.WeaponSpinKick
            },
            [UpgradeKind.PassiveMikiri] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveMikiri, IsWeapon = false,
                Name = "MIKIRI INSTINCT", ShortTag = "MKR",
                Description = "Graze band +20% & counter DMG +35%",
                Accent = Palette.AccentMikiri,
                SynergyPartner = UpgradeKind.WeaponHoodSweep
            },
            [UpgradeKind.PassiveSpirit] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveSpirit, IsWeapon = false,
                Name = "BATTLE SPIRIT", ShortTag = "SPR",
                Description = "Spirit gain +25% & Awakening +2s",
                Accent = Palette.AccentXP,
                SynergyPartner = UpgradeKind.WeaponKiWave
            },
            [UpgradeKind.PassiveHaste] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveHaste, IsWeapon = false,
                Name = "RAPID STRIKE", ShortTag = "HST",
                Description = "Weapon cooldown -10%",
                Accent = Palette.RedHoodPrimary,
                SynergyPartner = UpgradeKind.WeaponPunch
            },
            [UpgradeKind.PassiveArea] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveArea, IsWeapon = false,
                Name = "GENEROUS HEART", ShortTag = "AREA",
                Description = "Attack area & zone radius +16%",
                Accent = Palette.AccentHellfire,
                SynergyPartner = UpgradeKind.WeaponWine
            },
            [UpgradeKind.PassiveArmor] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveArmor, IsWeapon = false,
                Name = "STURDY HOOD", ShortTag = "ARM",
                Description = "Max HP +20, Heal +20 & damage taken -8%",
                Accent = Palette.BossBonnet,
                SynergyPartner = UpgradeKind.WeaponAura
            },
            [UpgradeKind.PassiveMagnet] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveMagnet, IsWeapon = false,
                Name = "GREEDY BASKET", ShortTag = "MAG",
                Description = "XP magnet radius +28%",
                Accent = Palette.AccentEvoGold,
                SynergyPartner = UpgradeKind.WeaponBasket
            }
        };

        public static UpgradeMeta Get(UpgradeKind kind)
        {
            return _metas[kind];
        }

        public static IEnumerable<UpgradeMeta> AllMetas()
        {
            return _metas.Values;
        }
    }
}
