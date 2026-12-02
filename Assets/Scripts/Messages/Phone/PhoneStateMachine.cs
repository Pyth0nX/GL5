using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

[Serializable]
public enum PhoneState
{
    IDLE,
    MESSAGING,
    CONTACTS,
    GALLERY,
    SETTINGS,
    APP_STORE,
    CONNECT,
    CALLS,
    QUIT
}

public class PhoneStateMachine : MonoBehaviour
{
    public static PhoneStateMachine Instance { get; private set; }

    private PhoneState _currentState = PhoneState.IDLE;

    [Header("Buttons")]
    [SerializeField]
    private Button _backButton;

    [Header("Tabs")]
    [SerializeField]
    private GameObject _startTab;
    [SerializeField]
    private GameObject _contactsTab;

    [SerializeField]
    private GameObject _messagingTab;

    [SerializeField]
    private GameObject _galleryTab;

    [SerializeField]
    private GameObject _quickGalleryButton;

    [SerializeField]
    private GameObject _dialogueTab; 

    [SerializeField]
    private GameObject _appStoreTab;

    [SerializeField]
    private GameObject _connectTab;

    [SerializeField]
    private GameObject _quitTab;

    [Header("App Managers (Optional - Auto-Detected)")]
    [SerializeField]
    private GalleryManager _galleryManager;
    [SerializeField]
    private AppStoreManager _appStoreManager;
    [SerializeField]
    private ConnectAppManager _connectAppManager;

    [Header("Phone Background")]
    [Tooltip("Background Image component of the phone screen (PhoneBG).")]
    [SerializeField] private Image _phoneBgImage;
    [Tooltip("Default wallpaper sprite when on the phone home screen (Phone-Screen).")]
    [SerializeField] private Sprite _defaultBgSprite;
    [Tooltip("Background sprite used while inside the Messages app (Messages-UI).")]
    [SerializeField] private Sprite _messagesBgSprite;
    [Tooltip("Background sprite used while inside the Connect app (Connect-UI).")]
    [SerializeField] private Sprite _connectBgSprite;
    [Tooltip("Background sprite used while inside the App Store. Falls back to Messages background if unassigned.")]
    [SerializeField] private Sprite _appStoreBgSprite;

    [Header("App Notification Badges")]
    [Tooltip("Notification icon sprite displayed in the top-right corner of app icons (Notifications).")]
    [SerializeField] private Sprite _notificationBadgeSprite;
    [SerializeField] private Button _messagesAppButton;
    [SerializeField] private Button _connectAppButton;

    [Header("Connect App Reputation Icons")]
    [SerializeField] private Sprite _connectVeryLowSprite;
    [SerializeField] private Sprite _connectLowSprite;
    [SerializeField] private Sprite _connectNeutralSprite;
    [SerializeField] private Sprite _connectHighSprite;
    [SerializeField] private Sprite _connectVeryHighSprite;

    private TMP_FontAsset _cachedBadgeFont;
    private int _backButtonState = 0;

    private void Awake()
    {
        Instance = this;
        EnsureBackgroundReferences();
        EnsureAppButtons();
        MessagesManager.OnUnreadCountsChanged += UpdateNotificationBadges;
    }

    private void OnEnable()
    {
        UpdatePhoneBackground();
        UpdateNotificationBadges();
        UpdateConnectAppIcon();
    }

    void Start()
    {
        EnsureBackgroundReferences();
        EnsureAppButtons();

        if (_backButton != null)
        {
            _backButton.onClick.AddListener(OnBackButtonPressed);
        }

        if (EventBus.Instance != null)
        {
            EventBus.Instance.Subscribe<int>(GameEvents.PhoneClosed, ChangeState);
            EventBus.Instance.Subscribe(ReputationManager.EventTierChanged, UpdateConnectAppIcon);
        }

        UpdatePhoneBackground();
        UpdateNotificationBadges();
        UpdateConnectAppIcon();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        MessagesManager.OnUnreadCountsChanged -= UpdateNotificationBadges;

        if (_backButton != null)
        {
            _backButton.onClick.RemoveListener(OnBackButtonPressed);
        }

        if (EventBus.Instance != null)
        {
            EventBus.Instance.Unsubscribe<int>(GameEvents.PhoneClosed, ChangeState);
            EventBus.Instance.Unsubscribe(ReputationManager.EventTierChanged, UpdateConnectAppIcon);
        }
    }

