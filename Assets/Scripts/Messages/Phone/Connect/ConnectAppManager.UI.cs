using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public partial class ConnectAppManager
{

    private void BuildCreateProfileView()
    {
        _createProfileView = new GameObject(
            "CreateProfileView",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline));
        _createProfileView.layer = gameObject.layer;
        _createProfileView.transform.SetParent(transform, false);

        RectTransform viewRect = _createProfileView.GetComponent<RectTransform>();
        StretchRect(viewRect, Vector2.zero, Vector2.zero);

        Image bgImg = _createProfileView.GetComponent<Image>();
        bgImg.sprite = GetRoundedCardSprite();
        bgImg.type = Image.Type.Sliced;
        bgImg.color = ScreenBgLight;

        UnityEngine.UI.Outline cardOutline = _createProfileView.GetComponent<UnityEngine.UI.Outline>();
        cardOutline.effectColor = new Color(0.84f, 0.85f, 0.90f, 1f);
        cardOutline.effectDistance = new Vector2(1.5f, -1.5f);

        GameObject accentStrip = new GameObject("TopAccent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        accentStrip.layer = gameObject.layer;
        accentStrip.transform.SetParent(_createProfileView.transform, false);
        RectTransform stripRect = accentStrip.GetComponent<RectTransform>();
        stripRect.anchorMin = new Vector2(0f, 1f);
        stripRect.anchorMax = new Vector2(1f, 1f);
        stripRect.pivot = new Vector2(0.5f, 1f);
        stripRect.anchoredPosition = Vector2.zero;
        stripRect.sizeDelta = new Vector2(0f, 8f);
        accentStrip.GetComponent<Image>().color = AccentPink;

        TMP_Text titleText = CreateText("Title", _createProfileView.transform, "Create your profile", 27f, FontStyles.Bold, InkDark);
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -20f);
        titleRect.sizeDelta = new Vector2(-32f, 40f);
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.raycastTarget = false;

        GameObject ringGO = new GameObject(
            "AvatarSelectorCircle",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button));
        ringGO.layer = gameObject.layer;
        ringGO.transform.SetParent(_createProfileView.transform, false);
        RectTransform ringRect = ringGO.GetComponent<RectTransform>();
        ringRect.anchorMin = new Vector2(0.5f, 1f);
        ringRect.anchorMax = new Vector2(0.5f, 1f);
        ringRect.pivot = new Vector2(0.5f, 1f);
        ringRect.anchoredPosition = new Vector2(0f, -68f);
        ringRect.sizeDelta = new Vector2(104f, 104f);

        Image ringImg = ringGO.GetComponent<Image>();
        ringImg.sprite = GetCircleFillSprite();
        ringImg.preserveAspect = true;
        ringImg.color = BorderDark;

        Button avatarBtn = ringGO.GetComponent<Button>();
        DisableNavigation(avatarBtn);
        avatarBtn.targetGraphic = ringImg;
        avatarBtn.onClick.AddListener(OnPickProfilePhotoClicked);

        GameObject innerCircle = new GameObject("InnerBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        innerCircle.layer = gameObject.layer;
        innerCircle.transform.SetParent(ringGO.transform, false);
        StretchRect(innerCircle.GetComponent<RectTransform>(), new Vector2(3f, 3f), new Vector2(-3f, -3f));
        Image innerImg = innerCircle.GetComponent<Image>();
        innerImg.sprite = GetCircleFillSprite();
        innerImg.preserveAspect = true;
        innerImg.color = CardSurfaceSoft;
        innerImg.raycastTarget = false;

        GameObject camGO = new GameObject("CameraIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        camGO.layer = gameObject.layer;
        camGO.transform.SetParent(ringGO.transform, false);
        RectTransform camRect = camGO.GetComponent<RectTransform>();
        camRect.anchorMin = new Vector2(0.5f, 0.5f);
        camRect.anchorMax = new Vector2(0.5f, 0.5f);
        camRect.pivot = new Vector2(0.5f, 0.5f);
        camRect.anchoredPosition = Vector2.zero;
        camRect.sizeDelta = new Vector2(50f, 50f);
        _cameraIconImage = camGO.GetComponent<Image>();
        _cameraIconImage.sprite = _cameraPickerSprite != null ? _cameraPickerSprite : GetCameraPickerSprite();
        _cameraIconImage.preserveAspect = true;
        _cameraIconImage.color = InkDark;
        _cameraIconImage.raycastTarget = false;

        GameObject avatarInner = new GameObject("AvatarMasked", typeof(RectTransform));
        avatarInner.layer = gameObject.layer;
        avatarInner.transform.SetParent(ringGO.transform, false);
        _avatarPreviewRingRect = avatarInner.GetComponent<RectTransform>();
        StretchRect(_avatarPreviewRingRect, new Vector2(3f, 3f), new Vector2(-3f, -3f));
        avatarInner.SetActive(false);

        UIHoverFeedback avatarHover = ringGO.AddComponent<UIHoverFeedback>();
        avatarHover.EnableScale = true;
        avatarHover.HoverScaleMultiplier = 1.06f;

        _avatarHoverTooltip = new GameObject("AvatarHoverTooltip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        _avatarHoverTooltip.layer = gameObject.layer;
        _avatarHoverTooltip.transform.SetParent(_createProfileView.transform, false);
        RectTransform tipRect = _avatarHoverTooltip.GetComponent<RectTransform>();
        tipRect.anchorMin = new Vector2(0.5f, 1f);
        tipRect.anchorMax = new Vector2(0.5f, 1f);
        tipRect.pivot = new Vector2(0.5f, 1f);
        tipRect.anchoredPosition = new Vector2(0f, -176f);
        tipRect.sizeDelta = new Vector2(224f, 28f);

        Image tipBg = _avatarHoverTooltip.GetComponent<Image>();
        tipBg.sprite = GetRoundedPillSprite();
        tipBg.type = Image.Type.Sliced;
        tipBg.color = new Color(0.086f, 0.086f, 0.118f, 0.94f);
        tipBg.raycastTarget = false;

        _avatarHoverTooltipLabel = CreateText(
            "TooltipLabel",
            _avatarHoverTooltip.transform,
            string.IsNullOrWhiteSpace(_avatarHoverTooltipText) ? "Choose profile picture" : _avatarHoverTooltipText,
            14.5f,
            FontStyles.Bold,
            Color.white);
        StretchRect(_avatarHoverTooltipLabel.rectTransform, new Vector2(10f, 0f), new Vector2(-10f, 0f));
        _avatarHoverTooltipLabel.alignment = TextAlignmentOptions.Center;
        _avatarHoverTooltipLabel.raycastTarget = false;
        _avatarHoverTooltip.SetActive(false);

        PointerHoverRelay hoverRelay = ringGO.AddComponent<PointerHoverRelay>();
        hoverRelay.Initialize(() => SetAvatarHoverTooltipVisible(true), () => SetAvatarHoverTooltipVisible(false));

        _requiredFields.Clear();

        CreateFormLabel("NameLabel", _createProfileView.transform, "Name:<color=#D6263D>*</color>", -214f);
        (_nameInput, _nameInputOutline) = CreateFormInputField("NameInput", _createProfileView.transform, "Enter display name...", -210f, 28, singleLine: true, fieldHeight: 44f);
        _nameInput.onValueChanged.AddListener(OnNameFieldChanged);
        _requiredFields.Add(new RequiredFieldBinding { input = _nameInput, outline = _nameInputOutline });

        BuildUseRealNameButton(-264f);

        CreateFormLabel("FirstNameLabel", _createProfileView.transform, "First name:", -314f);
        (_firstNameInput, _) = CreateFormInputField("FirstNameInput", _createProfileView.transform, "Optional", -310f, 24, singleLine: true, fieldHeight: 44f);

        CreateFormLabel("DescriptionLabel", _createProfileView.transform, "Description:", -370f);
        (_bioInput, _) = CreateFormInputField("BioInput", _createProfileView.transform, "Add a short bio... (Optional)", -366f, 140, singleLine: false, fieldHeight: 88f);

        BuildLocationPermissionToggle(-470f);

        _validationErrorText = CreateText(
            "ValidationError",
            _createProfileView.transform,
            GetRequiredFieldsErrorText(),
            15.5f,
            FontStyles.Bold,
            ErrorRed);
        RectTransform errRect = _validationErrorText.rectTransform;
        errRect.anchorMin = new Vector2(0f, 1f);
        errRect.anchorMax = new Vector2(1f, 1f);
        errRect.pivot = new Vector2(0.5f, 1f);
        errRect.anchoredPosition = new Vector2(0f, -550f);
        errRect.sizeDelta = new Vector2(-36f, 44f);
        _validationErrorText.alignment = TextAlignmentOptions.Center;
        _validationErrorText.textWrappingMode = TextWrappingModes.Normal;
        _validationErrorText.raycastTarget = false;
        _validationErrorText.gameObject.SetActive(false);

        TMP_Text privacyNote = CreateText(
            "PrivacyHint",
            _createProfileView.transform,
            "* Required field. Only share details you want visible online.",
            13.5f,
            FontStyles.Italic,
            MutedSlate);
        RectTransform noteRect = privacyNote.rectTransform;
        noteRect.anchorMin = new Vector2(0f, 1f);
        noteRect.anchorMax = new Vector2(1f, 1f);
        noteRect.pivot = new Vector2(0.5f, 1f);
        noteRect.anchoredPosition = new Vector2(0f, -600f);
        noteRect.sizeDelta = new Vector2(-44f, 34f);
        privacyNote.alignment = TextAlignmentOptions.Center;
        privacyNote.textWrappingMode = TextWrappingModes.Normal;
        privacyNote.raycastTarget = false;

        GameObject doneGO = new GameObject(
            "DoneButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(Button));
        doneGO.layer = gameObject.layer;
        doneGO.transform.SetParent(_createProfileView.transform, false);

        RectTransform doneRect = doneGO.GetComponent<RectTransform>();
        doneRect.anchorMin = new Vector2(0.5f, 0f);
        doneRect.anchorMax = new Vector2(0.5f, 0f);
        doneRect.pivot = new Vector2(0.5f, 0f);
        doneRect.anchoredPosition = new Vector2(0f, 30f);
        doneRect.sizeDelta = new Vector2(192f, 54f);

        Image doneImg = doneGO.GetComponent<Image>();
        doneImg.sprite = GetRoundedPillSprite();
        doneImg.type = Image.Type.Sliced;
        doneImg.color = CardWhite;

        UnityEngine.UI.Outline doneOutline = doneGO.GetComponent<UnityEngine.UI.Outline>();
        doneOutline.effectColor = BorderDark;
        doneOutline.effectDistance = new Vector2(2.5f, -2.5f);

        _doneButton = doneGO.GetComponent<Button>();
        DisableNavigation(_doneButton);
        _doneButton.targetGraphic = doneImg;
        _doneButton.onClick.AddListener(OnDoneCreateProfileClicked);
        doneGO.AddComponent<UIHoverFeedback>();

        TMP_Text doneText = CreateText("DoneText", doneGO.transform, "Done", 24f, FontStyles.Bold, InkDark);
        StretchRect(doneText.rectTransform, Vector2.zero, Vector2.zero);
        doneText.alignment = TextAlignmentOptions.Center;
        doneText.raycastTarget = false;

        UpdateAvatarPreviewUI();
    }

    private void CreateFormLabel(string name, Transform parent, string text, float topY)
    {
        TMP_Text label = CreateText(name, parent, text, 20f, FontStyles.Bold, InkDark);
        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(24f, topY);
        rect.sizeDelta = new Vector2(126f, 40f);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
    }

    private (TMP_InputField, UnityEngine.UI.Outline) CreateFormInputField(
        string name,
        Transform parent,
        string placeholder,
        float topY,
        int charLimit,
        bool singleLine = true,
        float fieldHeight = 46f)
    {
        GameObject inputGO = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(TMP_InputField));
        inputGO.layer = gameObject.layer;
        inputGO.transform.SetParent(parent, false);

        RectTransform inputRect = inputGO.GetComponent<RectTransform>();
        inputRect.anchorMin = new Vector2(0f, 1f);
        inputRect.anchorMax = new Vector2(1f, 1f);
        inputRect.pivot = new Vector2(0f, 1f);
        inputRect.offsetMin = new Vector2(154f, topY - fieldHeight);
        inputRect.offsetMax = new Vector2(-24f, topY);

        Image bgImg = inputGO.GetComponent<Image>();
        bgImg.sprite = GetRoundedCardSprite();
        bgImg.type = Image.Type.Sliced;
        bgImg.color = CardWhite;

        UnityEngine.UI.Outline outline = inputGO.GetComponent<UnityEngine.UI.Outline>();
        outline.effectColor = BorderDark;
        outline.effectDistance = new Vector2(2f, -2f);

        GameObject textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
        textArea.layer = gameObject.layer;
        textArea.transform.SetParent(inputGO.transform, false);
        RectTransform areaRect = textArea.GetComponent<RectTransform>();
        StretchRect(areaRect, new Vector2(10f, singleLine ? 4f : 8f), new Vector2(-10f, singleLine ? -4f : -8f));

        TMP_Text placeholderTxt = CreateText("Placeholder", textArea.transform, placeholder, 16.5f, FontStyles.Italic, new Color(0.55f, 0.56f, 0.62f, 1f));
        StretchRect(placeholderTxt.rectTransform, Vector2.zero, Vector2.zero);
        placeholderTxt.alignment = singleLine ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.TopLeft;
        placeholderTxt.textWrappingMode = singleLine ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
        placeholderTxt.raycastTarget = false;

        TMP_Text textComp = CreateText("Text", textArea.transform, string.Empty, 18f, FontStyles.Normal, InkDark);
        StretchRect(textComp.rectTransform, Vector2.zero, Vector2.zero);
        textComp.alignment = singleLine ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.TopLeft;
        textComp.textWrappingMode = singleLine ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
        textComp.richText = false;

        TMP_InputField field = inputGO.GetComponent<TMP_InputField>();
        Navigation nav = field.navigation;
        nav.mode = Navigation.Mode.None;
        field.navigation = nav;
        field.targetGraphic = bgImg;
        field.textViewport = areaRect;
        field.textComponent = textComp;
        field.placeholder = placeholderTxt;
        field.pointSize = 18f;
        field.characterLimit = charLimit;
        field.lineType = singleLine ? TMP_InputField.LineType.SingleLine : TMP_InputField.LineType.MultiLineNewline;
        field.restoreOriginalTextOnEscape = false;
        field.richText = false;
        if (_sharedFont != null) field.fontAsset = _sharedFont;

        return (field, outline);
    }

    private void BuildUseRealNameButton(float topY)
    {
        GameObject btnGO = new GameObject(
            "UseRealNameButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(Button));
        btnGO.layer = gameObject.layer;
        btnGO.transform.SetParent(_createProfileView.transform, false);

        RectTransform btnRect = btnGO.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0f, 1f);
        btnRect.anchorMax = new Vector2(1f, 1f);
        btnRect.pivot = new Vector2(0f, 1f);
        btnRect.offsetMin = new Vector2(154f, topY - 36f);
        btnRect.offsetMax = new Vector2(-58f, topY);

        _useRealNameButtonImage = btnGO.GetComponent<Image>();
        _useRealNameButtonImage.color = CardWhite;

        UnityEngine.UI.Outline outline = btnGO.GetComponent<UnityEngine.UI.Outline>();
        outline.effectColor = BorderDark;
        outline.effectDistance = new Vector2(2f, -2f);

        _useRealNameButton = btnGO.GetComponent<Button>();
        DisableNavigation(_useRealNameButton);
        _useRealNameButton.targetGraphic = _useRealNameButtonImage;
        _useRealNameButton.onClick.AddListener(OnUseRealNameClicked);

        TMP_Text label = CreateText("Label", btnGO.transform, "use ur real name", 16f, FontStyles.Bold, InkDark);
        StretchRect(label.rectTransform, new Vector2(6f, 0f), new Vector2(-6f, 0f));
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    private void BuildLocationPermissionToggle(float topY)
    {
        GameObject rowGO = new GameObject(
            "LocationPermissionRow",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(Toggle));
        rowGO.layer = gameObject.layer;
        rowGO.transform.SetParent(_createProfileView.transform, false);

        RectTransform rowRect = rowGO.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0f, 1f);
        rowRect.anchorMax = new Vector2(1f, 1f);
        rowRect.pivot = new Vector2(0.5f, 1f);
        rowRect.offsetMin = new Vector2(24f, topY - 68f);
        rowRect.offsetMax = new Vector2(-24f, topY);

        Image rowBg = rowGO.GetComponent<Image>();
        rowBg.sprite = GetRoundedCardSprite();
        rowBg.type = Image.Type.Sliced;
        rowBg.color = CardWhite;

        UnityEngine.UI.Outline rowOutline = rowGO.GetComponent<UnityEngine.UI.Outline>();
        rowOutline.effectColor = BorderSoft;
        rowOutline.effectDistance = new Vector2(1.5f, -1.5f);

        TMP_Text titleTxt = CreateText("Title", rowGO.transform, "Device location", 17f, FontStyles.Bold, InkDark);
        RectTransform titleRect = titleTxt.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0f, 1f);
        titleRect.offsetMin = new Vector2(14f, -30f);
        titleRect.offsetMax = new Vector2(-82f, -8f);
        titleTxt.alignment = TextAlignmentOptions.MidlineLeft;
        titleTxt.raycastTarget = false;

        TMP_Text subTxt = CreateText("Subtitle", rowGO.transform, "Allow Connect to access your device location", 13.5f, FontStyles.Normal, MutedSlate);
        RectTransform subRect = subTxt.rectTransform;
        subRect.anchorMin = new Vector2(0f, 0f);
        subRect.anchorMax = new Vector2(1f, 1f);
        subRect.pivot = new Vector2(0f, 0.5f);
        subRect.offsetMin = new Vector2(14f, 6f);
        subRect.offsetMax = new Vector2(-82f, -28f);
        subTxt.alignment = TextAlignmentOptions.TopLeft;
        subTxt.textWrappingMode = TextWrappingModes.Normal;
        subTxt.raycastTarget = false;

        GameObject trackGO = new GameObject("SwitchTrack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        trackGO.layer = gameObject.layer;
        trackGO.transform.SetParent(rowGO.transform, false);
        RectTransform trackRect = trackGO.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(1f, 0.5f);
        trackRect.anchorMax = new Vector2(1f, 0.5f);
        trackRect.pivot = new Vector2(1f, 0.5f);
        trackRect.anchoredPosition = new Vector2(-14f, 0f);
        trackRect.sizeDelta = new Vector2(54f, 30f);

        _locationToggleTrack = trackGO.GetComponent<Image>();
        _locationToggleTrack.sprite = GetRoundedPillSprite();
        _locationToggleTrack.type = Image.Type.Sliced;
        _locationToggleTrack.raycastTarget = false;

        GameObject knobGO = new GameObject("SwitchKnob", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        knobGO.layer = gameObject.layer;
        knobGO.transform.SetParent(trackGO.transform, false);
        _locationToggleKnob = knobGO.GetComponent<RectTransform>();
        _locationToggleKnob.anchorMin = new Vector2(0.5f, 0.5f);
        _locationToggleKnob.anchorMax = new Vector2(0.5f, 0.5f);
        _locationToggleKnob.pivot = new Vector2(0.5f, 0.5f);
        _locationToggleKnob.sizeDelta = new Vector2(24f, 24f);

        Image knobImg = knobGO.GetComponent<Image>();
        knobImg.sprite = GetCircleFillSprite();
        knobImg.preserveAspect = true;
        knobImg.color = CardWhite;
        knobImg.raycastTarget = false;

        _locationToggle = rowGO.GetComponent<Toggle>();
        Navigation toggleNav = _locationToggle.navigation;
        toggleNav.mode = Navigation.Mode.None;
        _locationToggle.navigation = toggleNav;
        _locationToggle.targetGraphic = rowBg;
        _locationToggle.graphic = null;
        _locationToggle.isOn = false;
        _locationToggle.onValueChanged.AddListener(_ => UpdateLocationToggleVisual());
        UpdateLocationToggleVisual();
    }

    private void UpdateLocationToggleVisual()
    {
        bool isOn = _locationToggle != null && _locationToggle.isOn;
        if (_locationToggleTrack != null)
        {
            _locationToggleTrack.color = isOn ? AccentPink : new Color(0.76f, 0.78f, 0.84f, 1f);
        }
        if (_locationToggleKnob != null)
        {
            _locationToggleKnob.anchoredPosition = new Vector2(isOn ? 12f : -12f, 0f);
        }
    }

    private void SetAvatarHoverTooltipVisible(bool visible)
    {
        if (_avatarHoverTooltip == null) return;
        if (visible && _avatarHoverTooltipLabel != null)
        {
            _avatarHoverTooltipLabel.text = string.IsNullOrWhiteSpace(_avatarHoverTooltipText)
                ? "Choose profile picture"
                : _avatarHoverTooltipText;
        }
        _avatarHoverTooltip.SetActive(visible);
    }

    private void OnPickProfilePhotoClicked()
    {
        SetAvatarHoverTooltipVisible(false);
        UnfocusAllInputs();

        GalleryManager gallery = GalleryManager.Instance != null
            ? GalleryManager.Instance
            : (_phoneStateMachine != null && _phoneStateMachine.GetGalleryTab() != null
                ? _phoneStateMachine.GetGalleryTab().GetComponentInChildren<GalleryManager>(true)
                : FindAnyObjectByType<GalleryManager>(FindObjectsInactive.Include));

        if (gallery == null)
        {
            Debug.LogWarning("[ConnectAppManager] GalleryManager not found for profile photo selection.");
            return;
        }

        List<GalleryPhotoData> extraBasePhotos = new List<GalleryPhotoData>
        {
            new GalleryPhotoData(
                id: "BookwormAvatar",
                title: "Bookworm Avatar",
                imagePath: string.Empty,
                sprite: _bookwormAvatarSprite != null ? _bookwormAvatarSprite : GetBookAvatarSprite(),
                unlocked: true,
                isPersonalPhoto: false)
        };

        if (_casualSelfieSprite != null)
        {
            extraBasePhotos.Add(new GalleryPhotoData(
                id: "LunaNormalSelfie",
                title: "Casual Selfie",
                imagePath: "Sprites/Phone/Gallery/LunaNormalSelfie1.png",
                sprite: _casualSelfieSprite,
                unlocked: true,
                isPersonalPhoto: true));
        }

        if (_personalSelfieSprite != null)
        {
            extraBasePhotos.Add(new GalleryPhotoData(
                id: "LunaFlirtSelfie",
                title: "Personal Selfie",
                imagePath: "Sprites/Phone/Gallery/LunaFlirtSelfie1.png",
                sprite: _personalSelfieSprite,
                unlocked: true,
                isPersonalPhoto: true));
        }

        string bannerTitle = string.IsNullOrWhiteSpace(_avatarHoverTooltipText)
            ? "Choose profile picture"
            : _avatarHoverTooltipText;

        gallery.OpenProfilePhotoSelect(
            OnProfilePhotoChosenFromGallery,
            OnProfilePhotoSelectionCancelled,
            bannerTitle,
            extraBasePhotos);
    }

    private void OnProfilePhotoChosenFromGallery(GalleryPhotoData photo)
    {
        if (photo != null)
        {
            _hasSelectedProfilePhoto = true;
            _selectedAvatarImagePath = photo.GetEffectiveImageKey();
            _selectedAvatarSprite = photo.ResolveSprite();
            _selectedPhotoIsPersonal = photo.IsPersonalPortraitPhoto();
            _selectedAvatarIndex = _selectedPhotoIsPersonal ? 2 : 0;
        }

        ReturnFromGalleryToCreateProfile();
    }

    private void OnProfilePhotoSelectionCancelled()
    {
        ReturnFromGalleryToCreateProfile();
    }

    private void ReturnFromGalleryToCreateProfile()
    {
        if (_phoneStateMachine == null)
        {
            _phoneStateMachine = GetComponentInParent<PhoneStateMachine>();
        }

        if (_phoneStateMachine != null && _phoneStateMachine.GetCurrentState() != PhoneState.CONNECT)
        {
            _phoneStateMachine.ChangeState((int)PhoneState.CONNECT);
        }
        else
        {
            RenderCurrentState();
        }
    }

    private void UpdateAvatarPreviewUI()
    {
        bool showChosenPhoto = _hasSelectedProfilePhoto && _selectedAvatarSprite != null;

        if (_cameraIconImage != null)
        {
            if (!showChosenPhoto)
            {
                _cameraIconImage.sprite = _cameraPickerSprite != null ? _cameraPickerSprite : GetCameraPickerSprite();
            }
            _cameraIconImage.gameObject.SetActive(!showChosenPhoto);
        }

        if (_avatarPreviewRingRect != null)
        {
            _avatarPreviewRingRect.gameObject.SetActive(showChosenPhoto);
            if (showChosenPhoto)
            {
                MessagesUI.ApplyCircularAvatar(_avatarPreviewRingRect, _selectedAvatarSprite, Color.white, coverCrop: true);
            }
        }
    }

    private void OnUseRealNameClicked()
    {
        string realName = PlayerNameService.GetActivePlayerName();
        if (string.IsNullOrWhiteSpace(realName))
        {
            realName = PlayerNameService.DefaultPlayerName;
        }

        _usedRealName = true;
        if (_nameInput != null)
        {
            _suppressNameChangedCallback = true;
            _nameInput.text = realName;
            _suppressNameChangedCallback = false;
        }

        ClearValidationError();
        UpdateUseRealNameButtonVisual();
    }

    private void OnNameFieldChanged(string currentText)
    {
        if (_suppressNameChangedCallback)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(currentText))
        {
            ClearValidationError();
        }

        string realName = PlayerNameService.GetActivePlayerName();
        _usedRealName = !string.IsNullOrWhiteSpace(currentText) &&
                        !string.IsNullOrWhiteSpace(realName) &&
                        currentText.IndexOf(realName, StringComparison.OrdinalIgnoreCase) >= 0;
        UpdateUseRealNameButtonVisual();
    }

    private void UpdateUseRealNameButtonVisual()
    {
        if (_useRealNameButtonImage != null)
        {
            _useRealNameButtonImage.color = _usedRealName ? RealNameFill : CardWhite;
        }
    }

    private string GetRequiredFieldsErrorText()
    {
        return string.IsNullOrWhiteSpace(_requiredFieldsErrorMessage)
            ? "* Please fill in all required fields marked with *."
            : _requiredFieldsErrorMessage;
    }

    private void ClearValidationError()
    {
        if (_validationErrorText != null)
        {
            _validationErrorText.gameObject.SetActive(false);
        }

        for (int i = 0; i < _requiredFields.Count; i++)
        {
            if (_requiredFields[i].outline != null)
            {
                _requiredFields[i].outline.effectColor = BorderDark;
            }
        }

        if (_nameInputOutline != null)
        {
            _nameInputOutline.effectColor = BorderDark;
        }
    }

    private bool ValidateRequiredFields(out TMP_InputField firstMissing)
    {
        firstMissing = null;
        bool allValid = true;

        for (int i = 0; i < _requiredFields.Count; i++)
        {
            RequiredFieldBinding binding = _requiredFields[i];
            if (binding.input == null) continue;

            bool missing = string.IsNullOrWhiteSpace(binding.input.text);
            if (binding.outline != null)
            {
                binding.outline.effectColor = missing ? ErrorRed : BorderDark;
            }

            if (missing)
            {
                allValid = false;
                if (firstMissing == null)
                {
                    firstMissing = binding.input;
                }
            }
        }

        return allValid;
    }

    private void ShowRequiredFieldsValidationError(TMP_InputField firstMissing)
    {
        if (_validationErrorText != null)
        {
            _validationErrorText.text = GetRequiredFieldsErrorText();
            _validationErrorText.gameObject.SetActive(true);
        }

        if (firstMissing != null)
        {
            firstMissing.Select();
            firstMissing.ActivateInputField();
        }
    }

    private void OnDoneCreateProfileClicked()
    {
        if (!ValidateRequiredFields(out TMP_InputField firstMissing))
        {
            ShowRequiredFieldsValidationError(firstMissing);
            return;
        }

        string enteredName = _nameInput != null ? _nameInput.text.Trim() : string.Empty;
        CompleteProfileCreation(enteredName);
    }

    private void CompleteProfileCreation(string displayName)
    {
        UnfocusAllInputs();
        SetAvatarHoverTooltipVisible(false);

        string firstName = _firstNameInput != null ? _firstNameInput.text.Trim() : string.Empty;
        string enteredBio = _bioInput != null ? _bioInput.text.Trim() : string.Empty;
        bool allowLocation = _locationToggle != null && _locationToggle.isOn;
        bool isPersonalPhoto = _hasSelectedProfilePhoto && _selectedPhotoIsPersonal;

        string realName = PlayerNameService.GetActivePlayerName();
        bool disclosesRealName = _usedRealName ||
                                 (!string.IsNullOrWhiteSpace(realName) &&
                                  displayName.IndexOf(realName, StringComparison.OrdinalIgnoreCase) >= 0);

        int routeIndex = ComputeChoice1PrivacyRoute(
            displayName,
            disclosesRealName,
            firstName,
            allowLocation,
            isPersonalPhoto);

        int branchNodeId = routeIndex switch
        {
            0 => 1,
            2 => 3,
            _ => 2
        };

        string defaultBio = routeIndex switch
        {
            0 => "Here for reading discussions and fan theories.",
            2 => allowLocation ? "Student at Rainfall High School" : "Open book, say hi!",
            _ => !string.IsNullOrWhiteSpace(firstName) ? $"Hi, I'm {firstName}." : "New to Connect."
        };

        string bioSummary = !string.IsNullOrWhiteSpace(enteredBio) ? enteredBio : defaultBio;

        s_profileData = new ConnectProfileData
        {
            displayName = displayName,
            handle = FormatHandle(displayName),
            usedRealName = disclosesRealName,
            firstName = firstName,
            schoolName = allowLocation ? "Rainfall High School" : string.Empty,
            avatarIndex = _selectedAvatarIndex,
            avatarImagePath = _hasSelectedProfilePhoto ? _selectedAvatarImagePath : string.Empty,
            allowLocationAccess = allowLocation,
            isPersonalPhoto = isPersonalPhoto,
            isPrivateAccount = false,
            resolvedPrivacyRoute = routeIndex,
            bioText = bioSummary
        };

        s_posts.Clear();
        EnsureInitialDay1Post();
        SyncProfilePhotoDecisionVariable();

        ApplyChoice1NarrativeOutcome(routeIndex, branchNodeId);

        s_activeTab = ConnectTab.Profile;
        RenderCurrentState();
        TryStartNavigationTutorialAfterProfileCreation();

        if (SaveManager.HasInstance && SaveManager.Instance.HasActiveSlot)
        {
            SaveManager.Instance.SaveCurrentSlot();
        }
    }

    private static int ComputeChoice1PrivacyRoute(
        string displayName,
        bool disclosesRealName,
        string firstName,
        bool allowLocationAccess,
        bool hasPersonalPhoto)
    {
        bool hasFirstName = !string.IsNullOrWhiteSpace(firstName);
        bool multiWordRealName = disclosesRealName && displayName.Contains(" ");

        int exposureScore = 0;
        if (disclosesRealName) exposureScore += 1;
        if (multiWordRealName) exposureScore += 1;
        if (hasFirstName) exposureScore += 1;
        if (allowLocationAccess) exposureScore += 2;
        if (hasPersonalPhoto) exposureScore += 1;

        if (exposureScore == 0)
        {
            return 0;
        }

        if (exposureScore >= 3 || (allowLocationAccess && (disclosesRealName || hasFirstName || hasPersonalPhoto)))
        {
            return 2;
        }

        return 1;
    }

    private static void ApplyChoice1NarrativeOutcome(int routeIndex, int branchNodeId)
    {
        MessagesManager messages = MessagesManager.Instance;
        NarrativeNode node0 = messages != null ? messages.GetNarrativeNode(0) : null;
        Option chosenOption = null;
        if (node0 != null && node0.Options() != null && routeIndex >= 0 && routeIndex < node0.Options().Length)
        {
            chosenOption = node0.Options()[routeIndex];
        }

        if (chosenOption != null)
        {
            chosenOption.ApplyReputationImpact();
        }
        else if (ReputationManager.Instance != null)
        {
            if (routeIndex == 0) ReputationManager.Instance.AddReputation(DayManager.ChoiceReputationStep);
            else if (routeIndex == 2) ReputationManager.Instance.SubtractReputation(DayManager.ChoiceReputationStep);
        }

        string choiceEvent = !string.IsNullOrEmpty(chosenOption?.eventToPublish)
            ? chosenOption.eventToPublish
            : routeIndex switch
            {
                0 => "Choice1_Safe",
                2 => "Choice1_Risky",
                _ => "Choice1_Neutral"
            };

        if (EventBus.Instance != null)
        {
            EventBus.Instance.Publish(choiceEvent);
        }

        if (DecisionDataManager.Instance != null)
        {
            DecisionDataManager.Instance.SetOrAddIntVariable("Scenario_Node_0", routeIndex);
            DecisionDataManager.Instance.SetOrAddIntVariable("Scenario_NodeNext_0", branchNodeId);
            DecisionDataManager.Instance.SetOrAddIntVariable("Scenario_Choice_1", routeIndex);
        }

        if (messages != null)
        {
            messages.MarkContactNotificationsAsRead("Connect");
            messages.SetContactNarrativeStateSilently("Connect", branchNodeId);
        }

        if (EventBus.Instance != null)
        {
            EventBus.Instance.Publish(GameEvents.D1ProfileEnd);
        }
    }

    private static void UnfocusAllInputs()
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
        {
            if (EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }
    }

    private void BuildMainConnectView()
    {
        _mainConnectView = new GameObject("MainConnectView", typeof(RectTransform));
        _mainConnectView.layer = gameObject.layer;
        _mainConnectView.transform.SetParent(transform, false);
        StretchRect(_mainConnectView.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero);

        BuildTopHeaderBar();
        BuildEmptyInboxPanel();
        BuildProfileFeedView();
        BuildNavigationTutorialOverlay();
        BuildPersistentBottomNavBar();
    }

    private void BuildTopHeaderBar()
    {
        _topHeaderBar = new GameObject("ConnectTopHeader", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        _topHeaderBar.layer = gameObject.layer;
        _topHeaderBar.transform.SetParent(_mainConnectView.transform, false);

        RectTransform headerRect = _topHeaderBar.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.anchoredPosition = Vector2.zero;
        headerRect.sizeDelta = new Vector2(0f, 64f);

        Image bgImg = _topHeaderBar.GetComponent<Image>();
        bgImg.sprite = GetRoundedCardSprite();
        bgImg.type = Image.Type.Sliced;
        bgImg.color = TopHeaderBg;

        GameObject logoGO = new GameObject("Logo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        logoGO.layer = gameObject.layer;
        logoGO.transform.SetParent(_topHeaderBar.transform, false);
        RectTransform logoRect = logoGO.GetComponent<RectTransform>();
        logoRect.anchorMin = new Vector2(0f, 0.5f);
        logoRect.anchorMax = new Vector2(0f, 0.5f);
        logoRect.pivot = new Vector2(0f, 0.5f);
        logoRect.anchoredPosition = new Vector2(14f, 0f);
        logoRect.sizeDelta = new Vector2(36f, 36f);
        _topHeaderLogoImage = logoGO.GetComponent<Image>();
        _topHeaderLogoImage.preserveAspect = true;
        _topHeaderLogoImage.raycastTarget = false;

        TMP_Text brandText = CreateText("Brand", _topHeaderBar.transform, "Connect", 24f, FontStyles.Bold, Color.white);
        RectTransform brandRect = brandText.rectTransform;
        brandRect.anchorMin = new Vector2(0f, 0f);
        brandRect.anchorMax = new Vector2(0.55f, 1f);
        brandRect.offsetMin = new Vector2(58f, 0f);
        brandRect.offsetMax = new Vector2(0f, 0f);
        brandText.alignment = TextAlignmentOptions.MidlineLeft;
        brandText.raycastTarget = false;

        GameObject pillGO = new GameObject("ContextPill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        pillGO.layer = gameObject.layer;
        pillGO.transform.SetParent(_topHeaderBar.transform, false);
        RectTransform pillRect = pillGO.GetComponent<RectTransform>();
        pillRect.anchorMin = new Vector2(1f, 0.5f);
        pillRect.anchorMax = new Vector2(1f, 0.5f);
        pillRect.pivot = new Vector2(1f, 0.5f);
        pillRect.anchoredPosition = new Vector2(-12f, 0f);
        pillRect.sizeDelta = new Vector2(146f, 30f);
        Image pillImg = pillGO.GetComponent<Image>();
        pillImg.sprite = GetRoundedPillSprite();
        pillImg.type = Image.Type.Sliced;
        pillImg.color = new Color(1f, 1f, 1f, 0.14f);

        _topHeaderContextPillText = CreateText("PillText", pillGO.transform, "Direct", 14f, FontStyles.Bold, Color.white);
        StretchRect(_topHeaderContextPillText.rectTransform, new Vector2(8f, 0f), new Vector2(-8f, 0f));
        _topHeaderContextPillText.alignment = TextAlignmentOptions.Center;
        _topHeaderContextPillText.overflowMode = TextOverflowModes.Ellipsis;
        _topHeaderContextPillText.textWrappingMode = TextWrappingModes.NoWrap;
        _topHeaderContextPillText.raycastTarget = false;

        GameObject divider = new GameObject("Divider", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        divider.layer = gameObject.layer;
        divider.transform.SetParent(_topHeaderBar.transform, false);
        RectTransform divRect = divider.GetComponent<RectTransform>();
        divRect.anchorMin = new Vector2(0f, 0f);
        divRect.anchorMax = new Vector2(1f, 0f);
        divRect.pivot = new Vector2(0.5f, 0f);
        divRect.sizeDelta = new Vector2(0f, 2f);
        divider.GetComponent<Image>().color = AccentPink;
    }

    private void BuildEmptyInboxPanel()
    {
        _emptyInboxPanel = new GameObject(
            "EmptyInboxCard",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        _emptyInboxPanel.layer = gameObject.layer;
        _emptyInboxPanel.transform.SetParent(_mainConnectView.transform, false);

        RectTransform rect = _emptyInboxPanel.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, 10f);
        rect.sizeDelta = new Vector2(360f, 164f);

        Image bgImg = _emptyInboxPanel.GetComponent<Image>();
        bgImg.sprite = GetRoundedCardSprite();
        bgImg.type = Image.Type.Sliced;
        bgImg.color = new Color(1f, 1f, 1f, 0.94f);

        TMP_Text title = CreateText("Title", _emptyInboxPanel.transform, "No Direct Messages Yet", 20f, FontStyles.Bold, InkDark);
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(0f, -26f);
        titleRect.sizeDelta = new Vector2(-32f, 34f);
        title.alignment = TextAlignmentOptions.Center;

        TMP_Text body = CreateText(
            "Body",
            _emptyInboxPanel.transform,
            "People you connect with will message you here. Check your Profile tab below to view your posts!",
            15.5f,
            FontStyles.Normal,
            MutedSlate);
        StretchRect(body.rectTransform, new Vector2(22f, 20f), new Vector2(-22f, -66f));
        body.alignment = TextAlignmentOptions.Center;
        body.textWrappingMode = TextWrappingModes.Normal;

        _emptyInboxPanel.SetActive(false);
    }

    private void BuildProfileFeedView()
    {
        _profileView = new GameObject("ProfileFeedView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        _profileView.layer = gameObject.layer;
        _profileView.transform.SetParent(_mainConnectView.transform, false);

        Image bg = _profileView.GetComponent<Image>();
        bg.sprite = null;
        bg.color = ScreenBgLight;
        bg.raycastTarget = false;

        RectTransform viewRect = _profileView.GetComponent<RectTransform>();
        StretchRect(viewRect, new Vector2(0f, 44f), new Vector2(0f, -64f));

        GameObject scrollGO = new GameObject("ProfileScrollView", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect));
        scrollGO.layer = gameObject.layer;
        scrollGO.transform.SetParent(_profileView.transform, false);
        RectTransform scrollRectTransform = scrollGO.GetComponent<RectTransform>();
        StretchRect(scrollRectTransform, Vector2.zero, Vector2.zero);

        GameObject contentGO = new GameObject(
            "Content",
            typeof(RectTransform),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        contentGO.layer = gameObject.layer;
        contentGO.transform.SetParent(scrollGO.transform, false);

        _profileContentRoot = contentGO.GetComponent<RectTransform>();
        _profileContentRoot.anchorMin = new Vector2(0f, 1f);
        _profileContentRoot.anchorMax = new Vector2(1f, 1f);
        _profileContentRoot.pivot = new Vector2(0.5f, 1f);
        _profileContentRoot.anchoredPosition = Vector2.zero;
        _profileContentRoot.sizeDelta = Vector2.zero;

        VerticalLayoutGroup vLayout = contentGO.GetComponent<VerticalLayoutGroup>();
        vLayout.spacing = 12f;
        vLayout.padding = new RectOffset(8, 8, 10, 20);
        vLayout.childControlWidth = true;
        vLayout.childControlHeight = true;
        vLayout.childForceExpandWidth = true;
        vLayout.childForceExpandHeight = false;

        ContentSizeFitter fitter = contentGO.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        _profileScrollRect = scrollGO.GetComponent<ScrollRect>();
        _profileScrollRect.viewport = scrollRectTransform;
        _profileScrollRect.content = _profileContentRoot;
        _profileScrollRect.horizontal = false;
        _profileScrollRect.vertical = true;
        _profileScrollRect.movementType = ScrollRect.MovementType.Elastic;
        _profileScrollRect.scrollSensitivity = 25f;

        _profileView.SetActive(false);
    }

    private void BuildNavigationTutorialOverlay()
    {
        if (_mainConnectView == null)
        {
            return;
        }

        _navTutorialOverlay = new GameObject(
            "ConnectNavigationTutorialOverlay",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        _navTutorialOverlay.layer = gameObject.layer;
        _navTutorialOverlay.transform.SetParent(_mainConnectView.transform, false);
        StretchRect(_navTutorialOverlay.GetComponent<RectTransform>(), Vector2.zero, Vector2.zero);

        Image scrim = _navTutorialOverlay.GetComponent<Image>();
        scrim.color = new Color(0.05f, 0.03f, 0.09f, 0.46f);
        scrim.raycastTarget = true;

        GameObject cardGO = new GameObject(
            "TutorialCard",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        cardGO.layer = gameObject.layer;
        cardGO.transform.SetParent(_navTutorialOverlay.transform, false);

        _navTutorialCardRect = cardGO.GetComponent<RectTransform>();
        _navTutorialCardRect.anchorMin = new Vector2(0.5f, 0.5f);
        _navTutorialCardRect.anchorMax = new Vector2(0.5f, 0.5f);
        _navTutorialCardRect.pivot = new Vector2(0.5f, 0.5f);
        _navTutorialCardRect.anchoredPosition = new Vector2(0f, -120f);
        _navTutorialCardRect.sizeDelta = new Vector2(404f, 240f);

        Image cardBg = cardGO.GetComponent<Image>();
        cardBg.sprite = GetRoundedCardSprite();
        cardBg.type = Image.Type.Sliced;
        cardBg.color = CardWhite;

        UnityEngine.UI.Outline cardOutline = cardGO.GetComponent<UnityEngine.UI.Outline>();
        cardOutline.effectColor = AccentPink;
        cardOutline.effectDistance = new Vector2(2f, -2f);

        VerticalLayoutGroup cardVlg = cardGO.GetComponent<VerticalLayoutGroup>();
        cardVlg.padding = new RectOffset(16, 16, 14, 14);
        cardVlg.spacing = 10f;
        cardVlg.childAlignment = TextAnchor.UpperLeft;
        cardVlg.childControlWidth = true;
        cardVlg.childControlHeight = true;
        cardVlg.childForceExpandWidth = true;
        cardVlg.childForceExpandHeight = false;

        ContentSizeFitter cardCsf = cardGO.GetComponent<ContentSizeFitter>();
        cardCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        cardCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Header row: step badge pill on the left, Skip button on the right
        GameObject headerRow = new GameObject(
            "HeaderRow",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        headerRow.layer = gameObject.layer;
        headerRow.transform.SetParent(cardGO.transform, false);
        LayoutElement headerLE = headerRow.GetComponent<LayoutElement>();
        headerLE.minHeight = 28f;
        headerLE.preferredHeight = 28f;

        HorizontalLayoutGroup headerHlg = headerRow.GetComponent<HorizontalLayoutGroup>();
        headerHlg.spacing = 8f;
        headerHlg.childAlignment = TextAnchor.MiddleLeft;
        headerHlg.childControlWidth = true;
        headerHlg.childControlHeight = true;
        headerHlg.childForceExpandWidth = false;
        headerHlg.childForceExpandHeight = false;

        GameObject badgeGO = new GameObject(
            "StepBadge",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(LayoutElement));
        badgeGO.layer = gameObject.layer;
        badgeGO.transform.SetParent(headerRow.transform, false);
        LayoutElement badgeLE = badgeGO.GetComponent<LayoutElement>();
        badgeLE.minWidth = 178f;
        badgeLE.preferredWidth = 178f;
        badgeLE.minHeight = 26f;
        badgeLE.preferredHeight = 26f;

        Image badgeBg = badgeGO.GetComponent<Image>();
        badgeBg.sprite = GetRoundedPillSprite();
        badgeBg.type = Image.Type.Sliced;
        badgeBg.color = new Color(0.455f, 0.145f, 0.467f, 0.14f);

        _navTutorialStepBadgeText = CreateText(
            "BadgeLabel",
            badgeGO.transform,
            "CONNECT GUIDE  \u2022  1 / 3",
            13f,
            FontStyles.Bold,
            AccentPlum);
        StretchRect(_navTutorialStepBadgeText.rectTransform, new Vector2(10f, 0f), new Vector2(-10f, 0f));
        _navTutorialStepBadgeText.alignment = TextAlignmentOptions.Center;
        _navTutorialStepBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
        _navTutorialStepBadgeText.raycastTarget = false;

        GameObject spacerGO = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
        spacerGO.layer = gameObject.layer;
        spacerGO.transform.SetParent(headerRow.transform, false);
        spacerGO.GetComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject skipGO = new GameObject(
            "SkipButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement));
        skipGO.layer = gameObject.layer;
        skipGO.transform.SetParent(headerRow.transform, false);
        LayoutElement skipLE = skipGO.GetComponent<LayoutElement>();
        skipLE.minWidth = 56f;
        skipLE.preferredWidth = 56f;
        skipLE.minHeight = 26f;
        skipLE.preferredHeight = 26f;

        Image skipBg = skipGO.GetComponent<Image>();
        skipBg.color = new Color(1f, 1f, 1f, 0.01f);

        _navTutorialSkipButton = skipGO.GetComponent<Button>();
        DisableNavigation(_navTutorialSkipButton);
        _navTutorialSkipButton.targetGraphic = skipBg;
        _navTutorialSkipButton.onClick.AddListener(() => FinishNavigationTutorial(reRender: true));

        TMP_Text skipLabel = CreateText("SkipLabel", skipGO.transform, "Skip", 13.5f, FontStyles.Bold, MutedSlate);
        StretchRect(skipLabel.rectTransform, Vector2.zero, Vector2.zero);
        skipLabel.alignment = TextAlignmentOptions.MidlineRight;
        skipLabel.raycastTarget = false;

        // Title & body
        _navTutorialTitleText = CreateText("Title", cardGO.transform, "Navigating Connect", 20f, FontStyles.Bold, InkDark);
        _navTutorialTitleText.textWrappingMode = TextWrappingModes.Normal;
        _navTutorialTitleText.raycastTarget = false;

        _navTutorialBodyText = CreateText("Body", cardGO.transform, string.Empty, 15.5f, FontStyles.Normal, MutedSlate);
        _navTutorialBodyText.textWrappingMode = TextWrappingModes.Normal;
        _navTutorialBodyText.raycastTarget = false;

        // Example UI Chip (shown on steps 2 & 3)
        _navTutorialChipContainer = new GameObject(
            "ExampleChip",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(LayoutElement));
        _navTutorialChipContainer.layer = gameObject.layer;
        _navTutorialChipContainer.transform.SetParent(cardGO.transform, false);
        LayoutElement chipLE = _navTutorialChipContainer.GetComponent<LayoutElement>();
        chipLE.minHeight = 34f;
        chipLE.preferredHeight = 34f;

        Image chipBg = _navTutorialChipContainer.GetComponent<Image>();
        chipBg.sprite = GetRoundedPillSprite();
        chipBg.type = Image.Type.Sliced;
        chipBg.color = CardSurfaceSoft;

        UnityEngine.UI.Outline chipOutline = _navTutorialChipContainer.GetComponent<UnityEngine.UI.Outline>();
        chipOutline.effectColor = BorderSoft;
        chipOutline.effectDistance = new Vector2(1f, -1f);

        _navTutorialChipText = CreateText("ChipLabel", _navTutorialChipContainer.transform, string.Empty, 15f, FontStyles.Bold, AccentPlum);
        StretchRect(_navTutorialChipText.rectTransform, new Vector2(12f, 0f), new Vector2(-12f, 0f));
        _navTutorialChipText.alignment = TextAlignmentOptions.Center;
        _navTutorialChipText.raycastTarget = false;

        // Directional pointer hint (shown on steps 1 & 3)
        _navTutorialPointerText = CreateText("PointerHint", cardGO.transform, string.Empty, 14f, FontStyles.Bold, AccentPink);
        _navTutorialPointerText.alignment = TextAlignmentOptions.Center;
        _navTutorialPointerText.textWrappingMode = TextWrappingModes.Normal;
        _navTutorialPointerText.raycastTarget = false;

        // Footer row: Back & Next / Got it! buttons
        GameObject footerRow = new GameObject(
            "FooterRow",
            typeof(RectTransform),
            typeof(HorizontalLayoutGroup),
            typeof(LayoutElement));
        footerRow.layer = gameObject.layer;
        footerRow.transform.SetParent(cardGO.transform, false);
        LayoutElement footerLE = footerRow.GetComponent<LayoutElement>();
        footerLE.minHeight = 40f;
        footerLE.preferredHeight = 40f;

        HorizontalLayoutGroup footerHlg = footerRow.GetComponent<HorizontalLayoutGroup>();
        footerHlg.spacing = 10f;
        footerHlg.childAlignment = TextAnchor.MiddleCenter;
        footerHlg.childControlWidth = true;
        footerHlg.childControlHeight = true;
        footerHlg.childForceExpandWidth = true;
        footerHlg.childForceExpandHeight = true;

        GameObject backGO = new GameObject(
            "BackButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement));
        backGO.layer = gameObject.layer;
        backGO.transform.SetParent(footerRow.transform, false);

        Image backImg = backGO.GetComponent<Image>();
        backImg.sprite = GetRoundedPillSprite();
        backImg.type = Image.Type.Sliced;
        backImg.color = CardSurfaceSoft;

        _navTutorialBackButton = backGO.GetComponent<Button>();
        DisableNavigation(_navTutorialBackButton);
        _navTutorialBackButton.targetGraphic = backImg;
        _navTutorialBackButton.onClick.AddListener(() => ShowNavigationTutorialStep(_navTutorialStep - 1));

        TMP_Text backLabel = CreateText("Label", backGO.transform, "< Back", 15f, FontStyles.Bold, InkDark);
        StretchRect(backLabel.rectTransform, Vector2.zero, Vector2.zero);
        backLabel.alignment = TextAlignmentOptions.Center;
        backLabel.raycastTarget = false;

        GameObject nextGO = new GameObject(
            "NextButton",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement));
        nextGO.layer = gameObject.layer;
        nextGO.transform.SetParent(footerRow.transform, false);

        Image nextImg = nextGO.GetComponent<Image>();
        nextImg.sprite = GetRoundedPillSprite();
        nextImg.type = Image.Type.Sliced;
        nextImg.color = AccentPink;

        _navTutorialNextButton = nextGO.GetComponent<Button>();
        DisableNavigation(_navTutorialNextButton);
        _navTutorialNextButton.targetGraphic = nextImg;
        _navTutorialNextButton.onClick.AddListener(() =>
        {
            if (_navTutorialStep < 2)
            {
                ShowNavigationTutorialStep(_navTutorialStep + 1);
            }
            else
            {
                FinishNavigationTutorial(reRender: true);
            }
        });

        _navTutorialNextButtonLabel = CreateText("Label", nextGO.transform, "Next >", 15.5f, FontStyles.Bold, Color.white);
        StretchRect(_navTutorialNextButtonLabel.rectTransform, Vector2.zero, Vector2.zero);
        _navTutorialNextButtonLabel.alignment = TextAlignmentOptions.Center;
        _navTutorialNextButtonLabel.raycastTarget = false;

        _navTutorialOverlay.SetActive(false);
    }

    private void TryStartNavigationTutorialAfterProfileCreation()
    {
        if (DecisionDataManager.Instance != null &&
            DecisionDataManager.Instance.GetIntVariable(NavigationTutorialCompletedVar, 0) > 0)
        {
            return;
        }

        _navTutorialActive = true;
        ShowNavigationTutorialStep(0);
    }

    private ConnectPostData FindFirstVisiblePostForNavigationTutorial()
    {
        for (int i = s_posts.Count - 1; i >= 0; i--)
        {
            if (s_posts[i] != null && !s_posts[i].isDeleted)
            {
                return s_posts[i];
            }
        }
        return null;
    }

    private void ShowNavigationTutorialStep(int stepIndex)
    {
        EnsureUI();
        if (_navTutorialOverlay == null)
        {
            return;
        }

        _navTutorialActive = true;
        _navTutorialStep = Mathf.Clamp(stepIndex, 0, 2);
        s_activeTab = ConnectTab.Profile;

        ConnectPostData firstPost = FindFirstVisiblePostForNavigationTutorial();

        if (_navTutorialStep == 0)
        {
            s_focusedCommentsPostId = string.Empty;
            RenderCurrentState();

            Canvas.ForceUpdateCanvases();
            if (_profileScrollRect != null)
            {
                _profileScrollRect.verticalNormalizedPosition = 1f;
            }

            if (_bottomNavOutline != null)
            {
                _bottomNavOutline.effectColor = AccentPink;
            }

            if (_navTutorialCardRect != null)
            {
                _navTutorialCardRect.anchoredPosition = new Vector2(0f, -120f);
            }

            _navTutorialStepBadgeText.text = "CONNECT GUIDE  \u2022  1 / 3";
            _navTutorialTitleText.text = "Navigating Connect";
            _navTutorialBodyText.text = "Use the bottom bar to switch between <b>Messages</b> (your direct chats) and <b>Profile</b> (your bio and posts). Scroll down on your Profile to browse your posts.";
            _navTutorialChipContainer.SetActive(false);
            _navTutorialPointerText.gameObject.SetActive(true);
            _navTutorialPointerText.text = "\u25BC   Messages & Profile tabs below   \u25BC";
            _navTutorialBackButton.gameObject.SetActive(false);
            _navTutorialNextButtonLabel.text = "Next >";
        }
        else if (_navTutorialStep == 1)
        {
            s_focusedCommentsPostId = string.Empty;
            RenderCurrentState();

            Canvas.ForceUpdateCanvases();
            if (_profileScrollRect != null)
            {
                _profileScrollRect.verticalNormalizedPosition = 0.05f;
            }

            if (_bottomNavOutline != null)
            {
                _bottomNavOutline.effectColor = _defaultBottomNavOutlineColor;
            }

            if (_navTutorialCardRect != null)
            {
                _navTutorialCardRect.anchoredPosition = new Vector2(0f, 95f);
            }

            int commentCount = firstPost != null
                ? Mathf.Max(firstPost.commentsCount, GetDisplayCommentsForPost(firstPost).Count)
                : 3;

            _navTutorialStepBadgeText.text = "CONNECT GUIDE  \u2022  2 / 3";
            _navTutorialTitleText.text = "Checking Post Comments";
            _navTutorialBodyText.text = "Scroll down to any post on your Profile and tap the <b>View comments</b> button underneath it to open the full comment thread.";
            _navTutorialChipContainer.SetActive(true);
            _navTutorialChipText.text = $"View comments ({commentCount})";
            _navTutorialPointerText.gameObject.SetActive(false);
            _navTutorialBackButton.gameObject.SetActive(true);
            _navTutorialNextButtonLabel.text = "Next >";
        }
        else
        {
            s_focusedCommentsPostId = firstPost != null ? firstPost.postId : string.Empty;
            RenderCurrentState();

            if (_bottomNavOutline != null)
            {
                _bottomNavOutline.effectColor = _defaultBottomNavOutlineColor;
            }

            if (_navTutorialCardRect != null)
            {
                _navTutorialCardRect.anchoredPosition = new Vector2(0f, -110f);
            }

            _navTutorialStepBadgeText.text = "CONNECT GUIDE  \u2022  3 / 3";
            _navTutorialTitleText.text = "Leaving the Comments Screen";
            _navTutorialBodyText.text = "To exit comments, tap <b>< Back to profile</b> at the top of the screen, or press the phone's <b>Back</b> button at the bottom right.";
            _navTutorialChipContainer.SetActive(true);
            _navTutorialChipText.text = "< Back to profile";
            _navTutorialPointerText.gameObject.SetActive(true);
            _navTutorialPointerText.text = "\u25B2   Tap < Back to profile above   \u25B2";
            _navTutorialBackButton.gameObject.SetActive(true);
            _navTutorialNextButtonLabel.text = "Got it!";
        }

        _navTutorialOverlay.SetActive(true);
        _navTutorialOverlay.transform.SetAsLastSibling();
        Canvas.ForceUpdateCanvases();
        if (_navTutorialCardRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(_navTutorialCardRect);
        }
    }

    private void FinishNavigationTutorial(bool reRender)
    {
        HideNavigationTutorialVisuals();

        DecisionDataManager.Instance?.SetOrAddIntVariable(
            NavigationTutorialCompletedVar,
            1,
            "Completed Connect navigation mini-tutorial");

        s_focusedCommentsPostId = string.Empty;

        if (reRender)
        {
            RenderCurrentState();
        }
    }

    private void HideNavigationTutorialVisuals()
    {
        _navTutorialActive = false;
        _navTutorialStep = 0;

        if (_navTutorialOverlay != null)
        {
            _navTutorialOverlay.SetActive(false);
        }

        if (_bottomNavOutline != null)
        {
            _bottomNavOutline.effectColor = _defaultBottomNavOutlineColor;
        }
    }

    private void SyncNavigationTutorialOverlayVisibility()
    {
        if (_navTutorialOverlay == null)
        {
            return;
        }

        if (_navTutorialActive)
        {
            _navTutorialOverlay.SetActive(true);
            _navTutorialOverlay.transform.SetAsLastSibling();
        }
        else
        {
            _navTutorialOverlay.SetActive(false);
        }
    }

    private void BuildPersistentBottomNavBar()
    {
        Transform parentRoot = _phoneStateMachine != null ? _phoneStateMachine.transform : transform;

        Transform existing = parentRoot.Find("ConnectBottomNavBar");
        if (existing != null)
        {
            Destroy(existing.gameObject);
        }

        _bottomNavBar = new GameObject(
            "ConnectBottomNavBar",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline));
        _bottomNavBar.layer = gameObject.layer;
        _bottomNavBar.transform.SetParent(parentRoot, false);

        RectTransform navRect = _bottomNavBar.GetComponent<RectTransform>();
        navRect.anchorMin = new Vector2(0.5f, 0.5f);
        navRect.anchorMax = new Vector2(0.5f, 0.5f);
        navRect.pivot = new Vector2(0.5f, 0.5f);
        navRect.anchoredPosition = ConnectBottomNavPosition;
        navRect.sizeDelta = ConnectBottomNavSize;

        Transform homeBtn = parentRoot.Find("HomeButton");
        if (homeBtn != null)
        {
            _bottomNavBar.transform.SetSiblingIndex(homeBtn.GetSiblingIndex());
        }

        Image navImg = _bottomNavBar.GetComponent<Image>();
        navImg.sprite = GetRoundedCardSprite();
        navImg.type = Image.Type.Sliced;
        navImg.color = NavBarBg;

        UnityEngine.UI.Outline navOutline = _bottomNavBar.GetComponent<UnityEngine.UI.Outline>();
        navOutline.effectColor = new Color(0.28f, 0.21f, 0.39f, 1f);
        navOutline.effectDistance = new Vector2(1.5f, -1.5f);
        _bottomNavOutline = navOutline;
        _defaultBottomNavOutlineColor = navOutline.effectColor;

        GameObject rowGO = new GameObject("TabsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        rowGO.layer = gameObject.layer;
        rowGO.transform.SetParent(_bottomNavBar.transform, false);
        StretchRect(rowGO.GetComponent<RectTransform>(), new Vector2(8f, 4f), new Vector2(-8f, -4f));

        HorizontalLayoutGroup hlg = rowGO.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 8f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        (_messagesTabButton, _messagesTabBg, _messagesTabAccent, _messagesTabIcon, _messagesTabLabel) = CreateBottomTabItem(
            "MessagesTabButton",
            rowGO.transform,
            "Messages",
            GetMessagesTabSprite(),
            () => SelectTab(ConnectTab.Messages));

        (_profileTabButton, _profileTabBg, _profileTabAccent, _profileTabIcon, _profileTabLabel) = CreateBottomTabItem(
            "ProfileTabButton",
            rowGO.transform,
            "Profile",
            GetProfileTabSprite(),
            () => SelectTab(ConnectTab.Profile));

        _bottomNavBar.SetActive(false);
    }

    private (Button, Image, Image, Image, TMP_Text) CreateBottomTabItem(
        string name,
        Transform parent,
        string labelText,
        Sprite iconSprite,
        Action onClick)
    {
        GameObject tabGO = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(LayoutElement));
        tabGO.layer = gameObject.layer;
        tabGO.transform.SetParent(parent, false);

        Image bgImg = tabGO.GetComponent<Image>();
        bgImg.sprite = GetRoundedPillSprite();
        bgImg.type = Image.Type.Sliced;
        bgImg.color = Color.clear;

        Button btn = tabGO.GetComponent<Button>();
        DisableNavigation(btn);
        btn.targetGraphic = bgImg;
        btn.onClick.AddListener(() => onClick?.Invoke());

        GameObject accentGO = new GameObject("ActiveIndicator", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        accentGO.layer = gameObject.layer;
        accentGO.transform.SetParent(tabGO.transform, false);
        RectTransform accentRect = accentGO.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0.18f, 1f);
        accentRect.anchorMax = new Vector2(0.82f, 1f);
        accentRect.pivot = new Vector2(0.5f, 1f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(0f, 4f);
        Image accentImg = accentGO.GetComponent<Image>();
        accentImg.color = AccentPink;
        accentImg.raycastTarget = false;

        GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconGO.layer = gameObject.layer;
        iconGO.transform.SetParent(tabGO.transform, false);
        RectTransform iconRect = iconGO.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 1f);
        iconRect.anchorMax = new Vector2(0.5f, 1f);
        iconRect.pivot = new Vector2(0.5f, 1f);
        iconRect.anchoredPosition = new Vector2(0f, -8f);
        iconRect.sizeDelta = new Vector2(22f, 22f);
        Image iconImg = iconGO.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;

        TMP_Text label = CreateText("Label", tabGO.transform, labelText, 14f, FontStyles.Bold, NavInactiveTint);
        RectTransform lblRect = label.rectTransform;
        lblRect.anchorMin = new Vector2(0f, 0f);
        lblRect.anchorMax = new Vector2(1f, 0f);
        lblRect.pivot = new Vector2(0.5f, 0f);
        lblRect.anchoredPosition = new Vector2(0f, 3f);
        lblRect.sizeDelta = new Vector2(-8f, 22f);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;

        return (btn, bgImg, accentImg, iconImg, label);
    }

    private void UpdateTopHeaderChrome()
    {
        if (_topHeaderLogoImage != null && _phoneStateMachine != null)
        {
            Sprite connectIcon = _phoneStateMachine.GetConnectAppIcon();
            if (connectIcon != null)
            {
                _topHeaderLogoImage.sprite = connectIcon;
            }
        }

        if (_topHeaderContextPillText != null)
        {
            if (s_activeTab == ConnectTab.Messages)
            {
                _topHeaderContextPillText.text = "Messages";
            }
            else if (!string.IsNullOrEmpty(s_focusedCommentsPostId))
            {
                ConnectPostData focused = FindPostById(s_focusedCommentsPostId);
                _topHeaderContextPillText.text = (focused != null && !focused.isDeleted)
                    ? "Comments"
                    : (s_profileData != null && !string.IsNullOrEmpty(s_profileData.handle) ? s_profileData.handle : "@profile");
            }
            else
            {
                string handle = s_profileData != null && !string.IsNullOrEmpty(s_profileData.handle)
                    ? s_profileData.handle
                    : "@profile";
                _topHeaderContextPillText.text = handle;
            }
        }
    }

    private void UpdateBottomNavTabVisuals()
    {
        bool messagesActive = s_activeTab == ConnectTab.Messages;
        bool profileActive = s_activeTab == ConnectTab.Profile;

        if (_messagesTabBg != null) _messagesTabBg.color = messagesActive ? NavPillActive : Color.clear;
        if (_messagesTabAccent != null) _messagesTabAccent.enabled = messagesActive;
        if (_messagesTabIcon != null) _messagesTabIcon.color = messagesActive ? AccentPink : NavInactiveTint;
        if (_messagesTabLabel != null)
        {
            _messagesTabLabel.color = messagesActive ? Color.white : NavInactiveTint;
            _messagesTabLabel.fontStyle = messagesActive ? FontStyles.Bold : FontStyles.Normal;
        }

        if (_profileTabBg != null) _profileTabBg.color = profileActive ? NavPillActive : Color.clear;
        if (_profileTabAccent != null) _profileTabAccent.enabled = profileActive;
        if (_profileTabIcon != null) _profileTabIcon.color = profileActive ? AccentPink : NavInactiveTint;
        if (_profileTabLabel != null)
        {
            _profileTabLabel.color = profileActive ? Color.white : NavInactiveTint;
            _profileTabLabel.fontStyle = profileActive ? FontStyles.Bold : FontStyles.Normal;
        }
    }

    private void UpdateBottomNavUnreadBadge()
    {
        if (_messagesTabButton == null)
        {
            return;
        }

        int unreadCount = MessagesManager.Instance != null
            ? MessagesManager.Instance.GetChannelUnreadCount(MessagingChannel.Connect)
            : 0;

        MessagesUI.ApplyNotificationBadge(
            _messagesTabButton.transform,
            unreadCount,
            null,
            _sharedFont,
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 1f),
            new Vector2(0.5f, 0.5f),
            new Vector2(28f, -14f),
            new Vector2(22f, 22f),
            10f,
            15f);
    }

    private void RebuildProfileAndPostsFeed()
    {
        if (_profileContentRoot == null)
        {
            return;
        }

        for (int i = _profileContentRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(_profileContentRoot.GetChild(i).gameObject);
        }

        SyncStateWithStoryProgression();
        EnsureAllPostsCommentsMatchCount();
        ConnectProfileData profile = s_profileData ?? new ConnectProfileData();

        if (!string.IsNullOrEmpty(s_focusedCommentsPostId))
        {
            ConnectPostData focusedPost = FindPostById(s_focusedCommentsPostId);
            if (focusedPost != null && !focusedPost.isDeleted)
            {
                BuildFocusedCommentsBackBar();
                BuildPostCard(profile, focusedPost, isFocusedCommentsView: true);

                Canvas.ForceUpdateCanvases();
                if (_profileScrollRect != null)
                {
                    _profileScrollRect.verticalNormalizedPosition = 1f;
                }
                return;
            }

            s_focusedCommentsPostId = string.Empty;
        }

        List<ConnectPostData> visiblePosts = new List<ConnectPostData>();
        for (int i = s_posts.Count - 1; i >= 0; i--)
        {
            if (s_posts[i] != null && !s_posts[i].isDeleted)
            {
                visiblePosts.Add(s_posts[i]);
            }
        }

        BuildProfileHeaderCard(profile, visiblePosts.Count);
        BuildPostsSectionHeader(visiblePosts.Count);

        if (visiblePosts.Count == 0)
        {
            BuildEmptyPostsCard();
        }
        else
        {
            for (int i = 0; i < visiblePosts.Count; i++)
            {
                BuildPostCard(profile, visiblePosts[i], isFocusedCommentsView: false);
            }
        }

        Canvas.ForceUpdateCanvases();
        if (_profileScrollRect != null)
        {
            _profileScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void BuildFocusedCommentsBackBar()
    {
        GameObject bar = new GameObject(
            "CommentsBackBar",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(Button),
            typeof(LayoutElement));
        bar.layer = gameObject.layer;
        bar.transform.SetParent(_profileContentRoot, false);

        LayoutElement le = bar.GetComponent<LayoutElement>();
        le.minHeight = 42f;
        le.preferredHeight = 42f;

        Image img = bar.GetComponent<Image>();
        img.sprite = GetRoundedPillSprite();
        img.type = Image.Type.Sliced;
        img.color = CardWhite;

        UnityEngine.UI.Outline outline = bar.GetComponent<UnityEngine.UI.Outline>();
        outline.effectColor = BorderSoft;
        outline.effectDistance = new Vector2(1f, -1f);

        Button backBtn = bar.GetComponent<Button>();
        DisableNavigation(backBtn);
        backBtn.targetGraphic = img;
        backBtn.onClick.AddListener(() =>
        {
            ClearFocusedCommentsAndHandleClose();
            RenderCurrentState();
        });

        TMP_Text label = CreateText("BackLabel", bar.transform, "< Back to profile", _profilePostsHeaderFontSize, FontStyles.Bold, AccentPlum);
        StretchRect(label.rectTransform, new Vector2(14f, 0f), new Vector2(-14f, 0f));
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
    }

    private void BuildProfileHeaderCard(ConnectProfileData profile, int postCount)
    {
        GameObject card = new GameObject(
            "ProfileHeaderCard",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        card.layer = gameObject.layer;
        card.transform.SetParent(_profileContentRoot, false);

        Image cardBg = card.GetComponent<Image>();
        cardBg.sprite = GetRoundedCardSprite();
        cardBg.type = Image.Type.Sliced;
        cardBg.color = CardWhite;

        UnityEngine.UI.Outline cardOutline = card.GetComponent<UnityEngine.UI.Outline>();
        cardOutline.effectColor = BorderSoft;
        cardOutline.effectDistance = new Vector2(1f, -1f);

        VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(14, 14, 14, 14);
        vlg.spacing = 10f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = card.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject topRow = new GameObject("TopRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        topRow.layer = gameObject.layer;
        topRow.transform.SetParent(card.transform, false);
        LayoutElement topLE = topRow.GetComponent<LayoutElement>();
        topLE.minHeight = 86f;
        topLE.preferredHeight = 86f;

        HorizontalLayoutGroup topHLG = topRow.GetComponent<HorizontalLayoutGroup>();
        topHLG.spacing = 12f;
        topHLG.childAlignment = TextAnchor.MiddleLeft;
        topHLG.childControlWidth = true;
        topHLG.childControlHeight = true;
        topHLG.childForceExpandWidth = false;
        topHLG.childForceExpandHeight = false;

        GameObject avatarGO = new GameObject("ProfileAvatar", typeof(RectTransform), typeof(LayoutElement));
        avatarGO.layer = gameObject.layer;
        avatarGO.transform.SetParent(topRow.transform, false);
        RectTransform avRect = avatarGO.GetComponent<RectTransform>();
        avRect.sizeDelta = new Vector2(80f, 80f);
        LayoutElement avLE = avatarGO.GetComponent<LayoutElement>();
        avLE.minWidth = 80f;
        avLE.preferredWidth = 80f;
        avLE.minHeight = 80f;
        avLE.preferredHeight = 80f;
        avLE.flexibleWidth = 0f;
        avLE.flexibleHeight = 0f;
        MessagesUI.ApplyCircularAvatar(avRect, ResolveProfileAvatarSprite(profile), CardSurfaceSoft, coverCrop: true);

        int followers = ComputeFollowerCount(profile, postCount);
        int following = profile.resolvedPrivacyRoute == 0 ? 18 : (profile.resolvedPrivacyRoute == 2 ? 94 : 42);
        CreateProfileStatCell(topRow.transform, postCount.ToString(), "Posts");
        CreateProfileStatCell(topRow.transform, followers.ToString(), "Followers");
        CreateProfileStatCell(topRow.transform, following.ToString(), "Following");

        string displayName = string.IsNullOrWhiteSpace(profile.displayName)
            ? PlayerNameService.GetActivePlayerName()
            : profile.displayName;
        string handle = !string.IsNullOrWhiteSpace(profile.handle)
            ? profile.handle
            : FormatHandle(displayName);

        TMP_Text nameTmp = CreateText("DisplayName", card.transform, displayName, _profileDisplayNameFontSize, FontStyles.Bold, InkDark);
        nameTmp.textWrappingMode = TextWrappingModes.Normal;

        TMP_Text handleTmp = CreateText("Handle", card.transform, handle, _profileHandleFontSize, FontStyles.Normal, MutedSlate);

        List<string> detailParts = new List<string>();
        detailParts.Add(GetPrivacyStatusLabel(profile));
        if (!string.IsNullOrWhiteSpace(profile.firstName))
        {
            detailParts.Add($"First name: {profile.firstName}");
        }
        if (profile.allowLocationAccess)
        {
            detailParts.Add(!string.IsNullOrWhiteSpace(profile.schoolName)
                ? $"Location: {profile.schoolName}"
                : "Location: Enabled");
        }
        else if (!string.IsNullOrWhiteSpace(profile.schoolName))
        {
            detailParts.Add($"School: {profile.schoolName}");
        }

        TMP_Text metaTmp = CreateText("Details", card.transform, string.Join("  |  ", detailParts), _profileDetailsFontSize, FontStyles.Bold, AccentPlum);
        metaTmp.textWrappingMode = TextWrappingModes.Normal;

        if (!string.IsNullOrWhiteSpace(profile.bioText))
        {
            TMP_Text bioTmp = CreateText("Bio", card.transform, profile.bioText, _profileBioFontSize, FontStyles.Normal, InkDark);
            bioTmp.textWrappingMode = TextWrappingModes.Normal;
        }
    }

    private void CreateProfileStatCell(Transform parent, string value, string label)
    {
        GameObject cell = new GameObject($"Stat_{label}", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        cell.layer = gameObject.layer;
        cell.transform.SetParent(parent, false);
        LayoutElement le = cell.GetComponent<LayoutElement>();
        le.flexibleWidth = 1f;
        le.minWidth = 64f;
        le.minHeight = 68f;
        le.preferredHeight = 68f;

        VerticalLayoutGroup vlg = cell.GetComponent<VerticalLayoutGroup>();
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.spacing = 4f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        TMP_Text valText = CreateText("Value", cell.transform, value, _profileStatValueFontSize, FontStyles.Bold, InkDark);
        valText.alignment = TextAlignmentOptions.Center;

        TMP_Text lblText = CreateText("Label", cell.transform, label, _profileStatLabelFontSize, FontStyles.Normal, MutedSlate);
        lblText.alignment = TextAlignmentOptions.Center;
    }

    private void BuildPostsSectionHeader(int count)
    {
        GameObject bar = new GameObject(
            "PostsSectionHeader",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(LayoutElement));
        bar.layer = gameObject.layer;
        bar.transform.SetParent(_profileContentRoot, false);
        LayoutElement le = bar.GetComponent<LayoutElement>();
        le.minHeight = 44f;
        le.preferredHeight = 44f;

        Image img = bar.GetComponent<Image>();
        img.sprite = GetRoundedPillSprite();
        img.type = Image.Type.Sliced;
        img.color = new Color(1f, 1f, 1f, 0.92f);

        TMP_Text txt = CreateText("Title", bar.transform, $"YOUR POSTS ({count})", _profilePostsHeaderFontSize, FontStyles.Bold, AccentPlum);
        StretchRect(txt.rectTransform, new Vector2(14f, 0f), new Vector2(-14f, 0f));
        txt.alignment = TextAlignmentOptions.MidlineLeft;
    }

    private void BuildEmptyPostsCard()
    {
        GameObject card = new GameObject("EmptyPostsCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        card.layer = gameObject.layer;
        card.transform.SetParent(_profileContentRoot, false);
        LayoutElement le = card.GetComponent<LayoutElement>();
        le.minHeight = 104f;
        le.preferredHeight = 104f;

        Image img = card.GetComponent<Image>();
        img.sprite = GetRoundedCardSprite();
        img.type = Image.Type.Sliced;
        img.color = CardWhite;

        TMP_Text txt = CreateText("Label", card.transform, "No posts on your profile yet.", _profileEmptyPostsFontSize, FontStyles.Normal, MutedSlate);
        StretchRect(txt.rectTransform, new Vector2(16f, 12f), new Vector2(-16f, -12f));
        txt.alignment = TextAlignmentOptions.Center;
    }

    private void BuildPostCard(ConnectProfileData profile, ConnectPostData post, bool isFocusedCommentsView = false)
    {
        EnsurePostCommentsMatchCount(post);

        GameObject card = new GameObject(
            $"Post_{post.postId}",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(UnityEngine.UI.Outline),
            typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter));
        card.layer = gameObject.layer;
        card.transform.SetParent(_profileContentRoot, false);

        Image cardImg = card.GetComponent<Image>();
        cardImg.sprite = GetRoundedCardSprite();
        cardImg.type = Image.Type.Sliced;
        cardImg.color = CardWhite;

        UnityEngine.UI.Outline cardOutline = card.GetComponent<UnityEngine.UI.Outline>();
        cardOutline.effectColor = BorderSoft;
        cardOutline.effectDistance = new Vector2(1f, -1f);

        VerticalLayoutGroup vlg = card.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(12, 12, 12, 12);
        vlg.spacing = 8f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter csf = card.GetComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject headerRow = new GameObject("Header", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        headerRow.layer = gameObject.layer;
        headerRow.transform.SetParent(card.transform, false);
        LayoutElement hLE = headerRow.GetComponent<LayoutElement>();
        hLE.minHeight = 44f;
        hLE.preferredHeight = 44f;

        HorizontalLayoutGroup hlg = headerRow.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject miniAv = new GameObject("Avatar", typeof(RectTransform), typeof(LayoutElement));
        miniAv.layer = gameObject.layer;
        miniAv.transform.SetParent(headerRow.transform, false);
        miniAv.GetComponent<RectTransform>().sizeDelta = new Vector2(38f, 38f);
        LayoutElement mAvLE = miniAv.GetComponent<LayoutElement>();
        mAvLE.minWidth = 38f;
        mAvLE.preferredWidth = 38f;
        mAvLE.minHeight = 38f;
        mAvLE.preferredHeight = 38f;
        mAvLE.flexibleWidth = 0f;
        mAvLE.flexibleHeight = 0f;
        MessagesUI.ApplyCircularAvatar(miniAv.GetComponent<RectTransform>(), ResolveProfileAvatarSprite(profile), CardSurfaceSoft, coverCrop: true);

        string displayName = string.IsNullOrWhiteSpace(profile.displayName)
            ? PlayerNameService.GetActivePlayerName()
            : profile.displayName;

        string authorLine = string.IsNullOrWhiteSpace(post.locationTag)
            ? $"<b>{displayName}</b>"
            : $"<b>{displayName}</b>  <size={Mathf.RoundToInt(_postLocationTagFontSize)}><color=#646878>@ {post.locationTag}</color></size>";

        TMP_Text authorText = CreateText("Author", headerRow.transform, authorLine, _postAuthorFontSize, FontStyles.Normal, InkDark);
        authorText.textWrappingMode = TextWrappingModes.Normal;
        LayoutElement aLE = authorText.gameObject.AddComponent<LayoutElement>();
        aLE.flexibleWidth = 1f;

        if (!string.IsNullOrWhiteSpace(post.timestampLabel))
        {
            TMP_Text timeText = CreateText("Timestamp", headerRow.transform, post.timestampLabel, _postTimestampFontSize, FontStyles.Normal, MutedSlate);
            timeText.alignment = TextAlignmentOptions.MidlineRight;
            LayoutElement tLE = timeText.gameObject.AddComponent<LayoutElement>();
            tLE.minWidth = 118f;
        }

        Sprite postSprite = ResolvePostSprite(post);
        if (postSprite != null)
        {
            GameObject mediaFrame = new GameObject(
                "MediaFrame",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(LayoutElement));
            mediaFrame.layer = gameObject.layer;
            mediaFrame.transform.SetParent(card.transform, false);

            LayoutElement mediaLE = mediaFrame.GetComponent<LayoutElement>();
            mediaLE.minHeight = 200f;
            mediaLE.preferredHeight = 200f;

            Image frameImg = mediaFrame.GetComponent<Image>();
            frameImg.sprite = GetRoundedCardSprite();
            frameImg.type = Image.Type.Sliced;
            frameImg.color = CardSurfaceSoft;

            GameObject photoGO = new GameObject("Photo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            photoGO.layer = gameObject.layer;
            photoGO.transform.SetParent(mediaFrame.transform, false);
            StretchRect(photoGO.GetComponent<RectTransform>(), new Vector2(6f, 6f), new Vector2(-6f, -6f));

            Image photoImg = photoGO.GetComponent<Image>();
            photoImg.sprite = postSprite;
            photoImg.preserveAspect = true;
            photoImg.color = Color.white;
        }

        GameObject engageRow = new GameObject("EngagementRow", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        engageRow.layer = gameObject.layer;
        engageRow.transform.SetParent(card.transform, false);
        LayoutElement engLE = engageRow.GetComponent<LayoutElement>();
        engLE.minHeight = 28f;
        engLE.preferredHeight = 28f;

        HorizontalLayoutGroup engHLG = engageRow.GetComponent<HorizontalLayoutGroup>();
        engHLG.spacing = 12f;
        engHLG.childAlignment = TextAnchor.MiddleLeft;
        engHLG.childControlWidth = true;
        engHLG.childControlHeight = true;
        engHLG.childForceExpandWidth = false;
        engHLG.childForceExpandHeight = false;

        CreateInlineMetric(engageRow.transform, GetHeartSprite(), AccentPink, $"{post.likesCount} likes");
        CreateInlineMetric(engageRow.transform, GetCommentSprite(), MutedSlate, $"{post.commentsCount} comments");

        string formattedCaption = PlayerNameService.FormatText(post.caption ?? string.Empty);
        TMP_Text capTmp = CreateText("Caption", card.transform, $"<b>{displayName}</b>  {formattedCaption}", _postCaptionFontSize, FontStyles.Normal, InkDark);
        capTmp.textWrappingMode = TextWrappingModes.Normal;

        List<ConnectCommentData> displayComments = GetDisplayCommentsForPost(post);
        if (displayComments.Count > 0)
        {
            if (isFocusedCommentsView)
            {
                GameObject commentsHeaderBar = new GameObject(
                    "CommentsSectionHeader",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(LayoutElement));
                commentsHeaderBar.layer = gameObject.layer;
                commentsHeaderBar.transform.SetParent(_profileContentRoot, false);
                LayoutElement chLE = commentsHeaderBar.GetComponent<LayoutElement>();
                chLE.minHeight = 36f;
                chLE.preferredHeight = 36f;

                Image chImg = commentsHeaderBar.GetComponent<Image>();
                chImg.sprite = GetRoundedPillSprite();
                chImg.type = Image.Type.Sliced;
                chImg.color = new Color(1f, 1f, 1f, 0.92f);

                TMP_Text chTxt = CreateText("Title", commentsHeaderBar.transform, $"COMMENTS ({displayComments.Count})", _profilePostsHeaderFontSize, FontStyles.Bold, AccentPlum);
                StretchRect(chTxt.rectTransform, new Vector2(14f, 0f), new Vector2(-14f, 0f));
                chTxt.alignment = TextAlignmentOptions.MidlineLeft;

                GameObject commentsBox = new GameObject(
                    "CommentsSection",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(UnityEngine.UI.Outline),
                    typeof(VerticalLayoutGroup),
                    typeof(ContentSizeFitter));
                commentsBox.layer = gameObject.layer;
                commentsBox.transform.SetParent(_profileContentRoot, false);

                Image cbImg = commentsBox.GetComponent<Image>();
                cbImg.sprite = GetRoundedCardSprite();
                cbImg.type = Image.Type.Sliced;
                cbImg.color = CardWhite;

                UnityEngine.UI.Outline cbOutline = commentsBox.GetComponent<UnityEngine.UI.Outline>();
                cbOutline.effectColor = BorderSoft;
                cbOutline.effectDistance = new Vector2(1f, -1f);

                VerticalLayoutGroup cVlg = commentsBox.GetComponent<VerticalLayoutGroup>();
                cVlg.padding = new RectOffset(10, 10, 10, 10);
                cVlg.spacing = 8f;
                cVlg.childControlWidth = true;
                cVlg.childControlHeight = true;
                cVlg.childForceExpandWidth = true;
                cVlg.childForceExpandHeight = false;
                commentsBox.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                for (int c = 0; c < displayComments.Count; c++)
                {
                    ConnectCommentData comment = displayComments[c];
                    if (comment == null) continue;

                    GameObject commentPill = new GameObject(
                        $"Comment_{c}",
                        typeof(RectTransform),
                        typeof(CanvasRenderer),
                        typeof(Image),
                        typeof(VerticalLayoutGroup),
                        typeof(ContentSizeFitter));
                    commentPill.layer = gameObject.layer;
                    commentPill.transform.SetParent(commentsBox.transform, false);

                    Image cpImg = commentPill.GetComponent<Image>();
                    cpImg.sprite = GetRoundedCardSprite();
                    cpImg.type = Image.Type.Sliced;
                    cpImg.color = CardSurfaceSoft;

                    VerticalLayoutGroup cpVlg = commentPill.GetComponent<VerticalLayoutGroup>();
                    cpVlg.padding = new RectOffset(10, 10, 8, 8);
                    cpVlg.childControlWidth = true;
                    cpVlg.childControlHeight = true;
                    commentPill.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                    string header = !string.IsNullOrWhiteSpace(comment.authorHandle)
                        ? $"<b>{comment.authorName}</b> <color=#646878>{comment.authorHandle}</color>"
                        : $"<b>{comment.authorName}</b>";
                    string timeSuffix = !string.IsNullOrWhiteSpace(comment.timestampLabel)
                        ? $"  <size={Mathf.RoundToInt(_postLocationTagFontSize)}><color=#646878>{comment.timestampLabel}</color></size>"
                        : string.Empty;
                    string line = PlayerNameService.FormatText($"{header}{timeSuffix}\n{comment.text}");

                    TMP_Text cpText = CreateText("CommentText", commentPill.transform, line, _postCommentFontSize, FontStyles.Normal, InkDark);
                    cpText.textWrappingMode = TextWrappingModes.Normal;
                }
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(post.topCommentPreview))
                {
                    GameObject commentPill = new GameObject("TopComment", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                    commentPill.layer = gameObject.layer;
                    commentPill.transform.SetParent(card.transform, false);
                    Image cpImg = commentPill.GetComponent<Image>();
                    cpImg.sprite = GetRoundedCardSprite();
                    cpImg.type = Image.Type.Sliced;
                    cpImg.color = CardSurfaceSoft;
                    VerticalLayoutGroup cpVlg = commentPill.GetComponent<VerticalLayoutGroup>();
                    cpVlg.padding = new RectOffset(10, 10, 8, 8);
                    cpVlg.childControlWidth = true;
                    cpVlg.childControlHeight = true;
                    commentPill.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                    TMP_Text cpText = CreateText("CommentText", commentPill.transform, PlayerNameService.FormatText(post.topCommentPreview), _postCommentFontSize, FontStyles.Normal, MutedSlate);
                    cpText.textWrappingMode = TextWrappingModes.Normal;
                }

                GameObject commentsToggleGO = new GameObject(
                    "CommentsToggleButton",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(Button),
                    typeof(LayoutElement));
                commentsToggleGO.layer = gameObject.layer;
                commentsToggleGO.transform.SetParent(card.transform, false);

                LayoutElement toggleLE = commentsToggleGO.GetComponent<LayoutElement>();
                toggleLE.minHeight = 32f;
                toggleLE.preferredHeight = 32f;

                Image toggleImg = commentsToggleGO.GetComponent<Image>();
                toggleImg.sprite = GetRoundedPillSprite();
                toggleImg.type = Image.Type.Sliced;
                toggleImg.color = CardSurfaceSoft;

                Button toggleBtn = commentsToggleGO.GetComponent<Button>();
                DisableNavigation(toggleBtn);
                toggleBtn.targetGraphic = toggleImg;
                string targetPostId = post.postId;
                toggleBtn.onClick.AddListener(() =>
                {
                    s_focusedCommentsPostId = targetPostId;
                    NotifyDay2CommentsViewedIfApplicable(targetPostId);
                    RenderCurrentState();
                });

                string toggleLabel = $"View comments ({Mathf.Max(post.commentsCount, displayComments.Count)})";
                TMP_Text toggleTmp = CreateText("ToggleLabel", commentsToggleGO.transform, toggleLabel, _postMetricFontSize, FontStyles.Bold, AccentPlum);
                StretchRect(toggleTmp.rectTransform, new Vector2(12f, 0f), new Vector2(-12f, 0f));
                toggleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            }
        }
    }

    private static void NotifyDay2CommentsViewedIfApplicable(string postId)
    {
        if (!string.Equals(postId, "d2_choice4_post", StringComparison.Ordinal))
        {
            return;
        }

        ConnectPostData post = FindPostById(postId);
        if (post == null || post.comments == null)
        {
            return;
        }

        bool hasEmmaOrSophieComment = false;
        for (int i = 0; i < post.comments.Count; i++)
        {
            ConnectCommentData c = post.comments[i];
            if (c != null &&
                (string.Equals(c.commentId, "d2_emma_comment", StringComparison.Ordinal) ||
                 string.Equals(c.commentId, "d2_sophie_comment", StringComparison.Ordinal)))
            {
                hasEmmaOrSophieComment = true;
                break;
            }
        }

        if (!hasEmmaOrSophieComment)
        {
            return;
        }

        if (DecisionDataManager.Instance != null &&
            DecisionDataManager.Instance.GetIntVariable(Day2CommentsViewedVar, 0) > 0)
        {
            return;
        }

        s_day2CommentsOpenedPendingTrigger = true;
    }

    private static void ClearFocusedCommentsAndHandleClose()
    {
        s_focusedCommentsPostId = string.Empty;
        if (!s_day2CommentsOpenedPendingTrigger)
        {
            return;
        }

        s_day2CommentsOpenedPendingTrigger = false;

        if (DecisionDataManager.Instance != null &&
            DecisionDataManager.Instance.GetIntVariable(Day2CommentsViewedVar, 0) > 0)
        {
            return;
        }

        if (DayManager.Instance != null && DayManager.Instance.TryGetRecordedChoice(5, out _))
        {
            return;
        }

        DecisionDataManager.Instance?.SetOrAddIntVariable(
            Day2CommentsViewedVar,
            1,
            "Player closed Connect comments on Day 2 post after seeing Emma and Sophie comments");
        EventBus.Instance?.Publish(GameEvents.D2PostCommentsViewed);
    }

    private static List<ConnectCommentData> GetDisplayCommentsForPost(ConnectPostData post)
    {
        List<ConnectCommentData> list = new List<ConnectCommentData>();
        if (post == null)
        {
            return list;
        }

        if (post.comments != null && post.comments.Count > 0)
        {
            for (int i = 0; i < post.comments.Count; i++)
            {
                if (post.comments[i] != null && !string.IsNullOrWhiteSpace(post.comments[i].text))
                {
                    list.Add(post.comments[i]);
                }
            }
        }
        else if (!string.IsNullOrWhiteSpace(post.topCommentPreview))
        {
            int colon = post.topCommentPreview.IndexOf(':');
            string author = colon > 0 ? post.topCommentPreview.Substring(0, colon).Trim() : "User";
            string text = colon > 0 && colon + 1 < post.topCommentPreview.Length
                ? post.topCommentPreview.Substring(colon + 1).Trim()
                : post.topCommentPreview.Trim();
            list.Add(new ConnectCommentData
            {
                commentId = $"{post.postId}_fallback",
                authorName = author,
                authorHandle = string.Empty,
                text = text,
                timestampLabel = post.timestampLabel
            });
        }

        return list;
    }

    private void CreateInlineMetric(Transform parent, Sprite iconSprite, Color iconTint, string label)
    {
        GameObject item = new GameObject("Metric", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        item.layer = gameObject.layer;
        item.transform.SetParent(parent, false);
        HorizontalLayoutGroup hlg = item.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 6f;
        hlg.padding = new RectOffset(0, 8, 0, 0);
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        iconGO.layer = gameObject.layer;
        iconGO.transform.SetParent(item.transform, false);
        iconGO.GetComponent<RectTransform>().sizeDelta = new Vector2(18f, 18f);
        LayoutElement iconLE = iconGO.GetComponent<LayoutElement>();
        iconLE.minWidth = 18f;
        iconLE.preferredWidth = 18f;
        iconLE.minHeight = 18f;
        iconLE.preferredHeight = 18f;
        Image img = iconGO.GetComponent<Image>();
        img.sprite = iconSprite;
        img.color = iconTint;
        img.preserveAspect = true;
        img.raycastTarget = false;

        TMP_Text txt = CreateText("Count", item.transform, label, _postMetricFontSize, FontStyles.Bold, InkDark);
        txt.textWrappingMode = TextWrappingModes.NoWrap;
        txt.alignment = TextAlignmentOptions.MidlineLeft;
        txt.raycastTarget = false;
    }

    private bool _catalogBound;

    private void BindCatalogTriggers()
    {
        if (_catalogBound || _customPostCatalog == null || _customPostCatalog.Count == 0 || EventBus.Instance == null)
        {
            return;
        }

        _catalogBound = true;
        for (int i = 0; i < _customPostCatalog.Count; i++)
        {
            ConnectPostCatalogEntry entry = _customPostCatalog[i];
            if (entry == null || string.IsNullOrWhiteSpace(entry.triggerEventName)) continue;

            string eventName = entry.triggerEventName.Trim();
            Action action = () => ApplyCatalogEntry(entry);
            s_eventSubscriptions.Add(new KeyValuePair<string, Action>(eventName, action));
            EventBus.Instance.Subscribe(eventName, action);
        }
    }

    private static void ApplyCatalogEntry(ConnectPostCatalogEntry entry)
    {
        if (entry == null) return;

        if (entry.deletePostOnTrigger)
        {
            MarkPostDeleted(entry.targetPostIdToDelete);
            Instance?.RefreshActiveViewsIfVisible();
            return;
        }

        if (string.IsNullOrWhiteSpace(entry.postId) || FindPostById(entry.postId) != null)
        {
            return;
        }

        if (entry.customImageSprite != null && !string.IsNullOrWhiteSpace(entry.imageKey))
        {
            MessagesUI.RegisterSpriteInCache(entry.imageKey, entry.customImageSprite);
        }

        ConnectPostData createdPost = new ConnectPostData
        {
            postId = entry.postId,
            caption = entry.caption ?? string.Empty,
            imageKey = entry.imageKey ?? string.Empty,
            locationTag = entry.locationTag ?? string.Empty,
            timestampLabel = entry.timestampLabel ?? $"Day {Mathf.Max(1, entry.dayPosted)}",
            likesCount = Mathf.Max(0, entry.initialLikes),
            commentsCount = Mathf.Max(0, entry.initialComments),
            topCommentPreview = entry.topCommentPreview ?? string.Empty,
            dayPosted = Mathf.Max(1, entry.dayPosted),
            isDeleted = false
        };
        EnsurePostCommentsMatchCount(createdPost);
        s_posts.Add(createdPost);

        Instance?.RefreshActiveViewsIfVisible();
    }

}
