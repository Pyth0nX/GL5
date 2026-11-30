using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; } // Singleton instance

    [SerializeField]
    private GameObject _dialogueBox; // The dialogue box UI element
    [SerializeField]
    private TextMeshProUGUI _characterNameText; // The text component for displaying the character's name
    [SerializeField]
    private TextMeshProUGUI _dialogueText; // The text component for displaying dialogue

    [Header("Visual Styling")]
    [Tooltip("Optional shared ScriptableObject palette for Narrator, Thought, and NPC name-box colors across scenes.")]
    [SerializeField]
    private DialogueVisualTheme _visualTheme;
    [Tooltip("Optional per-scene overrides for specific NPC name-box colors.")]
    [SerializeField]
    private List<CharacterDialogueStyle> _npcStyleOverrides = new();

    private readonly DialogueStyleResolver _styleResolver = new DialogueStyleResolver();

    private List<Message> _currentDialogues; // The list of dialogues for the current conversation
    private string _currentContact; // The contact that is currently being interacted with
    private int _currentDialogueIndex = 0; // The index of the current dialogue being displayed
    private bool _isEndNode = false;
    private bool _hasActiveDecision = false;

    private Button _dialogueAdvanceButton;
    private CanvasGroup _dialogueCanvasGroup;
    private bool _standaloneMonologueActive;
    private Action _standaloneMonologueClosed;
    private bool _disabledMovementForStandalone;
    private Canvas _dialogueCanvas;
    private bool _previousOverrideSorting;
    private int _previousSortingOrder;
    private int _openedFrame = -1;
    private int _lastAdvanceFrame = -1;
    private float _lastAdvanceTime = -1f;
    private const float DialogueAdvanceCooldownSeconds = 0.18f;
    private bool _closingForIdleSafeguard;

    public bool HasActiveDecision => _hasActiveDecision;
    public bool IsDialogueActive => _dialogueBox != null && _dialogueBox.activeSelf;

    public void SetHasActiveDecision(bool hasActiveDecision)
    {
        _hasActiveDecision = hasActiveDecision;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            ConfigureDialogueClick();
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        if (EventBus.Instance != null)
        {
            EventBus.Instance.Subscribe("Conversation_Started", StartDialogue);
        }
    }

    private void OnDestroy()
    {
        if (_dialogueAdvanceButton != null)
        {
            _dialogueAdvanceButton.onClick.RemoveListener(ContinueDialogue);
        }

        if (EventBus.Instance != null)
        {
            EventBus.Instance.Unsubscribe("Conversation_Started", StartDialogue);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (DebugCampaignPanelUI.Instance != null && DebugCampaignPanelUI.Instance.IsOpen)
        {
            return;
        }

        if (_dialogueBox == null || !_dialogueBox.activeSelf)
        {
            return;
        }

        if (Time.frameCount <= _openedFrame + 1 ||
            Time.frameCount <= _lastAdvanceFrame + 1 ||
            Time.unscaledTime - _lastAdvanceTime < DialogueAdvanceCooldownSeconds)
        {
            return;
        }

        if (!_standaloneMonologueActive && _hasActiveDecision)
        {
            return;
        }

        if (InputManager.Instance != null && InputManager.Instance.IsDialogueAdvanceSuppressed())
        {
            return;
        }

        bool advanceRequested = false;
        if (InputManager.Instance != null)
        {
            advanceRequested = InputManager.Instance.ContinueDialogueWasPressed() ||
                               InputManager.Instance.RawInteractWasPressed() ||
                               InputManager.Instance.LeftClickWasPressed();
        }
        else
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) advanceRequested = true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) advanceRequested = true;
        }

        if (advanceRequested)
        {
            if (InputManager.Instance != null && !InputManager.Instance.TryConsumeDialogueAdvance(0.2f, 3))
            {
                return;
            }

            _lastAdvanceFrame = Time.frameCount;
            _lastAdvanceTime = Time.unscaledTime;
            ContinueDialogue();
        }
    }

    public void StartDialogue()
    {
        Debug.Log("[DialogueManager] Dialogue activated");

        if (_dialogueAdvanceButton == null && _dialogueBox != null)
        {
            ConfigureDialogueClick();
        }

        // Resolve entry redirects based on Reputation/Safety before starting the node
        NarrativeNode currentNode = MessagesManager.Instance != null
            ? MessagesManager.Instance.ResolveAndGetCurrentContactNode()
            : null;

        if (currentNode == null)
        {
            RecoverFromInvalidDialogue("Cannot start dialogue because the current contact has no valid narrative node.");
            return;
        }

        _currentDialogueIndex = 0;
        _currentDialogues = currentNode.GetActiveDialogues();
        _currentContact = MessagesManager.Instance.GetCurrentContactName();
        _isEndNode = currentNode.IsEndNode();
        _openedFrame = Time.frameCount;
        _lastAdvanceFrame = Time.frameCount;
        _lastAdvanceTime = Time.unscaledTime;
        InputManager.Instance?.ConsumeDialogueAdvance(0.2f, 3);

        if (_dialogueBox != null)
        {
            _dialogueBox.SetActive(true);
        }

        if (InputManager.Instance != null)
        {
            InputManager.Instance.DisableMovementMap();
        }

        // Choice nodes often contain an introductory exchange. Keep the choice panel hidden
        // until all lines in the node have been displayed, then EndDialogue reveals the options.
        SetHasActiveDecision(false);
        SetChoiceMode(false);
        MessagesManager.Instance.GetOptionsChanger()?.ActiveDecisionsPanel(false);

        ContinueDialogue();
    }

    /// <summary>
    /// Shows a one-line inner monologue in the dialogue box without changing the active narrative contact
    /// or forcing the phone to close. E or a click on the dialogue box dismisses it.
    /// </summary>
    public bool ShowInnerMonologue(string text, Action onClosed = null)
    {
        return ShowStandaloneDialogue($"[{PlayerNameService.GetActivePlayerName()}]", text, onClosed);
    }

    /// <summary>
    /// Shows a narration line in the dialogue box while preserving the active phone conversation.
    /// E or a click dismisses it, then the caller can resume the remaining phone messages.
    /// </summary>
    public bool ShowNarration(string text, Action onClosed = null)
    {
        return ShowStandaloneDialogue("Narration", text, onClosed);
    }

    /// <summary>
    /// Shows a self-contained world dialogue without changing the active narrative contact.
    /// Intended for ambient NPCs whose lines must not advance or interrupt a story conversation.
    /// </summary>
    public bool ShowStandaloneLine(string speaker, string text, Action onClosed = null)
    {
        return ShowStandaloneDialogue(speaker, text, onClosed);
    }

    private bool ShowStandaloneDialogue(string speaker, string text, Action onClosed)
    {
        if (_dialogueBox == null || string.IsNullOrWhiteSpace(text) ||
            _dialogueBox.activeSelf || _standaloneMonologueActive)
        {
            return false;
        }

        if (_dialogueAdvanceButton == null)
        {
            ConfigureDialogueClick();
        }

        _standaloneMonologueActive = true;
        _standaloneMonologueClosed = onClosed;
        _currentDialogueIndex = 0;
        _currentDialogues = null;
        _isEndNode = false;
        _openedFrame = Time.frameCount;
        _lastAdvanceFrame = Time.frameCount;
        _lastAdvanceTime = Time.unscaledTime;
        InputManager.Instance?.ConsumeDialogueAdvance(0.2f, 3);

        ApplyDialogueVisualStyle(speaker);
        if (_dialogueText != null) _dialogueText.text = PlayerNameService.FormatText(text);
        SetChoiceMode(false);

        _dialogueCanvas = _dialogueBox.GetComponentInParent<Canvas>();
        if (_dialogueCanvas != null)
        {
            _previousOverrideSorting = _dialogueCanvas.overrideSorting;
            _previousSortingOrder = _dialogueCanvas.sortingOrder;
            _dialogueCanvas.overrideSorting = true;
            _dialogueCanvas.sortingOrder = 100;
        }

        _dialogueBox.SetActive(true);
        _disabledMovementForStandalone = InputManager.Instance != null && InputManager.Instance.IsMovementMapEnabled;
        if (InputManager.Instance != null)
        {
            InputManager.Instance.DisableMovementMap();
        }
        return true;
    }

    public void ContinueDialogue()
    {
        if (_dialogueBox == null || !_dialogueBox.activeSelf)
        {
            return;
        }

        if (_standaloneMonologueActive)
        {
            EndStandaloneMonologue();
            return;
        }

        if (_hasActiveDecision)
        {
            return;
        }

        NarrativeNode currentNode = MessagesManager.Instance != null
            ? MessagesManager.Instance.GetCurrentContactNarrativeNode()
            : null;

        if (currentNode == null)
        {
            RecoverFromInvalidDialogue("Cannot continue dialogue because the current contact has no valid narrative node.");
            return;
        }

        if (_currentDialogues == null || _currentDialogueIndex >= _currentDialogues.Count)
        {
            EndDialogue();
            return;
        }

        Message currentMessage = _currentDialogues[_currentDialogueIndex];

        string speaker;
        if (currentMessage.Sender() == Sender.Player)
        {
            speaker = PlayerNameService.GetActivePlayerName();
        }
        else if (!string.IsNullOrEmpty(currentMessage.SpeakerName()))
        {
            speaker = PlayerNameService.FormatText(currentMessage.SpeakerName());
        }
        else
        {
            speaker = PlayerNameService.FormatText(_currentContact);
        }

        bool isThoughtLine = MessagesManager.IsThought(currentMessage);
        string styleSpeaker = isThoughtLine ? "Thought" : speaker;

        ApplyDialogueVisualStyle(styleSpeaker, isThoughtLine);
        if (_dialogueText != null) _dialogueText.text = PlayerNameService.FormatText(currentMessage.Content());
        _currentDialogueIndex++;
    }

    private void EndStandaloneMonologue()
    {
        _standaloneMonologueActive = false;
        if (_dialogueBox != null)
        {
            _dialogueBox.SetActive(false);
        }
        _currentDialogueIndex = 0;
        _currentDialogues = null;

        if (_dialogueCanvas != null)
        {
            _dialogueCanvas.overrideSorting = _previousOverrideSorting;
            _dialogueCanvas.sortingOrder = _previousSortingOrder;
            _dialogueCanvas = null;
        }

        Action closed = _standaloneMonologueClosed;
        bool shouldRestore = _disabledMovementForStandalone;
        _standaloneMonologueClosed = null;
        _disabledMovementForStandalone = false;
        InputManager.Instance?.SuppressInteract();
        InputManager.Instance?.ConsumeDialogueAdvance(0.2f, 3);
        closed?.Invoke();
        RestoreMovementAfterStandaloneIfAllowed(shouldRestore);
    }

    private void EndDialogue()
    {
        NarrativeNode currentNode = MessagesManager.Instance != null
            ? MessagesManager.Instance.GetCurrentContactNarrativeNode()
            : null;

        if (currentNode == null)
        {
            RecoverFromInvalidDialogue("Cannot end dialogue because the current contact has no valid narrative node.");
            return;
        }

        // If the current node has options, show the decisions panel now that all introductory lines have played
        if (currentNode.HasOptions())
        {
            InputManager.Instance?.ConsumeDialogueAdvance(0.2f, 3);
            SetHasActiveDecision(true);
            SetChoiceMode(true);
            OptionsChanger optionsChanger = MessagesManager.Instance.GetOptionsChanger();
            if (optionsChanger != null)
            {
                optionsChanger.SetCurrentNode(currentNode);
                optionsChanger.ActiveDecisionsPanel(true);
            }
            return;
        }

        bool isLoopNode = currentNode.IsLoop();
        bool reachedEndNode = _isEndNode || isLoopNode;
        _currentDialogueIndex = 0;
        _currentDialogues = null;

        if (reachedEndNode)
        {
            InputManager.Instance?.SuppressInteract();
            InputManager.Instance?.ConsumeDialogueAdvance(0.2f, 3);
            SetHasActiveDecision(false);
            SetChoiceMode(false);
            if (_dialogueBox != null)
            {
                _dialogueBox.SetActive(false);
            }
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ChangeState(0);
            }
            ReturnPlayerToIdle();
        }

        // 1. Apply any Reputation/Safety impact configured upon finishing the node
        currentNode.ApplyEndReputationImpact();

        // 2. Publish node end event
        PublishNodeEndEvent(currentNode);

        Contact currentContact = MessagesManager.Instance.GetCurrentContact();
        if (currentContact == null)
        {
            if (!reachedEndNode)
            {
                RecoverFromInvalidDialogue("Cannot advance dialogue because no current contact is selected.");
            }
            return;
        }

        // If this node is configured as a loop (e.g. default recurring NPC phrase), reset back to the loop target
        // node so subsequent interactions replay the dialogue identically.
        if (isLoopNode)
        {
            int loopTargetId = currentNode.GetLoopTargetNodeId();
            loopTargetId = MessagesManager.Instance.ResolveEntryRedirects(loopTargetId);
            currentContact.SetNarrativeNode(loopTargetId);
            currentContact.SetCurrentMessageIndex(0);
            _isEndNode = false;
            return;
        }

        // 3. Resolve the next node by evaluating conditional reputation branches
        int nextNodeId = currentNode.ResolveNextNode();
        if (nextNodeId < 0)
        {
            if (reachedEndNode)
            {
                currentContact.SetNarrativeNode(-1);
                currentContact.SetCurrentMessageIndex(0);
                _isEndNode = false;
                return;
            }

            RecoverFromInvalidDialogue($"Narrative node {currentNode.ID()} ended without a valid next node.");
            return;
        }

        nextNodeId = MessagesManager.Instance.ResolveEntryRedirects(nextNodeId);
        currentContact.SetNarrativeNode(nextNodeId);
        currentContact.SetCurrentMessageIndex(0);

        if (reachedEndNode)
        {
            _isEndNode = false;
            return;
        }

        NarrativeNode nextNode = MessagesManager.Instance.GetCurrentContactNarrativeNode();
        if (nextNode != null)
        {
            SetHasActiveDecision(false);
            StartDialogue();
        }
        else
        {
            RecoverFromInvalidDialogue($"Target narrative node {nextNodeId} was not found.");
        }
    }

    private void ConfigureDialogueClick()
    {
        if (_dialogueBox == null)
        {
            return;
        }

        _dialogueAdvanceButton = _dialogueBox.GetComponent<Button>();
        if (_dialogueAdvanceButton == null)
        {
            _dialogueAdvanceButton = _dialogueBox.AddComponent<Button>();
        }

        _dialogueAdvanceButton.targetGraphic = _dialogueBox.GetComponent<Graphic>();
        _dialogueAdvanceButton.transition = Selectable.Transition.None;
        Navigation navigation = _dialogueAdvanceButton.navigation;
        navigation.mode = Navigation.Mode.None;
        _dialogueAdvanceButton.navigation = navigation;
        // Advance input is handled centrally in Update() so left-clicking does not double-fire via Button.onClick
        _dialogueAdvanceButton.onClick.RemoveListener(ContinueDialogue);

        _dialogueCanvasGroup = _dialogueBox.GetComponent<CanvasGroup>();
        if (_dialogueCanvasGroup == null)
        {
            _dialogueCanvasGroup = _dialogueBox.AddComponent<CanvasGroup>();
        }

        SetChoiceMode(false);
        _styleResolver.EnsureInitialized(_dialogueBox, _characterNameText, _dialogueText);
    }

    private void OnValidate()
    {
        _styleResolver.InvalidateSceneOverrideCache();
    }

    private void ApplyDialogueVisualStyle(string rawSpeaker, bool forceThought = false)
    {
        _styleResolver.ApplyStyle(
            _dialogueBox,
            _characterNameText,
            _dialogueText,
            rawSpeaker,
            forceThought,
            _visualTheme,
            _npcStyleOverrides);
    }

    public void SetChoiceMode(bool isChoosing)
    {
        if (_dialogueAdvanceButton != null)
        {
            _dialogueAdvanceButton.interactable = !isChoosing;
        }

        if (_dialogueCanvasGroup != null)
        {
            // While choice buttons are layered over the dialogue box, prevent the dialogue background
            // from consuming pointer events meant for the decision buttons.
            _dialogueCanvasGroup.blocksRaycasts = !isChoosing;
        }
    }

    /// <summary>
    /// Clears any active or standalone dialogue state cleanly (e.g., on new game or replay reset).
    /// </summary>
    public void ResetDialogueState(bool forceResetUiState = false)
    {
        bool hadActiveDialogue = _currentDialogues != null
            || _standaloneMonologueActive
            || (_dialogueBox != null && _dialogueBox.activeSelf);

        _currentDialogueIndex = 0;
        _currentDialogues = null;
        _isEndNode = false;
        _standaloneMonologueActive = false;
        _standaloneMonologueClosed = null;
        _disabledMovementForStandalone = false;
        SetHasActiveDecision(false);
        SetChoiceMode(false);

        if (_dialogueBox != null)
        {
            _dialogueBox.SetActive(false);
        }

        MessagesManager.Instance?.GetOptionsChanger()?.ActiveDecisionsPanel(false);

        if (forceResetUiState || hadActiveDialogue)
        {
            InputManager.Instance?.SuppressInteract();

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ChangeState(0);
            }

            ReturnPlayerToIdle();
        }
    }

    /// <summary>
    /// Safeguard invoked when the player returns to Idle: ensures no world/standalone dialogue
    /// remains visibly open while the player regains movement control.
    /// </summary>
    public void EnsureClosedOnPlayerIdle()
    {
        if (_closingForIdleSafeguard)
        {
            return;
        }

        bool hasOpenOrPendingDialogue = IsDialogueActive || _standaloneMonologueActive || _currentDialogues != null;
        if (!hasOpenOrPendingDialogue)
        {
            return;
        }

        if (UIManager.Instance != null && UIManager.Instance.GetCurrentState() == UIState.PHONE)
        {
            return;
        }

        _closingForIdleSafeguard = true;
        try
        {
            _currentDialogueIndex = 0;
            _currentDialogues = null;
            _isEndNode = false;
            _standaloneMonologueActive = false;
            SetHasActiveDecision(false);
            SetChoiceMode(false);

            if (_dialogueBox != null && _dialogueBox.activeSelf)
            {
                _dialogueBox.SetActive(false);
            }

            if (_dialogueCanvas != null)
            {
                _dialogueCanvas.overrideSorting = _previousOverrideSorting;
                _dialogueCanvas.sortingOrder = _previousSortingOrder;
                _dialogueCanvas = null;
            }

            MessagesManager.Instance?.GetOptionsChanger()?.ActiveDecisionsPanel(false);

            Action closed = _standaloneMonologueClosed;
            bool shouldRestore = _disabledMovementForStandalone;
            _standaloneMonologueClosed = null;
            _disabledMovementForStandalone = false;
            closed?.Invoke();
            RestoreMovementAfterStandaloneIfAllowed(shouldRestore);
        }
        finally
        {
            _closingForIdleSafeguard = false;
        }
    }

    private void RestoreMovementAfterStandaloneIfAllowed(bool shouldRestore)
    {
        if (IsDialogueActive || _standaloneMonologueActive)
        {
            return;
        }

        if (TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning)
        {
            return;
        }

        if (DebugCampaignPanelUI.Instance != null && DebugCampaignPanelUI.Instance.IsOpen)
        {
            return;
        }

        if (ScenarioSystemUI.Instance != null && ScenarioSystemUI.Instance.IsVisible)
        {
            return;
        }

        if (UIManager.Instance != null &&
            (UIManager.Instance.GetCurrentState() != UIState.DEFAULT || UIManager.Instance.IsScenarioSystemOpen))
        {
            return;
        }

        PlayerStateMachine playerState = FindAnyObjectByType<PlayerStateMachine>();
        if (playerState != null && playerState.IsPhoneOpen())
        {
            return;
        }

        if (shouldRestore || (UIManager.Instance != null && UIManager.Instance.GetCurrentState() == UIState.DEFAULT))
        {
            InputManager.Instance?.EnableMovementMap();
        }
    }

    private void RecoverFromInvalidDialogue(string reason)
    {
        Debug.LogWarning($"[DialogueManager] {reason}");
        ResetDialogueState(forceResetUiState: true);
    }

    private void ReturnPlayerToIdle()
    {
        PlayerStateMachine playerState = FindAnyObjectByType<PlayerStateMachine>();
        if (playerState != null)
        {
            playerState.ChangeState(PlayerState.Idle);
        }
    }

    private static void PublishNodeEndEvent(NarrativeNode node)
    {
        if (node == null || string.IsNullOrEmpty(node.EventOnEnd()) || EventBus.Instance == null)
            return;

        EventBus.Instance.Publish(node.EventOnEnd());

        if (node.EndEventDataType() != EventDataType.NONE)
        {
            object val = node.EventDataValue();
            if (val == null) return;

            switch (node.EndEventDataType())
            {
                case EventDataType.INT:
                    EventBus.Instance.Publish<int>(node.EventOnEnd(), (int)val);
                    break;
                case EventDataType.FLOAT:
                    EventBus.Instance.Publish<float>(node.EventOnEnd(), (float)val);
                    break;
                case EventDataType.BOOL:
                    EventBus.Instance.Publish<bool>(node.EventOnEnd(), (bool)val);
                    break;
                case EventDataType.STRING:
                    EventBus.Instance.Publish<string>(node.EventOnEnd(), (string)val);
                    break;
            }
        }
    }
}
