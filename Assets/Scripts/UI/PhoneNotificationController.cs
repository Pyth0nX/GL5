using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum PhoneApp
{
    Messages,
    Mail,
    Notes,
    Calendar,
    Bank,
    Social,
    Connect,
    AppStore
}

[Serializable]
public class NotificationData
{
    public string AppName;
    public string Message;
    public Sprite AppIcon;
    public float Duration = 4.0f;
    [NonSerialized] public int EnqueuedFrame;

    public NotificationData(string appName, string message, Sprite appIcon = null, float duration = 4.0f)
    {
        AppName = appName;
        Message = message;
        AppIcon = appIcon;
        Duration = duration;
        EnqueuedFrame = Time.frameCount;
    }

    public NotificationData(PhoneApp app, string message, Sprite appIcon = null, float duration = 4.0f)
    {
        AppName = app.ToString();
        Message = message;
        AppIcon = appIcon;
        Duration = duration;
        EnqueuedFrame = Time.frameCount;
    }
}

[Serializable]
public class AppNotificationConfig
{
    public PhoneApp App;
    public string DisplayName = "Messages";
    public Sprite AppIcon;
}

public class PhoneNotificationController : MonoBehaviour
{
    private static PhoneNotificationController _instance;
    public static PhoneNotificationController Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<PhoneNotificationController>();
                if (_instance == null)
                {
                    GameObject notifGO = GameObject.Find("PhoneNotifications");
                    if (notifGO == null)
                    {
                        var allCanvases = Resources.FindObjectsOfTypeAll<Canvas>();
                        foreach (var c in allCanvases)
                        {
                            if (c.gameObject.scene.isLoaded && c.gameObject.name == "PhoneNotifications")
                            {
                                notifGO = c.gameObject;
                                break;
                            }
                        }
                    }

                    if (notifGO != null)
                    {
                        _instance = notifGO.GetComponent<PhoneNotificationController>();
                        if (_instance == null)
                        {
                            _instance = notifGO.AddComponent<PhoneNotificationController>();
                        }
                    }
                }
            }
            return _instance;
        }
        private set
        {
            _instance = value;
        }
    }

    [Header("UI Elements")]
    [SerializeField] private TMP_Text _appNameText;
    [SerializeField] private TMP_Text _notificationMessageText;
    [SerializeField] private Image _appLogoImage;
    [SerializeField] private Image _bgImage;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private RectTransform _panelRect;

    [Header("Animation Settings")]
    [SerializeField] private float _stayDuration = 4.0f;
    [SerializeField] private float _slideDuration = 0.45f;
    [SerializeField] private float _slideDistance = 600f;
    [SerializeField] private Ease _slideInEase = Ease.OutCubic;
    [SerializeField] private Ease _slideOutEase = Ease.InCubic;
    [SerializeField] private float _defaultDisplayDuration = 4.0f;

    [Header("Audio")]
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _notificationSound;

    [Header("App Configurations")]
    [SerializeField] private List<AppNotificationConfig> _appConfigs = new List<AppNotificationConfig>
    {
        new AppNotificationConfig { App = PhoneApp.Messages, DisplayName = "Messages" },
        new AppNotificationConfig { App = PhoneApp.Connect, DisplayName = "Connect" },
        new AppNotificationConfig { App = PhoneApp.AppStore, DisplayName = "App Store" }
    };

    [Tooltip("Summary text displayed when multiple notifications for the same app arrive together.")]
    [SerializeField] private string _multipleMessagesText = "New unread messages";

    private readonly List<NotificationData> _notificationQueue = new List<NotificationData>();
    private NotificationData _activeNotification = null;
    private bool _isActiveNotificationVisible = false;
    private Coroutine _displayCoroutine = null;

    public bool HasActiveOrQueuedNotifications => _isActiveNotificationVisible || _notificationQueue.Count > 0;
    public bool IsActiveNotificationVisible => _isActiveNotificationVisible;
    private Vector2 _onScreenPosition;
    private Vector2 _offScreenPosition;
    private bool _isInitialized = false;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
        }
        else if (_instance != this)
        {
            Destroy(this);
            return;
        }

        InitializeComponents();
    }

    private void Start()
    {
        if (EventBus.Instance != null)
        {
            EventBus.Instance.Subscribe<NotificationData>(GameEvents.ShowPhoneNotification, ShowNotification);
        }
    }

    private void OnEnable()
    {
        if (_displayCoroutine == null && _notificationQueue.Count > 0)
        {
            _displayCoroutine = StartCoroutine(ProcessNotificationQueue());
        }
    }

    private void OnDisable()
    {
        if (_panelRect != null)
        {
            _panelRect.DOKill();
        }
        if (_canvasGroup != null)
        {
            _canvasGroup.DOKill();
        }
        _displayCoroutine = null;
        _activeNotification = null;
        _isActiveNotificationVisible = false;
    }

    private void OnDestroy()
    {
        if (_panelRect != null)
        {
            _panelRect.DOKill();
        }
        if (_canvasGroup != null)
        {
            _canvasGroup.DOKill();
        }
        if (EventBus.Instance != null)
        {
            EventBus.Instance.Unsubscribe<NotificationData>(GameEvents.ShowPhoneNotification, ShowNotification);
        }
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void InitializeComponents()
    {
        if (_isInitialized) return;

        if (_appNameText == null)
            _appNameText = transform.Find("AppName")?.GetComponent<TMP_Text>()
                        ?? transform.Find("NotificationPanel/AppName")?.GetComponent<TMP_Text>();

        if (_notificationMessageText == null)
            _notificationMessageText = transform.Find("NotificationMessage")?.GetComponent<TMP_Text>()
                                    ?? transform.Find("NotificationPanel/NotificationMessage")?.GetComponent<TMP_Text>();

        if (_appLogoImage == null)
            _appLogoImage = transform.Find("AppLogo")?.GetComponent<Image>()
                         ?? transform.Find("NotificationPanel/AppLogo")?.GetComponent<Image>();

        if (_bgImage == null)
            _bgImage = transform.Find("BG")?.GetComponent<Image>()
                    ?? transform.Find("NotificationPanel/BG")?.GetComponent<Image>();

        if (_canvasGroup == null)
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }

        if (_audioSource == null)
        {
            _audioSource = GetComponent<AudioSource>();
        }

        if (_audioSource != null)
        {
            _audioSource.playOnAwake = false;
        }

        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null)
        {
            canvas.overrideSorting = true;
            canvas.sortingOrder = 95;
        }

        if (_notificationMessageText != null)
        {
            _notificationMessageText.overflowMode = TextOverflowModes.Ellipsis;
        }

        if (_appLogoImage != null)
        {
            _appLogoImage.preserveAspect = true;
        }

        SetupPanelContainer();

        _isInitialized = true;
    }

    private void SetupPanelContainer()
    {
        if (_panelRect == null)
        {
            Transform existing = transform.Find("NotificationPanel");
            if (existing != null)
            {
                _panelRect = existing as RectTransform;
            }
            else
            {
                GameObject panelGO = new GameObject("NotificationPanel", typeof(RectTransform));
                _panelRect = panelGO.GetComponent<RectTransform>();
                _panelRect.SetParent(transform, false);
                _panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                _panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                _panelRect.pivot = new Vector2(0.5f, 0.5f);
                _panelRect.anchoredPosition = Vector2.zero;
                _panelRect.sizeDelta = Vector2.zero;
                _panelRect.localScale = Vector3.one;
                _panelRect.localRotation = Quaternion.identity;

                List<Transform> children = new List<Transform>();
                for (int i = 0; i < transform.childCount; i++)
                {
                    Transform child = transform.GetChild(i);
                    if (child != _panelRect.transform)
                    {
                        children.Add(child);
                    }
                }
                foreach (var child in children)
                {
                    child.SetParent(_panelRect, true);
                }
            }
        }

        _onScreenPosition = _panelRect.anchoredPosition;
        _offScreenPosition = _onScreenPosition + new Vector2(_slideDistance, 0f);

        _panelRect.anchoredPosition = _offScreenPosition;
        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
        _canvasGroup.interactable = false;
    }

    public void ShowNotification(PhoneApp app, string message, Sprite appIcon = null, float duration = -1f)
    {
        string appName = GetAppDisplayName(app);
        Sprite icon = appIcon != null ? appIcon : (app == PhoneApp.Connect ? null : GetDefaultAppIcon(app));
        float dur = duration > 0f ? duration : _stayDuration;
        ShowNotification(new NotificationData(appName, message, icon, dur));
    }

    public void ShowNotification(string appName, string message, Sprite appIcon = null, float duration = -1f)
    {
        float dur = duration > 0f ? duration : _stayDuration;
        ShowNotification(new NotificationData(appName, message, appIcon, dur));
    }

    public void ShowNotification(NotificationData data)
    {
        if (data == null) return;

        data.Message = PlayerNameService.FormatText(data.Message);

        InitializeComponents();

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        // Only coalesce same-frame batch updates for Messages (e.g. Start_Day1 updating Dad, Mom, Maya).
        // Other apps (such as App Store download completions) always show their individual notifications.
        if (string.Equals(data.AppName, "Messages", StringComparison.OrdinalIgnoreCase))
        {
            for (int i = 0; i < _notificationQueue.Count; i++)
            {
                NotificationData queued = _notificationQueue[i];
                if (queued != null &&
                    queued.EnqueuedFrame == data.EnqueuedFrame &&
                    string.Equals(queued.AppName, data.AppName, StringComparison.OrdinalIgnoreCase))
                {
                    queued.Message = _multipleMessagesText;
                    if (queued.AppIcon == null && data.AppIcon != null)
                    {
                        queued.AppIcon = data.AppIcon;
                    }
                    return;
                }
            }
        }

        _notificationQueue.Add(data);

        if (_displayCoroutine == null && gameObject.activeInHierarchy)
        {
            _displayCoroutine = StartCoroutine(ProcessNotificationQueue());
        }
    }

    public void ClearAllNotifications()
    {
        _notificationQueue.Clear();

        if (_displayCoroutine != null)
        {
            StopCoroutine(_displayCoroutine);
            _displayCoroutine = null;
        }

        _activeNotification = null;
        _isActiveNotificationVisible = false;

        if (_panelRect != null)
        {
            _panelRect.DOKill();
            _panelRect.anchoredPosition = _offScreenPosition;
        }

        if (_canvasGroup != null)
        {
            _canvasGroup.DOKill();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
            _canvasGroup.interactable = false;
        }
    }

    private IEnumerator ProcessNotificationQueue()
    {
        yield return null;

        while (_notificationQueue.Count > 0)
        {
            while (TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning)
            {
                yield return null;
            }

            if (_notificationQueue.Count == 0) break;

            NotificationData data = _notificationQueue[0];
            _notificationQueue.RemoveAt(0);

            _activeNotification = data;
            yield return StartCoroutine(DisplayNotification(data));
            _activeNotification = null;
        }
        _displayCoroutine = null;
        _activeNotification = null;
        _isActiveNotificationVisible = false;
    }

    private IEnumerator DisplayNotification(NotificationData data)
    {
        if (_appNameText != null)
        {
            _appNameText.text = data.AppName;
        }

        if (_appLogoImage != null)
        {
            Sprite icon = data.AppIcon != null ? data.AppIcon : GetDefaultAppIconByName(data.AppName);
            if (icon != null)
            {
                _appLogoImage.sprite = icon;
                _appLogoImage.enabled = true;
            }
        }

        if (_notificationMessageText != null)
        {
            string fittingText = TruncateMessageToFit(_notificationMessageText, data.Message);
            _notificationMessageText.text = fittingText;
        }

        PlayNotificationSound();

        if (_panelRect != null)
        {
            _panelRect.DOKill();
            _panelRect.anchoredPosition = _offScreenPosition;
        }

        _canvasGroup.DOKill();
        _canvasGroup.alpha = 1f;
        _canvasGroup.blocksRaycasts = true;
        _isActiveNotificationVisible = true;

        if (_panelRect != null)
        {
            _panelRect.DOAnchorPos(_onScreenPosition, _slideDuration).SetEase(_slideInEase);
        }

        yield return new WaitForSeconds(_slideDuration);

        float displayTime = data.Duration > 0f ? data.Duration : _stayDuration;
        yield return new WaitForSeconds(displayTime);

        _isActiveNotificationVisible = false;

        if (_panelRect != null)
        {
            _panelRect.DOAnchorPos(_offScreenPosition, _slideDuration).SetEase(_slideOutEase);
        }

        yield return new WaitForSeconds(_slideDuration);

        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = false;
    }

    public string TruncateMessageToFit(TMP_Text textComponent, string rawMessage)
    {
        if (string.IsNullOrEmpty(rawMessage)) return "";

        string clean = rawMessage.Replace("\r\n", " ").Replace("\n", " ").Trim();
        if (textComponent == null) return clean;

        textComponent.text = clean;
        textComponent.overflowMode = TextOverflowModes.Ellipsis;
        textComponent.ForceMeshUpdate();

        if (textComponent.textInfo != null &&
            textComponent.textInfo.characterCount > 0 &&
            textComponent.textInfo.characterInfo != null)
        {
            int charCount = textComponent.textInfo.characterCount;
            int lastVisible = -1;
            for (int i = 0; i < charCount && i < textComponent.textInfo.characterInfo.Length; i++)
            {
                if (textComponent.textInfo.characterInfo[i].isVisible)
                {
                    lastVisible = i;
                }
            }

            if (lastVisible >= 0 && lastVisible < clean.Length - 1)
            {
                return clean.Substring(0, lastVisible + 1).TrimEnd() + "...";
            }
        }

        return clean;
    }

    private void PlayNotificationSound()
    {
        if (_audioSource != null && _notificationSound != null)
        {
            _audioSource.PlayOneShot(_notificationSound);
        }
    }

    private string GetAppDisplayName(PhoneApp app)
    {
        var config = _appConfigs != null ? _appConfigs.Find(c => c.App == app) : null;
        if (config != null && !string.IsNullOrWhiteSpace(config.DisplayName))
        {
            return config.DisplayName;
        }

        if (app == PhoneApp.AppStore)
        {
            return "App Store";
        }

        return app.ToString();
    }

    private Sprite GetDefaultAppIcon(PhoneApp app)
    {
        if (app == PhoneApp.Connect)
        {
            Sprite dynamicConnectIcon = PhoneStateMachine.ResolveConnectIconForCurrentReputation();
            if (dynamicConnectIcon != null)
            {
                return dynamicConnectIcon;
            }
        }

        var config = _appConfigs != null ? _appConfigs.Find(c => c.App == app) : null;
        if (config != null && config.AppIcon != null)
        {
            return config.AppIcon;
        }

        if (app == PhoneApp.AppStore)
        {
            return MessagesUI.LoadSprite("Sprites/Phone/System/App-Store.png");
        }

        return null;
    }

    private Sprite GetDefaultAppIconByName(string appName)
    {
        if (string.Equals(appName, "Connect", StringComparison.OrdinalIgnoreCase))
        {
            Sprite dynamicConnectIcon = PhoneStateMachine.ResolveConnectIconForCurrentReputation();
            if (dynamicConnectIcon != null)
            {
                return dynamicConnectIcon;
            }
        }

        if (_appConfigs != null)
        {
            var config = _appConfigs.Find(c => string.Equals(c.DisplayName, appName, StringComparison.OrdinalIgnoreCase)
                                            || c.App.ToString().Equals(appName, StringComparison.OrdinalIgnoreCase));
            if (config != null && config.AppIcon != null)
            {
                return config.AppIcon;
            }
        }

        if (string.Equals(appName, "App Store", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(appName, "AppStore", StringComparison.OrdinalIgnoreCase))
        {
            return MessagesUI.LoadSprite("Sprites/Phone/System/App-Store.png");
        }

        return null;
    }
}
