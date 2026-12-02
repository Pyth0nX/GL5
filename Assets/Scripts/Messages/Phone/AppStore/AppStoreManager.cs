using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class AppStoreAppData
{
    public string appId;
    public string displayName;
    public string developerName;
    public string category;
    public string ratingLabel = "4.6 / 5";
    public string sizeLabel = "32 MB";
    public string downloadsLabel = "1M+";

    [TextArea(2, 4)]
    public string shortTagline;

    [TextArea(3, 8)]
    public string fullDescription;

    public Sprite iconSprite;
    public string iconResourcePath;
    public Color accentColor = new Color(0.004f, 0.529f, 0.373f, 1f);

    public List<Sprite> screenshots = new List<Sprite>();
    public string[] previewCaptions;

    public bool isConnectApp = false;
    public bool requireConnectStoryUnlock = false;

    [Min(0.5f)]
    public float downloadDurationSeconds = 2.4f;

    [Tooltip("Optional EventBus event published when installation completes.")]
    public string onInstalledEvent;

    [Tooltip("Optional EventBus event published when the player presses Open.")]
    public string onOpenedEvent;

    [Tooltip("Optional protagonist inner thought shown when opening non-interactive store apps.")]
    public string openFallbackMonologue;
}

public partial class AppStoreManager : MonoBehaviour
{
    public static AppStoreManager Instance { get; private set; }

    private static readonly Color PlayGreen = new Color(0.004f, 0.529f, 0.373f, 1f);
    private static readonly Color PlayGreenSoft = new Color(0.902f, 0.957f, 0.937f, 1f);
    private static readonly Color PlayCardWhite = new Color(1f, 1f, 1f, 1f);
    private static readonly Color PlaySurfaceAlt = new Color(0.945f, 0.957f, 0.969f, 1f);
    private static readonly Color PlayBorderGray = new Color(0.835f, 0.863f, 0.886f, 1f);
    private static readonly Color PlayProgressTrack = new Color(0.867f, 0.898f, 0.922f, 1f);
    private static readonly Color PlayTextDark = new Color(0.110f, 0.129f, 0.153f, 1f);
    private static readonly Color PlayTextMuted = new Color(0.361f, 0.400f, 0.439f, 1f);

    private sealed class AppRuntimeState
    {
        public bool isDownloading;
        public bool isInstalled;
        public float progress;
        public Coroutine downloadCoroutine;
    }

    private sealed class CardViewRefs
    {
        public AppStoreAppData app;
        public GameObject rootGO;
        public Button actionButton;
        public Image actionButtonImage;
        public UnityEngine.UI.Outline actionButtonOutline;
        public TMP_Text actionButtonLabel;
        public GameObject progressRow;
        public TMP_Text progressText;
        public RectTransform progressFill;
    }

    [Header("App Catalog")]
    [Tooltip("Includes the built-in Play Store apps (Connect + realistic store apps).")]
    [SerializeField] private bool _includeBuiltInApps = true;

    [Tooltip("Add new apps here (or match an existing appId to override a built-in app) without editing code.")]
    [SerializeField] private List<AppStoreAppData> _apps = new List<AppStoreAppData>();

    [Header("Default Assets (Optional Overrides)")]
    [SerializeField] private Sprite _appStoreLogoSprite;
    [SerializeField] private Sprite _connectIconOverride;
    [SerializeField] private Sprite _connectPreviewSprite;
    [SerializeField] private Sprite _roundedCardSprite;

    private sealed class BackgroundDownloadHost : MonoBehaviour
    {
    }

    private static readonly HashSet<string> s_installedAppIds =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, AppRuntimeState> s_runtimeStates =
        new Dictionary<string, AppRuntimeState>(StringComparer.OrdinalIgnoreCase);

    private static BackgroundDownloadHost s_downloadHost;
    private static Sprite s_cachedAppStoreLogoSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticInstalledCache()
    {
        s_installedAppIds.Clear();
        s_runtimeStates.Clear();
        if (s_downloadHost != null)
        {
            s_downloadHost.StopAllCoroutines();
            Destroy(s_downloadHost.gameObject);
            s_downloadHost = null;
        }
        s_cachedAppStoreLogoSprite = null;
    }

