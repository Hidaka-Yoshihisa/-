using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RedHoodSurvivor
{
    /// <summary>
    /// ScreenSpace-Camera uGUI shell + HUD built strictly from Palette and styled TMP text.
    /// Includes Title, Granny's House Hub (Training + 3D Dress-up), HUD, Level-Up, Chest, Pause, and End screens.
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
        private Image _fadeOverlay;
        private Image _flashOverlay;

        private TextMeshProUGUI _titlePrompt;
        private TextMeshProUGUI _goalTimerText;
        private TextMeshProUGUI _levelText;
        private TextMeshProUGUI _statsText;
        private TextMeshProUGUI _buildSummaryText;
        private TextMeshProUGUI _bossNameText;
        private GameObject _bossBarGroup;
        private Image _bossBarFill;

        private Image _hpFill;
        private Image _xpFill;
        private Image _spiritFill;
        private TextMeshProUGUI _bannerText;

        // Hub UI
        private TextMeshProUGUI _hubPeltsText;
        private TextMeshProUGUI _hubPreviewSummary;
        private Image _tabTrainingBg;
        private Image _tabDressupBg;
        private GameObject _hubTrainingTab;
        private GameObject _hubDressupTab;
        private int _hubTabIndex;

        private readonly TextMeshProUGUI[] _trainTitleTexts = new TextMeshProUGUI[6];
        private readonly Image[] _trainBtnBgs = new Image[6];
        private readonly TextMeshProUGUI[] _trainBtnLabels = new TextMeshProUGUI[6];

        private readonly Image[] _styleBtnBgs = new Image[5];
        private readonly TextMeshProUGUI[] _styleBtnLabels = new TextMeshProUGUI[5];
        private TextMeshProUGUI _hubStyleInfoText;

        private readonly Image[] _outfitBtnBgs = new Image[5];
        private readonly TextMeshProUGUI[] _outfitBtnLabels = new TextMeshProUGUI[5];

        private readonly Image[] _hoodBtnBgs = new Image[5];
        private readonly TextMeshProUGUI[] _hoodBtnLabels = new TextMeshProUGUI[5];

        private readonly Image[] _accBtnBgs = new Image[4];
        private readonly TextMeshProUGUI[] _accBtnLabels = new TextMeshProUGUI[4];

        // Level-Up
        private readonly Button[] _choiceButtons = new Button[3];
        private readonly TextMeshProUGUI[] _choiceTitles = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _choiceDescs = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _choiceSynergies = new TextMeshProUGUI[3];
        private readonly Image[] _choiceAccents = new Image[3];

        // Chest
        private Image _chestTrimImage;
        private TextMeshProUGUI _chestHeadingText;
        private TextMeshProUGUI _chestTitleText;
        private TextMeshProUGUI _chestRecipeText;
        private TextMeshProUGUI _chestDescText;

        // End Screen
        private TextMeshProUGUI _endHeadingText;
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
        }

        void OnDestroy()
        {
            if (LiveServicesBootstrap.Instance != null)
            {
                LiveServicesBootstrap.Instance.ProgressChanged -= RefreshHubUI;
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
                    if (Keyboard.current.digit1Key.wasPressedThisFrame) SetHubTab(0);
                    else if (Keyboard.current.digit2Key.wasPressedThisFrame) SetHubTab(1);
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

        public void SetHubTab(int tabIndex)
        {
            _hubTabIndex = tabIndex == 1 ? 1 : 0;
            if (_hubTrainingTab != null) _hubTrainingTab.SetActive(_hubTabIndex == 0);
            if (_hubDressupTab != null) _hubDressupTab.SetActive(_hubTabIndex == 1);
            if (_tabTrainingBg != null) _tabTrainingBg.color = _hubTabIndex == 0 ? Palette.RedHoodPrimary : Palette.UiPanelLight;
            if (_tabDressupBg != null) _tabDressupBg.color = _hubTabIndex == 1 ? Palette.RedHoodPrimary : Palette.UiPanelLight;
            RefreshHubUI();
        }

        public void RefreshHubUI()
        {
            var services = LiveServicesBootstrap.Instance;
            if (services == null || services.Progress == null) return;

            var p = services.Progress;
            p.EnsureDefaults();

            if (_hubPeltsText != null)
            {
                _hubPeltsText.text = $"狼の毛皮: {p.wolfPelts}P   |   クリア: {p.totalClears}回";
            }

            StyleId activeStyle = (StyleId)p.selectedStyle;
            CosmeticLoadout loadout = p.GetLoadout();
            var styleMeta = MetaProgressionDatabase.GetStyle(activeStyle);
            var outfitMeta = MetaProgressionDatabase.GetOutfit(loadout.Outfit);
            var hoodMeta = MetaProgressionDatabase.GetHoodColor(loadout.HoodColor);
            var accMeta = MetaProgressionDatabase.GetAccessory(loadout.Accessory);

            if (_hubPreviewSummary != null)
            {
                _hubPreviewSummary.text = $"{styleMeta.Name}  |  {outfitMeta.Name}  |  {hoodMeta.Name}  |  {accMeta.Name}";
            }

            // Refresh 6 Training cards
            for (int i = 0; i < MetaProgressionDatabase.AllTrainings.Length && i < 6; i++)
            {
                var t = MetaProgressionDatabase.AllTrainings[i];
                int lv = p.GetTrainingLevel(t.Kind);
                bool maxed = lv >= MetaProgressionDatabase.MaxTrainingLevel;
                int cost = MetaProgressionDatabase.GetTrainingCost(lv);

                if (_trainTitleTexts[i] != null)
                {
                    _trainTitleTexts[i].text = $"{t.Name}  LV {lv}/{MetaProgressionDatabase.MaxTrainingLevel}";
                }
                if (_trainBtnLabels[i] != null)
                {
                    _trainBtnLabels[i].text = maxed ? "MAX" : $"特訓 ({cost}P)";
                }
                if (_trainBtnBgs[i] != null)
                {
                    _trainBtnBgs[i].color = maxed
                        ? Palette.AccentEvoGold
                        : (p.wolfPelts >= cost ? Palette.AccentHeal : Palette.UiBorder);
                }
            }

            // Refresh 5 Styles
            for (int i = 0; i < MetaProgressionDatabase.AllStyles.Length && i < 5; i++)
            {
                var s = MetaProgressionDatabase.AllStyles[i];
                bool unlocked = p.IsStyleUnlocked(s.Id);
                bool equipped = activeStyle == s.Id;
                if (_styleBtnLabels[i] != null)
                {
                    string status = equipped ? "[使用中]" : (unlocked ? "選択" : $"{s.UnlockCost}P");
                    _styleBtnLabels[i].text = $"{s.Name}\n{status}";
                }
                if (_styleBtnBgs[i] != null)
                {
                    _styleBtnBgs[i].color = equipped
                        ? s.Accent
                        : (unlocked ? Palette.UiPanel : Palette.Shadow);
                }
            }

            if (_hubStyleInfoText != null)
            {
                _hubStyleInfoText.text = $"選択中の流派: {styleMeta.Name}  —  {styleMeta.PerkLine}";
                _hubStyleInfoText.color = styleMeta.Accent;
            }

            // Refresh 5 Outfits
            for (int i = 0; i < MetaProgressionDatabase.AllOutfits.Length && i < 5; i++)
            {
                var o = MetaProgressionDatabase.AllOutfits[i];
                bool unlocked = p.IsOutfitUnlocked(o.Id);
                bool equipped = loadout.Outfit == o.Id;
                if (_outfitBtnLabels[i] != null)
                {
                    string status = equipped ? "[装備中]" : (unlocked ? "着る" : $"{o.UnlockCost}P");
                    _outfitBtnLabels[i].text = $"{o.Name}\n{status}";
                }
                if (_outfitBtnBgs[i] != null)
                {
                    _outfitBtnBgs[i].color = equipped
                        ? Palette.RedHoodPrimary
                        : (unlocked ? Palette.UiPanel : Palette.Shadow);
                }
            }

            // Refresh 5 Hood Colors
            for (int i = 0; i < MetaProgressionDatabase.AllHoodColors.Length && i < 5; i++)
            {
                var h = MetaProgressionDatabase.AllHoodColors[i];
                bool equipped = loadout.HoodColor == h.Id;
                if (_hoodBtnLabels[i] != null)
                {
                    _hoodBtnLabels[i].text = equipped ? $"{h.Name}\n[装備中]" : h.Name;
                    bool bright = h.Id == HoodColorId.Snow || h.Id == HoodColorId.Sakura || h.Id == HoodColorId.RoyalGold;
                    _hoodBtnLabels[i].color = bright ? Palette.Shadow : Palette.UiText;
                }
                if (_hoodBtnBgs[i] != null)
                {
                    _hoodBtnBgs[i].color = h.Color;
                }
            }

            // Refresh 4 Accessories
            for (int i = 0; i < MetaProgressionDatabase.AllAccessories.Length && i < 4; i++)
            {
                var a = MetaProgressionDatabase.AllAccessories[i];
                bool unlocked = p.IsAccessoryUnlocked(a.Id);
                bool equipped = loadout.Accessory == a.Id;
                if (_accBtnLabels[i] != null)
                {
                    string status = equipped ? "[装備中]" : (unlocked ? "着る" : $"{a.UnlockCost}P");
                    _accBtnLabels[i].text = $"{a.Name}\n{status}";
                }
                if (_accBtnBgs[i] != null)
                {
                    _accBtnBgs[i].color = equipped
                        ? Palette.RedHoodPrimary
                        : (unlocked ? Palette.UiPanel : Palette.Shadow);
                }
            }
        }

        void UpdateHudTimer(GameLoop loop)
        {
            float rem = Mathf.Max(0f, loop.TargetRunSeconds - loop.ElapsedSeconds);
            int min = Mathf.FloorToInt(rem / 60f);
            int sec = Mathf.FloorToInt(rem % 60f);
            if (_goalTimerText != null)
            {
                _goalTimerText.text = loop.BossSpawned
                    ? "目標：ボスを撃破せよ！"
                    : $"生存目標 {min:00}:{sec:00}  |  大ボスを倒せ";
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
            else if (state == RunState.Won || state == RunState.Lost)
            {
                ShowEndScreen(state == RunState.Won);
            }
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
                _statsText.text = $"撃破 {kills}   |   見切り {mikiri}";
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
            var choices = GameLoop.Instance?.CurrentChoices;
            if (choices == null) return;
            for (int i = 0; i < 3; i++)
            {
                if (i < choices.Count)
                {
                    var opt = choices[i];
                    _choiceButtons[i].gameObject.SetActive(true);
                    _choiceTitles[i].text = $"[{i + 1}] {opt.Title} (LV {opt.NextLevel})";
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
                _chestTitleText.color = reward.IsEvolution ? Palette.AccentEvoGold : Palette.UiText;
            }
            if (_chestRecipeText != null) _chestRecipeText.text = reward.RecipeLine;
            if (_chestDescText != null) _chestDescText.text = reward.Description;

            if (reward.IsEvolution)
            {
                TriggerMilestoneBanner("武器進化！", Palette.AccentEvoGold);
            }
        }

        public void CloseChestModal()
        {
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
            UpdateBuildSummary();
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
            int peltsEarned = loop != null ? loop.LastRunPeltsEarned : 0;

            if (_endHeadingText != null)
            {
                _endHeadingText.text = won ? "森を制覇！大ボス撃破！" : "森で力尽きた…";
                _endHeadingText.color = won ? Palette.AccentXP : Palette.AccentDanger;
            }
            if (_endStatsText != null && loop != null)
            {
                int m = Mathf.FloorToInt(loop.ElapsedSeconds / 60f);
                int s = Mathf.FloorToInt(loop.ElapsedSeconds % 60f);
                _endStatsText.text = $"時間: {m:00}:{s:00}   |   LV: {loop.Level}   |   +{peltsEarned} 毛皮\n撃破数: {loop.KillCount}   |   見切り回数: {loop.MikiriCount}";
            }
            if (_endRankText != null) _endRankText.text = "セーブ中...";

            TriggerMilestoneBanner(won ? "勝利！" : "敗北…", won ? Palette.AccentXP : Palette.AccentDanger);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayMilestone();

            if (LiveServicesBootstrap.Instance != null && loop != null)
            {
                await LiveServicesBootstrap.Instance.RecordRunEndAsync(loop.KillCount, loop.Level, loop.MikiriCount, won, peltsEarned);
                if (_endRankText != null)
                {
                    _endRankText.text = $"{LiveServicesBootstrap.Instance.LastRankText}   |   所持毛皮: {LiveServicesBootstrap.Instance.Progress.wolfPelts}P   |   最高撃破: {LiveServicesBootstrap.Instance.Progress.bestKills}";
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

            var scaler = gameObject.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (gameObject.GetComponent<GraphicRaycaster>() == null)
            {
                gameObject.AddComponent<GraphicRaycaster>();
            }

            // 1. Title screen (open 3D forest backdrop)
            _titlePanel = CreatePanel("TitlePanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.08f), false);
            var titleScrim = CreatePanel("TitleScrim", _titlePanel.transform, new Vector2(0.18f, 0.66f), new Vector2(0.82f, 0.90f), new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 0.78f), true);
            var titleHeading = CreateStyledText("TitleText", titleScrim.transform, "戦闘民族の赤ずきん", 72f, Palette.RedHoodPrimary, TextAlignmentOptions.Center);
            Stretch(titleHeading.rectTransform, new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.92f));
            var titleSub = CreateStyledText("TitleSub", titleScrim.transform, "LITTLE RED FIST  -  3Dサバイバーアクション", 26f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(titleSub.rectTransform, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.38f));

            var promptScrim = CreatePanel("PromptScrim", _titlePanel.transform, new Vector2(0.22f, 0.14f), new Vector2(0.78f, 0.24f), new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 0.72f), true);
            _titlePrompt = CreateStyledText("PromptText", promptScrim.transform, "キー入力またはクリックで開始", 28f, Palette.UiText, TextAlignmentOptions.Center);
            _titlePrompt.characterSpacing = 2f;
            Stretch(_titlePrompt.rectTransform, Vector2.zero, Vector2.one);

            // 1b. Granny's House Hub Screen
            BuildHubPanel();

            // 2. Gameplay HUD
            _hudPanel = CreatePanel("HudPanel", transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f), false);

            var goalBox = CreatePanel("GoalBox", _hudPanel.transform, new Vector2(0.30f, 0.91f), new Vector2(0.70f, 0.975f), Palette.UiPanel, true);
            _goalTimerText = CreateStyledText("GoalText", goalBox.transform, "生存目標 03:00  |  大ボスを倒せ", 24f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_goalTimerText.rectTransform, Vector2.zero, Vector2.one);

            _bossBarGroup = CreatePanel("BossBarGroup", _hudPanel.transform, new Vector2(0.28f, 0.84f), new Vector2(0.72f, 0.90f), Palette.UiPanel, true);
            _bossBarFill = CreateBar("BossBarFill", _bossBarGroup.transform, new Vector2(0.02f, 0.15f), new Vector2(0.98f, 0.48f), Palette.AccentDanger);
            _bossNameText = CreateStyledText("BossName", _bossBarGroup.transform, "ボス", 20f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(_bossNameText.rectTransform, new Vector2(0.02f, 0.50f), new Vector2(0.98f, 0.96f));
            _bossBarGroup.SetActive(false);

            var leftCard = CreatePanel("StatusCard", _hudPanel.transform, new Vector2(0.02f, 0.80f), new Vector2(0.26f, 0.97f), Palette.UiPanel, true);
            _levelText = CreateStyledText("LevelText", leftCard.transform, "LV 1", 28f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(_levelText.rectTransform, new Vector2(0.06f, 0.72f), new Vector2(0.45f, 0.96f));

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

            var rightCard = CreatePanel("StatsCard", _hudPanel.transform, new Vector2(0.71f, 0.80f), new Vector2(0.98f, 0.97f), Palette.UiPanel, true);
            _statsText = CreateStyledText("StatsText", rightCard.transform, "撃破 0   |   見切り 0", 22f, Palette.UiText, TextAlignmentOptions.Right);
            Stretch(_statsText.rectTransform, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.94f));
            _buildSummaryText = CreateStyledText("BuildSummaryText", rightCard.transform, "装備: 百裂拳 L1 | 赤頭巾 L1", 15f, Palette.AccentXP, TextAlignmentOptions.Left);
            _buildSummaryText.enableAutoSizing = true;
            _buildSummaryText.fontSizeMin = 11f;
            _buildSummaryText.fontSizeMax = 15f;
            Stretch(_buildSummaryText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.64f, 0.54f));
            CreateGlyphIcon("IconFist", rightCard.transform, new Vector2(0.66f, 0.14f), new Vector2(0.74f, 0.48f), UiSpriteFactory.FistGlyph(), Palette.RedHoodPrimary);
            CreateGlyphIcon("IconHood", rightCard.transform, new Vector2(0.77f, 0.14f), new Vector2(0.85f, 0.48f), UiSpriteFactory.HoodGlyph(), Palette.AccentDanger);
            CreateGlyphIcon("IconMikiri", rightCard.transform, new Vector2(0.88f, 0.14f), new Vector2(0.96f, 0.48f), UiSpriteFactory.StarGlyph(), Palette.AccentMikiri);

            // Milestone Banner
            _bannerText = CreateStyledText("MilestoneBanner", transform, "レベル 2！", 56f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(_bannerText.rectTransform, new Vector2(0.15f, 0.78f), new Vector2(0.85f, 0.89f));
            _bannerText.gameObject.SetActive(false);

            // 3. Level-Up 3-Choice Modal
            _levelUpPanel = CreatePanel("LevelUpPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.68f), false);
            var luHeader = CreateStyledText("LuHeader", _levelUpPanel.transform, "レベルアップ！強化を選択 (1 / 2 / 3)", 36f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(luHeader.rectTransform, new Vector2(0.15f, 0.67f), new Vector2(0.85f, 0.77f));

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                float xMin = 0.14f + i * 0.25f;
                var card = CreatePanel($"ChoiceCard_{i}", _levelUpPanel.transform, new Vector2(xMin, 0.22f), new Vector2(xMin + 0.22f, 0.68f), Palette.UiPanelLight, true);
                var btn = card.AddComponent<Button>();
                btn.onClick.AddListener(() => SelectUpgrade(idx));
                _choiceButtons[i] = btn;

                var accentBar = CreatePanel($"Accent_{i}", card.transform, new Vector2(0.08f, 0.86f), new Vector2(0.92f, 0.93f), Palette.RedHoodPrimary, false).GetComponent<Image>();
                _choiceAccents[i] = accentBar;

                var cTitle = CreateStyledText($"ChoiceTitle_{i}", card.transform, "強化", 21f, Palette.UiText, TextAlignmentOptions.Center);
                cTitle.enableAutoSizing = true;
                cTitle.fontSizeMin = 14f;
                cTitle.fontSizeMax = 21f;
                Stretch(cTitle.rectTransform, new Vector2(0.06f, 0.54f), new Vector2(0.94f, 0.83f));
                _choiceTitles[i] = cTitle;

                var cDesc = CreateStyledText($"ChoiceDesc_{i}", card.transform, "説明", 19f, Palette.UiTextMuted, TextAlignmentOptions.Center);
                Stretch(cDesc.rectTransform, new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.52f));
                _choiceDescs[i] = cDesc;

                var cSyn = CreateStyledText($"ChoiceSynergy_{i}", card.transform, "進化", 16f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                cSyn.enableAutoSizing = true;
                cSyn.fontSizeMin = 12f;
                cSyn.fontSizeMax = 16f;
                Stretch(cSyn.rectTransform, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.22f));
                _choiceSynergies[i] = cSyn;
            }

            // 3b. Granny's Chest / Evolution Modal
            _chestPanel = CreatePanel("ChestPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.78f), false);
            var chestTrim = CreatePanel("ChestTrim", _chestPanel.transform, new Vector2(0.24f, 0.21f), new Vector2(0.76f, 0.77f), Palette.AccentEvoGold, true);
            _chestTrimImage = chestTrim.GetComponent<Image>();
            var chestBgCol = new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 1f);
            var chestBox = CreatePanel("ChestBox", chestTrim.transform, new Vector2(0.015f, 0.022f), new Vector2(0.985f, 0.978f), chestBgCol, true);

            _chestHeadingText = CreateStyledText("ChestHeading", chestBox.transform, "武器進化！", 38f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_chestHeadingText.rectTransform, new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.94f));

            _chestRecipeText = CreateStyledText("ChestRecipe", chestBox.transform, "百裂パンチラッシュ ＋ 連撃の心得", 22f, Palette.UiTextMuted, TextAlignmentOptions.Center);
            Stretch(_chestRecipeText.rectTransform, new Vector2(0.06f, 0.60f), new Vector2(0.94f, 0.74f));

            _chestTitleText = CreateStyledText("ChestTitle", chestBox.transform, "流星・千烈拳", 42f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_chestTitleText.rectTransform, new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.60f));

            _chestDescText = CreateStyledText("ChestDesc", chestBox.transform, "進化効果の説明", 24f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_chestDescText.rectTransform, new Vector2(0.08f, 0.23f), new Vector2(0.92f, 0.40f));

            CreateUiButton("ChestContinueBtn", chestBox.transform, "続ける (SPACE / クリック)", new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.20f), Palette.RedHoodPrimary, CloseChestModal);

            // 4. Pause Panel (with Music & SFX sliders)
            _pausePanel = CreatePanel("PausePanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.72f), false);
            var pauseBox = CreatePanel("PauseBox", _pausePanel.transform, new Vector2(0.31f, 0.16f), new Vector2(0.69f, 0.84f), Palette.UiPanel, true);
            var pauseTitle = CreateStyledText("PauseTitle", pauseBox.transform, "一時停止", 42f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(pauseTitle.rectTransform, new Vector2(0.1f, 0.80f), new Vector2(0.9f, 0.95f));

            CreateVolumeSlider(pauseBox.transform, "BGM", new Vector2(0.10f, 0.66f), new Vector2(0.90f, 0.75f), 0.65f, v => SynthAudioManager.Instance?.SetMusicVolume(v));
            CreateVolumeSlider(pauseBox.transform, "SE", new Vector2(0.10f, 0.54f), new Vector2(0.90f, 0.63f), 0.80f, v => SynthAudioManager.Instance?.SetSfxVolume(v));

            CreateUiButton("ResumeBtn", pauseBox.transform, "ゲーム再開", new Vector2(0.18f, 0.37f), new Vector2(0.82f, 0.48f), Palette.AccentHeal, () => GameLoop.Instance?.TogglePause());
            CreateUiButton("PauseHubBtn", pauseBox.transform, "おばあちゃんの家へ", new Vector2(0.18f, 0.22f), new Vector2(0.82f, 0.33f), Palette.AccentChest, () => GameLoop.Instance?.ReturnToHub());
            CreateUiButton("RestartBtn", pauseBox.transform, "最初からやり直す", new Vector2(0.18f, 0.07f), new Vector2(0.82f, 0.18f), Palette.RedHoodPrimary, () => GameLoop.Instance?.PlayAgainImmediate());

            // 5. End Screen (Won / Lost)
            _endPanel = CreatePanel("EndPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.78f), false);
            var endBox = CreatePanel("EndBox", _endPanel.transform, new Vector2(0.22f, 0.18f), new Vector2(0.78f, 0.82f), Palette.UiPanel, true);
            _endHeadingText = CreateStyledText("EndHeading", endBox.transform, "勝利！", 44f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(_endHeadingText.rectTransform, new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.93f));

            _endStatsText = CreateStyledText("EndStats", endBox.transform, "リザルト", 26f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_endStatsText.rectTransform, new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.68f));

            _endRankText = CreateStyledText("EndRank", endBox.transform, "セーブ中...", 21f, Palette.AccentMikiri, TextAlignmentOptions.Center);
            Stretch(_endRankText.rectTransform, new Vector2(0.06f, 0.27f), new Vector2(0.94f, 0.40f));

            CreateUiButton("EndHubBtn", endBox.transform, "おばあちゃんの家", new Vector2(0.08f, 0.08f), new Vector2(0.48f, 0.23f), Palette.AccentChest, () => GameLoop.Instance?.ReturnToHub());
            CreateUiButton("EndRestartBtn", endBox.transform, "もう一度遊ぶ", new Vector2(0.52f, 0.08f), new Vector2(0.92f, 0.23f), Palette.RedHoodPrimary, () => GameLoop.Instance?.PlayAgainImmediate());

            // Flash & Fade overlays
            _flashOverlay = CreatePanel("FlashOverlay", transform, Vector2.zero, Vector2.one, new Color(Palette.AccentXP.r, Palette.AccentXP.g, Palette.AccentXP.b, 0f), false).GetComponent<Image>();
            _flashOverlay.raycastTarget = false;

            _fadeOverlay = CreatePanel("FadeOverlay", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0f), false).GetComponent<Image>();
            _fadeOverlay.raycastTarget = false;
        }

        void BuildHubPanel()
        {
            _hubPanel = CreatePanel("HubPanel", transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f), false);

            // Top-left header + Pelt counter above 3D showcase
            var leftTop = CreatePanel("HubLeftTop", _hubPanel.transform, new Vector2(0.02f, 0.85f), new Vector2(0.38f, 0.96f), Palette.UiPanel, true);
            var hubTitle = CreateStyledText("HubTitle", leftTop.transform, "おばあちゃんの家", 28f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(hubTitle.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.94f, 0.94f));
            _hubPeltsText = CreateStyledText("HubPelts", leftTop.transform, "狼の毛皮: 0P   |   クリア: 0回", 20f, Palette.UiText, TextAlignmentOptions.Left);
            Stretch(_hubPeltsText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.48f));

            // Bottom-left preview controls & loadout summary
            var leftBot = CreatePanel("HubLeftBot", _hubPanel.transform, new Vector2(0.02f, 0.04f), new Vector2(0.38f, 0.16f), Palette.UiPanel, true);
            _hubPreviewSummary = CreateStyledText("HubPreviewSummary", leftBot.transform, "見習い赤ずきん  |  定番赤ずきん  |  深紅", 15f, Palette.UiText, TextAlignmentOptions.Center);
            _hubPreviewSummary.enableAutoSizing = true;
            _hubPreviewSummary.fontSizeMin = 11f;
            _hubPreviewSummary.fontSizeMax = 15f;
            Stretch(_hubPreviewSummary.rectTransform, new Vector2(0.04f, 0.52f), new Vector2(0.96f, 0.94f));
            CreateUiButton("TurnLeftBtn", leftBot.transform, "< 回転", new Vector2(0.05f, 0.08f), new Vector2(0.48f, 0.48f), Palette.UiPanelLight, () => FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(-45f), 18f);
            CreateUiButton("TurnRightBtn", leftBot.transform, "回転 >", new Vector2(0.52f, 0.08f), new Vector2(0.95f, 0.48f), Palette.UiPanelLight, () => FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(45f), 18f);

            // Right Hub Panel
            var rightBox = CreatePanel("HubRightPanel", _hubPanel.transform, new Vector2(0.41f, 0.04f), new Vector2(0.98f, 0.96f), Palette.UiPanel, true);

            // Top Tabs
            _tabTrainingBg = CreateUiButton("TabTrainingBtn", rightBox.transform, "[1] おばあちゃんの特訓", new Vector2(0.02f, 0.89f), new Vector2(0.49f, 0.97f), Palette.RedHoodPrimary, () => SetHubTab(0), 21f);
            _tabDressupBg = CreateUiButton("TabDressupBtn", rightBox.transform, "[2] 流派・着せ替え", new Vector2(0.51f, 0.89f), new Vector2(0.98f, 0.97f), Palette.UiPanelLight, () => SetHubTab(1), 21f);

            // Tab 0: Training (2x3 grid)
            _hubTrainingTab = CreatePanel("HubTrainingTab", rightBox.transform, new Vector2(0.02f, 0.14f), new Vector2(0.98f, 0.87f), new Color(0f, 0f, 0f, 0f), false);
            for (int i = 0; i < MetaProgressionDatabase.AllTrainings.Length && i < 6; i++)
            {
                var t = MetaProgressionDatabase.AllTrainings[i];
                int col = i % 2;
                int row = i / 2;
                float xMin = col == 0 ? 0.01f : 0.51f;
                float xMax = col == 0 ? 0.49f : 0.99f;
                float yMax = 0.98f - row * 0.33f;
                float yMin = yMax - 0.30f;

                var card = CreatePanel($"TrainCard_{i}", _hubTrainingTab.transform, new Vector2(xMin, yMin), new Vector2(xMax, yMax), Palette.UiPanelLight, true);
                CreatePanel($"TrainAccent_{i}", card.transform, new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.95f), t.Accent, false);

                var titleTxt = CreateStyledText($"TrainTitle_{i}", card.transform, $"{t.Name}  LV 0/5", 19f, Palette.UiText, TextAlignmentOptions.Left);
                titleTxt.enableAutoSizing = true;
                titleTxt.fontSizeMin = 13f;
                titleTxt.fontSizeMax = 19f;
                Stretch(titleTxt.rectTransform, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.86f));
                _trainTitleTexts[i] = titleTxt;

                var descTxt = CreateStyledText($"TrainDesc_{i}", card.transform, t.Description, 16f, Palette.UiTextMuted, TextAlignmentOptions.Left);
                descTxt.enableAutoSizing = true;
                descTxt.fontSizeMin = 12f;
                descTxt.fontSizeMax = 16f;
                Stretch(descTxt.rectTransform, new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.60f));

                TrainingKind kindCopy = t.Kind;
                _trainBtnBgs[i] = CreateUiButtonWithLabel(
                    $"TrainBtn_{i}", card.transform, "特訓 (40P)",
                    new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.33f),
                    Palette.AccentHeal, Palette.UiText, 18f,
                    () => LiveServicesBootstrap.Instance?.TryPurchaseTraining(kindCopy),
                    out _trainBtnLabels[i]);
            }

            // Tab 1: Combat Style + 3D Dress-up
            _hubDressupTab = CreatePanel("HubDressupTab", rightBox.transform, new Vector2(0.02f, 0.14f), new Vector2(0.98f, 0.87f), new Color(0f, 0f, 0f, 0f), false);

            // Section 1: Combat Style (gameplay performance)
            var styleSec = CreatePanel("StyleSection", _hubDressupTab.transform, new Vector2(0.0f, 0.66f), new Vector2(1.0f, 0.99f), Palette.UiPanelLight, true);
            var styleHdr = CreateStyledText("StyleHdr", styleSec.transform, "流派（戦闘スタイル・性能）", 17f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(styleHdr.rectTransform, new Vector2(0.02f, 0.80f), new Vector2(0.98f, 0.98f));

            for (int i = 0; i < MetaProgressionDatabase.AllStyles.Length && i < 5; i++)
            {
                var s = MetaProgressionDatabase.AllStyles[i];
                StyleId sId = s.Id;
                float xMin = 0.015f + i * 0.195f;
                _styleBtnBgs[i] = CreateUiButtonWithLabel(
                    $"StyleBtn_{i}", styleSec.transform, s.Name,
                    new Vector2(xMin, 0.28f), new Vector2(xMin + 0.185f, 0.78f),
                    Palette.UiPanel, Palette.UiText, 14f,
                    () => LiveServicesBootstrap.Instance?.TrySelectOrUnlockStyle(sId),
                    out _styleBtnLabels[i]);
            }

            _hubStyleInfoText = CreateStyledText("StyleInfo", styleSec.transform, "選択中の流派", 16f, Palette.UiText, TextAlignmentOptions.Left);
            _hubStyleInfoText.enableAutoSizing = true;
            _hubStyleInfoText.fontSizeMin = 12f;
            _hubStyleInfoText.fontSizeMax = 16f;
            Stretch(_hubStyleInfoText.rectTransform, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.26f));

            // Section 2: Outfits (3D appearance)
            var outfitSec = CreatePanel("OutfitSection", _hubDressupTab.transform, new Vector2(0.0f, 0.43f), new Vector2(1.0f, 0.64f), Palette.UiPanelLight, true);
            var outfitHdr = CreateStyledText("OutfitHdr", outfitSec.transform, "衣装（3D見た目・流派と自由に組合せ可能）", 16f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(outfitHdr.rectTransform, new Vector2(0.02f, 0.70f), new Vector2(0.98f, 0.98f));

            for (int i = 0; i < MetaProgressionDatabase.AllOutfits.Length && i < 5; i++)
            {
                var o = MetaProgressionDatabase.AllOutfits[i];
                OutfitId oId = o.Id;
                float xMin = 0.015f + i * 0.195f;
                _outfitBtnBgs[i] = CreateUiButtonWithLabel(
                    $"OutfitBtn_{i}", outfitSec.transform, o.Name,
                    new Vector2(xMin, 0.06f), new Vector2(xMin + 0.185f, 0.68f),
                    Palette.UiPanel, Palette.UiText, 14f,
                    () => LiveServicesBootstrap.Instance?.TrySelectOrUnlockOutfit(oId),
                    out _outfitBtnLabels[i]);
            }

            // Section 3: Hood Color
            var hoodSec = CreatePanel("HoodSection", _hubDressupTab.transform, new Vector2(0.0f, 0.22f), new Vector2(1.0f, 0.41f), Palette.UiPanelLight, true);
            var hoodHdr = CreateStyledText("HoodHdr", hoodSec.transform, "頭巾カラー", 16f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(hoodHdr.rectTransform, new Vector2(0.02f, 0.70f), new Vector2(0.98f, 0.98f));

            for (int i = 0; i < MetaProgressionDatabase.AllHoodColors.Length && i < 5; i++)
            {
                var h = MetaProgressionDatabase.AllHoodColors[i];
                HoodColorId hId = h.Id;
                float xMin = 0.015f + i * 0.195f;
                _hoodBtnBgs[i] = CreateUiButtonWithLabel(
                    $"HoodBtn_{i}", hoodSec.transform, h.Name,
                    new Vector2(xMin, 0.06f), new Vector2(xMin + 0.185f, 0.68f),
                    h.Color, Palette.UiText, 14f,
                    () => LiveServicesBootstrap.Instance?.SelectHoodColor(hId),
                    out _hoodBtnLabels[i]);
            }

            // Section 4: Accessory
            var accSec = CreatePanel("AccSection", _hubDressupTab.transform, new Vector2(0.0f, 0.01f), new Vector2(1.0f, 0.20f), Palette.UiPanelLight, true);
            var accHdr = CreateStyledText("AccHdr", accSec.transform, "アクセサリー", 16f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(accHdr.rectTransform, new Vector2(0.02f, 0.70f), new Vector2(0.98f, 0.98f));

            for (int i = 0; i < MetaProgressionDatabase.AllAccessories.Length && i < 4; i++)
            {
                var a = MetaProgressionDatabase.AllAccessories[i];
                AccessoryId aId = a.Id;
                float xMin = 0.015f + i * 0.245f;
                _accBtnBgs[i] = CreateUiButtonWithLabel(
                    $"AccBtn_{i}", accSec.transform, a.Name,
                    new Vector2(xMin, 0.06f), new Vector2(xMin + 0.232f, 0.68f),
                    Palette.UiPanel, Palette.UiText, 15f,
                    () => LiveServicesBootstrap.Instance?.TrySelectOrUnlockAccessory(aId),
                    out _accBtnLabels[i]);
            }

            // Bottom Depart Button
            CreateUiButton("DepartBtn", rightBox.transform, "森へ出発！ (SPACE)", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.12f), Palette.RedHoodPrimary, () =>
            {
                if (!_isTransitioning) StartCoroutine(TransitionAndStartRun());
            }, 28f);

            SetHubTab(0);
        }

        GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color, bool rounded)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Stretch(rt, anchorMin, anchorMax);
            var img = go.GetComponent<Image>();
            img.sprite = rounded ? UiSpriteFactory.RoundedPanel() : UiSpriteFactory.Solid();
            img.type = rounded ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return go;
        }

        Image CreateBar(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color fillColor)
        {
            var bg = CreatePanel(name + "_Bg", parent, anchorMin, anchorMax, Palette.Shadow, false);
            var fillGo = new GameObject(name, typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(bg.transform, false);
            Stretch(fillGo.GetComponent<RectTransform>(), new Vector2(0.02f, 0.10f), new Vector2(0.98f, 0.90f));
            var img = fillGo.GetComponent<Image>();
            img.sprite = UiSpriteFactory.Solid();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            img.fillAmount = 1f;
            img.color = fillColor;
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
            return tmp;
        }

        void CreateGlyphIcon(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Sprite sprite, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go.GetComponent<RectTransform>(), anchorMin, anchorMax);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = tint;
        }

        Image CreateUiButton(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color bgColor, System.Action onClick, float fontSize = 26f)
        {
            return CreateUiButtonWithLabel(name, parent, label, anchorMin, anchorMax, bgColor, Palette.UiText, fontSize, onClick, out _);
        }

        Image CreateUiButtonWithLabel(string name, Transform parent, string label, Vector2 anchorMin, Vector2 anchorMax, Color bgColor, Color textColor, float fontSize, System.Action onClick, out TextMeshProUGUI labelOut)
        {
            var panel = CreatePanel(name, parent, anchorMin, anchorMax, bgColor, true);
            var img = panel.GetComponent<Image>();
            var btn = panel.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayUiClick();
                onClick?.Invoke();
            });
            labelOut = CreateStyledText(name + "_Label", panel.transform, label, fontSize, textColor, TextAlignmentOptions.Center);
            labelOut.enableAutoSizing = true;
            labelOut.fontSizeMin = 12f;
            labelOut.fontSizeMax = fontSize;
            Stretch(labelOut.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
            return img;
        }

        void CreateVolumeSlider(Transform parent, string labelText, Vector2 anchorMin, Vector2 anchorMax, float initial, System.Action<float> onChanged)
        {
            var row = CreatePanel(labelText + "Row", parent, anchorMin, anchorMax, Palette.UiPanelLight, true);
            var lbl = CreateStyledText(labelText + "Lbl", row.transform, labelText, 22f, Palette.UiText, TextAlignmentOptions.Left);
            Stretch(lbl.rectTransform, new Vector2(0.05f, 0.1f), new Vector2(0.32f, 0.9f));

            var sliderGo = new GameObject(labelText + "Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(row.transform, false);
            Stretch(sliderGo.GetComponent<RectTransform>(), new Vector2(0.35f, 0.25f), new Vector2(0.94f, 0.75f));

            var bg = CreatePanel("Bg", sliderGo.transform, new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), Palette.Shadow, false);
            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>(), new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));
            var fill = CreatePanel("Fill", fillArea.transform, Vector2.zero, Vector2.one, Palette.AccentXP, false);

            var handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            Stretch(handleArea.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
            var handle = CreatePanel("Handle", handleArea.transform, new Vector2(0f, 0f), new Vector2(0.06f, 1f), Palette.UiText, true);

            var slider = sliderGo.GetComponent<Slider>();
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
