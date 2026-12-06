using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public partial class GalleryManager : MonoBehaviour
{
    public static GalleryManager Instance { get; private set; }

    [Header("1. Grid Structure & Scrolling")]
    [Tooltip("Main ScrollRect wrapping the thumbnail container.")]
    [SerializeField] private ScrollRect _galleryScrollRect;

    [Tooltip("GridLayoutGroup where photo thumbnails are instantiated.")]
    [SerializeField] private GridLayoutGroup _gridLayoutGroup;

    [Tooltip("RectTransform of the cell container (if omitted, fetched from GridLayoutGroup).")]
    [SerializeField] private RectTransform _gridContainer;

    [Tooltip("Prefab for each photo cell/item (with GalleryPhotoItem). If null, generated procedurally at runtime.")]
    [SerializeField] private GameObject _photoItemPrefab;

    [Tooltip("Horizontal and vertical spacing in pixels between thumbnails.")]
    [SerializeField] private Vector2 _gridSpacing = new Vector2(6f, 6f);

    [Tooltip("Internal padding of the Grid (Left, Right, Top, Bottom).")]
    [SerializeField] private int _paddingLeft = 6;
    [SerializeField] private int _paddingRight = 6;
    [SerializeField] private int _paddingTop = 6;
    [SerializeField] private int _paddingBottom = 6;

    [Tooltip("Default column count when opening the Gallery (e.g. 4 columns).")]
    [Range(1, 8)]
    [SerializeField] private int _defaultColumns = 4;

    [Tooltip("Column presets available when cycling zoom levels (e.g. 4 compact -> 2 zoomed -> 1 single).")]
    [SerializeField] private int[] _zoomColumnPresets = new int[] { 4, 2, 1 };

    [Tooltip("Height-to-width aspect ratio for each cell (1.0 = square thumbnails).")]
    [Range(0.5f, 2f)]
    [SerializeField] private float _cellHeightToWidthRatio = 1.0f;

    [Tooltip("Minimum safe size for a cell in pixels.")]
    [SerializeField] private float _minCellSize = 24f;

    [Tooltip("Crops photos to fill the cell square without distorting aspect ratio.")]
    [SerializeField] private bool _fillAndCropThumbnails = true;

    [Header("2. Zoom & Scale Controls (Optional)")]
    [Tooltip("Button to cycle through column zoom levels (e.g. 4 -> 2 -> 1 -> 4).")]
    [SerializeField] private Button _zoomToggleButton;

    [Tooltip("Optional button to zoom in (fewer columns, larger photos).")]
    [SerializeField] private Button _zoomInButton;

    [Tooltip("Optional button to zoom out (more columns, more compact view).")]
    [SerializeField] private Button _zoomOutButton;

    [Tooltip("Optional text showing current zoom status (e.g. '4x' or '2 col').")]
    [SerializeField] private TMP_Text _zoomStatusText;

    [Tooltip("Enables zooming via Ctrl + Mouse Scroll Wheel when hovering over the Gallery.")]
    [SerializeField] private bool _enableCtrlScrollZoom = true;

    [Header("3. Outline & Highlight Style (Hover / Selection)")]
    [Tooltip("Outline color when hovering or selecting a thumbnail.")]
    [SerializeField] private Color _hoverBorderColor = new Color(0.25f, 0.85f, 1f, 1f);

    [Tooltip("Thickness in pixels for the highlight outline.")]
    [Range(1f, 16f)]
    [SerializeField] private float _hoverBorderThickness = 3f;

    [Tooltip("Visual outline style (SolidInside, SolidOutside, CornerBrackets).")]
    [SerializeField] private GalleryBorderStyle _hoverBorderStyle = GalleryBorderStyle.SolidInside;

    [Tooltip("Relative corner bracket segment length when style is CornerBrackets.")]
    [Range(0.15f, 0.48f)]
    [SerializeField] private float _cornerBracketRatio = 0.28f;

    [Tooltip("Enables subtle scale punch on thumbnail hover.")]
    [SerializeField] private bool _enableHoverScale = true;

    [Range(1f, 1.15f)]
    [SerializeField] private float _hoverScale = 1.04f;

    [Range(0f, 0.3f)]
    [SerializeField] private float _hoverFadeDuration = 0.08f;

    [Header("4. Full-Size Preview Panel")]
    [Tooltip("Root panel of the detailed photo preview.")]
    [SerializeField] private GameObject _previewPanel;

    [Tooltip("Image component displaying the full-size photo.")]
    [SerializeField] private Image _previewImage;

    [Tooltip("Optional text displaying photo title or caption in preview.")]
    [SerializeField] private TMP_Text _previewTitleText;

    [Tooltip("'Close' button inside preview to return to grid.")]
    [SerializeField] private Button _closePreviewButton;

    [Tooltip("'Share / Send' button inside preview.")]
    [SerializeField] private Button _sharePhotoButton;

    [Tooltip("Optional text label for share button to update dynamically.")]
    [SerializeField] private TMP_Text _shareButtonLabel;

    [SerializeField] private string _defaultShareButtonText = "Share";

    [Header("5. Contact Selector (Gallery -> Messages)")]
    [Tooltip("Popup/panel listing valid contacts to send photo to.")]
    [SerializeField] private GameObject _contactSelectorPanel;

    [Tooltip("Container where contact buttons are instantiated.")]
    [SerializeField] private Transform _contactSelectorContainer;

    [Tooltip("Contact button prefab (can reuse ContactButton.prefab or null to generate procedurally).")]
    [SerializeField] private GameObject _contactSelectorItemPrefab;

    [Tooltip("Button to close/dismiss the contact selector.")]
    [SerializeField] private Button _closeContactSelectorButton;

    [Tooltip("Optional text displayed when no contacts have received messages yet.")]
    [SerializeField] private TMP_Text _emptyContactsText;

    [Tooltip("When enabled, strictly filters contacts who already have received messages in the system.")]
    [SerializeField] private bool _onlyContactsWithReceivedMessages = true;

    [Header("6. Quick-Select Mode (Messages -> Gallery)")]
    [Tooltip("When true, clicking a thumbnail in Quick-Select mode immediately sends it to the contact and returns to chat. If false, opens preview first for confirmation.")]
    [SerializeField] private bool _instantSendOnQuickSelect = true;

    [Tooltip("Optional top banner visible only when opened in Quick-Select mode from chat.")]
    [SerializeField] private GameObject _quickSelectBanner;

    [Tooltip("Optional text inside Quick-Select banner (e.g. 'Send photo to Mom').")]
    [SerializeField] private TMP_Text _quickSelectBannerText;

    [Tooltip("Optional button in banner to cancel quick-select and return to chat.")]
    [SerializeField] private Button _cancelQuickSelectButton;

    [Header("7. Photo Storage & Preloads")]
    [Tooltip("List of photo entries configured in the Inspector.")]
    [SerializeField] private List<GalleryPhotoData> _photos = new List<GalleryPhotoData>();

    [Tooltip("Optional extra base profile photos preloaded from the start of the game.")]
    [SerializeField] private List<GalleryPhotoData> _baseProfilePhotos = new List<GalleryPhotoData>();

    [Tooltip("Automatically registers default profile photos (selfies and default avatar) so players can pick one from day 1.")]
    [SerializeField] private bool _autoRegisterDefaultProfilePhotos = true;

    [Tooltip("Automatically scans StreamingAssets/Images (.png/.jpg/.jpeg) at startup and adds found images without duplicates.")]
    [SerializeField] private bool _autoLoadStreamingAssetsImages = true;

    [Tooltip("Automatically unlocks/adds photos received from NPCs via chat.")]
    [SerializeField] private bool _autoAddReceivedChatImages = true;

    [Tooltip("Optional empty state message when no photos are unlocked.")]
    [SerializeField] private TMP_Text _emptyGalleryText;

    private readonly List<GalleryPhotoItem> _spawnedItems = new List<GalleryPhotoItem>();

    private int _currentColumns;
    private int _currentZoomPresetIndex = 0;
    private GalleryPhotoData _selectedPhoto;

    private bool _isQuickSelectMode = false;
    private string _quickSelectTargetContact = string.Empty;
    private string _pendingQuickSelectContact = null;

    private bool _isProfilePhotoSelectMode = false;
    private bool _pendingProfilePhotoSelect = false;
    private Action<GalleryPhotoData> _onProfilePhotoSelected;
    private Action _onProfilePhotoCancelled;
    private Action<GalleryPhotoData> _pendingOnProfilePhotoSelected;
    private Action _pendingOnProfilePhotoCancelled;
    private IEnumerable<GalleryPhotoData> _pendingProfileExtraPhotos;
    private string _profileSelectBannerMessage = "Choose profile picture";

    private bool _hasInitializedPhotos = false;
    private bool _uiListenersBound = false;
    private Coroutine _deferredLayoutCoroutine;
    private float _lastKnownViewportWidth = -1f;
    private float _defaultScrollTopOffset = -52f;
    private bool _hasRecordedDefaultScrollOffset = false;

    public bool IsQuickSelectMode => _isQuickSelectMode;
    public bool IsProfilePhotoSelectMode => _isProfilePhotoSelectMode;
    public string QuickSelectTargetContact => _quickSelectTargetContact;
    public int CurrentColumns => _currentColumns;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }

        _currentColumns = Mathf.Max(1, _defaultColumns);
        SyncZoomPresetIndexFromColumns(_currentColumns);

        ResolveMissingReferences();
        RecordDefaultScrollTopOffset();
        EnsureGridComponents();
        BindUIButtons();
        InitializePhotoCollection();
    }

    private void Start()
    {
        SubscribeEvents();
        if (gameObject.activeInHierarchy)
        {
            RefreshGallery();
        }
    }

    private void OnEnable()
    {
        if (Instance == null)
        {
            Instance = this;
        }

        ResolveMissingReferences();
        RecordDefaultScrollTopOffset();
        EnsureGridComponents();
        BindUIButtons();
        InitializePhotoCollection();

        if (_autoAddReceivedChatImages)
        {
            SyncImagesFromChatHistory();
        }

        if (!string.IsNullOrEmpty(_pendingQuickSelectContact))
        {
            _isQuickSelectMode = true;
            _quickSelectTargetContact = _pendingQuickSelectContact;
            _pendingQuickSelectContact = null;
        }

        if (_pendingProfilePhotoSelect)
        {
            _isProfilePhotoSelectMode = true;
            _onProfilePhotoSelected = _pendingOnProfilePhotoSelected;
            _onProfilePhotoCancelled = _pendingOnProfilePhotoCancelled;
            IEnumerable<GalleryPhotoData> extra = _pendingProfileExtraPhotos;
            _pendingProfilePhotoSelect = false;
            _pendingOnProfilePhotoSelected = null;
            _pendingOnProfilePhotoCancelled = null;
            _pendingProfileExtraPhotos = null;
            EnsureBaseProfilePhotos(extra);
        }

        CloseContactSelector();
        ClosePreview();
        UpdateQuickSelectBanner();
        RefreshGallery();

        if (_deferredLayoutCoroutine != null)
        {
            StopCoroutine(_deferredLayoutCoroutine);
        }
        _deferredLayoutCoroutine = StartCoroutine(RecalculateLayoutNextFrame());
    }

    private void OnDisable()
    {
        if (_deferredLayoutCoroutine != null)
        {
            StopCoroutine(_deferredLayoutCoroutine);
            _deferredLayoutCoroutine = null;
        }

        // When leaving the Gallery screen (via Home, Back, phone close, or sending),
        // clean up modals and reset quick-select / profile-select state for future normal openings.
        CloseContactSelector();
        ClosePreview();
        _isQuickSelectMode = false;
        _quickSelectTargetContact = string.Empty;
        _pendingQuickSelectContact = null;
        _isProfilePhotoSelectMode = false;
        _onProfilePhotoSelected = null;
        _onProfilePhotoCancelled = null;
        _pendingProfilePhotoSelect = false;
        _pendingOnProfilePhotoSelected = null;
        _pendingOnProfilePhotoCancelled = null;
        _pendingProfileExtraPhotos = null;
        UpdateQuickSelectBanner();
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (!gameObject.activeInHierarchy) return;

        float currentWidth = GetAvailableGridWidth();
        if (currentWidth > 1f && Mathf.Abs(currentWidth - _lastKnownViewportWidth) > 0.5f)
        {
            RecalculateGridLayout();
        }

        if (_enableCtrlScrollZoom && !IsPreviewOpen() && !IsContactSelectorOpen())
        {
            if (Keyboard.current != null && Mouse.current != null &&
                (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed))
            {
                float scrollY = Mouse.current.scroll.ReadValue().y;
                if (scrollY > 0.01f)
                {
                    ZoomIn();
                }
                else if (scrollY < -0.01f)
                {
                    ZoomOut();
                }
            }
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        if (isActiveAndEnabled && _gridLayoutGroup != null)
        {
            RecalculateGridLayout();
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        _defaultColumns = Mathf.Max(1, _defaultColumns);
        _minCellSize = Mathf.Max(10f, _minCellSize);
        _hoverBorderThickness = Mathf.Max(1f, _hoverBorderThickness);

        if (Application.isPlaying && isActiveAndEnabled)
        {
            ApplyHoverStyleToSpawnedItems();
            RecalculateGridLayout();
        }
    }
#endif

    private void SubscribeEvents()
    {
        if (EventBus.Instance == null) return;

        EventBus.Instance.Subscribe<string>("Gallery_UnlockPhoto", UnlockPhotoByIdOrPath);
        EventBus.Instance.Subscribe<string>("Gallery_AddPhotoFromPath", AddPhotoFromPathEvent);
    }

    private void UnsubscribeEvents()
    {
        if (EventBus.Instance == null) return;

        EventBus.Instance.Unsubscribe<string>("Gallery_UnlockPhoto", UnlockPhotoByIdOrPath);
        EventBus.Instance.Unsubscribe<string>("Gallery_AddPhotoFromPath", AddPhotoFromPathEvent);
    }

    private void ResolveMissingReferences()
    {
        if (_gridLayoutGroup == null)
        {
            _gridLayoutGroup = GetComponentInChildren<GridLayoutGroup>(true);
        }

        if (_gridContainer == null && _gridLayoutGroup != null)
        {
            _gridContainer = _gridLayoutGroup.GetComponent<RectTransform>();
        }

        if (_gridLayoutGroup == null && _gridContainer != null)
        {
            _gridLayoutGroup = _gridContainer.GetComponent<GridLayoutGroup>();
        }

        if (_galleryScrollRect == null)
        {
            if (_gridContainer != null)
            {
                _galleryScrollRect = _gridContainer.GetComponentInParent<ScrollRect>();
            }

            if (_galleryScrollRect == null)
            {
                _galleryScrollRect = GetComponentInChildren<ScrollRect>(true);
            }
        }

        if (_shareButtonLabel == null && _sharePhotoButton != null)
        {
            _shareButtonLabel = _sharePhotoButton.GetComponentInChildren<TMP_Text>(true);
        }

        if (_quickSelectBanner == null)
        {
            Transform bannerTrans = transform.Find("GalleryContainer/QuickSelectBanner") ?? transform.Find("QuickSelectBanner");
            if (bannerTrans != null)
            {
                _quickSelectBanner = bannerTrans.gameObject;
            }
        }

        if (_quickSelectBanner != null)
        {
            if (_quickSelectBannerText == null)
            {
                _quickSelectBannerText = _quickSelectBanner.GetComponentInChildren<TMP_Text>(true);
            }
            if (_cancelQuickSelectButton == null)
            {
                _cancelQuickSelectButton = _quickSelectBanner.GetComponentInChildren<Button>(true);
            }
        }

        if (_shareButtonLabel != null)
        {
            // If serialized text has legacy Spanish default or is empty, sanitize to "Share"
            if (_defaultShareButtonText == "Enviar a..." || string.IsNullOrEmpty(_defaultShareButtonText))
            {
                _defaultShareButtonText = "Share";
            }

            // If the user manually modified the button text in the prefab/hierarchy, respect that custom text
            if (!string.IsNullOrWhiteSpace(_shareButtonLabel.text) && _shareButtonLabel.text != "Enviar a...")
            {
                _defaultShareButtonText = _shareButtonLabel.text;
            }
            else
            {
                if (!string.IsNullOrEmpty(_defaultShareButtonText) && _defaultShareButtonText != "Enviar a...")
                {
                    _shareButtonLabel.text = _defaultShareButtonText;
                }
                else if (string.IsNullOrEmpty(_shareButtonLabel.text) || _shareButtonLabel.text == "Enviar a...")
                {
                    _shareButtonLabel.text = "Share";
                }
            }
        }
    }

    private void EnsureGridComponents()
    {
        if (_gridContainer == null) return;

        if (_gridLayoutGroup == null)
        {
            _gridLayoutGroup = _gridContainer.gameObject.AddComponent<GridLayoutGroup>();
        }

        _gridContainer.anchorMin = new Vector2(0f, 1f);
        _gridContainer.anchorMax = new Vector2(1f, 1f);
        _gridContainer.pivot = new Vector2(0.5f, 1f);
        _gridContainer.sizeDelta = new Vector2(0f, _gridContainer.sizeDelta.y);

        ContentSizeFitter fitter = _gridContainer.GetComponent<ContentSizeFitter>();
        if (fitter == null)
        {
            fitter = _gridContainer.gameObject.AddComponent<ContentSizeFitter>();
        }
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (_galleryScrollRect != null && _galleryScrollRect.content == null)
        {
            _galleryScrollRect.content = _gridContainer;
        }
    }

    private void BindUIButtons()
    {
        if (_uiListenersBound) return;
        _uiListenersBound = true;

        if (_zoomToggleButton != null)
            _zoomToggleButton.onClick.AddListener(ToggleZoom);

        if (_zoomInButton != null)
            _zoomInButton.onClick.AddListener(ZoomIn);

        if (_zoomOutButton != null)
            _zoomOutButton.onClick.AddListener(ZoomOut);

        if (_closePreviewButton != null)
            _closePreviewButton.onClick.AddListener(ClosePreview);

        if (_sharePhotoButton != null)
            _sharePhotoButton.onClick.AddListener(OnShareButtonClicked);

        if (_closeContactSelectorButton != null)
            _closeContactSelectorButton.onClick.AddListener(CloseContactSelector);

        if (_cancelQuickSelectButton != null)
            _cancelQuickSelectButton.onClick.AddListener(CancelQuickSelectAndReturnToChat);
    }

    private void InitializePhotoCollection()
    {
        if (_hasInitializedPhotos) return;
        _hasInitializedPhotos = true;

        for (int i = 0; i < _photos.Count; i++)
        {
            if (_photos[i] != null)
            {
                _photos[i].ResolveSprite();
            }
        }

        if (_autoLoadStreamingAssetsImages)
        {
            bool loadedAnyFromDisk = false;

#if !UNITY_WEBGL || UNITY_EDITOR
            string imagesDir = Path.Combine(Application.streamingAssetsPath, "Images");
            if (Directory.Exists(imagesDir))
            {
                string[] validExtensions = { ".png", ".jpg", ".jpeg" };
                string[] files = Directory.GetFiles(imagesDir);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);

                foreach (string filePath in files)
                {
                    string ext = Path.GetExtension(filePath);
                    bool supported = false;
                    for (int e = 0; e < validExtensions.Length; e++)
                    {
                        if (string.Equals(ext, validExtensions[e], StringComparison.OrdinalIgnoreCase))
                        {
                            supported = true;
                            break;
                        }
                    }

                    if (!supported) continue;

                    string fileName = Path.GetFileName(filePath);
                    string relativePath = $"Images/{fileName}";
                    if (!ContainsPhotoWithPathOrKey(relativePath))
                    {
                        string cleanTitle = Path.GetFileNameWithoutExtension(fileName);
                        GalleryPhotoData newPhoto = new GalleryPhotoData(
                            id: cleanTitle,
                            title: cleanTitle,
                            imagePath: relativePath,
                            sprite: null,
                            unlocked: true);
                        newPhoto.ResolveSprite();
                        _photos.Add(newPhoto);
                        loadedAnyFromDisk = true;
                    }
                }
            }
#endif

            if (!loadedAnyFromDisk)
            {
                Sprite[] bundledImages = Resources.LoadAll<Sprite>("WebGLSprites/Images");
                if (bundledImages != null && bundledImages.Length > 0)
                {
                    Array.Sort(bundledImages, (a, b) => string.Compare(
                        a != null ? a.name : string.Empty,
                        b != null ? b.name : string.Empty,
                        StringComparison.OrdinalIgnoreCase));

                    for (int i = 0; i < bundledImages.Length; i++)
                    {
                        Sprite bundledSprite = bundledImages[i];
                        if (bundledSprite == null || string.IsNullOrEmpty(bundledSprite.name))
                        {
                            continue;
                        }

                        string relativePath = $"Images/{bundledSprite.name}.png";
                        if (!ContainsPhotoWithPathOrKey(relativePath))
                        {
                            GalleryPhotoData newPhoto = new GalleryPhotoData(
                                id: bundledSprite.name,
                                title: bundledSprite.name,
                                imagePath: relativePath,
                                sprite: bundledSprite,
                                unlocked: true);
                            _photos.Add(newPhoto);
                        }
                    }
                }
            }
        }

        if (_autoAddReceivedChatImages)
        {
            SyncImagesFromChatHistory();
        }

        EnsureBaseProfilePhotos(_pendingProfileExtraPhotos);
    }

    public void EnsureBaseProfilePhotos(IEnumerable<GalleryPhotoData> extraPhotos = null)
    {
        if (!_hasInitializedPhotos)
        {
            InitializePhotoCollection();
        }

        if (_baseProfilePhotos != null)
        {
            for (int i = 0; i < _baseProfilePhotos.Count; i++)
            {
                RegisterPhotoDataIfMissing(_baseProfilePhotos[i]);
            }
        }

        if (_autoRegisterDefaultProfilePhotos)
        {
            MessagesUI ui = MessagesManager.Instance?.GetMessagesUI() ?? FindAnyObjectByType<MessagesUI>(FindObjectsInactive.Include);

            RegisterPhotoDataIfMissing(new GalleryPhotoData(
                id: "LunaNormalSelfie",
                title: "Casual Selfie",
                imagePath: "Sprites/Phone/Gallery/LunaNormalSelfie1.png",
                sprite: ui != null ? ui.GetLunaNormalSelfieSprite() : MessagesUI.LoadSprite("Sprites/Phone/Gallery/LunaNormalSelfie1.png"),
                unlocked: true,
                isPersonalPhoto: true));

            RegisterPhotoDataIfMissing(new GalleryPhotoData(
                id: "LunaFlirtSelfie",
                title: "Personal Selfie",
                imagePath: "Sprites/Phone/Gallery/LunaFlirtSelfie1.png",
                sprite: ui != null ? ui.GetLunaFlirtSelfieSprite() : MessagesUI.LoadSprite("Sprites/Phone/Gallery/LunaFlirtSelfie1.png"),
                unlocked: true,
                isPersonalPhoto: true));

            RegisterPhotoDataIfMissing(new GalleryPhotoData(
                id: "DefaultAvatar",
                title: "Default Avatar",
                imagePath: "Sprites/Phone/Messaging/DefaultProfilePicture.png",
                sprite: ui != null ? ui.GetDefaultAvatarSprite() : MessagesUI.LoadSprite("Sprites/Phone/Messaging/DefaultProfilePicture.png"),
                unlocked: true,
                isPersonalPhoto: false));
        }

        if (extraPhotos != null)
        {
            foreach (GalleryPhotoData extra in extraPhotos)
            {
                RegisterPhotoDataIfMissing(extra);
            }
        }
    }

    private void RegisterPhotoDataIfMissing(GalleryPhotoData candidate)
    {
        if (candidate == null) return;

        string key = candidate.GetEffectiveImageKey();
        if (ContainsPhotoWithPathOrKey(key, candidate.Id))
        {
            return;
        }

        Sprite resolved = candidate.ResolveSprite();
        if (resolved == null)
        {
            return;
        }

        candidate.IsUnlocked = true;
        _photos.Add(candidate);
    }

    public Sprite FindPhotoSpriteByKey(string keyOrPath)
    {
        if (string.IsNullOrEmpty(keyOrPath)) return null;

        if (!_hasInitializedPhotos)
        {
            InitializePhotoCollection();
        }

        string normalized = keyOrPath.Replace('\\', '/');
        string fileName = Path.GetFileName(normalized);

        for (int i = 0; i < _photos.Count; i++)
        {
            GalleryPhotoData p = _photos[i];
            if (p == null) continue;

            if (string.Equals(p.GetEffectiveImageKey(), normalized, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.Id, normalized, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(p.ImagePath) &&
                 (string.Equals(p.ImagePath.Replace('\\', '/'), normalized, StringComparison.OrdinalIgnoreCase) ||
                  (!string.IsNullOrEmpty(fileName) && string.Equals(Path.GetFileName(p.ImagePath), fileName, StringComparison.OrdinalIgnoreCase)))))
            {
                return p.ResolveSprite();
            }
        }

        return null;
    }

    public void SyncImagesFromChatHistory()
    {
        if (MessagesManager.Instance == null) return;

        List<Contact> contacts = MessagesManager.Instance.GetContacts();
        if (contacts == null) return;

        for (int i = 0; i < contacts.Count; i++)
        {
            Contact c = contacts[i];
            if (c == null) continue;

            List<Message> messages = MessagesManager.Instance.GetContactMessages(c.Name());
            if (messages == null) continue;

            for (int m = 0; m < messages.Count; m++)
            {
                Message msg = messages[m];
                if (msg != null && msg.HasImage() && !string.IsNullOrEmpty(msg.ImagePath()))
                {
                    RegisterImagePathIfMissing(msg.ImagePath());
                }
            }
        }
    }

    public void NotifyChatImageReceived(string imagePath)
    {
        if (!_autoAddReceivedChatImages || string.IsNullOrEmpty(imagePath)) return;

        if (RegisterImagePathIfMissing(imagePath) && isActiveAndEnabled)
        {
            RefreshGallery();
        }
    }

    private bool RegisterImagePathIfMissing(string imagePath)
    {
        if (string.IsNullOrEmpty(imagePath)) return false;

        string normalized = imagePath.Replace('\\', '/');
        for (int i = 0; i < _photos.Count; i++)
        {
            GalleryPhotoData existing = _photos[i];
            if (existing == null) continue;

            if (string.Equals(existing.GetEffectiveImageKey(), normalized, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrEmpty(existing.ImagePath) &&
                 string.Equals(Path.GetFileName(existing.ImagePath), Path.GetFileName(normalized), StringComparison.OrdinalIgnoreCase)))
            {
                if (!existing.IsUnlocked)
                {
                    existing.IsUnlocked = true;
                    return true;
                }
                return false;
            }
        }

        Sprite sp = MessagesUI.LoadSprite(normalized);
        if (sp == null) return false;

        string baseName = Path.GetFileNameWithoutExtension(normalized);
        GalleryPhotoData added = new GalleryPhotoData(baseName, baseName, normalized, sp, unlocked: true);
        _photos.Add(added);
        return true;
    }

    private bool ContainsPhotoWithPathOrKey(string imagePath, string id = null)
    {
        string normalized = !string.IsNullOrEmpty(imagePath) ? imagePath.Replace('\\', '/') : string.Empty;
        string fileName = !string.IsNullOrEmpty(normalized) ? Path.GetFileName(normalized) : string.Empty;

        for (int i = 0; i < _photos.Count; i++)
        {
            GalleryPhotoData p = _photos[i];
            if (p == null) continue;

            if (!string.IsNullOrEmpty(id) && string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase))
                return true;

            if (!string.IsNullOrEmpty(normalized))
            {
                if (string.Equals(p.GetEffectiveImageKey(), normalized, StringComparison.OrdinalIgnoreCase))
                    return true;

                if (!string.IsNullOrEmpty(p.ImagePath) &&
                    string.Equals(Path.GetFileName(p.ImagePath), fileName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        return false;
    }

    public void AddOrUnlockPhoto(string id, string title, string imagePath, Sprite sprite = null, string defaultCaption = "")
    {
        for (int i = 0; i < _photos.Count; i++)
        {
            GalleryPhotoData existing = _photos[i];
            if (existing == null) continue;

            if ((!string.IsNullOrEmpty(id) && string.Equals(existing.Id, id, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(imagePath) && string.Equals(existing.ImagePath, imagePath, StringComparison.OrdinalIgnoreCase)))
            {
                existing.IsUnlocked = true;
                if (sprite != null) existing.DirectSprite = sprite;
                existing.ResolveSprite();
                if (isActiveAndEnabled) RefreshGallery();
                return;
            }
        }

        GalleryPhotoData added = new GalleryPhotoData(id, title, imagePath, sprite, unlocked: true, defaultCaption: defaultCaption);
        added.ResolveSprite();
        _photos.Add(added);

        if (isActiveAndEnabled)
        {
            RefreshGallery();
        }
    }

    public void UnlockPhotoByIdOrPath(string idOrPath)
    {
        if (string.IsNullOrEmpty(idOrPath)) return;

        bool changed = false;
        for (int i = 0; i < _photos.Count; i++)
        {
            GalleryPhotoData p = _photos[i];
            if (p == null) continue;

            if (string.Equals(p.Id, idOrPath, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.ImagePath, idOrPath, StringComparison.OrdinalIgnoreCase))
            {
                if (!p.IsUnlocked)
                {
                    p.IsUnlocked = true;
                    changed = true;
                }
            }
        }

        if (changed && isActiveAndEnabled)
        {
            RefreshGallery();
        }
    }

    private void AddPhotoFromPathEvent(string imagePath)
    {
        if (RegisterImagePathIfMissing(imagePath) && isActiveAndEnabled)
        {
            RefreshGallery();
        }
    }

    public List<string> ExportUnlockedPhotoPaths()
    {
        InitializePhotoCollection();
        List<string> unlocked = new List<string>();

        for (int i = 0; i < _photos.Count; i++)
        {
            GalleryPhotoData photo = _photos[i];
            if (photo != null && photo.IsUnlocked)
            {
                string key = !string.IsNullOrEmpty(photo.ImagePath) ? photo.ImagePath : photo.Id;
                if (!string.IsNullOrEmpty(key) && !unlocked.Contains(key))
                {
                    unlocked.Add(key);
                }
            }
        }

        return unlocked;
    }

    public void RestoreUnlockedPhotos(List<string> unlockedPaths)
    {
        InitializePhotoCollection();
        if (unlockedPaths == null) return;

        for (int i = 0; i < unlockedPaths.Count; i++)
        {
            string pathOrId = unlockedPaths[i];
            if (string.IsNullOrEmpty(pathOrId)) continue;

            UnlockPhotoByIdOrPath(pathOrId);
            RegisterImagePathIfMissing(pathOrId);
        }

        if (isActiveAndEnabled)
        {
            RefreshGallery();
        }
    }

}
