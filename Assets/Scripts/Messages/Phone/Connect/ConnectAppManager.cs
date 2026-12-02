using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class ConnectAppManager : MonoBehaviour
{
    public static ConnectAppManager Instance { get; private set; }

    public static bool IsNavigationTutorialActive =>
        Instance != null &&
        Instance._navTutorialActive &&
        Instance._navTutorialOverlay != null &&
        Instance._navTutorialOverlay.activeInHierarchy;

    private static readonly Color ScreenBgLight = new Color(0.985f, 0.985f, 0.992f, 1f);
    private static readonly Color CardWhite = new Color(1f, 1f, 1f, 1f);
    private static readonly Color CardSurfaceSoft = new Color(0.953f, 0.957f, 0.976f, 1f);
    private static readonly Color InkDark = new Color(0.086f, 0.086f, 0.118f, 1f);
    private static readonly Color MutedSlate = new Color(0.392f, 0.408f, 0.471f, 1f);
    private static readonly Color BorderDark = new Color(0.118f, 0.118f, 0.157f, 1f);
    private static readonly Color BorderSoft = new Color(0.847f, 0.859f, 0.902f, 1f);
    private static readonly Color AccentPink = new Color(0.886f, 0.212f, 0.459f, 1f);
    private static readonly Color AccentPlum = new Color(0.455f, 0.145f, 0.467f, 1f);
    private static readonly Color NavBarBg = new Color(0.098f, 0.067f, 0.145f, 0.97f);
    private static readonly Color NavPillActive = new Color(0.886f, 0.212f, 0.459f, 0.22f);
    private static readonly Color NavInactiveTint = new Color(0.706f, 0.663f, 0.784f, 1f);
    private static readonly Color TopHeaderBg = new Color(0.165f, 0.071f, 0.196f, 0.92f);
    private static readonly Color ErrorRed = new Color(0.839f, 0.149f, 0.239f, 1f);
    private static readonly Color RealNameFill = new Color(0.914f, 0.957f, 0.996f, 1f);

    private static readonly Vector2 ConnectBottomNavPosition = new Vector2(0f, -376f);
    private static readonly Vector2 ConnectBottomNavSize = new Vector2(456f, 64f);
    private static readonly Vector2 ConnectContactsPosition = new Vector2(0f, -4f);
    private static readonly Vector2 ConnectContactsSize = new Vector2(460f, 668f);

    public const string ProfilePhotoIsPersonalVar = "Connect_ProfilePhotoIsPersonal";
    public const string SharedOrPostedPersonalPhotoVar = "Player_SharedOrPostedPersonalPhoto";
    public const string Day2CommentsViewedVar = "D2_PostCommentsViewed";
    public const string NavigationTutorialCompletedVar = "Connect_NavTutorialCompleted";

    private static ConnectProfileData s_profileData = new ConnectProfileData();
    private static readonly List<ConnectPostData> s_posts = new List<ConnectPostData>();
    private static string s_focusedCommentsPostId = string.Empty;
    private static ConnectTab s_activeTab = ConnectTab.Messages;
    private static bool s_staticSubscriptionsBound;
    private static readonly List<KeyValuePair<string, Action>> s_eventSubscriptions = new List<KeyValuePair<string, Action>>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticRuntimeState()
    {
        ClearEventSubscriptions();
        s_profileData = new ConnectProfileData();
        s_posts.Clear();
        s_focusedCommentsPostId = string.Empty;
        s_activeTab = ConnectTab.Messages;
        s_staticSubscriptionsBound = false;
        Instance = null;
    }

    [Header("Data-Driven Post Catalog (Optional Overrides / Extensions)")]
    [Tooltip("Additional or overriding protagonist posts triggered automatically by EventBus events.")]
    [SerializeField] private List<ConnectPostCatalogEntry> _customPostCatalog = new List<ConnectPostCatalogEntry>();

    [Header("Avatar Options (Optional Inspector Overrides)")]
    [SerializeField] private Sprite _anonymousAvatarSprite;
    [SerializeField] private Sprite _bookwormAvatarSprite;
    [SerializeField] private Sprite _casualSelfieSprite;
    [SerializeField] private Sprite _personalSelfieSprite;

    [Header("Create Profile UI & Texts")]
    [SerializeField] private Sprite _cameraPickerSprite;
    [SerializeField] private string _avatarHoverTooltipText = "Choose profile picture";
    [SerializeField] private string _requiredFieldsErrorMessage = "* Please fill in all required fields marked with *.";

    [Header("Profile Typography")]
    [SerializeField] private float _profileDisplayNameFontSize = 24f;
    [SerializeField] private float _profileHandleFontSize = 17f;
    [SerializeField] private float _profileStatValueFontSize = 22f;
    [SerializeField] private float _profileStatLabelFontSize = 15f;
    [SerializeField] private float _profileDetailsFontSize = 16f;
    [SerializeField] private float _profileBioFontSize = 18f;
    [SerializeField] private float _profilePostsHeaderFontSize = 17f;
    [SerializeField] private float _profileEmptyPostsFontSize = 18f;
    [SerializeField] private float _postAuthorFontSize = 18f;
    [SerializeField] private float _postLocationTagFontSize = 15f;
    [SerializeField] private float _postTimestampFontSize = 14.5f;
    [SerializeField] private float _postCaptionFontSize = 17.5f;
    [SerializeField] private float _postMetricFontSize = 15.5f;
    [SerializeField] private float _postCommentFontSize = 15.5f;

    private PhoneStateMachine _phoneStateMachine;
    private TMP_FontAsset _sharedFont;
    private bool _uiBuilt;
    private bool _unreadListenerBound;

    // Cached original ContactsScreen rect so classic Messages SMS is never shifted
    private bool _cachedContactsDefaultRect;
    private Vector2 _defaultContactsAnchoredPos;
    private Vector2 _defaultContactsSizeDelta;

    private Sprite _roundedCardSprite;
    private Sprite _roundedPillSprite;
    private Sprite _circleFillSprite;
    private Sprite _anonIconSprite;
    private Sprite _bookIconSprite;
    private Sprite _cameraIconProceduralSprite;
    private Sprite _messagesTabSprite;
    private Sprite _profileTabSprite;
    private Sprite _heartSprite;
    private Sprite _commentSprite;

    private struct RequiredFieldBinding
    {
        public TMP_InputField input;
        public UnityEngine.UI.Outline outline;
    }

    private GameObject _createProfileView;
    private RectTransform _avatarPreviewRingRect;
    private Image _cameraIconImage;
    private GameObject _avatarHoverTooltip;
    private TMP_Text _avatarHoverTooltipLabel;
    private bool _hasSelectedProfilePhoto;
    private string _selectedAvatarImagePath = string.Empty;
    private Sprite _selectedAvatarSprite;
    private bool _selectedPhotoIsPersonal;
    private int _selectedAvatarIndex;
    private TMP_InputField _nameInput;
    private UnityEngine.UI.Outline _nameInputOutline;
    private Button _useRealNameButton;
    private Image _useRealNameButtonImage;
    private TMP_InputField _firstNameInput;
    private TMP_InputField _bioInput;
    private Toggle _locationToggle;
    private Image _locationToggleTrack;
    private RectTransform _locationToggleKnob;
    private TMP_Text _validationErrorText;
    private Button _doneButton;
    private bool _usedRealName;
    private bool _suppressNameChangedCallback;
    private readonly List<RequiredFieldBinding> _requiredFields = new List<RequiredFieldBinding>();

    private GameObject _mainConnectView;
    private GameObject _topHeaderBar;
    private Image _topHeaderLogoImage;
    private TMP_Text _topHeaderContextPillText;

    private GameObject _emptyInboxPanel;
    private GameObject _profileView;
    private ScrollRect _profileScrollRect;
    private RectTransform _profileContentRoot;

    // Persistent Bottom Tab Bar (created under PhoneStateMachine so it persists in both Connect inbox/profile & Connect DMs)
    private GameObject _bottomNavBar;
    private Button _messagesTabButton;
    private Image _messagesTabBg;
    private Image _messagesTabAccent;
    private Image _messagesTabIcon;
    private TMP_Text _messagesTabLabel;

    private Button _profileTabButton;
    private Image _profileTabBg;
    private Image _profileTabAccent;
    private Image _profileTabIcon;
    private TMP_Text _profileTabLabel;
    private UnityEngine.UI.Outline _bottomNavOutline;
    private Color _defaultBottomNavOutlineColor = new Color(0.28f, 0.21f, 0.39f, 1f);

    // Post-profile-creation Connect navigation mini-tutorial
    private GameObject _navTutorialOverlay;
    private RectTransform _navTutorialCardRect;
    private TMP_Text _navTutorialStepBadgeText;
    private TMP_Text _navTutorialTitleText;
    private TMP_Text _navTutorialBodyText;
    private GameObject _navTutorialChipContainer;
    private TMP_Text _navTutorialChipText;
    private TMP_Text _navTutorialPointerText;
    private Button _navTutorialBackButton;
    private Button _navTutorialNextButton;
    private TMP_Text _navTutorialNextButtonLabel;
    private Button _navTutorialSkipButton;
    private bool _navTutorialActive;
    private int _navTutorialStep;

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

        _phoneStateMachine = GetComponentInParent<PhoneStateMachine>();
        EnsureStaticStorySubscriptions();
        EnsureUnreadListener(subscribe: true);
        EnsureUI();
    }

    private void OnEnable()
    {
        if (Instance == null)
        {
            Instance = this;
        }

        _phoneStateMachine = _phoneStateMachine != null ? _phoneStateMachine : GetComponentInParent<PhoneStateMachine>();
        EnsureStaticStorySubscriptions();
        EnsureUnreadListener(subscribe: true);
    }

    private void OnDestroy()
    {
        EnsureUnreadListener(subscribe: false);
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void SelectInitialTabOnOpen(bool preferMessagesIfUnread = true)
    {
        if (_navTutorialActive)
        {
            return;
        }

        if (preferMessagesIfUnread && MessagesManager.Instance != null &&
            MessagesManager.Instance.GetChannelUnreadCount(MessagingChannel.Connect) > 0)
        {
            s_activeTab = ConnectTab.Messages;
        }
    }

    public void SelectTab(ConnectTab tab)
    {
        if (_navTutorialActive)
        {
            return;
        }

        s_activeTab = tab;
        ClearFocusedCommentsAndHandleClose();

        if (_phoneStateMachine != null && _phoneStateMachine.GetCurrentState() != PhoneState.CONNECT)
        {
            _phoneStateMachine.ChangeState((int)PhoneState.CONNECT);
            return;
        }

        RenderCurrentState();
    }

    public void OnConnectOpened()
    {
        EnsureUI();
        BindCatalogTriggers();
        SyncStateWithStoryProgression();
        RenderCurrentState();
    }

    public void OnConnectExited(PhoneState nextState)
    {
        if (_navTutorialActive)
        {
            HideNavigationTutorialVisuals();
        }

        if (_createProfileView != null) _createProfileView.SetActive(false);
        if (_mainConnectView != null) _mainConnectView.SetActive(false);
        if (_profileView != null) _profileView.SetActive(false);
        if (_emptyInboxPanel != null) _emptyInboxPanel.SetActive(false);

        if (nextState != PhoneState.CONNECT)
        {
            ClearFocusedCommentsAndHandleClose();
        }

        if (nextState != PhoneState.CONNECT && _phoneStateMachine != null)
        {
            GameObject contactsTab = _phoneStateMachine.GetContactsTab();
            if (contactsTab != null && nextState != PhoneState.CONTACTS)
            {
                contactsTab.SetActive(false);
            }

            RestoreContactsDefaultRect();
        }

        SyncChromeVisibility(nextState);
    }

    public void SyncChromeVisibility(PhoneState phoneState)
    {
        bool profileCreated = UIManager.Instance != null && UIManager.Instance.IsConnectProfileCreated;
        bool showBottomNav = profileCreated && phoneState == PhoneState.CONNECT;

        SetBottomNavVisible(showBottomNav);

        if (!showBottomNav && phoneState != PhoneState.CONNECT)
        {
            RestoreContactsDefaultRect();
        }
    }

    public bool TryHandleBackButton()
    {
        if (_navTutorialActive)
        {
            if (_navTutorialStep > 0)
            {
                ShowNavigationTutorialStep(_navTutorialStep - 1);
            }
            return true;
        }

        if (s_activeTab == ConnectTab.Profile && !string.IsNullOrEmpty(s_focusedCommentsPostId))
        {
            ClearFocusedCommentsAndHandleClose();
            RenderCurrentState();
            return true;
        }

        return false;
    }

    public void RefreshMessagesEmptyState()
    {
        if (_phoneStateMachine == null || _phoneStateMachine.GetCurrentState() != PhoneState.CONNECT)
        {
            return;
        }

        bool profileCreated = UIManager.Instance != null && UIManager.Instance.IsConnectProfileCreated;
        if (!profileCreated || s_activeTab != ConnectTab.Messages)
        {
            if (_emptyInboxPanel != null) _emptyInboxPanel.SetActive(false);
            return;
        }

        MessagesUI ui = MessagesManager.Instance?.GetMessagesUI();
        int visibleCount = ui != null ? ui.GetVisibleContactCount() : 0;
        if (_emptyInboxPanel != null)
        {
            _emptyInboxPanel.SetActive(visibleCount == 0);
        }
    }

    private void RefreshActiveViewsIfVisible()
    {
        UpdateBottomNavUnreadBadge();

        if (_phoneStateMachine != null && _phoneStateMachine.GetCurrentState() == PhoneState.CONNECT && gameObject.activeInHierarchy)
        {
            RenderCurrentState();
        }
    }

    private void RenderCurrentState()
    {
        EnsureUI();

        bool profileCreated = UIManager.Instance != null && UIManager.Instance.IsConnectProfileCreated;
        if (!profileCreated)
        {
            RestoreContactsDefaultRect();
            if (_createProfileView != null) _createProfileView.SetActive(true);
            if (_mainConnectView != null) _mainConnectView.SetActive(false);
            if (_emptyInboxPanel != null) _emptyInboxPanel.SetActive(false);
            if (_profileView != null) _profileView.SetActive(false);

            GameObject contactsTab = _phoneStateMachine != null ? _phoneStateMachine.GetContactsTab() : null;
            if (contactsTab != null) contactsTab.SetActive(false);

            SetBottomNavVisible(false);
            HideNavigationTutorialVisuals();
            ClearValidationError();
            UpdateAvatarPreviewUI();
            UpdateUseRealNameButtonVisual();
            return;
        }

        if (_createProfileView != null) _createProfileView.SetActive(false);
        if (_mainConnectView != null) _mainConnectView.SetActive(true);

        UpdateTopHeaderChrome();
        SetBottomNavVisible(true);
        UpdateBottomNavTabVisuals();
        UpdateBottomNavUnreadBadge();

        GameObject phoneContactsTab = _phoneStateMachine != null ? _phoneStateMachine.GetContactsTab() : null;
        MessagesUI messagesUI = MessagesManager.Instance?.GetMessagesUI();

        if (s_activeTab == ConnectTab.Messages)
        {
            if (_profileView != null) _profileView.SetActive(false);

            if (phoneContactsTab != null)
            {
                ApplyConnectContactsRect(phoneContactsTab);
                phoneContactsTab.SetActive(true);
            }

            if (MessagesManager.Instance != null && MessagesManager.Instance.GetMessagingChannel() != MessagingChannel.Connect)
            {
                MessagesManager.Instance.SetMessagingChannel(MessagingChannel.Connect);
            }
            else
            {
                messagesUI?.RefreshContacts();
            }

            RefreshMessagesEmptyState();
        }
        else
        {
            if (_emptyInboxPanel != null) _emptyInboxPanel.SetActive(false);
            if (phoneContactsTab != null) phoneContactsTab.SetActive(false);
            if (_profileView != null) _profileView.SetActive(true);

            RebuildProfileAndPostsFeed();
        }

        SyncNavigationTutorialOverlayVisibility();
    }

    private void ApplyConnectContactsRect(GameObject contactsTab)
    {
        if (contactsTab == null || !(contactsTab.transform is RectTransform contactsRect))
        {
            return;
        }

        if (!_cachedContactsDefaultRect)
        {
            _defaultContactsAnchoredPos = contactsRect.anchoredPosition;
            _defaultContactsSizeDelta = contactsRect.sizeDelta;
            _cachedContactsDefaultRect = true;
        }

        contactsRect.anchoredPosition = ConnectContactsPosition;
        contactsRect.sizeDelta = ConnectContactsSize;
    }

    private void RestoreContactsDefaultRect()
    {
        if (!_cachedContactsDefaultRect || _phoneStateMachine == null)
        {
            return;
        }

        GameObject contactsTab = _phoneStateMachine.GetContactsTab();
        if (contactsTab != null && contactsTab.transform is RectTransform contactsRect)
        {
            contactsRect.anchoredPosition = _defaultContactsAnchoredPos;
            contactsRect.sizeDelta = _defaultContactsSizeDelta;
        }
    }

    private void SetBottomNavVisible(bool visible)
    {
        if (_bottomNavBar != null && _bottomNavBar.activeSelf != visible)
        {
            _bottomNavBar.SetActive(visible);
        }

        if (visible)
        {
            UpdateBottomNavTabVisuals();
            UpdateBottomNavUnreadBadge();
        }
    }

    private void EnsureUI()
    {
        if (_uiBuilt)
        {
            return;
        }
        _uiBuilt = true;

        _phoneStateMachine = _phoneStateMachine != null ? _phoneStateMachine : GetComponentInParent<PhoneStateMachine>();
        _sharedFont = _phoneStateMachine?.GetComponentInChildren<TextMeshProUGUI>(true)?.font;
        if (_sharedFont == null)
        {
            _sharedFont = TMP_Settings.defaultFontAsset;
        }

        BuildCreateProfileView();
        BuildMainConnectView();
    }

    private void EnsureUnreadListener(bool subscribe)
    {
        if (subscribe && !_unreadListenerBound)
        {
            MessagesManager.OnUnreadCountsChanged += OnUnreadCountsChangedHandler;
            _unreadListenerBound = true;
        }
        else if (!subscribe && _unreadListenerBound)
        {
            MessagesManager.OnUnreadCountsChanged -= OnUnreadCountsChangedHandler;
            _unreadListenerBound = false;
        }
    }

    private void OnUnreadCountsChangedHandler()
    {
        UpdateBottomNavUnreadBadge();
    }

    private Sprite ResolveProfileAvatarSprite(ConnectProfileData profile)
    {
        if (profile != null && !string.IsNullOrWhiteSpace(profile.avatarImagePath))
        {
            GalleryManager gallery = GalleryManager.Instance != null
                ? GalleryManager.Instance
                : (_phoneStateMachine != null && _phoneStateMachine.GetGalleryTab() != null
                    ? _phoneStateMachine.GetGalleryTab().GetComponentInChildren<GalleryManager>(true)
                    : FindAnyObjectByType<GalleryManager>(FindObjectsInactive.Include));

            if (gallery != null)
            {
                Sprite gallerySprite = gallery.FindPhotoSpriteByKey(profile.avatarImagePath);
                if (gallerySprite != null) return gallerySprite;
            }

            if (profile.avatarImagePath.IndexOf("BookwormAvatar", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return _bookwormAvatarSprite != null ? _bookwormAvatarSprite : GetBookAvatarSprite();
            }

            Sprite loaded = MessagesUI.LoadSprite(profile.avatarImagePath);
            if (loaded != null) return loaded;
        }

        return ResolveAvatarSprite(profile != null ? profile.avatarIndex : 0);
    }

    private Sprite ResolveAvatarSprite(int avatarIndex)
    {
        MessagesUI ui = MessagesManager.Instance?.GetMessagesUI();
        switch (avatarIndex)
        {
            case 1:
                if (_bookwormAvatarSprite != null) return _bookwormAvatarSprite;
                return GetBookAvatarSprite();
            case 2:
                if (_casualSelfieSprite != null) return _casualSelfieSprite;
                if (ui != null && ui.GetLunaNormalSelfieSprite() != null) return ui.GetLunaNormalSelfieSprite();
                return MessagesUI.LoadSprite("Sprites/Phone/Gallery/LunaNormalSelfie1.png");
            case 3:
                if (_personalSelfieSprite != null) return _personalSelfieSprite;
                if (ui != null && ui.GetLunaFlirtSelfieSprite() != null) return ui.GetLunaFlirtSelfieSprite();
                return MessagesUI.LoadSprite("Sprites/Phone/Gallery/LunaFlirtSelfie1.png");
            default:
                if (_anonymousAvatarSprite != null) return _anonymousAvatarSprite;
                if (ui != null && ui.GetDefaultAvatarSprite() != null) return ui.GetDefaultAvatarSprite();
                return GetAnonAvatarSprite();
        }
    }

    private Sprite ResolvePostSprite(ConnectPostData post)
    {
        if (post == null || string.IsNullOrWhiteSpace(post.imageKey))
        {
            return null;
        }

        MessagesUI ui = MessagesManager.Instance?.GetMessagesUI();
        if (string.Equals(post.imageKey, "luna_normal_selfie", StringComparison.OrdinalIgnoreCase))
        {
            return (ui != null ? ui.GetLunaNormalSelfieSprite() : null) ??
                   MessagesUI.LoadSprite("Sprites/Phone/Gallery/LunaNormalSelfie1.png");
        }

        if (string.Equals(post.imageKey, "luna_flirt_selfie", StringComparison.OrdinalIgnoreCase))
        {
            return (ui != null ? ui.GetLunaFlirtSelfieSprite() : null) ??
                   MessagesUI.LoadSprite("Sprites/Phone/Gallery/LunaFlirtSelfie1.png");
        }

        return MessagesUI.LoadSprite(post.imageKey);
    }

    private static string GetPrivacyStatusLabel(ConnectProfileData profile)
    {
        if (profile == null) return "Public";
        if (profile.isPrivateAccount) return "Private Account";
        return profile.resolvedPrivacyRoute switch
        {
            0 => "Protected Identity",
            2 => "Public - Full Info",
            _ => "Public - Partial Info"
        };
    }

    private static int ComputeFollowerCount(ConnectProfileData profile, int postCount)
    {
        int baseFollowers = profile.resolvedPrivacyRoute switch
        {
            0 => 14,
            2 => 68,
            _ => 31
        };

        if (profile.isPrivateAccount)
        {
            baseFollowers = Mathf.Min(baseFollowers, 19);
        }

        return baseFollowers + postCount * 6;
    }

    private static string FormatHandle(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return "@user";
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder(rawName.Length + 1);
        sb.Append('@');
        for (int i = 0; i < rawName.Length; i++)
        {
            char c = rawName[i];
            if (char.IsLetterOrDigit(c) || c == '_' || c == '.')
            {
                sb.Append(char.ToLowerInvariant(c));
            }
            else if (c == ' ')
            {
                sb.Append('_');
            }
        }

        return sb.Length > 1 ? sb.ToString() : "@user";
    }

    private TMP_Text CreateText(string name, Transform parent, string content, float fontSize, FontStyles style, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.layer = gameObject.layer;
        go.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        if (_sharedFont != null) tmp.font = _sharedFont;
        return tmp;
    }

    private static void StretchRect(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static void DisableNavigation(Button button)
    {
        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;
    }

    private Sprite GetRoundedCardSprite()
    {
        if (_roundedCardSprite == null)
        {
            _roundedCardSprite = BuildRoundedRectSprite(32, 9);
        }
        return _roundedCardSprite;
    }

    private Sprite GetRoundedPillSprite()
    {
        if (_roundedPillSprite == null)
        {
            _roundedPillSprite = BuildRoundedRectSprite(36, 15);
        }
        return _roundedPillSprite;
    }

    private Sprite GetCircleFillSprite()
    {
        if (_circleFillSprite != null) return _circleFillSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        float c = (size - 1) * 0.5f;
        float r = size * 0.5f - 1.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01((r - d) / 1.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        _circleFillSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return _circleFillSprite;
    }

    private Sprite GetAnonAvatarSprite()
    {
        if (_anonIconSprite != null) return _anonIconSprite;
        const int s = 64;
        Texture2D tex = CreateSolidTexture(s, new Color(0.84f, 0.86f, 0.94f, 1f));
        Color fg = new Color(0.32f, 0.35f, 0.48f, 1f);
        DrawDisc(tex, 32f, 40f, 11f, fg);
        DrawDisc(tex, 32f, 11f, 20f, fg);
        tex.Apply();
        _anonIconSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return _anonIconSprite;
    }

    private Sprite GetBookAvatarSprite()
    {
        if (_bookIconSprite != null) return _bookIconSprite;
        const int s = 64;
        Texture2D tex = CreateSolidTexture(s, new Color(0.83f, 0.93f, 0.92f, 1f));
        Color cover = new Color(0.14f, 0.49f, 0.48f, 1f);
        Color page = new Color(0.98f, 0.96f, 0.90f, 1f);
        DrawRect(tex, 15, 16, 49, 48, cover);
        DrawRect(tex, 20, 20, 46, 44, page);
        DrawRect(tex, 15, 16, 21, 48, new Color(0.10f, 0.36f, 0.36f, 1f));
        tex.Apply();
        _bookIconSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return _bookIconSprite;
    }

    private Sprite GetMessagesTabSprite()
    {
        if (_messagesTabSprite != null) return _messagesTabSprite;
        const int s = 32;
        Texture2D tex = CreateSolidTexture(s, Color.clear);
        DrawRect(tex, 4, 9, 28, 26, Color.white);
        DrawRect(tex, 8, 4, 14, 10, Color.white);
        DrawRect(tex, 9, 17, 12, 20, new Color(0.2f, 0.2f, 0.2f, 1f));
        DrawRect(tex, 15, 17, 18, 20, new Color(0.2f, 0.2f, 0.2f, 1f));
        DrawRect(tex, 21, 17, 24, 20, new Color(0.2f, 0.2f, 0.2f, 1f));
        tex.Apply();
        _messagesTabSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return _messagesTabSprite;
    }

    private Sprite GetProfileTabSprite()
    {
        if (_profileTabSprite != null) return _profileTabSprite;
        const int s = 32;
        Texture2D tex = CreateSolidTexture(s, Color.clear);
        DrawDisc(tex, 16f, 22f, 5.5f, Color.white);
        DrawDisc(tex, 16f, 4f, 11.5f, Color.white);
        tex.Apply();
        _profileTabSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return _profileTabSprite;
    }

    private Sprite GetHeartSprite()
    {
        if (_heartSprite != null) return _heartSprite;
        const int s = 24;
        Texture2D tex = CreateSolidTexture(s, Color.clear);
        DrawDisc(tex, 8f, 15f, 5f, Color.white);
        DrawDisc(tex, 16f, 15f, 5f, Color.white);
        for (int y = 4; y <= 15; y++)
        {
            float halfW = (y - 3f) * 0.72f;
            int minX = Mathf.Max(3, Mathf.RoundToInt(12f - halfW));
            int maxX = Mathf.Min(21, Mathf.RoundToInt(12f + halfW));
            for (int x = minX; x <= maxX; x++)
            {
                tex.SetPixel(x, y, Color.white);
            }
        }
        tex.Apply();
        _heartSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return _heartSprite;
    }

    private Sprite GetCommentSprite()
    {
        if (_commentSprite != null) return _commentSprite;
        const int s = 24;
        Texture2D tex = CreateSolidTexture(s, Color.clear);
        DrawRect(tex, 3, 7, 21, 20, Color.white);
        DrawRect(tex, 6, 3, 10, 8, Color.white);
        tex.Apply();
        _commentSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return _commentSprite;
    }

    private static Sprite BuildRoundedRectSprite(int size, int radius)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float alpha = 1f;
                int dx = x < radius ? radius - x - 1 : (x >= size - radius ? x - (size - radius) : 0);
                int dy = y < radius ? radius - y - 1 : (y >= size - radius ? y - (size - radius) : 0);
                if (dx > 0 && dy > 0)
                {
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    alpha = Mathf.Clamp01(radius - dist);
                }
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(radius, radius, radius, radius));
    }

    private static Texture2D CreateSolidTexture(int size, Color fill)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = fill;
        tex.SetPixels(pixels);
        return tex;
    }

    private static void DrawDisc(Texture2D tex, float cx, float cy, float radius, Color col)
    {
        int w = tex.width;
        int h = tex.height;
        int minX = Mathf.Max(0, Mathf.FloorToInt(cx - radius));
        int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(cx + radius));
        int minY = Mathf.Max(0, Mathf.FloorToInt(cy - radius));
        int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radius));
        float rSq = radius * radius;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                float dx = x - cx;
                float dy = y - cy;
                if (dx * dx + dy * dy <= rSq)
                {
                    tex.SetPixel(x, y, col);
                }
            }
        }
    }

    private Sprite GetCameraPickerSprite()
    {
        if (_cameraIconProceduralSprite != null) return _cameraIconProceduralSprite;

        const int s = 64;
        Texture2D tex = CreateSolidTexture(s, Color.clear);
        tex.filterMode = FilterMode.Bilinear;

        DrawRect(tex, 22, 42, 42, 50, Color.white);
        DrawRect(tex, 10, 14, 54, 43, Color.white);
        DrawDisc(tex, 32f, 28f, 11.5f, Color.clear);
        DrawDisc(tex, 32f, 28f, 7.5f, Color.white);
        DrawDisc(tex, 47f, 37f, 2.2f, Color.clear);

        tex.Apply();
        _cameraIconProceduralSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
        return _cameraIconProceduralSprite;
    }

    private static void DrawRect(Texture2D tex, int x0, int y0, int x1, int y1, Color col)
    {
        int minX = Mathf.Clamp(x0, 0, tex.width);
        int maxX = Mathf.Clamp(x1, 0, tex.width);
        int minY = Mathf.Clamp(y0, 0, tex.height);
        int maxY = Mathf.Clamp(y1, 0, tex.height);
        for (int y = minY; y < maxY; y++)
        {
            for (int x = minX; x < maxX; x++)
            {
                tex.SetPixel(x, y, col);
            }
        }
    }

    private sealed class PointerHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Action _onEnter;
        private Action _onExit;

        public void Initialize(Action onEnter, Action onExit)
        {
            _onEnter = onEnter;
            _onExit = onExit;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _onEnter?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _onExit?.Invoke();
        }

        private void OnDisable()
        {
            _onExit?.Invoke();
        }
    }

}
