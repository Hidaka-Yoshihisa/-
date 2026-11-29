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
                Name = "百裂パンチラッシュ", ShortTag = "百裂拳",
                Description = "前方へ高速パンチ衝撃波を連打",
                Accent = Palette.RedHoodPrimary,
                SynergyPartner = UpgradeKind.PassiveHaste,
                EvolvedName = "流星・千烈拳",
                EvolvedDesc = "5方向の流星連打が連鎖爆発を起こす！"
            },
            [UpgradeKind.WeaponSpinKick] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponSpinKick, IsWeapon = true,
                Name = "旋風脚", ShortTag = "旋風脚",
                Description = "周囲のオオカミを薙ぎ払う回転蹴り",
                Accent = Palette.AccentWind,
                SynergyPartner = UpgradeKind.PassiveAgility,
                EvolvedName = "暴風竜巻脚",
                EvolvedDesc = "巨大な蒼い暴風が赤ずきんの周囲を荒れ狂う！"
            },
            [UpgradeKind.WeaponKiWave] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponKiWave, IsWeapon = true,
                Name = "気功掌底波", ShortTag = "気功波",
                Description = "最も近い敵へ貫通する気の玉を放つ",
                Accent = Palette.AccentMikiri,
                SynergyPartner = UpgradeKind.PassiveSpirit,
                EvolvedName = "超赤狼波",
                EvolvedDesc = "直線上の群れを一掃する極太貫通ビーム！"
            },
            [UpgradeKind.WeaponAura] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponAura, IsWeapon = true,
                Name = "戦闘民族の覇気", ShortTag = "覇気",
                Description = "周囲の敵に継続ダメージを与える闘気",
                Accent = Palette.AccentAura,
                SynergyPartner = UpgradeKind.PassiveArmor,
                EvolvedName = "紅蓮無双オーラ",
                EvolvedDesc = "紅蓮の領域で周囲の群れを焼き払う！"
            },
            [UpgradeKind.WeaponBaguette] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponBaguette, IsWeapon = true,
                Name = "硬すぎるフランスパン", ShortTag = "仏パン",
                Description = "巨大バゲットで広範囲を強力に吹き飛ばす",
                Accent = Palette.AccentBread,
                SynergyPartner = UpgradeKind.PassiveMight,
                EvolvedName = "聖剣エクスバゲット",
                EvolvedDesc = "黄金の二連斬撃でオオカミの群れを粉砕！"
            },
            [UpgradeKind.WeaponWine] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponWine, IsWeapon = true,
                Name = "おばあちゃんのワイン瓶", ShortTag = "ワイン",
                Description = "ワイン瓶を投擲し炎上エリアを生成",
                Accent = Palette.AccentWine,
                SynergyPartner = UpgradeKind.PassiveArea,
                EvolvedName = "特濃ヴィンテージ地獄炎",
                EvolvedDesc = "3つの紫炎エリアが敵を焼き続ける！"
            },
            [UpgradeKind.WeaponBasket] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponBasket, IsWeapon = true,
                Name = "お見舞いバスケット", ShortTag = "篭",
                Description = "敵の間を跳弾するバスケットを投げる",
                Accent = Palette.RedHoodBasket,
                SynergyPartner = UpgradeKind.PassiveMagnet,
                EvolvedName = "無限お見舞い爆撃",
                EvolvedDesc = "爆裂跳弾の嵐＋経験値ジェム自動吸引！"
            },
            [UpgradeKind.WeaponHoodSweep] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponHoodSweep, IsWeapon = true,
                Name = "伸びる赤い頭巾", ShortTag = "赤頭巾",
                Description = "頭巾を鞭のように伸ばし全方位を掃討",
                Accent = Palette.AccentDanger,
                SynergyPartner = UpgradeKind.PassiveMikiri,
                EvolvedName = "深紅の舞・八岐頭巾",
                EvolvedDesc = "8条の深紅の刃が周囲の敵を切り刻む！"
            },

            // Passives
            [UpgradeKind.PassiveMight] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveMight, IsWeapon = false,
                Name = "戦闘民族の筋力", ShortTag = "筋力",
                Description = "全攻撃のダメージ +20%",
                Accent = Palette.AccentAura,
                SynergyPartner = UpgradeKind.WeaponBaguette
            },
            [UpgradeKind.PassiveAgility] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveAgility, IsWeapon = false,
                Name = "森駆けの俊足", ShortTag = "俊足",
                Description = "移動速度 +12%",
                Accent = Palette.AccentHeal,
                SynergyPartner = UpgradeKind.WeaponSpinKick
            },
            [UpgradeKind.PassiveMikiri] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveMikiri, IsWeapon = false,
                Name = "見切りの極意", ShortTag = "見切り",
                Description = "見切り範囲 +20% ＆ 反撃威力 +35%",
                Accent = Palette.AccentMikiri,
                SynergyPartner = UpgradeKind.WeaponHoodSweep
            },
            [UpgradeKind.PassiveSpirit] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveSpirit, IsWeapon = false,
                Name = "闘気の器", ShortTag = "闘気",
                Description = "闘気獲得 +25% ＆ 覚醒時間 +2秒",
                Accent = Palette.AccentXP,
                SynergyPartner = UpgradeKind.WeaponKiWave
            },
            [UpgradeKind.PassiveHaste] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveHaste, IsWeapon = false,
                Name = "連撃の心得", ShortTag = "連撃",
                Description = "武器クールタイム -10%",
                Accent = Palette.RedHoodPrimary,
                SynergyPartner = UpgradeKind.WeaponPunch
            },
            [UpgradeKind.PassiveArea] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveArea, IsWeapon = false,
                Name = "お見舞いの心", ShortTag = "範囲",
                Description = "攻撃範囲・エリアサイズ +16%",
                Accent = Palette.AccentHellfire,
                SynergyPartner = UpgradeKind.WeaponWine
            },
            [UpgradeKind.PassiveArmor] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveArmor, IsWeapon = false,
                Name = "頑丈な頭巾", ShortTag = "頑丈",
                Description = "最大HP +20、回復 +20、被ダメ -8%",
                Accent = Palette.BossBonnet,
                SynergyPartner = UpgradeKind.WeaponAura
            },
            [UpgradeKind.PassiveMagnet] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveMagnet, IsWeapon = false,
                Name = "強欲なバスケット", ShortTag = "磁石",
                Description = "経験値ジェム回収範囲 +28%",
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
