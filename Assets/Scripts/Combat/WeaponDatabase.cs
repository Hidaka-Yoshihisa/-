using System.Collections.Generic;
using UnityEngine;

namespace RedHoodSurvivor
{
    public enum UpgradeKind
    {
        // 11 Weapons
        WeaponPunch,
        WeaponSpinKick,
        WeaponKiWave,
        WeaponAura,
        WeaponBaguette,
        WeaponWine,
        WeaponBasket,
        WeaponHoodSweep,
        WeaponSilverDagger,
        WeaponAppleBomb,
        WeaponRoseThorns,

        // 11 Passives
        PassiveMight,
        PassiveAgility,
        PassiveMikiri,
        PassiveSpirit,
        PassiveHaste,
        PassiveArea,
        PassiveArmor,
        PassiveMagnet,
        PassiveCrit,
        PassiveBlast,
        PassiveThorns
    }

    /// <summary>
    /// Chest-exclusive relics: NEVER offered in normal Level-Up choices, ONLY dropped from Granny's Chests!
    /// </summary>
    public enum RelicKind
    {
        RelicTwinEcho = 0,
        RelicMikiriReset = 1,
        RelicExecutioner = 2,
        RelicCrimsonVamp = 3,
        RelicChainLightning = 4,
        RelicGiantSlayer = 5,
        RelicFateDice = 6,
        RelicMoonCloak = 7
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

    public sealed class RelicMeta
    {
        public RelicKind Kind;
        public string Name;
        public string ShortTag;
        public string SummaryLine;
        public string Description;
        public Color Accent;
    }

    /// <summary>
    /// Central catalog for all 11 weapons, 11 passives, 11 weapon evolutions, and 8 chest-exclusive relics.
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
            UpgradeKind.WeaponHoodSweep,
            UpgradeKind.WeaponSilverDagger,
            UpgradeKind.WeaponAppleBomb,
            UpgradeKind.WeaponRoseThorns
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
            UpgradeKind.PassiveMagnet,
            UpgradeKind.PassiveCrit,
            UpgradeKind.PassiveBlast,
            UpgradeKind.PassiveThorns
        };

        public static readonly RelicMeta[] AllRelics =
        {
            new RelicMeta
            {
                Kind = RelicKind.RelicTwinEcho,
                Name = "双狼のこだま鈴",
                ShortTag = "双狼鈴",
                SummaryLine = "【宝箱限定レリック】 全武器の発射数・連撃数 +1",
                Description = "すべての射撃・投擲・連打・周回武器の同時発射数が常時 +1 される！",
                Accent = Palette.AccentEvoGold
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicMikiriReset,
                Name = "見切りの緋色懐中時計",
                ShortTag = "緋時計",
                SummaryLine = "【宝箱限定レリック】 見切り時に全クールタイム即時解消 ＆ HP回復",
                Description = "「見切りカウンター」成功時、全武器が即座に再発動し HP が 10 回復する！",
                Accent = Palette.AccentMikiri
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicExecutioner,
                Name = "銀狼の処刑牙",
                ShortTag = "処刑牙",
                SummaryLine = "【宝箱限定レリック】 瀕死の敵を即処刑 ＆ 爆風発生",
                Description = "ボス以外の敵の残りHPが 20% 以下になった瞬間、即座に処刑して周囲に衝撃波を放つ！",
                Accent = Palette.AccentDanger
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicCrimsonVamp,
                Name = "赤ずきんの吸血ブローチ",
                ShortTag = "吸血飾",
                SummaryLine = "【宝箱限定レリック】 撃破吸収回復 ＆ 覚醒時間 +4秒",
                Description = "敵を 10 体撃破するたびに HP が 6 回復し、さらに覚醒持続時間が +4秒 伸びる！",
                Accent = Palette.RedHoodPrimary
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicChainLightning,
                Name = "紫電の狩人紋章",
                ShortTag = "紫電紋",
                SummaryLine = "【宝箱限定レリック】 攻撃ヒット時に連鎖雷撃が発生",
                Description = "攻撃ヒット時 28% の確率で周囲の敵 3 体に紫電が連鎖し追加ダメージを与える！",
                Accent = Palette.AccentHellfire
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicGiantSlayer,
                Name = "大狼狩りの銀弾",
                ShortTag = "銀弾",
                SummaryLine = "【宝箱限定レリック】 エリート・ボス特攻 +45% ＆ 被ダメ軽減",
                Description = "重装・呪術・黄金・中ボス・大ボスへのダメージ +45%、受けるダメージ -12%！",
                Accent = Palette.AccentAura
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicFateDice,
                Name = "運命の黄金ダイス",
                ShortTag = "金賽",
                SummaryLine = "【宝箱限定レリック】 リロール権 +3 ＆ XP +25% ＆ 会心 +15%",
                Description = "即座にリロール回数が +3 増え、獲得経験値 +25%・クリティカル率 +15%！",
                Accent = Palette.AccentXP
            },
            new RelicMeta
            {
                Kind = RelicKind.RelicMoonCloak,
                Name = "満月の疾風マント",
                ShortTag = "疾風衣",
                SummaryLine = "【宝箱限定レリック】 移動 +18%・攻撃速度 +16%・見切り拡大",
                Description = "移動速度 +18%、全武器クールタイム -16%、見切り判定範囲 +35%！",
                Accent = Palette.AccentWind
            }
        };