    private void OnBackButtonPressed()
    {
        // On the Idle home screen, Back does nothing and must never jump back into a closed app
        if (_currentState == PhoneState.IDLE)
        {
            return;
        }

        if (_currentState == PhoneState.GALLERY)
        {
            EnsureGalleryManager();
            if (_galleryManager != null && _galleryManager.TryHandleBackButton())
            {
                return;
            }
        }

        if (_currentState == PhoneState.APP_STORE)
        {
            EnsureAppStoreManager();
            if (_appStoreManager != null && _appStoreManager.TryHandleBackButton())
            {
                return;
            }
        }

        if (_currentState == PhoneState.CONNECT)
        {
            EnsureConnectAppManager();
            if (_connectAppManager != null && _connectAppManager.TryHandleBackButton())
            {
                return;
            }
        }

        ChangeState(_backButtonState);
    }

    private void EnsureGalleryManager()
    {
        if (_galleryManager == null && _galleryTab != null)
        {
            _galleryManager = _galleryTab.GetComponentInChildren<GalleryManager>(true);
        }

        if (_galleryManager == null)
        {
            _galleryManager = GalleryManager.Instance;
        }
    }

    private void EnsureAppStoreManager()
    {
        if (_appStoreManager == null && _appStoreTab != null)
        {
            _appStoreManager = _appStoreTab.GetComponentInChildren<AppStoreManager>(true);
        }

        if (_appStoreManager == null)
        {
            _appStoreManager = AppStoreManager.Instance ?? FindAnyObjectByType<AppStoreManager>(FindObjectsInactive.Include);
        }
    }

    public ConnectAppManager EnsureConnectAppManager()
    {
        if (_connectTab == null)
        {
            Transform existingTab = transform.Find("ConnectScreen");
            if (existingTab != null)
            {
                _connectTab = existingTab.gameObject;
            }
        }

        if (_connectAppManager == null && _connectTab != null)
        {
            _connectAppManager = _connectTab.GetComponentInChildren<ConnectAppManager>(true);
            if (_connectAppManager == null)
            {
                _connectAppManager = _connectTab.AddComponent<ConnectAppManager>();
            }
        }

        if (_connectAppManager == null)
        {
            _connectAppManager = GetComponentInChildren<ConnectAppManager>(true) ??
                                 ConnectAppManager.Instance ??
                                 FindAnyObjectByType<ConnectAppManager>(FindObjectsInactive.Include);

            if (_connectAppManager != null && _connectTab == null)
            {
                _connectTab = _connectAppManager.gameObject;
            }
        }

        if (_connectAppManager == null)
        {
            GameObject connectGO = new GameObject("ConnectScreen", typeof(RectTransform), typeof(CanvasRenderer));
            connectGO.layer = gameObject.layer;
            connectGO.transform.SetParent(transform, false);

            RectTransform rect = connectGO.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, 15f);
            rect.sizeDelta = new Vector2(460f, 770f);

            if (_appStoreTab != null && _appStoreTab.transform.parent == transform)
            {
                connectGO.transform.SetSiblingIndex(_appStoreTab.transform.GetSiblingIndex() + 1);
            }

            _connectTab = connectGO;
            _connectAppManager = connectGO.AddComponent<ConnectAppManager>();
            connectGO.SetActive(false);
        }

