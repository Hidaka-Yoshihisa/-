using UnityEngine;

namespace RedHoodSurvivor
{
    public enum DifficultyMode
    {
        Normal = 0,
        CrimsonMoonHard = 1
    }

    public sealed class DifficultyMeta
    {
        public DifficultyMode Mode;
        public string Name;
        public string Subtitle;
        public string RuleSummary;
        public float SpawnRateMult;
        public float MaxCrowdMult;
        public float EnemyHpMult;
        public float EnemySpeedMult;
        public float EnemyDamageMult;
        public float ScoreMult;
        public Color Accent;
    }

    /// <summary>
    /// Pure arcade-roguelite difficulty definitions and high-score calculation.
    /// All permanent stat upgrades, combat styles, and dress-up shops are abolished:
    /// every run starts on a responsive, comfortable baseline and scales purely via
    /// in-run Level-Ups and Chest-Exclusive Relics.
    /// </summary>
    public static class MetaProgressionDatabase
    {
        public const int BaseStartingRerolls = 3;

        public static readonly DifficultyMeta[] AllDifficulties =
        {
            new DifficultyMeta
            {
                Mode = DifficultyMode.Normal,
                Name = "通常モード：満月の森",
                Subtitle = "標準の3分間サバイバル ＆ 満月大ボス討伐",
                RuleSummary = "敵出現数：標準（最大230体） ｜ 敵HP・速度：×1.00 ｜ スコア倍率：×1.0",
                SpawnRateMult = 1.0f,
                MaxCrowdMult = 1.0f,
                EnemyHpMult = 1.0f,
                EnemySpeedMult = 1.0f,
                EnemyDamageMult = 1.0f,
                ScoreMult = 1.0f,
                Accent = Palette.RedHoodPrimary
            },
            new DifficultyMeta
            {
                Mode = DifficultyMode.CrimsonMoonHard,
                Name = "高難度：紅月ハード",
                Subtitle = "通常クリアで解放！押し寄せる大群と強化エリートに挑む極限サバイバル",
                RuleSummary = "敵出現数：×1.45（最大310体） ｜ 敵HP：×1.45 ｜ 敵速度：×1.12 ｜ スコア倍率：×1.5",
                SpawnRateMult = 1.45f,
                MaxCrowdMult = 1.35f,
                EnemyHpMult = 1.45f,
                EnemySpeedMult = 1.12f,
                EnemyDamageMult = 1.20f,
                ScoreMult = 1.5f,
                Accent = Palette.AccentAura
            }
        };

        public static DifficultyMeta GetDifficulty(DifficultyMode mode)
        {
            for (int i = 0; i < AllDifficulties.Length; i++)
            {
                if (AllDifficulties[i].Mode == mode) return AllDifficulties[i];
            }
            return AllDifficulties[0];
        }

        public static int CalculateRunScore(int kills, int mikiri, int level, int relics, bool won, DifficultyMode mode)
        {
            var diff = GetDifficulty(mode);
            int raw = kills * 12 + mikiri * 150 + level * 90 + relics * 250 + (won ? 2500 : 0);
            return Mathf.RoundToInt(raw * diff.ScoreMult);
        }
    }
}
