using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public partial class GalleryManager
{

    public void RefreshGallery()
    {
        EnsureGridComponents();
        if (_gridContainer == null) return;

        ClearSpawnedItems();

        int unlockedCount = 0;
        for (int i = 0; i < _photos.Count; i++)
        {
            GalleryPhotoData photo = _photos[i];
            if (photo == null || !photo.IsUnlocked) continue;

            Sprite sp = photo.ResolveSprite();
            if (sp == null) continue;

            GalleryPhotoItem item = SpawnPhotoItem(photo);
            if (item != null)
            {
                _spawnedItems.Add(item);
                unlockedCount++;
            }
        }

        if (_emptyGalleryText != null)
        {
            _emptyGalleryText.gameObject.SetActive(unlockedCount == 0);
        }

        RecalculateGridLayout();
        UpdateZoomStatusLabel();
    }

    private GalleryPhotoItem SpawnPhotoItem(GalleryPhotoData photo)
    {
        GameObject itemGO;
        if (_photoItemPrefab != null)
        {
            itemGO = Instantiate(_photoItemPrefab, _gridContainer);
        }
        else
        {
            itemGO = new GameObject($"Photo_{photo.Id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            itemGO.transform.SetParent(_gridContainer, false);
        }

        itemGO.SetActive(true);

        GalleryPhotoItem item = itemGO.GetComponent<GalleryPhotoItem>();
        if (item == null)
        {
            item = itemGO.AddComponent<GalleryPhotoItem>();
        }

        item.Initialize(photo, OnPhotoThumbnailClicked, _fillAndCropThumbnails);
        item.ApplyHoverStyle(
            _hoverBorderColor,
            _hoverBorderThickness,
            _hoverBorderStyle,
            _cornerBracketRatio,
            _enableHoverScale,
            _hoverScale,
            _hoverFadeDuration);

        return item;
    }

    private void ClearSpawnedItems()
    {
        _spawnedItems.Clear();
        if (_gridContainer == null) return;

        for (int i = _gridContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = _gridContainer.GetChild(i);
            if (_emptyGalleryText != null && child == _emptyGalleryText.transform) continue;
            Destroy(child.gameObject);
        }
    }

    private void ApplyHoverStyleToSpawnedItems()
    {
        for (int i = 0; i < _spawnedItems.Count; i++)
        {
            if (_spawnedItems[i] != null)
            {
                _spawnedItems[i].ApplyHoverStyle(
                    _hoverBorderColor,
                    _hoverBorderThickness,
                    _hoverBorderStyle,
                    _cornerBracketRatio,
                    _enableHoverScale,
                    _hoverScale,
                    _hoverFadeDuration);
            }
        }
    }

    public void RecalculateGridLayout()
    {
        if (_gridLayoutGroup == null || _gridContainer == null) return;

        Canvas.ForceUpdateCanvases();

        int cols = Mathf.Max(1, _currentColumns);
        _gridLayoutGroup.padding = new RectOffset(_paddingLeft, _paddingRight, _paddingTop, _paddingBottom);
        _gridLayoutGroup.spacing = _gridSpacing;
        _gridLayoutGroup.startCorner = GridLayoutGroup.Corner.UpperLeft;
        _gridLayoutGroup.startAxis = GridLayoutGroup.Axis.Horizontal;
        _gridLayoutGroup.childAlignment = TextAnchor.UpperLeft;
        _gridLayoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        _gridLayoutGroup.constraintCount = cols;

        float containerWidth = GetAvailableGridWidth();
        _lastKnownViewportWidth = containerWidth;

        float totalHorizontalPadding = _paddingLeft + _paddingRight;
        float totalHorizontalSpacing = _gridSpacing.x * (cols - 1);
        float usableWidth = Mathf.Max(_minCellSize * cols, containerWidth - totalHorizontalPadding - totalHorizontalSpacing);

        float cellWidth = Mathf.Max(_minCellSize, Mathf.Floor((usableWidth / cols) * 10f) / 10f);
        float cellHeight = Mathf.Max(_minCellSize, cellWidth * _cellHeightToWidthRatio);

        _gridLayoutGroup.cellSize = new Vector2(cellWidth, cellHeight);

        LayoutRebuilder.ForceRebuildLayoutImmediate(_gridContainer);

        for (int i = 0; i < _spawnedItems.Count; i++)
        {
            if (_spawnedItems[i] != null)
            {
                _spawnedItems[i].RefreshLayoutForCellSize();
            }
        }
    }

    private float GetAvailableGridWidth()
    {
        if (_galleryScrollRect != null && _galleryScrollRect.viewport != null && _galleryScrollRect.viewport.rect.width > 10f)
        {
            return _galleryScrollRect.viewport.rect.width;
        }

        if (_gridContainer != null)
        {
            if (_gridContainer.rect.width > 10f)
            {
                return _gridContainer.rect.width;
            }

            RectTransform parentRect = _gridContainer.parent as RectTransform;
            if (parentRect != null && parentRect.rect.width > 10f)
            {
                return parentRect.rect.width;
            }
        }

        if (_galleryScrollRect != null)
        {
            RectTransform scrollRectTransform = _galleryScrollRect.transform as RectTransform;
            if (scrollRectTransform != null && scrollRectTransform.rect.width > 10f)
            {
                return scrollRectTransform.rect.width;
            }
        }

        return 260f;
    }

    private IEnumerator RecalculateLayoutNextFrame()
    {
        yield return null;
        RecalculateGridLayout();
        if (_galleryScrollRect != null)
        {
            _galleryScrollRect.verticalNormalizedPosition = 1f;
        }
        _deferredLayoutCoroutine = null;
    }

    public void ToggleZoom()
    {
        if (_zoomColumnPresets == null || _zoomColumnPresets.Length == 0)
        {
            int fallbackCols = (_currentColumns == _defaultColumns) ? Mathf.Max(1, _defaultColumns / 2) : _defaultColumns;
            SetColumns(fallbackCols);
            return;
        }

        if (_currentZoomPresetIndex < 0 || _currentZoomPresetIndex >= _zoomColumnPresets.Length)
        {
            _currentZoomPresetIndex = 0;
        }

        _currentZoomPresetIndex = (_currentZoomPresetIndex + 1) % _zoomColumnPresets.Length;
        SetColumns(_zoomColumnPresets[_currentZoomPresetIndex]);
    }

    public void ZoomIn()
    {
        if (_zoomColumnPresets != null && _zoomColumnPresets.Length > 1)
        {
            int bestCols = _currentColumns;
            int bestDiff = int.MaxValue;
            for (int i = 0; i < _zoomColumnPresets.Length; i++)
            {
                int candidate = Mathf.Max(1, _zoomColumnPresets[i]);
                if (candidate < _currentColumns && (_currentColumns - candidate) < bestDiff)
                {
                    bestDiff = _currentColumns - candidate;
                    bestCols = candidate;
                }
            }

            if (bestCols < _currentColumns)
            {
                SetColumns(bestCols);
                return;
            }
        }

        if (_currentColumns > 1)
        {
            SetColumns(_currentColumns - 1);
        }
    }

    public void ZoomOut()
    {
        if (_zoomColumnPresets != null && _zoomColumnPresets.Length > 1)
        {
            int bestCols = _currentColumns;
            int bestDiff = int.MaxValue;
            for (int i = 0; i < _zoomColumnPresets.Length; i++)
            {
                int candidate = Mathf.Max(1, _zoomColumnPresets[i]);
                if (candidate > _currentColumns && (candidate - _currentColumns) < bestDiff)
                {
                    bestDiff = candidate - _currentColumns;
                    bestCols = candidate;
                }
            }

            if (bestCols > _currentColumns)
            {
                SetColumns(bestCols);
                return;
            }
        }

        if (_currentColumns < 8)
        {
            SetColumns(_currentColumns + 1);
        }
    }

    public void SetColumns(int columnCount)
    {
        _currentColumns = Mathf.Clamp(columnCount, 1, 8);
        SyncZoomPresetIndexFromColumns(_currentColumns);
        RecalculateGridLayout();
        UpdateZoomStatusLabel();
    }

    private void SyncZoomPresetIndexFromColumns(int cols)
    {
        if (_zoomColumnPresets == null || _zoomColumnPresets.Length == 0)
        {
            _currentZoomPresetIndex = 0;
            return;
        }

        for (int i = 0; i < _zoomColumnPresets.Length; i++)
        {
            if (_zoomColumnPresets[i] == cols)
            {
                _currentZoomPresetIndex = i;
                return;
            }
        }

        _currentZoomPresetIndex = Mathf.Clamp(_currentZoomPresetIndex, 0, _zoomColumnPresets.Length - 1);
    }

    private void UpdateZoomStatusLabel()
    {
        if (_zoomStatusText != null)
        {
            _zoomStatusText.text = $"{_currentColumns} col";
        }
    }

    private void OnPhotoThumbnailClicked(GalleryPhotoItem item)
    {
        if (item == null || item.PhotoData == null) return;

        _selectedPhoto = item.PhotoData;

        if (_isProfilePhotoSelectMode)
        {
            CompleteProfilePhotoSelect(_selectedPhoto);
            return;
        }

        if (_isQuickSelectMode && !string.IsNullOrEmpty(_quickSelectTargetContact) && _instantSendOnQuickSelect)
        {
            SendPhotoToContact(_selectedPhoto, _quickSelectTargetContact);
            return;
        }

        OpenPreview(_selectedPhoto);
    }

    public void OpenPreview(GalleryPhotoData photo)
    {
        if (photo == null) return;

        _selectedPhoto = photo;
        CloseContactSelector();

        if (_previewPanel == null)
        {
            if (_isProfilePhotoSelectMode)
            {
                CompleteProfilePhotoSelect(_selectedPhoto);
                return;
            }

            OnShareButtonClicked();
            return;
        }

        Sprite sp = photo.ResolveSprite();
        if (_previewImage != null)
        {
            _previewImage.sprite = sp;
            _previewImage.type = Image.Type.Simple;
            _previewImage.preserveAspect = true;
            _previewImage.color = Color.white;
        }

        if (_previewTitleText != null)
        {
            _previewTitleText.text = photo.Title;
        }

        if (_shareButtonLabel != null)
        {
            if (_isProfilePhotoSelectMode)
            {
                _shareButtonLabel.text = "Use as Profile Photo";
            }
            else if (_isQuickSelectMode && !string.IsNullOrEmpty(_quickSelectTargetContact))
            {
                _shareButtonLabel.text = $"Send to {_quickSelectTargetContact}";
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

        _previewPanel.SetActive(true);
        _previewPanel.transform.SetAsLastSibling();
    }

    public void ClosePreview()
    {
        if (_previewPanel != null)
        {
            _previewPanel.SetActive(false);
        }
    }

    public bool IsPreviewOpen()
    {
        return _previewPanel != null && _previewPanel.activeSelf;
    }

    public void OnShareButtonClicked()
    {
        if (_selectedPhoto == null) return;

        if (_isProfilePhotoSelectMode)
        {
            CompleteProfilePhotoSelect(_selectedPhoto);
            return;
        }

        if (_isQuickSelectMode && !string.IsNullOrEmpty(_quickSelectTargetContact))
        {
            if (MessagesManager.Instance == null || !MessagesManager.Instance.CanSendPhotoToContact(_quickSelectTargetContact))
            {
                MessagesManager.Instance?.TriggerBlockedPhotoSendMonologue();
                return;
            }

            SendPhotoToContact(_selectedPhoto, _quickSelectTargetContact);
            return;
        }

        if (MessagesManager.Instance == null || !MessagesManager.Instance.HasAnyContactRequiringPhoto())
        {
            MessagesManager.Instance?.TriggerBlockedPhotoSendMonologue();
            return;
        }

        OpenContactSelector();
    }

    public void OpenContactSelector()
    {
        if (_selectedPhoto == null || _contactSelectorPanel == null) return;

        if (MessagesManager.Instance == null || !MessagesManager.Instance.HasAnyContactRequiringPhoto())
        {
            MessagesManager.Instance?.TriggerBlockedPhotoSendMonologue();
            return;
        }

        PopulateContactSelectorList();
        _contactSelectorPanel.SetActive(true);
        _contactSelectorPanel.transform.SetAsLastSibling();
    }

    public void CloseContactSelector()
    {
        if (_contactSelectorPanel != null)
        {
            _contactSelectorPanel.SetActive(false);
        }
    }

    public bool IsContactSelectorOpen()
    {
        return _contactSelectorPanel != null && _contactSelectorPanel.activeSelf;
    }

    private void PopulateContactSelectorList()
    {
        if (_contactSelectorContainer == null) return;

        for (int i = _contactSelectorContainer.childCount - 1; i >= 0; i--)
        {
            Transform child = _contactSelectorContainer.GetChild(i);
            if (_emptyContactsText != null && child == _emptyContactsText.transform) continue;
            Destroy(child.gameObject);
        }

        List<Contact> writableContacts = MessagesManager.Instance != null
            ? MessagesManager.Instance.GetWritableContacts(_onlyContactsWithReceivedMessages)
            : new List<Contact>();

        List<Contact> validContacts = new List<Contact>();
        if (writableContacts != null && MessagesManager.Instance != null)
        {
            for (int i = 0; i < writableContacts.Count; i++)
            {
                Contact contact = writableContacts[i];
                if (contact != null && MessagesManager.Instance.CanSendPhotoToContact(contact.Name()))
                {
                    validContacts.Add(contact);
                }
            }
        }

        bool hasContacts = validContacts != null && validContacts.Count > 0;
        if (_emptyContactsText != null)
        {
            _emptyContactsText.gameObject.SetActive(!hasContacts);
        }

        if (!hasContacts) return;

        for (int i = 0; i < validContacts.Count; i++)
        {
            Contact contact = validContacts[i];
            if (contact == null) continue;

            string targetName = contact.Name();
            GameObject btnGO = CreateContactSelectorButton(contact);
            Button btn = btnGO.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SendPhotoToContact(_selectedPhoto, targetName));
            }
        }

        if (_contactSelectorContainer is RectTransform containerRect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);
        }
    }

    private GameObject CreateContactSelectorButton(Contact contact)
    {
        string contactName = contact != null ? contact.Name() : string.Empty;
        GameObject itemGO;

        if (_contactSelectorItemPrefab != null)
        {
            itemGO = Instantiate(_contactSelectorItemPrefab, _contactSelectorContainer);

            // If ContactButton.prefab from ContactsScreen was reused, remove navigation scripts
            // to prevent interference with the Gallery photo-sharing callback.
            ContactButtonHelper legacyHelper = itemGO.GetComponent<ContactButtonHelper>();
            if (legacyHelper != null)
            {
                legacyHelper.enabled = false;
                if (Application.isPlaying) Destroy(legacyHelper);
                else DestroyImmediate(legacyHelper);
            }

            TMP_Text label = itemGO.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = contactName;
            }

            MessagesUI ui = MessagesManager.Instance != null ? MessagesManager.Instance.GetMessagesUI() : null;
            Sprite avatar = ui != null ? ui.ResolveContactProfileSprite(contact) : null;
            MessagesUI.ApplyCircularAvatarToContactButton(itemGO, avatar);
        }
        else
        {
            itemGO = new GameObject($"SelectContact_{contactName}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            itemGO.transform.SetParent(_contactSelectorContainer, false);

            RectTransform rt = itemGO.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(200f, 30f);

            Image bg = itemGO.GetComponent<Image>();
            bg.color = new Color(0.92f, 0.92f, 0.95f, 1f);

            LayoutElement le = itemGO.GetComponent<LayoutElement>();
            le.preferredHeight = 28f;
            le.minHeight = 26f;
            le.flexibleWidth = 1f;

            GameObject textGO = new GameObject("Text (TMP)", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textGO.transform.SetParent(itemGO.transform, false);
            RectTransform textRect = textGO.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 2f);
            textRect.offsetMax = new Vector2(-8f, -2f);

            TextMeshProUGUI tmp = textGO.GetComponent<TextMeshProUGUI>();
            tmp.text = contactName;
            tmp.fontSize = 14f;
            tmp.color = new Color(0.15f, 0.15f, 0.18f, 1f);
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
        }

        itemGO.SetActive(true);
        return itemGO;
    }

    public void SendPhotoToContact(GalleryPhotoData photo, string contactName)
    {
        if (photo == null || string.IsNullOrEmpty(contactName) || MessagesManager.Instance == null)
        {
            Debug.LogWarning("[GalleryManager] Cannot send photo: invalid photo data or contact.");
            return;
        }

        if (!MessagesManager.Instance.CanSendPhotoToContact(contactName))
        {
            MessagesManager.Instance.TriggerBlockedPhotoSendMonologue();
            return;
        }

        Sprite sprite = photo.ResolveSprite();
        string imageKey = photo.GetEffectiveImageKey();
        string caption = photo.DefaultCaption;

        CloseContactSelector();
        ClosePreview();
        _isQuickSelectMode = false;
        _quickSelectTargetContact = string.Empty;
        _pendingQuickSelectContact = null;
        UpdateQuickSelectBanner();

        MessagesManager.Instance.SendImageMessageToContactAndOpenChat(contactName, imageKey, sprite, caption);

        if (EventBus.Instance != null)
        {
            if (!string.IsNullOrEmpty(photo.EventOnShare))
            {
                EventBus.Instance.Publish(photo.EventOnShare);
            }

            EventBus.Instance.Publish("Gallery_PhotoSent", new GalleryPhotoSentPayload
            {
                PhotoId = photo.Id,
                ImageKey = imageKey,
                ContactName = contactName
            });
        }
    }

    public void OpenQuickSelectForCurrentContact()
    {
        if (MessagesManager.Instance == null) return;

        string currentContact = MessagesManager.Instance.GetCurrentContactName();
        if (string.IsNullOrEmpty(currentContact))
        {
            Debug.LogWarning("[GalleryManager] No active contact selected for Quick-Select mode.");
            return;
        }

        OpenQuickSelectForContact(currentContact);
    }

    public void OpenQuickSelectForContact(string contactName)
    {
        if (string.IsNullOrEmpty(contactName)) return;

        if (MessagesManager.Instance == null || !MessagesManager.Instance.CanSendPhotoToContact(contactName))
        {
            MessagesManager.Instance?.TriggerBlockedPhotoSendMonologue();
            return;
        }

        _pendingQuickSelectContact = contactName;
        _isQuickSelectMode = true;
        _quickSelectTargetContact = contactName;

        PhoneStateMachine stateMachine = MessagesManager.Instance != null
            ? MessagesManager.Instance.GetPhoneStateMachine()
            : FindAnyObjectByType<PhoneStateMachine>(FindObjectsInactive.Include);

        if (stateMachine != null)
        {
            stateMachine.ChangeState((int)PhoneState.GALLERY);
        }
        else
        {
            gameObject.SetActive(true);
        }

        _isQuickSelectMode = true;
        _quickSelectTargetContact = contactName;
        _pendingQuickSelectContact = null;

        CloseContactSelector();
        ClosePreview();
        UpdateQuickSelectBanner();
        RefreshGallery();
    }

    public void OpenProfilePhotoSelect(
        Action<GalleryPhotoData> onPhotoSelected,
        Action onCancelled = null,
        string bannerMessage = "Choose profile picture",
        IEnumerable<GalleryPhotoData> extraBasePhotos = null)
    {
        _isQuickSelectMode = false;
        _quickSelectTargetContact = string.Empty;
        _pendingQuickSelectContact = null;

        _profileSelectBannerMessage = string.IsNullOrWhiteSpace(bannerMessage)
            ? "Choose profile picture"
            : bannerMessage;
        _pendingProfilePhotoSelect = true;
        _pendingOnProfilePhotoSelected = onPhotoSelected;
        _pendingOnProfilePhotoCancelled = onCancelled;
        _pendingProfileExtraPhotos = extraBasePhotos;

        PhoneStateMachine stateMachine = MessagesManager.Instance != null
            ? MessagesManager.Instance.GetPhoneStateMachine()
            : FindAnyObjectByType<PhoneStateMachine>(FindObjectsInactive.Include);

        if (stateMachine != null)
        {
            stateMachine.ChangeState((int)PhoneState.GALLERY);
        }
        else
        {
            gameObject.SetActive(true);
        }

        if (_pendingProfilePhotoSelect)
        {
            _isProfilePhotoSelectMode = true;
            _onProfilePhotoSelected = _pendingOnProfilePhotoSelected;
            _onProfilePhotoCancelled = _pendingOnProfilePhotoCancelled;
            _pendingProfilePhotoSelect = false;
            _pendingOnProfilePhotoSelected = null;
            _pendingOnProfilePhotoCancelled = null;
        }

        _pendingProfileExtraPhotos = null;
        EnsureBaseProfilePhotos(extraBasePhotos);
        CloseContactSelector();
        ClosePreview();
        UpdateQuickSelectBanner();
        RefreshGallery();
    }

    private void CompleteProfilePhotoSelect(GalleryPhotoData photo)
    {
        Action<GalleryPhotoData> callback = _onProfilePhotoSelected;
        _isProfilePhotoSelectMode = false;
        _onProfilePhotoSelected = null;
        _onProfilePhotoCancelled = null;
        _pendingProfilePhotoSelect = false;
        _pendingOnProfilePhotoSelected = null;
        _pendingOnProfilePhotoCancelled = null;
        _pendingProfileExtraPhotos = null;

        CloseContactSelector();
        ClosePreview();
        UpdateQuickSelectBanner();

        if (callback != null)
        {
            callback.Invoke(photo);
        }
        else
        {
            ReturnToConnectScreen();
        }
    }

    private void CancelProfilePhotoSelect()
    {
        Action cancelCallback = _onProfilePhotoCancelled;
        _isProfilePhotoSelectMode = false;
        _onProfilePhotoSelected = null;
        _onProfilePhotoCancelled = null;
        _pendingProfilePhotoSelect = false;
        _pendingOnProfilePhotoSelected = null;
        _pendingOnProfilePhotoCancelled = null;
        _pendingProfileExtraPhotos = null;

        CloseContactSelector();
        ClosePreview();
        UpdateQuickSelectBanner();

        if (cancelCallback != null)
        {
            cancelCallback.Invoke();
        }
        else
        {
            ReturnToConnectScreen();
        }
    }

    private static void ReturnToConnectScreen()
    {
        PhoneStateMachine stateMachine = MessagesManager.Instance != null
            ? MessagesManager.Instance.GetPhoneStateMachine()
            : FindAnyObjectByType<PhoneStateMachine>(FindObjectsInactive.Include);

        if (stateMachine != null)
        {
            stateMachine.ChangeState((int)PhoneState.CONNECT);
        }
    }

    public void CancelQuickSelectAndReturnToChat()
    {
        if (_isProfilePhotoSelectMode)
        {
            CancelProfilePhotoSelect();
            return;
        }

        string targetContact = _quickSelectTargetContact;
        _isQuickSelectMode = false;
        _quickSelectTargetContact = string.Empty;
        _pendingQuickSelectContact = null;
        UpdateQuickSelectBanner();

        if (!string.IsNullOrEmpty(targetContact) && MessagesManager.Instance != null)
        {
            MessagesManager.Instance.OpenContactConversation(targetContact);
        }
        else
        {
            PhoneStateMachine stateMachine = MessagesManager.Instance != null
                ? MessagesManager.Instance.GetPhoneStateMachine()
                : FindAnyObjectByType<PhoneStateMachine>(FindObjectsInactive.Include);

            stateMachine?.ChangeState((int)PhoneState.MESSAGING);
        }
    }

    private void RecordDefaultScrollTopOffset()
    {
        if (_hasRecordedDefaultScrollOffset) return;
        if (_galleryScrollRect == null)
        {
            ResolveMissingReferences();
        }

        if (_galleryScrollRect != null)
        {
            RectTransform scrollTransform = _galleryScrollRect.transform as RectTransform;
            if (scrollTransform != null)
            {
                float offset = scrollTransform.offsetMax.y;
                _defaultScrollTopOffset = (offset > -70f) ? offset : -52f;
                _hasRecordedDefaultScrollOffset = true;
            }
        }
    }

    private void AdjustScrollViewLayoutForBanner(bool isBannerActive)
    {
        RecordDefaultScrollTopOffset();

        if (_galleryScrollRect == null) return;
        RectTransform scrollTransform = _galleryScrollRect.transform as RectTransform;
        if (scrollTransform == null) return;

        if (_quickSelectBanner != null)
        {
            int scrollIndex = scrollTransform.GetSiblingIndex();
            int bannerIndex = _quickSelectBanner.transform.GetSiblingIndex();
            if (bannerIndex < scrollIndex)
            {
                _quickSelectBanner.transform.SetSiblingIndex(scrollIndex + 1);
            }
        }

        if (_previewPanel != null)
        {
            _previewPanel.transform.SetAsLastSibling();
        }
        if (_contactSelectorPanel != null)
        {
            _contactSelectorPanel.transform.SetAsLastSibling();
        }

        float bannerHeight = 40f;
        if (_quickSelectBanner != null)
        {
            RectTransform bannerRect = _quickSelectBanner.transform as RectTransform;
            if (bannerRect != null && bannerRect.rect.height > 1f)
            {
                bannerHeight = bannerRect.rect.height;
            }
        }

        float targetTopOffset = isBannerActive
            ? _defaultScrollTopOffset - bannerHeight
            : _defaultScrollTopOffset;

        Vector2 offsetMax = scrollTransform.offsetMax;
        if (Mathf.Abs(offsetMax.y - targetTopOffset) > 0.1f)
        {
            offsetMax.y = targetTopOffset;
            scrollTransform.offsetMax = offsetMax;

            _galleryScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void UpdateQuickSelectBanner()
    {
        bool showChatQuickSelect = _isQuickSelectMode && !string.IsNullOrEmpty(_quickSelectTargetContact);
        bool showBanner = showChatQuickSelect || _isProfilePhotoSelectMode;

        if (_quickSelectBanner != null)
        {
            _quickSelectBanner.SetActive(showBanner);
        }

        if (_quickSelectBannerText != null && showBanner)
        {
            _quickSelectBannerText.text = _isProfilePhotoSelectMode
                ? _profileSelectBannerMessage
                : $"Send photo to {_quickSelectTargetContact}";
        }

        AdjustScrollViewLayoutForBanner(showBanner);
    }

    public bool TryHandleBackButton()
    {
        if (IsContactSelectorOpen())
        {
            CloseContactSelector();
            return true;
        }

        if (IsPreviewOpen())
        {
            ClosePreview();
            return true;
        }

        if (_isProfilePhotoSelectMode)
        {
            CancelProfilePhotoSelect();
            return true;
        }

        if (_isQuickSelectMode && !string.IsNullOrEmpty(_quickSelectTargetContact))
        {
            CancelQuickSelectAndReturnToChat();
            return true;
        }

        return false;
    }

}
