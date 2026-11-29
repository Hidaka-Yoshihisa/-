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
                _hubPeltsText.text = $"WOLF PELTS: {p.wolfPelts}P   |   CLEARS: {p.totalClears}";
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
                    _trainTitleTexts[i].text = $"{t.Name}   LV {lv}/{MetaProgressionDatabase.MaxTrainingLevel}";
                }
                if (_trainBtnLabels[i] != null)
                {
                    _trainBtnLabels[i].text = maxed ? "MAXED" : $"TRAIN ({cost}P)";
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
                    string status = equipped ? "[ACTIVE]" : (unlocked ? "SELECT" : $"{s.UnlockCost}P");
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
                _hubStyleInfoText.text = $"ACTIVE STYLE: {styleMeta.Name}  --  {styleMeta.PerkLine}";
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
                    string status = equipped ? "[ON]" : (unlocked ? "WEAR" : $"{o.UnlockCost}P");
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
                    _hoodBtnLabels[i].text = equipped ? $"{h.Name}\n[ON]" : h.Name;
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
                    string status = equipped ? "[ON]" : (unlocked ? "WEAR" : $"{a.UnlockCost}P");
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
                    ? "GOAL: DEFEAT THE BOSS!"
                    : $"SURVIVE {min:00}:{sec:00}  |  DEFEAT ALPHA WOLF";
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
                _statsText.text = $"KILLS {kills}   |   MIKIRI {mikiri}";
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
            TriggerMilestoneBanner($"LEVEL {newLevel}!", Palette.AccentXP);
        }

        void OnAwakeningChanged(bool active)
        {
            if (active)
            {
                TriggerMilestoneBanner("BATTLE TRIBE AWAKENING!", Palette.AccentAura);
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
                TriggerMilestoneBanner("WEAPON EVOLVED!", Palette.AccentEvoGold);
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
                _endHeadingText.text = won ? "FOREST CLEARED! ALPHA DEFEATED!" : "FALLEN IN THE FOREST";
                _endHeadingText.color = won ? Palette.AccentXP : Palette.AccentDanger;
            }
            if (_endStatsText != null && loop != null)
            {
                int m = Mathf.FloorToInt(loop.ElapsedSeconds / 60f);
                int s = Mathf.FloorToInt(loop.ElapsedSeconds % 60f);
                _endStatsText.text = $"TIME: {m:00}:{s:00}   |   LEVEL: {loop.Level}   |   +{peltsEarned} WOLF PELTS\nKILLS: {loop.KillCount}   |   MIKIRI COUNTERS: {loop.MikiriCount}";
            }
            if (_endRankText != null) _endRankText.text = "Saving progress...";

            TriggerMilestoneBanner(won ? "VICTORY!" : "DEFEATED", won ? Palette.AccentXP : Palette.AccentDanger);
            if (SynthAudioManager.Instance != null) SynthAudioManager.Instance.PlayMilestone();

            if (LiveServicesBootstrap.Instance != null && loop != null)
            {
                await LiveServicesBootstrap.Instance.RecordRunEndAsync(loop.KillCount, loop.Level, loop.MikiriCount, won, peltsEarned);
                if (_endRankText != null)
                {
                    _endRankText.text = $"{LiveServicesBootstrap.Instance.LastRankText}   |   TOTAL PELTS: {LiveServicesBootstrap.Instance.Progress.wolfPelts}P   |   BEST: {LiveServicesBootstrap.Instance.Progress.bestKills}";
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
            var titleHeading = CreateStyledText("TitleText", titleScrim.transform, "LITTLE RED FIST", 74f, Palette.RedHoodPrimary, TextAlignmentOptions.Center);
            Stretch(titleHeading.rectTransform, new Vector2(0.05f, 0.36f), new Vector2(0.95f, 0.92f));
            var titleSub = CreateStyledText("TitleSub", titleScrim.transform, "BATTLE-TRIBE RED HOOD SURVIVOR", 26f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(titleSub.rectTransform, new Vector2(0.05f, 0.10f), new Vector2(0.95f, 0.38f));

            var promptScrim = CreatePanel("PromptScrim", _titlePanel.transform, new Vector2(0.22f, 0.14f), new Vector2(0.78f, 0.24f), new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 0.72f), true);
            _titlePrompt = CreateStyledText("PromptText", promptScrim.transform, "PRESS ANY KEY OR CLICK TO ENTER", 26f, Palette.UiText, TextAlignmentOptions.Center);
            _titlePrompt.characterSpacing = 5f;
            Stretch(_titlePrompt.rectTransform, Vector2.zero, Vector2.one);

            // 1b. Granny's House Hub Screen
            BuildHubPanel();

            // 2. Gameplay HUD
            _hudPanel = CreatePanel("HudPanel", transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f), false);

            var goalBox = CreatePanel("GoalBox", _hudPanel.transform, new Vector2(0.30f, 0.91f), new Vector2(0.70f, 0.975f), Palette.UiPanel, true);
            _goalTimerText = CreateStyledText("GoalText", goalBox.transform, "SURVIVE 03:00  |  DEFEAT ALPHA WOLF", 24f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_goalTimerText.rectTransform, Vector2.zero, Vector2.one);

            _bossBarGroup = CreatePanel("BossBarGroup", _hudPanel.transform, new Vector2(0.28f, 0.84f), new Vector2(0.72f, 0.90f), Palette.UiPanel, true);
            _bossBarFill = CreateBar("BossBarFill", _bossBarGroup.transform, new Vector2(0.02f, 0.15f), new Vector2(0.98f, 0.48f), Palette.AccentDanger);
            _bossNameText = CreateStyledText("BossName", _bossBarGroup.transform, "BOSS", 20f, Palette.AccentXP, TextAlignmentOptions.Center);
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

            var spLabel = CreateStyledText("SpiritLabel", leftCard.transform, "KI", 18f, Palette.UiTextMuted, TextAlignmentOptions.Left);
            Stretch(spLabel.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.20f, 0.27f));
            _spiritFill = CreateBar("SpiritFill", leftCard.transform, new Vector2(0.20f, 0.10f), new Vector2(0.94f, 0.25f), Palette.AccentMikiri);
            _spiritFill.fillAmount = 0f;

            var rightCard = CreatePanel("StatsCard", _hudPanel.transform, new Vector2(0.71f, 0.80f), new Vector2(0.98f, 0.97f), Palette.UiPanel, true);
            _statsText = CreateStyledText("StatsText", rightCard.transform, "KILLS 0   |   MIKIRI 0", 22f, Palette.UiText, TextAlignmentOptions.Right);
            Stretch(_statsText.rectTransform, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.94f));
            _buildSummaryText = CreateStyledText("BuildSummaryText", rightCard.transform, "WPN: FIST L1 | HOOD L1", 15f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(_buildSummaryText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.64f, 0.54f));
            CreateGlyphIcon("IconFist", rightCard.transform, new Vector2(0.66f, 0.14f), new Vector2(0.74f, 0.48f), UiSpriteFactory.FistGlyph(), Palette.RedHoodPrimary);
            CreateGlyphIcon("IconHood", rightCard.transform, new Vector2(0.77f, 0.14f), new Vector2(0.85f, 0.48f), UiSpriteFactory.HoodGlyph(), Palette.AccentDanger);
            CreateGlyphIcon("IconMikiri", rightCard.transform, new Vector2(0.88f, 0.14f), new Vector2(0.96f, 0.48f), UiSpriteFactory.StarGlyph(), Palette.AccentMikiri);

            // Milestone Banner
            _bannerText = CreateStyledText("MilestoneBanner", transform, "LEVEL 2!", 56f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(_bannerText.rectTransform, new Vector2(0.15f, 0.78f), new Vector2(0.85f, 0.89f));
            _bannerText.gameObject.SetActive(false);

            // 3. Level-Up 3-Choice Modal
            _levelUpPanel = CreatePanel("LevelUpPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.68f), false);
            var luHeader = CreateStyledText("LuHeader", _levelUpPanel.transform, "LEVEL UP! CHOOSE AN UPGRADE (1 / 2 / 3)", 36f, Palette.AccentXP, TextAlignmentOptions.Center);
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

                var cTitle = CreateStyledText($"ChoiceTitle_{i}", card.transform, "UPGRADE", 21f, Palette.UiText, TextAlignmentOptions.Center);
                Stretch(cTitle.rectTransform, new Vector2(0.06f, 0.54f), new Vector2(0.94f, 0.83f));
                _choiceTitles[i] = cTitle;

                var cDesc = CreateStyledText($"ChoiceDesc_{i}", card.transform, "Description", 19f, Palette.UiTextMuted, TextAlignmentOptions.Center);
                Stretch(cDesc.rectTransform, new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.52f));
                _choiceDescs[i] = cDesc;

                var cSyn = CreateStyledText($"ChoiceSynergy_{i}", card.transform, "EVO", 16f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
                Stretch(cSyn.rectTransform, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.22f));
                _choiceSynergies[i] = cSyn;
            }

            // 3b. Granny's Chest / Evolution Modal
            _chestPanel = CreatePanel("ChestPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.78f), false);
            var chestTrim = CreatePanel("ChestTrim", _chestPanel.transform, new Vector2(0.24f, 0.21f), new Vector2(0.76f, 0.77f), Palette.AccentEvoGold, true);
            _chestTrimImage = chestTrim.GetComponent<Image>();
            var chestBgCol = new Color(Palette.UiPanel.r, Palette.UiPanel.g, Palette.UiPanel.b, 1f);
            var chestBox = CreatePanel("ChestBox", chestTrim.transform, new Vector2(0.015f, 0.022f), new Vector2(0.985f, 0.978f), chestBgCol, true);

            _chestHeadingText = CreateStyledText("ChestHeading", chestBox.transform, "WEAPON EVOLUTION!", 38f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_chestHeadingText.rectTransform, new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.94f));

            _chestRecipeText = CreateStyledText("ChestRecipe", chestBox.transform, "HUNDRED FISTS + RAPID STRIKE", 22f, Palette.UiTextMuted, TextAlignmentOptions.Center);
            Stretch(_chestRecipeText.rectTransform, new Vector2(0.06f, 0.60f), new Vector2(0.94f, 0.74f));

            _chestTitleText = CreateStyledText("ChestTitle", chestBox.transform, "METEOR THOUSAND FISTS", 42f, Palette.AccentEvoGold, TextAlignmentOptions.Center);
            Stretch(_chestTitleText.rectTransform, new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.60f));

            _chestDescText = CreateStyledText("ChestDesc", chestBox.transform, "Evolution effect description", 24f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_chestDescText.rectTransform, new Vector2(0.08f, 0.23f), new Vector2(0.92f, 0.40f));

            CreateUiButton("ChestContinueBtn", chestBox.transform, "CONTINUE (SPACE / CLICK)", new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.20f), Palette.RedHoodPrimary, CloseChestModal);

            // 4. Pause Panel (with Music & SFX sliders)
            _pausePanel = CreatePanel("PausePanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.72f), false);
            var pauseBox = CreatePanel("PauseBox", _pausePanel.transform, new Vector2(0.31f, 0.16f), new Vector2(0.69f, 0.84f), Palette.UiPanel, true);
            var pauseTitle = CreateStyledText("PauseTitle", pauseBox.transform, "PAUSED", 42f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(pauseTitle.rectTransform, new Vector2(0.1f, 0.80f), new Vector2(0.9f, 0.95f));

            CreateVolumeSlider(pauseBox.transform, "MUSIC", new Vector2(0.10f, 0.66f), new Vector2(0.90f, 0.75f), 0.65f, v => SynthAudioManager.Instance?.SetMusicVolume(v));
            CreateVolumeSlider(pauseBox.transform, "SFX", new Vector2(0.10f, 0.54f), new Vector2(0.90f, 0.63f), 0.80f, v => SynthAudioManager.Instance?.SetSfxVolume(v));

            CreateUiButton("ResumeBtn", pauseBox.transform, "RESUME", new Vector2(0.18f, 0.37f), new Vector2(0.82f, 0.48f), Palette.AccentHeal, () => GameLoop.Instance?.TogglePause());
            CreateUiButton("PauseHubBtn", pauseBox.transform, "GRANNY'S HOUSE", new Vector2(0.18f, 0.22f), new Vector2(0.82f, 0.33f), Palette.AccentChest, () => GameLoop.Instance?.ReturnToHub());
            CreateUiButton("RestartBtn", pauseBox.transform, "RESTART RUN", new Vector2(0.18f, 0.07f), new Vector2(0.82f, 0.18f), Palette.RedHoodPrimary, () => GameLoop.Instance?.PlayAgainImmediate());

            // 5. End Screen (Won / Lost)
            _endPanel = CreatePanel("EndPanel", transform, Vector2.zero, Vector2.one, new Color(Palette.Shadow.r, Palette.Shadow.g, Palette.Shadow.b, 0.78f), false);
            var endBox = CreatePanel("EndBox", _endPanel.transform, new Vector2(0.22f, 0.18f), new Vector2(0.78f, 0.82f), Palette.UiPanel, true);
            _endHeadingText = CreateStyledText("EndHeading", endBox.transform, "VICTORY!", 44f, Palette.AccentXP, TextAlignmentOptions.Center);
            Stretch(_endHeadingText.rectTransform, new Vector2(0.06f, 0.70f), new Vector2(0.94f, 0.93f));

            _endStatsText = CreateStyledText("EndStats", endBox.transform, "STATS", 26f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_endStatsText.rectTransform, new Vector2(0.06f, 0.42f), new Vector2(0.94f, 0.68f));

            _endRankText = CreateStyledText("EndRank", endBox.transform, "Saving progress...", 21f, Palette.AccentMikiri, TextAlignmentOptions.Center);
            Stretch(_endRankText.rectTransform, new Vector2(0.06f, 0.27f), new Vector2(0.94f, 0.40f));

            CreateUiButton("EndHubBtn", endBox.transform, "GRANNY'S HOUSE", new Vector2(0.08f, 0.08f), new Vector2(0.48f, 0.23f), Palette.AccentChest, () => GameLoop.Instance?.ReturnToHub());
            CreateUiButton("EndRestartBtn", endBox.transform, "PLAY AGAIN", new Vector2(0.52f, 0.08f), new Vector2(0.92f, 0.23f), Palette.RedHoodPrimary, () => GameLoop.Instance?.PlayAgainImmediate());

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
            var hubTitle = CreateStyledText("HubTitle", leftTop.transform, "GRANNY'S HOUSE", 28f, Palette.AccentXP, TextAlignmentOptions.Left);
            Stretch(hubTitle.rectTransform, new Vector2(0.06f, 0.50f), new Vector2(0.94f, 0.94f));
            _hubPeltsText = CreateStyledText("HubPelts", leftTop.transform, "WOLF PELTS: 0P   |   CLEARS: 0", 20f, Palette.UiText, TextAlignmentOptions.Left);
            Stretch(_hubPeltsText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.48f));

            // Bottom-left preview controls & loadout summary
            var leftBot = CreatePanel("HubLeftBot", _hubPanel.transform, new Vector2(0.02f, 0.04f), new Vector2(0.38f, 0.16f), Palette.UiPanel, true);
            _hubPreviewSummary = CreateStyledText("HubPreviewSummary", leftBot.transform, "APPRENTICE  |  CLASSIC RED  |  CRIMSON", 15f, Palette.UiText, TextAlignmentOptions.Center);
            Stretch(_hubPreviewSummary.rectTransform, new Vector2(0.04f, 0.52f), new Vector2(0.96f, 0.94f));
            CreateUiButton("TurnLeftBtn", leftBot.transform, "< TURN", new Vector2(0.05f, 0.08f), new Vector2(0.48f, 0.48f), Palette.UiPanelLight, () => FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(-45f), 18f);
            CreateUiButton("TurnRightBtn", leftBot.transform, "TURN >", new Vector2(0.52f, 0.08f), new Vector2(0.95f, 0.48f), Palette.UiPanelLight, () => FindAnyObjectByType<RedHoodAnimator>()?.RotateHubPreview(45f), 18f);

            // Right Hub Panel
            var rightBox = CreatePanel("HubRightPanel", _hubPanel.transform, new Vector2(0.41f, 0.04f), new Vector2(0.98f, 0.96f), Palette.UiPanel, true);

            // Top Tabs
            _tabTrainingBg = CreateUiButton("TabTrainingBtn", rightBox.transform, "[1] GRANNY'S TRAINING", new Vector2(0.02f, 0.89f), new Vector2(0.49f, 0.97f), Palette.RedHoodPrimary, () => SetHubTab(0), 21f);
            _tabDressupBg = CreateUiButton("TabDressupBtn", rightBox.transform, "[2] STYLE & DRESS-UP", new Vector2(0.51f, 0.89f), new Vector2(0.98f, 0.97f), Palette.UiPanelLight, () => SetHubTab(1), 21f);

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

                var titleTxt = CreateStyledText($"TrainTitle_{i}", card.transform, $"{t.Name}   LV 0/5", 19f, Palette.UiText, TextAlignmentOptions.Left);
                Stretch(titleTxt.rectTransform, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.86f));
                _trainTitleTexts[i] = titleTxt;

                var descTxt = CreateStyledText($"TrainDesc_{i}", card.transform, t.Description, 16f, Palette.UiTextMuted, TextAlignmentOptions.Left);
                Stretch(descTxt.rectTransform, new Vector2(0.06f, 0.36f), new Vector2(0.94f, 0.60f));

                TrainingKind kindCopy = t.Kind;
                _trainBtnBgs[i] = CreateUiButtonWithLabel(
                    $"TrainBtn_{i}", card.transform, "TRAIN (40P)",
                    new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.33f),
                    Palette.AccentHeal, Palette.UiText, 18f,
                    () => LiveServicesBootstrap.Instance?.TryPurchaseTraining(kindCopy),
                    out _trainBtnLabels[i]);
            }

            // Tab 1: Combat Style + 3D Dress-up
            _hubDressupTab = CreatePanel("HubDressupTab", rightBox.transform, new Vector2(0.02f, 0.14f), new Vector2(0.98f, 0.87f), new Color(0f, 0f, 0f, 0f), false);

            // Section 1: Combat Style (gameplay performance)
            var styleSec = CreatePanel("StyleSection", _hubDressupTab.transform, new Vector2(0.0f, 0.66f), new Vector2(1.0f, 0.99f), Palette.UiPanelLight, true);
            var styleHdr = CreateStyledText("StyleHdr", styleSec.transform, "COMBAT STYLE (GAMEPLAY PERFORMANCE)", 17f, Palette.AccentXP, TextAlignmentOptions.Left);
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

            _hubStyleInfoText = CreateStyledText("StyleInfo", styleSec.transform, "ACTIVE STYLE", 16f, Palette.UiText, TextAlignmentOptions.Left);
            Stretch(_hubStyleInfoText.rectTransform, new Vector2(0.02f, 0.03f), new Vector2(0.98f, 0.26f));

            // Section 2: Outfits (3D appearance)
            var outfitSec = CreatePanel("OutfitSection", _hubDressupTab.transform, new Vector2(0.0f, 0.43f), new Vector2(1.0f, 0.64f), Palette.UiPanelLight, true);
            var outfitHdr = CreateStyledText("OutfitHdr", outfitSec.transform, "OUTFIT (3D APPEARANCE - FREE MIX WITH ANY STYLE)", 16f, Palette.AccentXP, TextAlignmentOptions.Left);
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
            var hoodHdr = CreateStyledText("HoodHdr", hoodSec.transform, "HOOD COLOR", 16f, Palette.AccentXP, TextAlignmentOptions.Left);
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
            var accHdr = CreateStyledText("AccHdr", accSec.transform, "ACCESSORY", 16f, Palette.AccentXP, TextAlignmentOptions.Left);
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
            CreateUiButton("DepartBtn", rightBox.transform, "DEPART TO FOREST! (SPACE)", new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.12f), Palette.RedHoodPrimary, () =>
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
            tmp.characterSpacing = 2.5f;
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