        return _connectAppManager;
    }

    void Update()
    {

    }

    public void ChangeState(int newState)
    {
        PhoneState targetState = (PhoneState)newState;
        if (_currentState == targetState) return;

        if (_currentState == PhoneState.CONNECT &&
            targetState != PhoneState.CONNECT &&
            ConnectAppManager.IsNavigationTutorialActive)
        {
            return;
        }

        _backButtonState = (int)_currentState;
        ExitCurrentState(targetState);
        _currentState = targetState;
        EnterNewState();
    }

    public void SetBackButtonState(int state)
    {
        _backButtonState = state;
    }

    public PhoneState GetCurrentState()
    {
        return _currentState;
    }

    private void ExitCurrentState(PhoneState nextState = PhoneState.IDLE)
    {
        switch (_currentState)
        {
            case PhoneState.IDLE:
                _startTab?.SetActive(false);
                break;
            case PhoneState.CONTACTS:
                _contactsTab?.SetActive(false);
                break;
            case PhoneState.MESSAGING:
                _messagingTab?.SetActive(false);
                _quickGalleryButton?.SetActive(false);
                _dialogueTab?.SetActive(false);

                OptionsChanger optionsChanger = MessagesManager.Instance?.GetOptionsChanger();
                if (optionsChanger != null && optionsChanger.IsDecisionsPanelActive())
                {
                    optionsChanger.ActiveDecisionsPanel(false);
                }

                MessagesManager.Instance?.GetMessagesUI()?.StopAnimationQueue();

                // Keep MESSAGING as return state if navigating to GALLERY (Quick Select); otherwise return to IDLE
                if (nextState != PhoneState.GALLERY)
                {
                    _backButtonState = (int)PhoneState.IDLE;
                    MessagesManager.Instance?.SchedulePendingNpcDeliveryIfLeftChat();
                }
                break;
            case PhoneState.GALLERY:
                _galleryTab?.SetActive(false);
                break;
            case PhoneState.APP_STORE:
                _appStoreTab?.SetActive(false);
                break;
            case PhoneState.CONNECT:
                _connectTab?.SetActive(false);
                EnsureConnectAppManager()?.OnConnectExited(nextState);
                break;
            case PhoneState.SETTINGS:
                if (EventBus.Instance != null)
                {
                    EventBus.Instance.Publish("CloseSettings");
                }
                break;
            case PhoneState.QUIT:
                _quitTab?.SetActive(false);
                break;
        }

    }

    private void EnterNewState()
    {
        switch (_currentState)
        {
            case PhoneState.IDLE:
                _backButtonState = (int)PhoneState.IDLE;
                _startTab?.SetActive(true);
                UpdateNotificationBadges();
                break;
            case PhoneState.CONTACTS:
                _contactsTab?.SetActive(true);
                MessagesManager.Instance?.GetMessagesUI()?.RefreshContacts();
                break;
            case PhoneState.MESSAGING:
                _messagingTab?.SetActive(true);
                _quickGalleryButton?.SetActive(true);
                _dialogueTab?.SetActive(true);
                if (_backButtonState == (int)PhoneState.GALLERY || _backButtonState == (int)PhoneState.MESSAGING)
                {
                    MessagingChannel activeChannel = MessagesManager.Instance != null
                        ? MessagesManager.Instance.GetMessagingChannel()
                        : MessagingChannel.Phone;
                    _backButtonState = activeChannel == MessagingChannel.Connect
                        ? (int)PhoneState.CONNECT
                        : (int)PhoneState.CONTACTS;
                }
                break;
            case PhoneState.GALLERY:
                _galleryTab?.SetActive(true);
                break;
            case PhoneState.APP_STORE:
                _backButtonState = (int)PhoneState.IDLE;
                _appStoreTab?.SetActive(true);
                EnsureAppStoreManager();
                _appStoreManager?.OnStoreOpened();
                break;
            case PhoneState.CONNECT:
                _backButtonState = (int)PhoneState.IDLE;
                EnsureConnectAppManager();
                _connectTab?.SetActive(true);
                _connectAppManager?.OnConnectOpened();
                break;
            case PhoneState.SETTINGS:
                if (EventBus.Instance != null)
                {
                    EventBus.Instance.Publish("OpenSettings");
                }
                break;
            case PhoneState.QUIT:
                _quitTab?.SetActive(true);
                break;
        }

        UpdatePhoneBackground();
        _connectAppManager?.SyncChromeVisibility(_currentState);
    }

    public GameObject GetStartTab()
    {
        return _startTab;
    }

    public GameObject GetContactsTab()
    {
        return _contactsTab;
    }

    public GameObject GetMessagingTab()
    {
        return _messagingTab;
    }

    public GameObject GetGalleryTab()
    {
        return _galleryTab;
    }

    public GameObject GetAppStoreTab()
    {
        return _appStoreTab;
    }

    public Sprite GetConnectAppIcon()
    {
        ReputationTier currentTier = ReputationManager.Instance != null
            ? ReputationManager.Instance.CurrentTier
            : ReputationTier.Neutral;
        return GetConnectIconForTier(currentTier);
    }

    public static Sprite ResolveConnectIconForCurrentReputation()
    {
        PhoneStateMachine sm = MessagesManager.Instance != null
            ? MessagesManager.Instance.GetPhoneStateMachine()
            : null;
        if (sm == null)
        {
            sm = FindAnyObjectByType<PhoneStateMachine>(FindObjectsInactive.Include);
        }

        if (sm != null)
        {
            Sprite icon = sm.GetConnectAppIcon();
            if (icon != null)
            {
                return icon;
            }
        }

        ReputationTier currentTier = ReputationManager.Instance != null
            ? ReputationManager.Instance.CurrentTier
            : ReputationTier.Neutral;

        return currentTier switch
        {
            ReputationTier.VeryLow => MessagesUI.LoadSprite("Sprites/Phone/Reputation/EVIL.png"),
            ReputationTier.Low => MessagesUI.LoadSprite("Sprites/Phone/Reputation/Slightly-Evil.png"),
            ReputationTier.High => MessagesUI.LoadSprite("Sprites/Phone/Reputation/Slightly-Good.png"),
            ReputationTier.VeryHigh => MessagesUI.LoadSprite("Sprites/Phone/Reputation/GOOD.png"),
            _ => MessagesUI.LoadSprite("Sprites/Phone/Reputation/Neutral.png")
        };
    }

    public void ShowDecisionsTab()
    {
    }

    public void ShowDialogueTab()
    {
        if (_dialogueTab != null)
        {
            _dialogueTab.SetActive(true);
        }
    }

    public void UpdatePhoneBackground()
    {
        EnsureBackgroundReferences();
        if (_phoneBgImage == null) return;

        Sprite targetSprite = null;
        if (_currentState == PhoneState.CONNECT)
        {
            targetSprite = _connectBgSprite != null
                ? _connectBgSprite
                : MessagesUI.LoadSprite("Sprites/Phone/Messaging/Connect-UI.png");
        }
        else if (_currentState == PhoneState.CONTACTS || _currentState == PhoneState.MESSAGING)
        {
            MessagingChannel channel = MessagesManager.Instance != null
                ? MessagesManager.Instance.GetMessagingChannel()
                : MessagingChannel.Phone;

            targetSprite = channel == MessagingChannel.Connect
                ? (_connectBgSprite != null ? _connectBgSprite : MessagesUI.LoadSprite("Sprites/Phone/Messaging/Connect-UI.png"))
                : (_messagesBgSprite != null ? _messagesBgSprite : MessagesUI.LoadSprite("Sprites/Phone/Messaging/Messages-UI.png"));
        }
        else if (_currentState == PhoneState.APP_STORE)
        {
            targetSprite = _appStoreBgSprite != null
                ? _appStoreBgSprite
                : MessagesUI.LoadSprite("Sprites/Phone/Messaging/Messages-UI.png");
        }
        else
        {
            targetSprite = _defaultBgSprite != null
                ? _defaultBgSprite
                : MessagesUI.LoadSprite("Sprites/Phone/System/Phone-Screen.png");
        }

        if (targetSprite != null)
        {
            _phoneBgImage.sprite = targetSprite;
        }
    }

    public void UpdateNotificationBadges()
    {
        EnsureAppButtons();

        Sprite badgeSprite = _notificationBadgeSprite != null
            ? _notificationBadgeSprite
            : MessagesUI.LoadSprite("Sprites/Phone/System/Notifications.png");

        MessagesManager manager = MessagesManager.Instance;
        int phoneUnread = manager != null ? manager.GetChannelUnreadCount(MessagingChannel.Phone) : 0;
        int connectUnread = manager != null ? manager.GetChannelUnreadCount(MessagingChannel.Connect) : 0;

        if (_messagesAppButton != null)
        {
            MessagesUI.ApplyNotificationBadge(
                _messagesAppButton.transform,
                phoneUnread,
                badgeSprite,
                _cachedBadgeFont,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-10f, -10f),
                new Vector2(36f, 36f),
                12f,
                22f);
        }

        if (_connectAppButton != null)
        {
            MessagesUI.ApplyNotificationBadge(
                _connectAppButton.transform,
                connectUnread,
                badgeSprite,
                _cachedBadgeFont,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-10f, -10f),
                new Vector2(36f, 36f),
                12f,
                22f);
        }
    }

    public void UpdateConnectAppIcon()
    {
        EnsureAppButtons();
        if (_connectAppButton == null)
        {
            return;
        }

        Image connectImage = _connectAppButton.GetComponent<Image>();
        if (connectImage == null)
        {
            return;
        }

        ReputationTier currentTier = ReputationManager.Instance != null
            ? ReputationManager.Instance.CurrentTier
            : ReputationTier.Neutral;

        Sprite targetIcon = GetConnectIconForTier(currentTier);
        if (targetIcon != null)
        {
            connectImage.sprite = targetIcon;
            connectImage.preserveAspect = true;
            _connectAppButton.targetGraphic = connectImage;
        }
    }

    private Sprite GetConnectIconForTier(ReputationTier tier)
    {
        return tier switch
        {
            ReputationTier.VeryLow => _connectVeryLowSprite != null
                ? _connectVeryLowSprite
                : MessagesUI.LoadSprite("Sprites/Phone/Reputation/EVIL.png"),
            ReputationTier.Low => _connectLowSprite != null
                ? _connectLowSprite
                : MessagesUI.LoadSprite("Sprites/Phone/Reputation/Slightly-Evil.png"),
            ReputationTier.High => _connectHighSprite != null
                ? _connectHighSprite
                : MessagesUI.LoadSprite("Sprites/Phone/Reputation/Slightly-Good.png"),
            ReputationTier.VeryHigh => _connectVeryHighSprite != null
                ? _connectVeryHighSprite
                : MessagesUI.LoadSprite("Sprites/Phone/Reputation/GOOD.png"),
            _ => _connectNeutralSprite != null
                ? _connectNeutralSprite
                : MessagesUI.LoadSprite("Sprites/Phone/Reputation/Neutral.png")
        };
    }

    private void EnsureBackgroundReferences()
    {
        if (_phoneBgImage == null)
        {
            Transform bgTransform = transform.Find("PhoneBG") ?? FindDescendantByName(transform, "PhoneBG");
            if (bgTransform != null)
            {
                _phoneBgImage = bgTransform.GetComponent<Image>();
            }
        }

        if (_defaultBgSprite == null && _phoneBgImage != null)
        {
            _defaultBgSprite = _phoneBgImage.sprite;
        }
    }

    private void EnsureAppButtons()
    {
        Transform searchRoot = _startTab != null ? _startTab.transform : transform;
        Transform buttonPanel = searchRoot.Find("ButtonPanel") ?? FindDescendantByName(searchRoot, "ButtonPanel") ?? searchRoot;

        if (_messagesAppButton == null && buttonPanel != null)
        {
            _messagesAppButton = (buttonPanel.Find("Messages") ?? FindDescendantByName(buttonPanel, "Messages"))?.GetComponent<Button>();
        }

        if (_connectAppButton == null && buttonPanel != null)
        {
            _connectAppButton = (buttonPanel.Find("Connect") ?? FindDescendantByName(buttonPanel, "Connect"))?.GetComponent<Button>();
        }

        if (_cachedBadgeFont == null)
        {
            _cachedBadgeFont = GetComponentInChildren<TextMeshProUGUI>(true)?.font;
        }
    }

    private static Transform FindDescendantByName(Transform root, string targetName)
    {
        if (root == null) return null;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child.name == targetName) return child;

            Transform match = FindDescendantByName(child, targetName);
            if (match != null) return match;
        }

        return null;
    }

}
