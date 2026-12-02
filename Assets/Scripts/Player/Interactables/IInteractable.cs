using System;
using UnityEngine;

public abstract class IInteractable : MonoBehaviour
{
    [Tooltip("Can this object be interacted with right now?")]
    [SerializeField] protected bool _canInteract = true;

    [Header("Messages to show when you try to interact with this object")]
    [SerializeField] protected string _interactMessage;
    [SerializeField] protected string _notAvailableMessage;

    [Header("Outline Colors")]
    [Tooltip("Color of the outline when the object can be interacted with.")]
    [SerializeField] protected Color _availableColor = new Color(0.2f, 0.85f, 0.2f, 1f);

    [Tooltip("Color of the outline when the object cannot be interacted with right now.")]
    [SerializeField] protected Color _notAvailableColor = new Color(0.85f, 0.2f, 0.2f, 1f);

    [Header("Outline Highlight (New)")]
    [Tooltip("InteractableOutline component(s) on this interactable or its children/parents to toggle on hover.")]
    [SerializeField] protected InteractableOutline[] _interactableOutlines;

    [Tooltip("If true, automatically creates an InteractableOutline component if none is found.")]
    [SerializeField] protected bool _autoAddOutline = true;

    [Tooltip("Default thickness applied when an InteractableOutline is automatically created.")]
    [Range(0.1f, 10f)]
    [SerializeField] protected float _defaultOutlineWidth = 2.5f;

    public const string InteractPromptPrefix = "Press [E] to ";

    abstract public void Interact();

    public string InteractionMessage() { return FormatInteractionPrompt(_interactMessage); }
    public string RawInteractionMessage() { return _interactMessage; }

    public static string FormatInteractionPrompt(string rawMessage)
    {
        if (string.IsNullOrWhiteSpace(rawMessage))
        {
            return InteractPromptPrefix + "interact";
        }

        string trimmed = rawMessage.Trim();
        if (trimmed.StartsWith(InteractPromptPrefix, StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("[E]", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        if (trimmed.Length >= 2 && char.IsUpper(trimmed[0]) && char.IsLower(trimmed[1]))
        {
            trimmed = char.ToLowerInvariant(trimmed[0]) + trimmed.Substring(1);
        }

        return InteractPromptPrefix + trimmed;
    }

    public string NotAvailableMessage() { return _notAvailableMessage; }
    public bool CanInteract() { return _canInteract; }

    public virtual bool CanBeTargetedByCollider(Collider hitCollider)
    {
        return hitCollider != null;
    }
    public Color AvailableColor { get => _availableColor; set => _availableColor = value; }
    public Color NotAvailableColor { get => _notAvailableColor; set => _notAvailableColor = value; }

    public virtual void SetCanInteract(bool canInteract)
    {
        _canInteract = canInteract;
        UpdateHoveredOutlineColor();
    }

    protected virtual void Awake()
    {
        CacheOutlines();
        SetOutlineActive(false);
    }

    protected virtual void Start()
    {
        SetOutlineActive(false);
    }

    public void CacheOutlines()
    {
        if (_interactableOutlines == null || _interactableOutlines.Length == 0)
        {
            _interactableOutlines = GetComponentsInChildren<InteractableOutline>(true);
            if (_interactableOutlines == null || _interactableOutlines.Length == 0)
            {
                _interactableOutlines = GetComponentsInParent<InteractableOutline>(true);
            }
        }

        if ((_interactableOutlines == null || _interactableOutlines.Length == 0) && _autoAddOutline)
        {
            InteractableOutline autoOutline = GetComponent<InteractableOutline>();
            if (autoOutline == null)
            {
                autoOutline = gameObject.AddComponent<InteractableOutline>();
                autoOutline.OutlineColor = CanInteract() ? _availableColor : _notAvailableColor;
                autoOutline.OutlineWidth = _defaultOutlineWidth;
            }
            _interactableOutlines = new InteractableOutline[] { autoOutline };
        }
    }

    public virtual void SetOutlineActive(bool active)
    {
        CacheOutlines();

        Color targetColor = CanInteract() ? _availableColor : _notAvailableColor;

        if (_interactableOutlines != null)
        {
            for (int i = 0; i < _interactableOutlines.Length; i++)
            {
                if (_interactableOutlines[i] != null)
                {
                    if (active)
                    {
                        _interactableOutlines[i].OutlineColor = targetColor;
                    }
                    _interactableOutlines[i].SetOutlineActive(active);
                }
            }
        }
    }

    public virtual void UpdateHoveredOutlineColor()
    {
        if (_interactableOutlines == null) return;

        Color targetColor = CanInteract() ? _availableColor : _notAvailableColor;
        for (int i = 0; i < _interactableOutlines.Length; i++)
        {
            if (_interactableOutlines[i] != null && _interactableOutlines[i].IsOutlineActive)
            {
                _interactableOutlines[i].OutlineColor = targetColor;
            }
        }
    }
}