        private static readonly Dictionary<UpgradeKind, UpgradeMeta> _metas = new Dictionary<UpgradeKind, UpgradeMeta>
        {
            // Weapons (11)
            [UpgradeKind.WeaponPunch] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponPunch, IsWeapon = true,
                Name = "百裂パンチラッシュ", ShortTag = "百裂拳",
                Description = "前方へ高速パンチ衝撃波を連打",
                Accent = Palette.RedHoodPrimary,
                SynergyPartner = UpgradeKind.PassiveHaste,
                EvolvedName = "流星・千烈拳",
                EvolvedDesc = "多方向の流星連打が連鎖爆発を起こす！"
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
                EvolvedDesc = "複数の紫炎エリアが敵を焼き続ける！"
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
                EvolvedDesc = "深紅の多連刃が周囲の敵を切り刻む！"
            },
            [UpgradeKind.WeaponSilverDagger] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponSilverDagger, IsWeapon = true,
                Name = "銀の狩人ナイフ", ShortTag = "銀刃",
                Description = "強敵を狙い扇状に高速の銀ナイフを連射",
                Accent = Palette.WolfSecondary,
                SynergyPartner = UpgradeKind.PassiveCrit,
                EvolvedName = "月光の千本刃",
                EvolvedDesc = "全方位へ貫通する月光刃の嵐を絶え間なく放つ！"
            },
            [UpgradeKind.WeaponAppleBomb] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponAppleBomb, IsWeapon = true,
                Name = "紅林檎ボム", ShortTag = "林檎爆",
                Description = "敵の密集地へ爆発する赤い林檎爆弾を投擲",
                Accent = Palette.RedHoodPrimary,
                SynergyPartner = UpgradeKind.PassiveBlast,
                EvolvedName = "禁断の黄金林檎ノヴァ",
                EvolvedDesc = "大爆発と連鎖衝撃波で群れごと吹き飛ばす！"
            },
            [UpgradeKind.WeaponRoseThorns] = new UpgradeMeta
            {
                Kind = UpgradeKind.WeaponRoseThorns, IsWeapon = true,
                Name = "茨の紅薔薇リング", ShortTag = "薔薇輪",
                Description = "赤ずきんの周囲を回転し続ける紅薔薇の刃",
                Accent = Palette.AccentHellfire,
                SynergyPartner = UpgradeKind.PassiveThorns,
                EvolvedName = "深紅の薔薇嵐・ロンド",
                EvolvedDesc = "二重反転する8枚の紅薔薇刃が近づく敵を粉砕！"
            },

            // Passives (11)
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
                Description = "移動速度 +11%",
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
                Description = "最大HP +22、即時回復 +22、被ダメ -8%",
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
            },
            [UpgradeKind.PassiveCrit] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveCrit, IsWeapon = false,
                Name = "狩人の急所突き", ShortTag = "会心",
                Description = "クリティカル率 +12%（会心時ダメージ 2.0倍）",
                Accent = Palette.WolfSecondary,
                SynergyPartner = UpgradeKind.WeaponSilverDagger
            },
            [UpgradeKind.PassiveBlast] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveBlast, IsWeapon = false,
                Name = "紅の爆裂弾帯", ShortTag = "弾帯",
                Description = "ノックバック +16% ＆ Lv3/Lv5で発射数 +1",
                Accent = Palette.AccentDanger,
                SynergyPartner = UpgradeKind.WeaponAppleBomb
            },
            [UpgradeKind.PassiveThorns] = new UpgradeMeta
            {
                Kind = UpgradeKind.PassiveThorns, IsWeapon = false,
                Name = "薔薇の再生衣", ShortTag = "再生棘",
                Description = "毎秒HP回復 +1.6 ＆ 接触した敵へ棘反撃",
                Accent = Palette.AccentHeal,
                SynergyPartner = UpgradeKind.WeaponRoseThorns
            }
        };

        public static UpgradeMeta Get(UpgradeKind kind)
        {
            return _metas[kind];
        }

        public static RelicMeta GetRelic(RelicKind kind)
        {
            for (int i = 0; i < AllRelics.Length; i++)
            {
                if (AllRelics[i].Kind == kind) return AllRelics[i];
            }
            return AllRelics[0];
        }

        public static IEnumerable<UpgradeMeta> AllMetas()
        {
            return _metas.Values;
        }
    }
}