    private static BackgroundDownloadHost EnsureBackgroundDownloadHost()
    {
        if (s_downloadHost != null)
        {
            return s_downloadHost;
        }

        GameObject hostGO = new GameObject("[AppStoreBackgroundDownloads]");
        DontDestroyOnLoad(hostGO);
        s_downloadHost = hostGO.AddComponent<BackgroundDownloadHost>();
        return s_downloadHost;
    }

    private readonly Dictionary<string, CardViewRefs> _cardViews =
        new Dictionary<string, CardViewRefs>(StringComparer.OrdinalIgnoreCase);

    private TMP_FontAsset _sharedFont;
    private Sprite _generatedRoundedSprite;
    private Sprite _generatedPlaySprite;
    private bool _uiBuilt;
    private bool _sortByTopCharts;
    private string _selectedDetailAppId;

    private GameObject _storefrontView;
    private RectTransform _storefrontContent;
    private GameObject _emptyStateGO;
    private Button _forYouChipButton;
    private Button _topChartsChipButton;
    private Image _forYouChipImage;
    private Image _topChartsChipImage;
    private TMP_Text _forYouChipText;
    private TMP_Text _topChartsChipText;

    private GameObject _detailView;
    private ScrollRect _detailScrollRect;
    private Image _detailIconImage;
    private TMP_Text _detailIconMonogram;
    private TMP_Text _detailTitleText;
    private TMP_Text _detailDeveloperText;
    private TMP_Text _detailCategoryText;
    private TMP_Text _detailRatingValueText;
    private TMP_Text _detailSizeValueText;
    private TMP_Text _detailDownloadsValueText;
    private Button _detailActionButton;
    private Image _detailActionImage;
    private UnityEngine.UI.Outline _detailActionOutline;
    private TMP_Text _detailActionLabel;
    private GameObject _detailProgressContainer;
    private TMP_Text _detailProgressLabel;
    private RectTransform _detailProgressFill;
    private RectTransform _detailScreenshotsContent;
    private TMP_Text _detailDescriptionText;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(this);
            return;
        }

        if (_appStoreLogoSprite != null)
        {
            s_cachedAppStoreLogoSprite = _appStoreLogoSprite;
        }

        EnsureUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void OnStoreOpened()
    {
        EnsureUI();
        SyncConnectRuntimeState();
        ShowStorefrontView();
        RebuildStorefrontList();
    }

    public void RefreshStoreState()
    {
        SyncConnectRuntimeState();

        if (!_uiBuilt || !gameObject.activeInHierarchy)
        {
            return;
        }

        if (_detailView != null && _detailView.activeSelf && !string.IsNullOrEmpty(_selectedDetailAppId))
        {
            AppStoreAppData selected = FindAppById(_selectedDetailAppId);
            if (selected != null && IsAppVisibleInStore(selected))
            {
                RefreshDetailActionUI(selected);
            }
            else
            {
                ShowStorefrontView();
            }
        }

        RebuildStorefrontList();
    }

    public void ResetStoreState()
    {
        StopAllDownloads(resetProgress: true);
        s_runtimeStates.Clear();
        s_installedAppIds.Clear();
        _selectedDetailAppId = null;
        _sortByTopCharts = false;

        if (_uiBuilt && gameObject.activeInHierarchy)
        {
            UpdateFilterChipsUI();
            ShowStorefrontView();
            RebuildStorefrontList();
        }
    }

    public static void ClearPersistedInstalledApps()
    {
        StopAllDownloads(resetProgress: true);
        s_runtimeStates.Clear();
        s_installedAppIds.Clear();
        if (Instance != null)
        {
            Instance.ResetStoreState();
        }
    }

    public static List<string> GetPersistedInstalledAppIds()
    {
        if (UIManager.Instance != null && UIManager.Instance.IsConnectInstalled)
        {
            s_installedAppIds.Add("connect");
        }

        List<string> result = new List<string>(s_installedAppIds);
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    public List<string> GetInstalledAppIds()
    {
        foreach (KeyValuePair<string, AppRuntimeState> kvp in s_runtimeStates)
        {
            if (kvp.Value != null && kvp.Value.isInstalled && !string.IsNullOrWhiteSpace(kvp.Key))
            {
                s_installedAppIds.Add(kvp.Key.Trim());
            }
        }

        SyncConnectRuntimeState();
        return GetPersistedInstalledAppIds();
    }

    public static void SetPersistedInstalledApps(IEnumerable<string> appIds)
    {
        s_installedAppIds.Clear();
        if (appIds == null)
        {
            return;
        }

        foreach (string appId in appIds)
        {
            if (!string.IsNullOrWhiteSpace(appId))
            {
                s_installedAppIds.Add(appId.Trim());
            }
        }
    }

    public void RestoreInstalledApps(IEnumerable<string> appIds)
    {
        StopAllDownloads(resetProgress: true);
        s_runtimeStates.Clear();
        SetPersistedInstalledApps(appIds);

        if (UIManager.Instance != null)
        {
            if (UIManager.Instance.IsConnectInstalled)
            {
                s_installedAppIds.Add("connect");
            }
            else if (s_installedAppIds.Contains("connect"))
            {
                UIManager.Instance.RestoreConnectState(true, true, UIManager.Instance.IsConnectProfileCreated);
            }
        }

        foreach (string appId in s_installedAppIds)
        {
            s_runtimeStates[appId] = new AppRuntimeState
            {
                isInstalled = true,
                isDownloading = false,
                progress = 1f
            };
        }

        RefreshStoreState();
    }

    public bool TryHandleBackButton()
    {
        if (_detailView != null && _detailView.activeSelf)
        {
            ShowStorefrontView();
            RefreshVisibleCardsUI();
            return true;
        }

        return false;
    }

    private List<AppStoreAppData> BuildEffectiveCatalog()
    {
        List<AppStoreAppData> result = new List<AppStoreAppData>();
        Dictionary<string, int> indexById = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        if (_includeBuiltInApps)
        {
            List<AppStoreAppData> builtIns = CreateBuiltInApps();
            for (int i = 0; i < builtIns.Count; i++)
            {
                AppStoreAppData app = builtIns[i];
                if (app == null || string.IsNullOrWhiteSpace(app.appId)) continue;
                indexById[app.appId.Trim()] = result.Count;
                result.Add(app);
            }
        }

        if (_apps != null)
        {
            for (int i = 0; i < _apps.Count; i++)
            {
                AppStoreAppData custom = _apps[i];
                if (custom == null || string.IsNullOrWhiteSpace(custom.appId)) continue;

                string key = custom.appId.Trim();
                if (indexById.TryGetValue(key, out int existingIndex))
                {
                    result[existingIndex] = custom;
                }
                else
                {
                    indexById[key] = result.Count;
                    result.Add(custom);
                }
            }
        }

        return result;
    }

    private List<AppStoreAppData> CreateBuiltInApps()
    {
        return new List<AppStoreAppData>
        {
            new AppStoreAppData
            {
                appId = "connect",
                displayName = "Connect",
                developerName = "Connect Social Ltd.",
                category = "Social",
                ratingLabel = "4.6 / 5",
                sizeLabel = "38 MB",
                downloadsLabel = "5M+",
                shortTagline = "Meet students, post photos, and message friends.",
                fullDescription =
                    "Connect brings students and creators together in one place. " +
                    "Customize your profile, share moments with friends, follow trending posts around school, " +
                    "and chat directly in real time.",
                accentColor = new Color(0.11f, 0.45f, 0.90f, 1f),
                previewCaptions = new[]
                {
                    "Create your custom profile",
                    "Chat with new friends",
                    "Discover school posts"
                },
                isConnectApp = true,
                requireConnectStoryUnlock = true,
                downloadDurationSeconds = 2.5f
            },
            new AppStoreAppData
            {
                appId = "pulse_beats",
                displayName = "PulseBeats",
                developerName = "SoundWave Labs",
                category = "Music & Audio",
                ratingLabel = "4.8 / 5",
                sizeLabel = "29 MB",
                downloadsLabel = "10M+",
                shortTagline = "Lo-fi playlists and indie tracks for studying.",
                fullDescription =
                    "Stream ad-free lo-fi study mixes, indie albums, and offline playlists built " +
                    "for late-night homework sessions and quiet bus rides.",
                accentColor = new Color(0.36f, 0.31f, 0.81f, 1f),
                previewCaptions = new[]
                {
                    "Chill Lo-Fi Mixes",
                    "Offline Listening",
                    "Custom Playlists"
                },
                downloadDurationSeconds = 2.0f,
                openFallbackMonologue = "I don't need to listen to music right now."
            },
            new AppStoreAppData
            {
                appId = "page_turner",
                displayName = "PageTurner",
                developerName = "ChapterOne Studio",
                category = "Books & Reference",
                ratingLabel = "4.7 / 5",
                sizeLabel = "18 MB",
                downloadsLabel = "500K+",
                shortTagline = "Track your reading list and mystery theories.",
                fullDescription =
                    "Keep up with your favorite novels, bookmark key clues, save quotes, " +
                    "and organize chapter notes without risking spoilers.",
                accentColor = new Color(0.06f, 0.54f, 0.48f, 1f),
                previewCaptions = new[]
                {
                    "Reading Tracker",
                    "Chapter Notes",
                    "Spoiler-Free Lists"
                },
                downloadDurationSeconds = 1.8f,
                openFallbackMonologue = "Maybe later, I already remember where I left off in Lost Cause."
            },
            new AppStoreAppData
            {
                appId = "study_spark",
                displayName = "StudySpark",
                developerName = "BrightDesk Apps",
                category = "Education",
                ratingLabel = "4.5 / 5",
                sizeLabel = "24 MB",
                downloadsLabel = "1M+",
                shortTagline = "Smart flashcards, focus timers, and homework notes.",
                fullDescription =
                    "Stay ahead of assignments with customizable Pomodoro focus sessions, " +
                    "flashcard decks for class, and weekly deadline reminders.",
                accentColor = new Color(0.88f, 0.43f, 0.12f, 1f),
                previewCaptions = new[]
                {
                    "Focus Timer",
                    "Smart Flashcards",
                    "Weekly Planner"
                },
                downloadDurationSeconds = 2.0f,
                openFallbackMonologue = "I'll organize my study notes later."
            }
        };
    }

    private bool IsAppVisibleInStore(AppStoreAppData app)
    {
        if (app == null) return false;
        if (!app.requireConnectStoryUnlock) return true;

        return UIManager.Instance != null &&
               (UIManager.Instance.IsConnectDownloadAvailable || UIManager.Instance.IsConnectInstalled);
    }

    private AppStoreAppData FindAppById(string appId)
    {
        if (string.IsNullOrWhiteSpace(appId)) return null;

        List<AppStoreAppData> catalog = BuildEffectiveCatalog();
        for (int i = 0; i < catalog.Count; i++)
        {
            if (string.Equals(catalog[i].appId, appId, StringComparison.OrdinalIgnoreCase))
            {
                return catalog[i];
            }
        }
        return null;
    }

    private AppRuntimeState GetOrCreateState(AppStoreAppData app)
    {
        string key = app.appId.Trim();
        if (!s_runtimeStates.TryGetValue(key, out AppRuntimeState state))
        {
            state = new AppRuntimeState();
            s_runtimeStates[key] = state;
        }

        if (app.isConnectApp)
        {
            bool connectInstalled = (UIManager.Instance != null && UIManager.Instance.IsConnectInstalled) ||
                                    s_installedAppIds.Contains(key);
            state.isInstalled = connectInstalled;
            if (connectInstalled)
            {
                s_installedAppIds.Add(key);
                state.isDownloading = false;
                state.progress = 1f;
            }
        }
        else if (s_installedAppIds.Contains(key))
        {
            state.isInstalled = true;
            state.isDownloading = false;
            state.progress = 1f;
        }

        return state;
    }

    private void SyncConnectRuntimeState()
    {
        if (UIManager.Instance == null) return;

        bool connectInstalled = UIManager.Instance.IsConnectInstalled;
        if (connectInstalled)
        {
            s_installedAppIds.Add("connect");
        }
        else
        {
            s_installedAppIds.Remove("connect");
        }

        if (s_runtimeStates.TryGetValue("connect", out AppRuntimeState connectState))
        {
            connectState.isInstalled = connectInstalled;
            if (connectInstalled)
            {
                connectState.isDownloading = false;
                connectState.progress = 1f;
            }
        }
    }

    private Sprite ResolveAppIcon(AppStoreAppData app)
    {
        if (app == null) return null;
        if (app.iconSprite != null) return app.iconSprite;

        if (!string.IsNullOrWhiteSpace(app.iconResourcePath))
        {
            Sprite loaded = MessagesUI.LoadSprite(app.iconResourcePath);
            if (loaded != null) return loaded;
        }

        if (app.isConnectApp)
        {
            if (_connectIconOverride != null) return _connectIconOverride;

            PhoneStateMachine phoneState = GetComponentInParent<PhoneStateMachine>();
            Sprite tierIcon = phoneState != null ? phoneState.GetConnectAppIcon() : null;
            if (tierIcon != null) return tierIcon;

            Sprite neutral = MessagesUI.LoadSprite("Sprites/Phone/Reputation/Neutral.png");
            if (neutral != null) return neutral;

            return MessagesUI.LoadSprite("Sprites/Phone/System/ConenctSocialMedia.png");
        }

        return null;
    }

    private void OnActionClicked(AppStoreAppData app)
    {
        if (app == null) return;

        AppRuntimeState state = GetOrCreateState(app);
        if (state.isDownloading)
        {
            return;
        }

        if (state.isInstalled)
        {
            OpenInstalledApp(app);
            return;
        }

        if (_appStoreLogoSprite != null)
        {
            s_cachedAppStoreLogoSprite = _appStoreLogoSprite;
        }

        BackgroundDownloadHost host = EnsureBackgroundDownloadHost();
        state.downloadCoroutine = host.StartCoroutine(DownloadAppRoutine(app, state));
    }

    private static IEnumerator DownloadAppRoutine(AppStoreAppData app, AppRuntimeState state)
    {
        state.isDownloading = true;
        state.progress = 0f;
        NotifyLiveProgressUI(app, state);

        float duration = Mathf.Max(0.5f, app.downloadDurationSeconds);
        DownloadProgressCurve progressCurve = DownloadProgressCurve.CreateRandom();
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float linear = Mathf.Clamp01(elapsed / duration);
            float curved = progressCurve.Evaluate(linear);

            state.progress = Mathf.Clamp01(Mathf.Max(state.progress, curved));
            NotifyLiveProgressUI(app, state);
            yield return null;
        }

        state.progress = 1f;
        state.isDownloading = false;
        state.isInstalled = true;
        state.downloadCoroutine = null;

        if (!string.IsNullOrWhiteSpace(app.appId))
        {
            s_installedAppIds.Add(app.appId.Trim());
        }

        if (app.isConnectApp)
        {
            UIManager.Instance?.CompleteConnectDownload();
        }

        if (!string.IsNullOrWhiteSpace(app.onInstalledEvent) && EventBus.Instance != null)
        {
            EventBus.Instance.Publish(app.onInstalledEvent);
        }

        NotifyAppDownloadComplete(app);
        NotifyLiveProgressUI(app, state);
        SaveManager.Instance?.RequestDeferredAutoSave();
    }

    private static void NotifyLiveProgressUI(AppStoreAppData app, AppRuntimeState state)
    {
        if (Instance != null && Instance.gameObject.activeInHierarchy)
        {
            Instance.UpdateAppProgressUI(app, state);
        }
    }

    private static Sprite ResolveAppStoreNotificationIcon()
    {
        if (Instance != null && Instance._appStoreLogoSprite != null)
        {
            s_cachedAppStoreLogoSprite = Instance._appStoreLogoSprite;
            return s_cachedAppStoreLogoSprite;
        }

        if (s_cachedAppStoreLogoSprite != null)
        {
            return s_cachedAppStoreLogoSprite;
        }

        s_cachedAppStoreLogoSprite = MessagesUI.LoadSprite("Sprites/Phone/System/App-Store.png");
        return s_cachedAppStoreLogoSprite;
    }

    public static string BuildDownloadCompleteNotificationMessage(AppStoreAppData app)
    {
        if (app == null)
        {
            return "Download Complete: App";
        }

        string appName = !string.IsNullOrWhiteSpace(app.displayName)
            ? app.displayName.Trim()
            : (!string.IsNullOrWhiteSpace(app.appId) ? app.appId.Trim() : "App");
        return $"Download Complete: {appName}";
    }

    private static void NotifyAppDownloadComplete(AppStoreAppData app)
    {
        string message = BuildDownloadCompleteNotificationMessage(app);
        Sprite storeIcon = ResolveAppStoreNotificationIcon();

        if (PhoneNotificationController.Instance != null)
        {
            PhoneNotificationController.Instance.ShowNotification(PhoneApp.AppStore, message, storeIcon);
        }
        else if (EventBus.Instance != null)
        {
            EventBus.Instance.Publish(GameEvents.ShowPhoneNotification, new NotificationData("App Store", message, storeIcon));
        }
    }

    internal readonly struct DownloadProgressCurve
    {
        private enum SegmentKind
        {
            Normal,
            Burst,
            Stall
        }

        private enum SegmentEasing
        {
            EaseInQuad,
            EaseOutQuad,
            SmoothStep,
            EaseOutCubic
        }

        private readonly float[] _timeKnots;
        private readonly float[] _progressKnots;
        private readonly SegmentEasing[] _easings;

        private DownloadProgressCurve(float[] timeKnots, float[] progressKnots, SegmentEasing[] easings)
        {
            _timeKnots = timeKnots;
            _progressKnots = progressKnots;
            _easings = easings;
        }

        public static DownloadProgressCurve CreateRandom()
        {
            return Create(
                (min, max) => UnityEngine.Random.Range(min, max),
                (minInclusive, maxExclusive) => UnityEngine.Random.Range(minInclusive, maxExclusive));
        }

        public static DownloadProgressCurve CreateRandom(System.Random rng)
        {
            if (rng == null)
            {
                return CreateRandom();
            }

            return Create(
                (min, max) => min + (float)rng.NextDouble() * (max - min),
                (minInclusive, maxExclusive) => rng.Next(minInclusive, maxExclusive));
        }

        private static DownloadProgressCurve Create(
            Func<float, float, float> nextFloat,
            Func<int, int, int> nextInt)
        {
            int segmentCount = nextInt(6, 9);
            SegmentKind[] kinds = new SegmentKind[segmentCount];

            // Keep start responsive and final stretch crisp (never stall on first or last segment)
            kinds[0] = nextFloat(0f, 1f) < 0.45f ? SegmentKind.Burst : SegmentKind.Normal;
            kinds[segmentCount - 1] = nextFloat(0f, 1f) < 0.50f ? SegmentKind.Burst : SegmentKind.Normal;

            int middleCount = segmentCount - 2;
            int stallCount = nextFloat(0f, 1f) < 0.65f ? 2 : 1;
            int burstCount = (middleCount - stallCount >= 2 && nextFloat(0f, 1f) < 0.55f) ? 2 : 1;

            SegmentKind[] middle = new SegmentKind[middleCount];
            int writeIdx = 0;
            for (int i = 0; i < stallCount; i++) middle[writeIdx++] = SegmentKind.Stall;
            for (int i = 0; i < burstCount; i++) middle[writeIdx++] = SegmentKind.Burst;
            while (writeIdx < middleCount) middle[writeIdx++] = SegmentKind.Normal;

            // Shuffle middle phases without allowing back-to-back stalls
            bool validOrder = false;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                for (int i = middleCount - 1; i > 0; i--)
                {
                    int j = nextInt(0, i + 1);
                    SegmentKind tmp = middle[i];
                    middle[i] = middle[j];
                    middle[j] = tmp;
                }

                validOrder = true;
                for (int i = 0; i < middleCount - 1; i++)
                {
                    if (middle[i] == SegmentKind.Stall && middle[i + 1] == SegmentKind.Stall)
                    {
                        validOrder = false;
                        break;
                    }
                }

                if (validOrder) break;
            }

            if (!validOrder)
            {
                for (int i = 0; i < middleCount; i++) middle[i] = SegmentKind.Normal;
                middle[0] = SegmentKind.Stall;
                if (stallCount >= 2 && middleCount >= 3) middle[2] = SegmentKind.Stall;
                int remainingBursts = burstCount;
                for (int i = 0; i < middleCount && remainingBursts > 0; i++)
                {
                    if (middle[i] != SegmentKind.Stall)
                    {
                        middle[i] = SegmentKind.Burst;
                        remainingBursts--;
                    }
                }
            }

            for (int i = 0; i < middleCount; i++)
            {
                kinds[i + 1] = middle[i];
            }

            float[] dtWeights = new float[segmentCount];
            float[] dpWeights = new float[segmentCount];
            SegmentEasing[] easings = new SegmentEasing[segmentCount];

            for (int i = 0; i < segmentCount; i++)
            {
                switch (kinds[i])
                {
                    case SegmentKind.Stall:
                        dtWeights[i] = nextFloat(0.60f, 1.05f);
                        dpWeights[i] = nextFloat(0f, 1f) < 0.40f ? 0f : nextFloat(0.01f, 0.06f);
                        easings[i] = SegmentEasing.SmoothStep;
                        break;

                    case SegmentKind.Burst:
                        dtWeights[i] = nextFloat(0.35f, 0.75f);
                        dpWeights[i] = nextFloat(1.80f, 3.40f);
                        easings[i] = (i == segmentCount - 1)
                            ? (nextFloat(0f, 1f) < 0.50f ? SegmentEasing.EaseInQuad : SegmentEasing.SmoothStep)
                            : (SegmentEasing)nextInt(0, 4);
                        break;

                    default:
                        dtWeights[i] = nextFloat(0.65f, 1.25f);
                        dpWeights[i] = nextFloat(0.45f, 1.35f);
                        easings[i] = (i == segmentCount - 1)
                            ? (nextFloat(0f, 1f) < 0.50f ? SegmentEasing.EaseInQuad : SegmentEasing.SmoothStep)
                            : (SegmentEasing)nextInt(0, 4);
                        break;
                }
            }

            float otherAfterFirst = 0f;
            for (int i = 1; i < segmentCount; i++) otherAfterFirst += dpWeights[i];
            if (dpWeights[0] < otherAfterFirst * 0.06f)
            {
                dpWeights[0] = otherAfterFirst * 0.06f;
            }

            float otherBeforeLast = 0f;
            for (int i = 0; i < segmentCount - 1; i++) otherBeforeLast += dpWeights[i];
            if (dpWeights[segmentCount - 1] < otherBeforeLast * 0.10f)
            {
                dpWeights[segmentCount - 1] = otherBeforeLast * 0.10f;
            }

            float totalDt = 0f;
            float totalDp = 0f;
            for (int i = 0; i < segmentCount; i++)
            {
                totalDt += dtWeights[i];
                totalDp += dpWeights[i];
            }

            float[] timeKnots = new float[segmentCount + 1];
            float[] progressKnots = new float[segmentCount + 1];
            timeKnots[0] = 0f;
            progressKnots[0] = 0f;

            float accumT = 0f;
            float accumP = 0f;
            for (int i = 0; i < segmentCount; i++)
            {
                accumT += dtWeights[i] / totalDt;
                accumP += dpWeights[i] / totalDp;
                timeKnots[i + 1] = accumT;
                progressKnots[i + 1] = accumP;
            }

            timeKnots[segmentCount] = 1f;
            progressKnots[segmentCount] = 1f;

            return new DownloadProgressCurve(timeKnots, progressKnots, easings);
        }

        public float Evaluate(float normalizedTime)
        {
            if (_timeKnots == null || _progressKnots == null || _easings == null || _easings.Length == 0)
            {
                return Mathf.Clamp01(normalizedTime);
            }

            if (normalizedTime <= 0f) return 0f;
            if (normalizedTime >= 1f) return 1f;

            int segmentCount = _easings.Length;
            int seg = segmentCount - 1;
            for (int i = 0; i < segmentCount; i++)
            {
                if (normalizedTime <= _timeKnots[i + 1])
                {
                    seg = i;
                    break;
                }
            }

            float t0 = _timeKnots[seg];
            float t1 = _timeKnots[seg + 1];
            float span = t1 - t0;
            float localT = span > 1e-6f ? Mathf.Clamp01((normalizedTime - t0) / span) : 1f;
            float eased = ApplyEasing(localT, _easings[seg]);

            return Mathf.Clamp01(Mathf.Lerp(_progressKnots[seg], _progressKnots[seg + 1], eased));
        }

        private static float ApplyEasing(float u, SegmentEasing easing)
        {
            u = Mathf.Clamp01(u);
            switch (easing)
            {
                case SegmentEasing.EaseInQuad:
                    return u * u;
                case SegmentEasing.EaseOutQuad:
                    float inv2 = 1f - u;
                    return 1f - inv2 * inv2;
                case SegmentEasing.EaseOutCubic:
                    float inv3 = 1f - u;
                    return 1f - inv3 * inv3 * inv3;
                default:
                    return u * u * (3f - 2f * u);
            }
        }
    }

    private void OpenInstalledApp(AppStoreAppData app)
    {
        if (app == null) return;

        if (!string.IsNullOrWhiteSpace(app.onOpenedEvent) && EventBus.Instance != null)
        {
            EventBus.Instance.Publish(app.onOpenedEvent);
        }

        if (app.isConnectApp)
        {
            UIManager.Instance?.OpenConnectApp();
            return;
        }

        if (!string.IsNullOrWhiteSpace(app.openFallbackMonologue) && DialogueManager.Instance != null)
        {
            DialogueManager.Instance.ShowInnerMonologue(app.openFallbackMonologue);
        }
    }

    private static void StopAllDownloads(bool resetProgress)
    {
        foreach (AppRuntimeState state in s_runtimeStates.Values)
        {
            if (state.downloadCoroutine != null)
            {
                if (s_downloadHost != null)
                {
                    s_downloadHost.StopCoroutine(state.downloadCoroutine);
                }
                state.downloadCoroutine = null;
            }

            if (resetProgress && state.isDownloading)
            {
                state.isDownloading = false;
                state.progress = 0f;
            }
        }
    }

    private void UpdateAppProgressUI(AppStoreAppData app, AppRuntimeState state)
    {
        if (app == null) return;

        if (_cardViews.TryGetValue(app.appId.Trim(), out CardViewRefs card))
        {
            ApplyStateToCardUI(card, state);
        }

        if (_detailView != null &&
            _detailView.activeSelf &&
            string.Equals(_selectedDetailAppId, app.appId, StringComparison.OrdinalIgnoreCase))
        {
            RefreshDetailActionUI(app);
        }
    }

}

internal static class TextAlignmentAnchorExtensions
{
    public static TextAnchor ToTextAnchor(this TextAlignmentOptions _) => TextAnchor.MiddleLeft;
}
