using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RedHoodSurvivor
{
    /// <summary>
    /// ScreenSpace-Camera uGUI shell + HUD built strictly from Palette tokens and styled TMP text.
    /// Visual direction: Storybook Battle-Tribe Arcade UI — deep plum-charcoal panels, warm parchment type,
    /// crimson action CTAs, and golden trophy/relic highlights framing the live 3D forest showcase.
    /// </summary>
    public class GameShellUI : MonoBehaviour
    {
        public static GameShellUI Instance { get; private set; }

        private Canvas _canvas;
        private GameObject _titlePanel;
        private GameObject _hubPanel;
        private GameObject _hudPanel;
        private GameObject _levelUpPanel;
        private GameObject _chestPanel;
        private GameObject _pausePanel;
        private GameObject _endPanel;
        private UnityEngine.UI.Image _fadeOverlay;
        private UnityEngine.UI.Image _flashOverlay;

        private TextMeshProUGUI _titlePrompt;
        private TextMeshProUGUI _goalTimerText;
        private TextMeshProUGUI _levelText;
        private TextMeshProUGUI _hudRerollText;
        private TextMeshProUGUI _statsText;
        private TextMeshProUGUI _buildSummaryText;
        private TextMeshProUGUI _bossNameText;
        private GameObject _bossBarGroup;
        private UnityEngine.UI.Image _bossBarFill;

        private UnityEngine.UI.Image _hpFill;
        private UnityEngine.UI.Image _xpFill;
        private UnityEngine.UI.Image _spiritFill;
        private TextMeshProUGUI _bannerText;

        // Expedition Prep & High-Score Hub UI
        private TextMeshProUGUI _hubHeaderStatsText;
        private readonly UnityEngine.UI.Image[] _diffCardBgs = new UnityEngine.UI.Image[2];
        private readonly UnityEngine.UI.Image[] _diffCardAccents = new UnityEngine.UI.Image[2];
        private readonly TextMeshProUGUI[] _diffCardTitles = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] _diffCardBadges = new TextMeshProUGUI[2];
        private TextMeshProUGUI _hubDiffDetailText;
        private readonly TextMeshProUGUI[] _recordValueTexts = new TextMeshProUGUI[6];
        private UnityEngine.UI.Image _departBtnBg;
        private TextMeshProUGUI _departBtnLabel;

        // Level-Up & Opening Weapon Choice
        private TextMeshProUGUI _luHeaderText;
        private TextMeshProUGUI _luSubHeaderText;
        private readonly UnityEngine.UI.Button[] _choiceButtons = new UnityEngine.UI.Button[3];
        private readonly TextMeshProUGUI[] _choiceCategories = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _choiceTitles = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _choiceDescs = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _choiceSynergies = new TextMeshProUGUI[3];
        private readonly UnityEngine.UI.Image[] _choiceAccents = new UnityEngine.UI.Image[3];
        private UnityEngine.UI.Button _rerollButton;
        private UnityEngine.UI.Image _rerollBtnBg;
        private UnityEngine.UI.Image _rerollBtnAccent;
        private TextMeshProUGUI _rerollBtnLabel;

        // Chest / Evolution / Relic Modal
        private UnityEngine.UI.Image _chestTrimImage;
        private TextMeshProUGUI _chestHeadingText;
        private TextMeshProUGUI _chestTitleText;
        private TextMeshProUGUI _chestRecipeText;
        private TextMeshProUGUI _chestDescText;

        // End Screen
        private TextMeshProUGUI _endHeadingText;
        private TextMeshProUGUI _endScoreText;
        private TextMeshProUGUI _endStatsText;
        private TextMeshProUGUI _endRankText;

        private float _targetHpFill = 1f;
        private float _targetXpFill;
        private float _targetSpiritFill;
        private Coroutine _xpTweenRoutine;
        private Coroutine _hpTweenRoutine;
        private Coroutine _bannerRoutine;
        private bool _isTransitioning;

        public float CurrentXpFillAmount => _xpFill != null ? _xpFill.fillAmount : 0f;
        public string ActiveBannerMessage => _bannerText != null && _bannerText.gameObject.activeSelf ? _bannerText.text : "";

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildUiHierarchy();
        }

        void Start()
        {
            var loop = GameLoop.Instance;
            if (loop != null)
            {
                loop.StateChanged += OnStateChanged;
                loop.XpChanged += OnXpChanged;
                loop.StatsChanged += OnStatsChanged;
                loop.SpiritChanged += OnSpiritChanged;
                loop.LevelUpTriggered += OnLevelUpTriggered;
                loop.ChoicesChanged += OnChoicesChanged;
                loop.ChestOpened += OnChestOpened;
                loop.AwakeningChanged += OnAwakeningChanged;
            }

            if (LiveServicesBootstrap.Instance != null)
            {
                LiveServicesBootstrap.Instance.ProgressChanged += RefreshHubUI;
            }

            var player = FindAnyObjectByType<RedHoodController>();
            if (player != null)
            {
                player.HpChanged += OnHpChanged;
            }

            RefreshVisibility(loop != null ? loop.State : RunState.Title);
            RefreshHubUI();
            RefreshHudRerollBadge();
            Canvas.ForceUpdateCanvases();
        }

        void OnDestroy()
        {
            var loop = GameLoop.Instance;
            if (loop != null)
            {
                loop.StateChanged -= OnStateChanged;
                loop.XpChanged -= OnXpChanged;
                loop.StatsChanged -= OnStatsChanged;
                loop.SpiritChanged -= OnSpiritChanged;
                loop.LevelUpTriggered -= OnLevelUpTriggered;
                loop.ChoicesChanged -= OnChoicesChanged;
                loop.ChestOpened -= OnChestOpened;
                loop.AwakeningChanged -= OnAwakeningChanged;
            }

            if (LiveServicesBootstrap.Instance != null)
            {
                LiveServicesBootstrap.Instance.ProgressChanged -= RefreshHubUI;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        void Update()
        {
            var loop = GameLoop.Instance;
            if (loop == null) return;

            if (loop.State == RunState.Title)
            {
                if (_titlePrompt != null)
                {
                    float a = 0.5f + 0.5f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 1.25f));
                    Color c = Palette.UiText;
                    c.a = a;
                    _titlePrompt.color = c;
                }

                bool anyPress = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                             || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                             || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
                if (anyPress && !_isTransitioning)
                {
                    if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
                    StartCoroutine(TransitionToHub());
                }
            }
            else if (loop.State == RunState.Hub)
            {
                if (Keyboard.current != null)
                {
                    if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectDifficultyMode(DifficultyMode.Normal);
                    else if (Keyboard.current.digit2Key.wasPressedThisFrame) SelectDifficultyMode(DifficultyMode.CrimsonMoonHard);
                    else if ((Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame) && !_isTransitioning)
                    {
                        if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
                        StartCoroutine(TransitionAndStartRun());
                    }
                }
            }
            else if (loop.State == RunState.Playing)
            {
                UpdateHudTimer(loop);
                UpdateBuildSummary();
            }
            else if (loop.State == RunState.LevelUp && Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame) SelectUpgrade(0);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) SelectUpgrade(1);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame) SelectUpgrade(2);
                else if (Keyboard.current.rKey.wasPressedThisFrame) TryReroll();
            }
            else if (loop.State == RunState.ChestReward && Keyboard.current != null)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
                {
                    CloseChestModal();
                }
            }
        }

        IEnumerator TransitionToHub()
        {
            _isTransitioning = true;
            yield return Ease.Tween(0.16f, a => SetFadeAlpha(a), Ease.OutCubic, true);
            GameLoop.Instance?.OpenHub();
            yield return Ease.Tween(0.20f, a => SetFadeAlpha(1f - a), Ease.OutCubic, true);
            _isTransitioning = false;
        }

        IEnumerator TransitionAndStartRun()
        {
            _isTransitioning = true;
            yield return Ease.Tween(0.18f, a => SetFadeAlpha(a), Ease.OutCubic, true);
            GameLoop.Instance?.StartRun();
            yield return Ease.Tween(0.22f, a => SetFadeAlpha(1f - a), Ease.OutCubic, true);
            _isTransitioning = false;
        }

        void SetFadeAlpha(float a)
        {
            if (_fadeOverlay == null) return;
            Color c = Palette.Shadow;
            c.a = Mathf.Clamp01(a);
            _fadeOverlay.color = c;
        }

        public void SelectDifficultyMode(DifficultyMode mode)
        {
            var services = LiveServicesBootstrap.Instance;
            if (services == null) return;
            if (services.TrySelectDifficulty(mode))
            {
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
                RefreshHubUI();
            }
        }

        public void RefreshHubUI()
        {
            var services = LiveServicesBootstrap.Instance;
            if (services == null || services.Progress == null) return;

            var p = services.Progress;
            p.EnsureDefaults();
            DifficultyMode selected = p.GetSelectedDifficulty();
            var selectedMeta = MetaProgressionDatabase.GetDifficulty(selected);

            if (_hubHeaderStatsText != null)
            {
                _hubHeaderStatsText.text = $"ハイスコア: {p.bestScore:N0}   ｜   クリア回数: {p.totalClears}回";
            }

            for (int i = 0; i < MetaProgressionDatabase.AllDifficulties.Length && i < 2; i++)
            {
                var d = MetaProgressionDatabase.AllDifficulties[i];
                bool unlocked = p.IsDifficultyUnlocked(d.Mode);
                bool active = selected == d.Mode;

                if (_diffCardTitles[i] != null)
                {
                    _diffCardTitles[i].text = $"[{i + 1}]  {d.Name}";
                    _diffCardTitles[i].color = unlocked ? Palette.UiText : Palette.UiTextMuted;
                }
                if (_diffCardBadges[i] != null)
                {
                    _diffCardBadges[i].text = active
                        ? "★ 選択中 ★"
                        : (unlocked ? "クリックで選択" : "通常モード1回クリアで解放");
                    _diffCardBadges[i].color = active
                        ? Palette.AccentEvoGold
                        : (unlocked ? Palette.UiTextMuted : Palette.AccentDanger);
                }
                if (_diffCardAccents[i] != null)
                {
                    _diffCardAccents[i].color = unlocked ? d.Accent : Palette.UiBorder;
                }
                if (_diffCardBgs[i] != null)
                {
                    if (active)
                    {
                        Color activeCol = Color.Lerp(Palette.UiPanelLight, d.Accent, 0.36f);
                        activeCol.a = 0.98f;
                        _diffCardBgs[i].color = activeCol;
                    }
                    else
                    {
                        _diffCardBgs[i].color = unlocked ? Palette.UiPanelLight : Palette.Shadow;
                    }
                }
            }

            if (_hubDiffDetailText != null)
            {
                _hubDiffDetailText.text = $"{selectedMeta.Subtitle}\n{selectedMeta.RuleSummary}";
            }

            // 6 High-Score & Career Record Cards
            if (_recordValueTexts[0] != null) _recordValueTexts[0].text = $"{p.bestScore:N0}";
            if (_recordValueTexts[1] != null) _recordValueTexts[1].text = $"{p.bestKills:N0} 体";
            if (_recordValueTexts[2] != null) _recordValueTexts[2].text = $"{p.bestMikiri:N0} 回";
            if (_recordValueTexts[3] != null)
            {
                if (p.bestClearSeconds > 0.1f)
                {
                    int cm = Mathf.FloorToInt(p.bestClearSeconds / 60f);
                    int cs = Mathf.FloorToInt(p.bestClearSeconds % 60f);
                    _recordValueTexts[3].text = $"{cm:00}:{cs:00}";
                }
                else
                {
                    _recordValueTexts[3].text = "--:--";
                }
            }
            if (_recordValueTexts[4] != null) _recordValueTexts[4].text = $"LV {p.bestLevel}";
            if (_recordValueTexts[5] != null) _recordValueTexts[5].text = $"{p.hardClears} 回 / 全{p.totalClears}回";

            if (_departBtnBg != null)
            {
                _departBtnBg.color = selected == DifficultyMode.CrimsonMoonHard
                    ? Palette.AccentDanger
                    : Palette.RedHoodPrimary;
            }
            if (_departBtnLabel != null)
            {
                _departBtnLabel.text = selected == DifficultyMode.CrimsonMoonHard
                    ? "紅月ハードへ出撃！ (SPACE)"
                    : "満月の森へ出発！ (SPACE)";
            }
        }

        void UpdateHudTimer(GameLoop loop)
        {
            float rem = Mathf.Max(0f, loop.TargetRunSeconds - loop.ElapsedSeconds);
            int min = Mathf.FloorToInt(rem / 60f);
            int sec = Mathf.FloorToInt(rem % 60f);
            bool hard = loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard;
            string prefix = hard ? "【紅月】 " : "";

            if (_goalTimerText != null)
            {
                _goalTimerText.text = loop.BossSpawned
                    ? $"{prefix}目標：大ボスを撃破せよ！"
                    : $"{prefix}生存目標 {min:00}:{sec:00}  ｜  大ボスを倒せ";
                _goalTimerText.color = hard ? Palette.AccentEvoGold : Palette.UiText;
            }

            if (_bossBarGroup != null)
            {
                _bossBarGroup.SetActive(loop.BossSpawned);
                if (loop.BossSpawned)
                {
                    _bossNameText.text = loop.ActiveBossName;
                    _bossBarFill.fillAmount = loop.BossHpRatio;
                }
            }
        }

        void OnStateChanged(RunState state)
        {
            RefreshVisibility(state);

            if (state == RunState.Hub)
            {
                RefreshHubUI();
            }
            else if (state == RunState.LevelUp)
            {
                PopulateLevelUpCards();
            }
            else if (state == RunState.Playing)
            {
                UpdateBuildSummary();
                RefreshHudRerollBadge();
                if (GameLoop.Instance != null) UpdateHudTimer(GameLoop.Instance);
            }
            else if (state == RunState.Won || state == RunState.Lost)
            {
                ShowEndScreen(state == RunState.Won);
            }
        }

        void OnChoicesChanged()
        {
            RefreshHudRerollBadge();
            if (GameLoop.Instance != null && GameLoop.Instance.State == RunState.LevelUp)
            {
                PopulateLevelUpCards();
            }
        }

        void RefreshHudRerollBadge()
        {
            if (_hudRerollText == null || GameLoop.Instance == null) return;
            _hudRerollText.text = $"リロール残 {GameLoop.Instance.RerollsRemaining}";
            _hudRerollText.color = GameLoop.Instance.RerollsRemaining > 0 ? Palette.AccentMikiri : Palette.UiTextMuted;
        }

        void UpdateBuildSummary()
        {
            if (_buildSummaryText == null) return;
            var combat = FindAnyObjectByType<AutoAttackController>();
            if (combat != null)
            {
                _buildSummaryText.text = combat.GetBuildSummaryText();
            }
        }

        void RefreshVisibility(RunState state)
        {
            if (_titlePanel != null) _titlePanel.SetActive(state == RunState.Title);
            if (_hubPanel != null) _hubPanel.SetActive(state == RunState.Hub);
            if (_hudPanel != null) _hudPanel.SetActive(state == RunState.Playing || state == RunState.LevelUp || state == RunState.ChestReward || state == RunState.Paused);
            if (_levelUpPanel != null) _levelUpPanel.SetActive(state == RunState.LevelUp);
            if (_chestPanel != null) _chestPanel.SetActive(state == RunState.ChestReward);
            if (_pausePanel != null) _pausePanel.SetActive(state == RunState.Paused);
            if (_endPanel != null) _endPanel.SetActive(state == RunState.Won || state == RunState.Lost);
        }

        void OnHpChanged(float cur, float max)
        {
            _targetHpFill = max > 0f ? Mathf.Clamp01(cur / max) : 0f;
            if (_hpFill == null) return;
            if (_hpTweenRoutine != null) StopCoroutine(_hpTweenRoutine);
            float start = _hpFill.fillAmount;
            _hpTweenRoutine = StartCoroutine(Ease.Tween(0.25f, t =>
            {
                if (_hpFill != null) _hpFill.fillAmount = Mathf.Lerp(start, _targetHpFill, t);
            }, Ease.OutCubic, true));
        }

        void OnXpChanged(float cur, float next)
        {
            _targetXpFill = next > 0f ? Mathf.Clamp01(cur / next) : 0f;
            if (_xpFill == null) return;
            if (_xpTweenRoutine != null) StopCoroutine(_xpTweenRoutine);
            float start = _xpFill.fillAmount;
            _xpTweenRoutine = StartCoroutine(Ease.Tween(0.30f, t =>
            {
                if (_xpFill != null) _xpFill.fillAmount = Mathf.Lerp(start, _targetXpFill, t);
            }, Ease.OutCubic, true));

            if (_levelText != null && GameLoop.Instance != null)
            {
                _levelText.text = $"LV {GameLoop.Instance.Level}";
            }
        }

        void OnStatsChanged(int kills, int mikiri)
        {
            if (_statsText != null)
            {
                _statsText.text = $"撃破 {kills}   ｜   見切り {mikiri}";
            }
        }

        void OnSpiritChanged(float spirit, bool awakened)
        {
            _targetSpiritFill = Mathf.Clamp01(spirit / 100f);
            if (_spiritFill != null)
            {
                _spiritFill.fillAmount = _targetSpiritFill;
                _spiritFill.color = awakened ? Palette.AccentAura : Palette.AccentMikiri;
            }
        }

        void OnLevelUpTriggered(int newLevel)
        {
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayMilestone();
            if (FeelAndVfxManager.Instance != null)
            {
                var p = FindAnyObjectByType<RedHoodController>();
                FeelAndVfxManager.Instance.PlayLevelUpConfetti(p != null ? p.transform.position : Vector3.zero);
            }
            TriggerMilestoneBanner($"レベル {newLevel}！", Palette.AccentXP);
        }

        void OnAwakeningChanged(bool active)
        {
            if (active)
            {
                TriggerMilestoneBanner("戦闘民族覚醒！", Palette.AccentAura);
            }
        }

        public void TriggerMilestoneBanner(string text, Color accent)
        {
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(MilestoneSequence(text, accent));
        }

        IEnumerator MilestoneSequence(string text, Color accent)
        {
            if (_flashOverlay != null)
            {
                StartCoroutine(Ease.Tween(0.14f, t =>
                {
                    Color c = accent;
                    c.a = Mathf.Lerp(0.45f, 0f, t);
                    _flashOverlay.color = c;
                }, Ease.OutCubic, true));
            }

            yield return new WaitForSecondsRealtime(0.05f);
            if (_bannerText != null)
            {
                _bannerText.text = text;
                _bannerText.color = accent;
                _bannerText.gameObject.SetActive(true);
                yield return Ease.Tween(0.32f, t =>
                {
                    _bannerText.transform.localScale = Vector3.one * Mathf.Lerp(0.1f, 1f, t);
                }, Ease.OutBack, true);

                yield return new WaitForSecondsRealtime(0.95f);

                yield return Ease.Tween(0.20f, t =>
                {
                    _bannerText.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0f, t);
                }, Ease.OutCubic, true);
                _bannerText.gameObject.SetActive(false);
            }
        }

        void PopulateLevelUpCards()
        {
            var loop = GameLoop.Instance;
            var choices = loop?.CurrentChoices;
            if (choices == null) return;

            bool opening = loop.IsOpeningWeaponChoice;
            if (_luHeaderText != null)
            {
                _luHeaderText.text = opening
                    ? "最初の相棒を選べ！ 開幕武器選択 (1 / 2 / 3)"
                    : $"レベル {loop.Level}！ 強化を選択 (1 / 2 / 3)";
                _luHeaderText.color = opening ? Palette.AccentEvoGold : Palette.AccentXP;
            }
            if (_luSubHeaderText != null)
            {
                _luSubHeaderText.text = opening
                    ? "選んだ武器でサバイバル開始！ 気に入らなければ [R] キーまたは下のボタンで引き直し可能"
                    : "LV5武器 ＋ 対応パッシブを揃えて宝箱を開けると超強力な進化武器が覚醒！";
            }

            for (int i = 0; i < 3; i++)
            {
                if (i < choices.Count)
                {
                    var opt = choices[i];
                    _choiceButtons[i].gameObject.SetActive(true);
                    if (_choiceCategories[i] != null)
                    {
                        string kindTag = opt.IsWeapon ? "武器" : "パッシブ";
                        string stateTag = opening ? "初期相棒" : (opt.IsOwned ? $"LV {opt.NextLevel} 強化" : "新規習得！");
                        _choiceCategories[i].text = $"【{kindTag}  ｜  {stateTag}】";
                        _choiceCategories[i].color = opt.IsOwned ? Palette.AccentXP : (opt.IsWeapon ? Palette.AccentEvoGold : Palette.AccentMikiri);
                    }
                    _choiceTitles[i].text = opening
                        ? $"[{i + 1}]  {opt.Title}"
                        : $"[{i + 1}]  {opt.Title} (LV {opt.NextLevel})";
                    _choiceDescs[i].text = opt.Subtitle;
                    _choiceSynergies[i].text = opt.SynergyHint;
                    _choiceSynergies[i].color = opt.IsSynergyMatch ? Palette.AccentEvoGold : Palette.UiTextMuted;
                    _choiceAccents[i].color = opt.Accent;
                }
                else
                {
                    _choiceButtons[i].gameObject.SetActive(false);
                }
            }

            int rerolls = loop.RerollsRemaining;
            if (_rerollButton != null)
            {
                _rerollButton.interactable = rerolls > 0;
            }
            if (_rerollBtnBg != null)
            {
                Color activeBg = Color.Lerp(Palette.UiPanelLight, Palette.AccentMikiri, 0.22f);
                activeBg.a = 0.98f;
                _rerollBtnBg.color = rerolls > 0 ? activeBg : Palette.Shadow;
            }
            if (_rerollBtnAccent != null)
            {
                _rerollBtnAccent.color = rerolls > 0 ? Palette.AccentMikiri : Palette.UiBorder;
            }
            if (_rerollBtnLabel != null)
            {
                _rerollBtnLabel.text = rerolls > 0
                    ? $"[R] 報酬を引き直す  （残り {rerolls} 回）"
                    : "引き直し回数なし  （残り 0 回）";
                _rerollBtnLabel.color = rerolls > 0 ? Palette.UiText : Palette.UiTextMuted;
            }
        }

        public void TryReroll()
        {
            if (GameLoop.Instance != null && GameLoop.Instance.TryRerollChoices())
            {
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
            }
        }

        void OnChestOpened(ChestRewardResult reward)
        {
            if (reward == null) return;
            if (_chestTrimImage != null) _chestTrimImage.color = reward.Accent;
            if (_chestHeadingText != null)
            {
                _chestHeadingText.text = reward.Heading;
                _chestHeadingText.color = reward.Accent;
            }
            if (_chestTitleText != null)
            {
                _chestTitleText.text = reward.Title;
                _chestTitleText.color = (reward.IsEvolution || reward.IsRelic) ? reward.Accent : Palette.UiText;
            }
            if (_chestRecipeText != null) _chestRecipeText.text = reward.RecipeLine;
            if (_chestDescText != null) _chestDescText.text = reward.Description;

            if (reward.IsEvolution)
            {
                TriggerMilestoneBanner("武器進化！", Palette.AccentEvoGold);
            }
            else if (reward.IsRelic)
            {
                TriggerMilestoneBanner("宝箱秘宝を獲得！", reward.Accent);
            }
        }

        public void CloseChestModal()
        {
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
            UpdateBuildSummary();
            RefreshHudRerollBadge();
            GameLoop.Instance?.CloseChestReward();
        }

        public void SelectUpgrade(int index)
        {
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
            GameLoop.Instance?.ApplyUpgradeChoice(index);
        }

        async void ShowEndScreen(bool won)
        {
            var loop = GameLoop.Instance;
            bool hard = loop != null && loop.ActiveDifficulty == DifficultyMode.CrimsonMoonHard;
            int relics = AutoAttackController.ActiveInstance != null ? AutoAttackController.ActiveInstance.OwnedRelicCount : 0;

            if (_endHeadingText != null)
            {
                _endHeadingText.text = won
                    ? (hard ? "紅月ハード完全制覇！覇王討伐！" : "満月の森を制覇！大ボス撃破！")
                    : "森で力尽きた…";
                _endHeadingText.color = won ? Palette.AccentEvoGold : Palette.AccentDanger;
            }
            if (_endScoreText != null && loop != null)
            {
                string badge = loop.LastRunWasNewBestScore ? "   ★ NEW RECORD! ★" : "";
                _endScoreText.text = $"SCORE  {loop.LastRunScore:N0}{badge}";
                _endScoreText.color = loop.LastRunWasNewBestScore ? Palette.AccentEvoGold : Palette.AccentXP;
            }
            if (_endStatsText != null && loop != null)
            {
                int m = Mathf.FloorToInt(loop.ElapsedSeconds / 60f);
                int s = Mathf.FloorToInt(loop.ElapsedSeconds % 60f);
                string modeName = hard ? "紅月ハード (×1.5)" : "通常モード";
                _endStatsText.text =
                    $"難易度: {modeName}   ｜   時間: {m:00}:{s:00}   ｜   到達 LV {loop.Level}\n" +
                    $"撃破数: {loop.KillCount} 体   ｜   見切り成功: {loop.MikiriCount} 回   ｜   獲得秘宝: {relics} 個";
            }
            if (_endRankText != null) _endRankText.text = "戦績をセーブ中...";

            TriggerMilestoneBanner(won ? "勝利！" : "敗北…", won ? Palette.AccentXP : Palette.AccentDanger);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayMilestone();

            if (LiveServicesBootstrap.Instance != null && loop != null)
            {
                await LiveServicesBootstrap.Instance.RecordRunEndAsync(
                    loop.LastRunScore,
                    loop.KillCount,
                    loop.Level,
                    loop.MikiriCount,
                    loop.ElapsedSeconds,
                    won,
                    loop.ActiveDifficulty);

                var prog = LiveServicesBootstrap.Instance.Progress;
                if (_endRankText != null && prog != null)
                {
                    string unlockNote = (won && !hard && prog.totalClears == 1)
                        ? "【新解放：紅月ハード！】  ｜  "
                        : "";
                    _endRankText.text = $"{unlockNote}歴代ベスト: {prog.bestScore:N0}   ｜   最多撃破: {prog.bestKills}   ｜   {LiveServicesBootstrap.Instance.LastRankText}";
                }
            }
        }

        void BuildUiHierarchy()
        {
            _canvas = gameObject.GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = Camera.main;
            _canvas.planeDistance = 0.6f;
            _canvas.sortingOrder = 50;

            var scaler = gameObject.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (gameObject.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            }

            // 1. Title screen (open 3D forest backdrop)
            _titlePanel = CreatePanel("TitlePanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.08f), false, false);
            var titleScrim = CreatePanel("TitleScrim", _titlePanel.transform, new Vector2(0.22f, 0.68f), new Vector2(0.78f, 0.94f), new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 0.84f), true, false);
            CreatePanel("TitleAccentTop", titleScrim.transform, new Vector2(0.08f, 0.90f), new Vector2(0.92f, 0.94f), Palette.RedHoodPrimary, false, false);
            var titleHeading = CreateStyledText("TitleText", titleScrim.transform, "修羅ずきん", 84f, Palette.RedHoodPrimary, TextAlignmentOptions.Center);
            titleHeading.characterSpacing = 6f;
            Stretch(titleHeading.rectTransform, new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.88f));
            var titleSub = CreateStyledText("TitleSub", titleScrim.transform, "LITTLE RED RAMPAGE", 30f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            titleSub.characterSpacing = 5f;
            Stretch(titleSub.rectTransform, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.36f));

            var promptScrim = CreatePanel("PromptScrim", _titlePanel.transform, new Vector2(0.22f, 0.14f), new Vector2(0.78f, 0.24f), new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 0.76f), true, false);
            _titlePrompt = CreateStyledText("PromptText", promptScrim.transform, "キー入力またはクリックで開始", 28f, Palette.UiText, TextAlignmentOptions.Center);
            _titlePrompt.characterSpacing = 2f;
            Stretch(_titlePrompt.rectTransform, Vector2.zero, Vector2.one);

            // 1b. Expedition Prep & High-Score Records Screen
            BuildHubPanel();

            // 2. Gameplay HUD
            _hudPanel = CreatePanel("HudPanel", transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f), false, false);

            var goalBox = CreatePanel("GoalBox", _hudPanel.transform, new Vector2(0.29f, 0.905f), new Vector2(0.67f, 0.97f), Palette.UiPanel, true, false);
            _goalTimerText = CreateStyledText("GoalText", goalBox.transform, "生存目標 03:00  ｜  大ボスを倒せ", 23f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_goalTimerText.rectTransform, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));

            _bossBarGroup = CreatePanel("BossBarGroup", _hudPanel.transform, new Vector2(0.29f, 0.835f), new Vector2(0.67f, 0.895f), Palette.UiPanel, true, false);
            _bossBarFill = CreateBar("BossBarFill", _bossBarGroup.transform, new Vector2(0.02f, 0.15f), new Vector2(0.98f, 0.48f), Palette.AccentDanger);
            _bossNameText = CreateStyledText("BossName", _bossBarGroup.transform, "ボス", 20f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(_bossNameText.rectTransform, new Vector2(0.02f, 0.50f), new Vector2(0.98f, 0.96f));
            _bossBarGroup.SetActive(false);

            var leftCard = CreatePanel("StatusCard", _hudPanel.transform, new Vector2(0.02f, 0.79f), new Vector2(0.27f, 0.97f), Palette.UiPanel, true, false);
            _levelText = CreateStyledText("LevelText", leftCard.transform, "LV 1", 28f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(_levelText.rectTransform, new Vector2(0.06f, 0.72f), new Vector2(0.50f, 0.96f));

            _hudRerollText = CreateStyledText("HudRerollText", leftCard.transform, "リロール残 3", 16f, Palette.AccentMikiri, TextAlignmentOptions.Right);
            Stretch(_hudRerollText.rectTransform, new Vector2(0.48f, 0.72f), new Vector2(0.94f, 0.96f));

            var hpLabel = CreateStyledText("HpLabel", leftCard.transform, "HP", 18f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            Stretch(hpLabel.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.20f, 0.70f));
            _hpFill = CreateBar("HpFill", leftCard.transform, new Vector2(0.20f, 0.52f), new Vector2(0.94f, 0.68f), Palette.AccentHeal);

            var xpLabel = CreateStyledText("XpLabel", leftCard.transform, "XP", 18f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            Stretch(xpLabel.rectTransform, new Vector2(0.06f, 0.29f), new Vector2(0.20f, 0.48f));
            _xpFill = CreateBar("XpFill", leftCard.transform, new Vector2(0.20f, 0.31f), new Vector2(0.94f, 0.46f), Palette.AccentXP);
            _xpFill.fillAmount = 0f;

            var spLabel = CreateStyledText("SpiritLabel", leftCard.transform, "闘気", 18f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            Stretch(spLabel.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.20f, 0.27f));
            _spiritFill = CreateBar("SpiritFill", leftCard.transform, new Vector2(0.20f, 0.10f), new Vector2(0.94f, 0.25f), Palette.AccentMikiri);
            _spiritFill.fillAmount = 0f;

            var rightCard = CreatePanel("StatsCard", _hudPanel.transform, new Vector2(0.69f, 0.79f), new Vector2(0.98f, 0.97f), Palette.UiPanel, true, false);
            _statsText = CreateStyledText("StatsText", rightCard.transform, "撃破 0   ｜   見切り 0", 22f, Palette.UiText, TextAlignmentOptions.Right);
            Stretch(_statsText.rectTransform, new Vector2(0.05f, 0.62f), new Vector2(0.95f, 0.94f));

            _buildSummaryText = CreateStyledText("BuildSummaryText", rightCard.transform, "武器: 選択中", 16f, Palette.AccentXP, TextAlignmentOptions.Left);
            _buildSummaryText.enableAutoSizing = true;
            _buildSummaryText.fontSizeMin = 14f;
            _buildSummaryText.fontSizeMax = 16f;
            Stretch(_buildSummaryText.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.60f));

            // Milestone Banner
            _bannerText = CreateStyledText("MilestoneBanner", transform, "レベル 2！", 56f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(_bannerText.rectTransform, new Vector2(0.15f, 0.78f), new Vector2(0.85f, 0.89f));
            _bannerText.gameObject.SetActive(false);

            // 3. Level-Up & Opening Weapon 3-Choice Modal + Reroll (positioned cleanly below HUD cards at y <= 0.77)
            _levelUpPanel = CreatePanel("LevelUpPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.76f), false, true);
            var luHeaderBox = CreatePanel("LuHeaderBox", _levelUpPanel.transform, new Vector2(0.14f, 0.65f), new Vector2(0.86f, 0.77f), Palette.UiPanel, true, false);
            _luHeaderText = CreateStyledText("LuHeader", luHeaderBox.transform, "レベルアップ！強化を選択 (1 / 2 / 3)", 31f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(_luHeaderText.rectTransform, new Vector2(0.04f, 0.44f), new Vector2(0.96f, 0.94f));
            _luSubHeaderText = CreateStyledText("LuSubHeader", luHeaderBox.transform, "LV5武器 ＋ 対応パッシブを揃えて宝箱を開けると超強力な進化武器が覚醒！", 16f, Palette.UiTextMuted, TextAlignmentOptions.Center);
            Stretch(_luSubHeaderText.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.43f));

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float xMin = 0.13f + i * 0.255f;
                var card = CreatePanel($"ChoiceCard_{i}", _levelUpPanel.transform, new Vector2(xMin, 0.185f), new Vector2(xMin + 0.23f, 0.625f), Palette.UiPanelLight, true, true);
                var btn = card.AddComponent<UnityEngine.UI.Button>();
                btn.onClick.AddListener(() => SelectUpgrade(idx));
                _choiceButtons[i] = btn;

                var accentBar = CreatePanel($"Accent_{i}", card.transform, new Vector2(0.06f, 0.90f), new Vector2(0.94f, 0.955f), Palette.RedHoodPrimary, false, false).GetComponent<UnityEngine.UI.Image>();
                _choiceAccents[i] = accentBar;

                var cCat = CreateStyledText($"ChoiceCategory_{i}", card.transform, "【武器】", 15f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                Stretch(cCat.rectTransform, new Vector2(0.06f, 0.77f), new Vector2(0.94f, 0.87f));
                _choiceCategories[i] = cCat;

                var cTitle = CreateStyledText($"ChoiceTitle_{i}", card.transform, "強化", 22f, Palette.UiText, TextAlignmentOptions.Center);
                cTitle.enableAutoSizing = true;
                cTitle.fontSizeMin = 15f;
                cTitle.fontSizeMax = 22f;
                Stretch(cTitle.rectTransform, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.76f));
                _choiceTitles[i] = cTitle;

                var descBox = CreatePanel($"ChoiceDescBox_{i}", card.transform, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.53f), Palette.UiPanel, true, false);
                var cDesc = CreateStyledText($"ChoiceDesc_{i}", descBox.transform, "説明", 18f, Palette.UiText, TextAlignmentOptions.Center);
                cDesc.enableAutoSizing = true;
                cDesc.fontSizeMin = 14f;
                cDesc.fontSizeMax = 18f;
                Stretch(cDesc.rectTransform, new Vector2(0.06f, 0.10f), new Vector2(0.94f, 0.90f));
                _choiceDescs[i] = cDesc;

                var cSyn = CreateStyledText($"ChoiceSynergy_{i}", card.transform, "進化", 15.5f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                cSyn.enableAutoSizing = true;
                cSyn.fontSizeMin = 14f;
                cSyn.fontSizeMax = 15.5f;
                Stretch(cSyn.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.21f));
                _choiceSynergies[i] = cSyn;
            }

            var rerollGo = CreatePanel("RerollBtn", _levelUpPanel.transform, new Vector2(0.32f, 0.055f), new Vector2(0.68f, 0.155f), Palette.UiPanelLight, true, true);
            _rerollBtnBg = rerollGo.GetComponent<UnityEngine.UI.Image>();
            _rerollButton = rerollGo.AddComponent<UnityEngine.UI.Button>();
            _rerollButton.onClick.AddListener(TryReroll);
            _rerollBtnAccent = CreatePanel("RerollAccent", rerollGo.transform, new Vector2(0.05f, 0.85f), new Vector2(0.95f, 0.94f), Palette.AccentMikiri, false, false).GetComponent<UnityEngine.UI.Image>();
            _rerollBtnLabel = CreateStyledText("RerollBtn_Label", rerollGo.transform, "[R] 報酬を引き直す  （残り 3 回）", 21f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_rerollBtnLabel.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.82f));

            // 3b. Granny's Chest / Evolution / Exclusive Relic Modal
            _chestPanel = CreatePanel("ChestPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.80f), false, true);
            var chestTrim = CreatePanel("ChestTrim", _chestPanel.transform, new Vector2(0.22f, 0.17f), new Vector2(0.78f, 0.76f), Palette.AccentEvoGold, true, false);
            _chestTrimImage = chestTrim.GetComponent<UnityEngine.UI.Image>();
            var chestBgCol = new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 1f);
            var chestBox = CreatePanel("ChestBox", chestTrim.transform, new Vector2(0.014f, 0.020f), new Vector2(0.986f, 0.980f), chestBgCol, true, false);

            _chestHeadingText = CreateStyledText("ChestHeading", chestBox.transform, "武器進化！", 36f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_chestHeadingText.rectTransform, new Vector2(0.06f, 0.76f), new Vector2(0.94f, 0.94f));

            _chestRecipeText = CreateStyledText("ChestRecipe", chestBox.transform, "百裂パンチラッシュ ＋ 連撃の心得", 21f, Palette.UiTextMuted, TextAlignmentOptions.Center);
            Stretch(_chestRecipeText.rectTransform, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.75f));

            _chestTitleText = CreateStyledText("ChestTitle", chestBox.transform, "流星・千烈拳", 42f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_chestTitleText.rectTransform, new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.61f));

            _chestDescText = CreateStyledText("ChestDesc", chestBox.transform, "進化効果の説明", 22f, Palette.UiText, TextAlignmentOptions.Center);
            _chestDescText.enableAutoSizing = true;
            _chestDescText.fontSizeMin = 16f;
            _chestDescText.fontSizeMax = 22f;
            Stretch(_chestDescText.rectTransform, new Vector2(0.07f, 0.23f), new Vector2(0.93f, 0.41f));

            CreateUiButton("ChestContinueBtn", chestBox.transform, "続ける (SPACE / クリック)", new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.20f), Palette.RedHoodPrimary, CloseChestModal);

            // 4. Pause Panel (with Music & SFX sliders)
            _pausePanel = CreatePanel("PausePanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.74f), false, true);
            var pauseBox = CreatePanel("PauseBox", _pausePanel.transform, new Vector2(0.31f, 0.16f), new Vector2(0.69f, 0.84f), Palette.UiPanel, true, false);
            var pauseTitle = CreateStyledText("PauseTitle", pauseBox.transform, "一時停止", 42f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(pauseTitle.rectTransform, new Vector2(0.1f, 0.80f), new Vector2(0.9f, 0.95f));

            CreateVolumeSlider(pauseBox.transform, "BGM", new Vector2(0.10f, 0.66f), new Vector2(0.90f, 0.75f), 0.65f, v => SynthAudioManager.Instance?.SetMusicVolume(v));
            CreateVolumeSlider(pauseBox.transform, "SE", new Vector2(0.10f, 0.54f), new Vector2(0.90f, 0.63f), 0.80f, v => SynthAudioManager.Instance?.SetSfxVolume(v));

            CreateUiButton("ResumeBtn", pauseBox.transform, "ゲーム再開", new Vector2(0.18f, 0.37f), new Vector2(0.82f, 0.48f), Palette.AccentHeal, () => GameLoop.Instance?.TogglePause());
            CreateUiButton("PauseHubBtn", pauseBox.transform, "出撃準備・戦績へ", new Vector2(0.18f, 0.22f), new Vector2(0.82f, 0.33f), Palette.AccentChest, () => GameLoop.Instance?.ReturnToHub());
            CreateUiButton("RestartBtn", pauseBox.transform, "最初からやり直す", new Vector2(0.18f, 0.07f), new Vector2(0.82f, 0.18f), Palette.RedHoodPrimary, () => GameLoop.Instance?.PlayAgainImmediate());

            // 5. End Screen (Won / Lost + Score Trophy)
            _endPanel = CreatePanel("EndPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.80f), false, true);
            var endBox = CreatePanel("EndBox", _endPanel.transform, new Vector2(0.20f, 0.15f), new Vector2(0.80f, 0.85f), Palette.UiPanel, true, false);
            _endHeadingText = CreateStyledText("EndHeading", endBox.transform, "勝利！", 42f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_endHeadingText.rectTransform, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.94f));

            var scoreStrip = CreatePanel("EndScoreStrip", endBox.transform, new Vector2(0.08f, 0.61f), new Vector2(0.92f, 0.76f), Palette.UiPanelLight, true, false);
            _endScoreText = CreateStyledText("EndScore", scoreStrip.transform, "SCORE  0", 36f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_endScoreText.rectTransform, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f));

            _endStatsText = CreateStyledText("EndStats", endBox.transform, "リザルト", 23f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_endStatsText.rectTransform, new Vector2(0.06f, 0.39f), new Vector2(0.94f, 0.59f));

            _endRankText = CreateStyledText("EndRank", endBox.transform, "セーブ中...", 19f, Palette.AccentMikiri, TextAlignmentOptions.Center);
            Stretch(_endRankText.rectTransform, new Vector2(0.06f, 0.25f), new Vector2(0.94f, 0.37f));

            CreateUiButton("EndHubBtn", endBox.transform, "出撃準備・戦績へ", new Vector2(0.08f, 0.07f), new Vector2(0.48f, 0.21f), Palette.AccentChest, () => GameLoop.Instance?.ReturnToHub());
            CreateUiButton("EndRestartBtn", endBox.transform, "もう一度遊ぶ", new Vector2(0.52f, 0.07f), new Vector2(0.92f, 0.21f), Palette.RedHoodPrimary, () => GameLoop.Instance?.PlayAgainImmediate());

            // Flash & Fade overlays
            _flashOverlay = CreatePanel("FlashOverlay", transform, Vector2.zero, Vector2.one, new Color(Palette.AccentXP.r, Palette.AccentXP.g, Palette.AccentXP.b, 0f), false, false).GetComponent<UnityEngine.UI.Image>();
            _fadeOverlay = CreatePanel("FadeOverlay", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0f), false, false).GetComponent<UnityEngine.UI.Image>();
        }

        void BuildHubPanel()
        {
            _hubPanel = CreatePanel("HubPanel", transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f), false, false);

            // Top-left header framing the 3D RedHood_Rossi showcase
            var leftTop = CreatePanel("HubLeftTop", _hubPanel.transform, new Vector2(0.02f, 0.84f), new Vector2(0.38f, 0.96f), Palette.UiPanel, true, false);
            var hubTitle = CreateStyledText("HubTitle", leftTop.transform, "森の入り口  —  出撃準備", 28f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(hubTitle.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.94f, 0.94f));
            _hubHeaderStatsText = CreateStyledText("HubHeaderStats", leftTop.transform, "ハイスコア: 0   ｜   クリア回数: 0回", 19f, Palette.UiText, TextAlignmentOptions.Left);
            Stretch(_hubHeaderStatsText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.48f));

            // Bottom-left 3D model rotation controls
            var leftBot = CreatePanel("HubLeftBot", _hubPanel.transform, new Vector2(0.02f, 0.04f), new Vector2(0.38f, 0.17f), Palette.UiPanel, true, false);
            var mottoTxt = CreateStyledText("HubMotto", leftBot.transform, "永続強化なし — レベルアップ＆宝箱秘宝で築く純粋サバイバル", 15f, Palette.UiTextMuted, TextAlignmentOptions.Center);
            mottoTxt.enableAutoSizing = true;
            mottoTxt.fontSizeMin = 14f;
            mottoTxt.fontSizeMax = 15f;
            Stretch(mottoTxt.rectTransform, new Vector2(0.04f, 0.54f), new Vector2(0.96f, 0.94f));
            CreateUiButton("TurnLeftBtn", leftBot.transform, "< 左回転", new Vector2(0.05f, 0.08f), new Vector2(0.48f, 0.48f), Palette.UiPanelLight, () => FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(-45f), 18f);
            CreateUiButton("TurnRightBtn", leftBot.transform, "右回転 >", new Vector2(0.52f, 0.08f), new Vector2(0.95f, 0.48f), Palette.UiPanelLight, () => FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(45f), 18f);

            // Right Expedition Prep & Trophy Panel
            var rightBox = CreatePanel("HubRightPanel", _hubPanel.transform, new Vector2(0.41f, 0.04f), new Vector2(0.98f, 0.96f), Palette.UiPanel, true, false);

            // Section 1: Difficulty Mode Selection
            var diffHdr = CreateStyledText("DiffHdr", rightBox.transform, "難易度モード選択  （1 / 2 キーで切替）", 22f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(diffHdr.rectTransform, new Vector2(0.03f, 0.90f), new Vector2(0.97f, 0.97f));

            for (int i = 0; i < 2; i++)
            {
                DifficultyMode modeCopy = (DifficultyMode)i;
                float xMin = i == 0 ? 0.03f : 0.51f;
                float xMax = i == 0 ? 0.49f : 0.97f;
                var cardGo = CreatePanel($"DiffCard_{i}", rightBox.transform, new Vector2(xMin, 0.74f), new Vector2(xMax, 0.89f), Palette.UiPanelLight, true, true);
                _diffCardBgs[i] = cardGo.GetComponent<UnityEngine.UI.Image>();
                var btn = cardGo.AddComponent<UnityEngine.UI.Button>();
                btn.onClick.AddListener(() => SelectDifficultyMode(modeCopy));

                _diffCardAccents[i] = CreatePanel($"DiffAccent_{i}", cardGo.transform, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.94f), Palette.RedHoodPrimary, false, false).GetComponent<UnityEngine.UI.Image>();

                var title = CreateStyledText($"DiffTitle_{i}", cardGo.transform, $"[{i + 1}] モード", 21f, Palette.UiText, TextAlignmentOptions.Center);
                title.enableAutoSizing = true;
                title.fontSizeMin = 15f;
                title.fontSizeMax = 21f;
                Stretch(title.rectTransform, new Vector2(0.05f, 0.44f), new Vector2(0.95f, 0.82f));
                _diffCardTitles[i] = title;

                var badge = CreateStyledText($"DiffBadge_{i}", cardGo.transform, "選択中", 16f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                Stretch(badge.rectTransform, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.42f));
                _diffCardBadges[i] = badge;
            }

            var diffDetailBox = CreatePanel("DiffDetailBox", rightBox.transform, new Vector2(0.03f, 0.62f), new Vector2(0.97f, 0.72f), Palette.UiPanelLight, true, false);
            _hubDiffDetailText = CreateStyledText("DiffDetailText", diffDetailBox.transform, "", 16f, Palette.UiText, TextAlignmentOptions.Center);
            _hubDiffDetailText.enableAutoSizing = true;
            _hubDiffDetailText.fontSizeMin = 14f;
            _hubDiffDetailText.fontSizeMax = 16f;
            Stretch(_hubDiffDetailText.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.92f));

            // Section 2: Career High-Score & Records (3x2 Grid)
            var recHdr = CreateStyledText("RecHdr", rightBox.transform, "歴代ハイスコア・討伐戦績", 22f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(recHdr.rectTransform, new Vector2(0.03f, 0.54f), new Vector2(0.97f, 0.60f));

            string[] recLabels =
            {
                "ベストスコア",
                "最多撃破数",
                "最多見切り成功",
                "最速クリアタイム",
                "最高到達レベル",
                "紅月ハード制覇"
            };
            Color[] recAccents =
            {
                Palette.AccentEvoGold,
                Palette.UiText,
                Palette.AccentMikiri,
                Palette.AccentHeal,
                Palette.AccentXP,
                Palette.AccentAura
            };

            for (int i = 0; i < 6; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float xMin = 0.03f + col * 0.32f;
                float xMax = xMin + 0.30f;
                float yMax = 0.53f - row * 0.125f;
                float yMin = yMax - 0.11f;

                var statCard = CreatePanel($"RecordCard_{i}", rightBox.transform, new Vector2(xMin, yMin), new Vector2(xMax, yMax), Palette.UiPanelLight, true, false);
                var cap = CreateStyledText($"RecordCap_{i}", statCard.transform, recLabels[i], 15f, Palette.UiTextMuted, TextAlignmentOptions.Center);
                cap.characterSpacing = 1.5f;
                Stretch(cap.rectTransform, new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.92f));

                var val = CreateStyledText($"RecordVal_{i}", statCard.transform, "0", 26f, recAccents[i], TextAlignmentOptions.Center);
                val.enableAutoSizing = true;
                val.fontSizeMin = 16f;
                val.fontSizeMax = 26f;
                Stretch(val.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.58f));
                _recordValueTexts[i] = val;
            }

            // Section 3: Run Arsenal & Rules Overview
            var rulesBox = CreatePanel("HubRulesBox", rightBox.transform, new Vector2(0.03f, 0.15f), new Vector2(0.97f, 0.28f), Palette.UiPanelLight, true, false);
            var rulesTitle = CreateStyledText("HubRulesTitle", rulesBox.transform, "ラン標準サポート ＆ 報酬システム", 17f, Palette.AccentMikiri, TextAlignmentOptions.Left);
            Stretch(rulesTitle.rectTransform, new Vector2(0.03f, 0.64f), new Vector2(0.97f, 0.94f));
            var rulesBody = CreateStyledText(
                "HubRulesBody",
                rulesBox.transform,
                "・開幕武器3択 ＆ 標準リロール権 3回（[R]キーで報酬引き直し）\n・レベルアップ報酬 22種（進化11種） ＋ 宝箱限定レリック 全8種！",
                16f,
                Palette.UiText,
                TextAlignmentOptions.Left);
            rulesBody.enableAutoSizing = true;
            rulesBody.fontSizeMin = 14f;
            rulesBody.fontSizeMax = 16f;
            Stretch(rulesBody.rectTransform, new Vector2(0.03f, 0.08f), new Vector2(0.97f, 0.64f));

            // Section 4: Primary Depart CTA
            _departBtnBg = CreateUiButtonWithLabel(
                "DepartBtn",
                rightBox.transform,
                "満月の森へ出発！ (SPACE)",
                new Vector2(0.03f, 0.03f),
                new Vector2(0.97f, 0.13f),
                Palette.RedHoodPrimary,
                Palette.UiText,
                28f,
                () =>
                {
                    if (!_isTransitioning) StartCoroutine(TransitionAndStartRun());
                },
                out _departBtnLabel);
        }

        GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color, bool rounded, bool interactive = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt, anchorMin, anchorMax);
            var img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = rounded ? UiSpriteFactory.RoundedPanel() : UiSpriteFactory.Solid();
            img.type = rounded ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = color;
            img.raycastTarget = interactive;
            return go;
        }

        UnityEngine.UI.Image CreateBar(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color fillColor)
        {
            var bg = CreatePanel(name + "_Bg", parent, anchorMin, anchorMax, Palette.Shadow, false, false);
            var fillGo = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            fillGo.transform.SetParent(bg.transform, false);
            Stretch(fillGo.GetComponent<RectTransform>(), new Vector2(0.02f, 0.10f), new Vector2(0.98f, 0.90f));
            var img = fillGo.GetComponent<UnityEngine.UI.Image>();
            img.sprite = UiSpriteFactory.Solid();
            img.type = UnityEngine.UI.Image.Type.Filled;
            img.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            img.fillAmount = 1f;
            img.color = fillColor;
            img.raycastTarget = false;
            return img;
        }

        TextMeshProUGUI CreateStyledText(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 0.5f;
            tmp.color = color;
            tmp.alignment = align;
            tmp.outlineWidth = 0.18f;
            tmp.outlineColor = Palette.Outline;
            tmp.raycastTarget = false;
            return tmp;
        }

        UnityEngine.UI.Image CreateUiButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color bgColor, System.Action onClick, float fontSize = 26f)
        {
            return CreateUiButtonWithLabel(name, parent, label, anchorMin, anchorMax, bgColor, Palette.UiText, fontSize, onClick, out _);
        }

        UnityEngine.UI.Image CreateUiButtonWithLabel(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color bgColor, Color textColor, float fontSize, System.Action onClick, out TextMeshProUGUI labelOut)
        {
            var panel = CreatePanel(name, parent, anchorMin, anchorMax, bgColor, true, true);
            var img = panel.GetComponent<UnityEngine.UI.Image>();
            var btn = panel.AddComponent<UnityEngine.UI.Button>();
            btn.onClick.AddListener(() =>
            {
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
                onClick?.Invoke();
            });
            labelOut = CreateStyledText(name + "_Label", panel.transform, label, fontSize, textColor, TextAlignmentOptions.Center);
            labelOut.enableAutoSizing = true;
            labelOut.fontSizeMin = 14f;
            labelOut.fontSizeMax = fontSize;
            Stretch(labelOut.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            return img;
        }

        void CreateVolumeSlider(Transform parent, string labelText, Vector2 anchorMin, Vector2 anchorMax, float initial, System.Action<float> onChanged)
        {
            var row = CreatePanel(labelText + "Row", parent, anchorMin, anchorMax, Palette.UiPanelLight, true, false);
            var lbl = CreateStyledText(labelText + "Lbl", row.transform, labelText, 22f, Palette.UiText, TextAlignmentOptions.Left);
            Stretch(lbl.rectTransform, new Vector2(0.05f, 0.1f), new Vector2(0.32f, 0.9f));

            var sliderGo = new GameObject(labelText + "Slider", typeof(RectTransform), typeof(UnityEngine.UI.Slider));
            sliderGo.transform.SetParent(row.transform, false);
            Stretch(sliderGo.GetComponent<RectTransform>(), new Vector2(0.35f, 0.25f), new Vector2(0.94f, 0.75f));

            CreatePanel("Bg", sliderGo.transform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Palette.Shadow, false, true);
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>(), new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));
            var fill = CreatePanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, Palette.AccentXP, false, false);

            var handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            Stretch(handleArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            var handle = CreatePanel("Handle", handleArea.transform, new Vector2(0f, 0f), new Vector2(0.06f, 1f), Palette.UiText, true, true);

            var slider = sliderGo.GetComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = initial;
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));
        }

        static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
