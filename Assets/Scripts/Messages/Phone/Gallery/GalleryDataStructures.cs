using System;
using UnityEngine;

[Serializable]
public enum GalleryBorderStyle
{
    SolidInside = 0,

    SolidOutside = 1,

    CornerBrackets = 2
}

[Serializable]
public struct GalleryPhotoSentPayload
{
    public string PhotoId;
    public string ImageKey;
    public string ContactName;
}

[Serializable]
public class GalleryPhotoData
{
    [Tooltip("Optional unique photo identifier. If left empty, it is generated from the image path or Sprite name.")]
    [SerializeField]
    private string _id;

    [Tooltip("Optional title or descriptive label shown in full-size preview.")]
    [SerializeField]
    private string _title;

    [Tooltip("Optional caption attached to the image message when sent via chat (empty = image only).")]
    [SerializeField]
    private string _defaultCaption;

    [Tooltip("Direct Sprite reference (optional if imagePath is provided in StreamingAssets/Resources).")]
    [SerializeField]
    private Sprite _sprite;

    [Tooltip("Image path relative to StreamingAssets or Resources (e.g. 'Images/Candy.png').")]
    [SerializeField]
    private string _imagePath;

    [Tooltip("Specifies whether the photo is unlocked and visible in the Gallery from the start.")]
    [SerializeField]
    private bool _unlocked = true;

    [Tooltip("Optional: Name of the event to publish via EventBus when the player shares this photo.")]
    [SerializeField]
    private string _eventOnShare;

    [Tooltip("Marks this photo as a personal/identifying portrait (e.g. selfie) for Connect profile privacy scoring.")]
    [SerializeField]
    private bool _isPersonalPhoto = false;

    public GalleryPhotoData() { }

    public GalleryPhotoData(string id, string title, string imagePath, Sprite sprite = null, bool unlocked = true, string defaultCaption = "", bool isPersonalPhoto = false)
    {
        _id = id;
        _title = title;
        _imagePath = imagePath;
        _sprite = sprite;
        _unlocked = unlocked;
        _defaultCaption = defaultCaption;
        _isPersonalPhoto = isPersonalPhoto;
    }

    public string Id
    {
        get
        {
            if (!string.IsNullOrEmpty(_id)) return _id;
            if (!string.IsNullOrEmpty(_imagePath)) return System.IO.Path.GetFileNameWithoutExtension(_imagePath);
            if (_sprite != null) return _sprite.name;
            return "photo_unnamed";
        }
        set => _id = value;
    }

    public string Title
    {
        get
        {
            if (!string.IsNullOrEmpty(_title)) return _title;
            if (!string.IsNullOrEmpty(_imagePath)) return System.IO.Path.GetFileNameWithoutExtension(_imagePath);
            if (_sprite != null) return _sprite.name;
            return string.Empty;
        }
        set => _title = value;
    }

    public string DefaultCaption
    {
        get => _defaultCaption ?? string.Empty;
        set => _defaultCaption = value;
    }

    public Sprite DirectSprite
    {
        get => _sprite;
        set => _sprite = value;
    }

    public string ImagePath
    {
        get => _imagePath;
        set => _imagePath = value;
    }

    public bool IsUnlocked
    {
        get => _unlocked;
        set => _unlocked = value;
    }

    public string EventOnShare
    {
        get => _eventOnShare;
        set => _eventOnShare = value;
    }

    public bool IsPersonalPhoto
    {
        get => _isPersonalPhoto;
        set => _isPersonalPhoto = value;
    }

    public bool IsPersonalPortraitPhoto()
    {
        if (_isPersonalPhoto)
        {
            return true;
        }

        string effectiveId = Id;
        string path = _imagePath ?? string.Empty;
        return (!string.IsNullOrEmpty(effectiveId) &&
                (effectiveId.IndexOf("selfie", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 effectiveId.IndexOf("lunanormalselfie", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 effectiveId.IndexOf("lunaflirtselfie", StringComparison.OrdinalIgnoreCase) >= 0)) ||
               (!string.IsNullOrEmpty(path) &&
                (path.IndexOf("selfie", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 path.IndexOf("lunanormalselfie", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 path.IndexOf("lunaflirtselfie", StringComparison.OrdinalIgnoreCase) >= 0));
    }

    public string GetEffectiveImageKey()
    {
        if (!string.IsNullOrEmpty(_imagePath))
        {
            return _imagePath.Replace('\\', '/');
        }

        if (_sprite != null)
        {
            return $"gallery://{Id}";
        }

        return string.Empty;
    }

    public Sprite ResolveSprite()
    {
        string key = GetEffectiveImageKey();

        if (_sprite == null && !string.IsNullOrEmpty(_imagePath))
        {
            _sprite = MessagesUI.LoadSprite(_imagePath);
        }

        if (_sprite != null && !string.IsNullOrEmpty(key))
        {
            MessagesUI.RegisterSpriteInCache(key, _sprite);
        }

        return _sprite;
    }
}
