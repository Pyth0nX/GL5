using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Name = System.String;

public enum MessagingChannel
{
    Phone,
    Connect
}

public class MessagesManager : MonoBehaviour
{
    public static MessagesManager Instance { get; private set; }

    public static event Action OnUnreadCountsChanged;

    private string _currentContact;

    private MessagesUI _messagesUI;

    private PhoneStateMachine _phoneStateMachine;

    private OptionsChanger _optionsChanger;

    private GalleryManager _galleryManager;

    [SerializeField]
    private Dictionary<Name, List<Message>> _contactsMessages = new();

    public const string BlockedContactVarPrefix = "BlockedContact_";
    public const string ParentPromptArmedPrefix = "ParentPromptArmed_";
    public const string ParentToldPrefix = "ParentTold_";
    private const int OptionalMomUnknownBlockedNodeId = 383;
    private const int OptionalMomRileyReportNodeId = 385;

    private readonly Dictionary<string, Coroutine> _pendingBackgroundNpcDeliveries =
        new Dictionary<string, Coroutine>(StringComparer.OrdinalIgnoreCase);
    private Coroutine _outsideChatOutcomeCoroutine;
    private Coroutine _day2Choice5Coroutine;
    private const float Day2CommentsChoiceDelaySeconds = 5f;
    private bool _suppressNextDay2CommentsViewedEvent;
    public bool IsDay2CommentsChoice5Pending => _day2Choice5Coroutine != null;

    [SerializeField]
    private Dictionary<Name, List<Message>> _connectMessages = new();

    private MessagingChannel _currentMessagingChannel = MessagingChannel.Phone;

    private static readonly string[] BlockedPhotoMonologues =
    {
        "I shouldn't send any photos right now.",
        "There's no reason to send a picture at the moment.",
        "Better not share any photos unless they ask for one.",
        "Sending a photo now doesn't make sense.",
        "Hold on, I don't need to attach a picture right now.",
        "I'd rather keep my photos to myself for now.",
        "Not the right time to send an image."
    };

    private int _lastBlockedPhotoMonologueIndex = -1;

    [SerializeField]
    private List<Contact> _contacts = new();

    [SerializeField]
    private Dictionary<int, NarrativeNode> _narrativeNodes = new();

    [Header("Inspector Narrative Nodes (Visual Editor & Overrides)")]
    [Tooltip("Allows visualizing, adding, or overriding NarrativeNodes directly from the Unity Inspector (use component context menu to import/export with narrativeNodes.json).")]
    [SerializeField]
    private List<NarrativeNode> _inspectorNarrativeNodes = new();

    [SerializeField]
    private string contactsFilePath = "contacts.json";

    [SerializeField]
    private string narrativeNodesFilePath = "narrativeNodes.json";

    [SerializeField]
    private string phoneMessagesFilePath = "messages.json";

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        CreateNarrativeNodes();
        CreateContacts();
        CreateMessages();
    }

    private void CreateNarrativeNodes()
    {
        _narrativeNodes = new Dictionary<int, NarrativeNode>();
        List<NarrativeNode> nodesList = DataLoader.LoadNarrativeNodes(narrativeNodesFilePath);

        // Populate from Inspector first as baseline fallback if any exist...
        if (_inspectorNarrativeNodes != null && _inspectorNarrativeNodes.Count > 0)
        {
            foreach (NarrativeNode inspectorNode in _inspectorNarrativeNodes)
            {
                if (inspectorNode != null)
                {
                    _narrativeNodes[inspectorNode.ID()] = inspectorNode;
                }
            }
        }

        // ...then apply JSON on top so modifications in narrativeNodes.json always take effect dynamically!
        if (nodesList != null)
        {
            foreach (NarrativeNode node in nodesList)
            {
                if (node != null)
                {
                    _narrativeNodes[node.ID()] = node;
                }
            }
        }
    }

    [ContextMenu("Narrative Nodes: Import from JSON to Inspector")]
    private void ImportNarrativeNodesFromJsonToInspector()
    {
        List<NarrativeNode> loaded = DataLoader.LoadNarrativeNodes(narrativeNodesFilePath);
        _inspectorNarrativeNodes = loaded ?? new List<NarrativeNode>();
        Debug.Log($"[MessagesManager] Imported {_inspectorNarrativeNodes.Count} narrative nodes from '{narrativeNodesFilePath}' to Inspector.");
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    [ContextMenu("Narrative Nodes: Save Inspector to JSON")]
    private void ExportInspectorNarrativeNodesToJson()
    {
#if UNITY_EDITOR
        if (_inspectorNarrativeNodes == null || _inspectorNarrativeNodes.Count == 0)
        {
            Debug.LogWarning("[MessagesManager] '_inspectorNarrativeNodes' is empty. Import from JSON first before saving.");
            return;
        }

        NarrativeNodeListWrapper wrapper = new NarrativeNodeListWrapper
        {
            narrativeNodes = _inspectorNarrativeNodes
        };

        string path = System.IO.Path.Combine(Application.streamingAssetsPath, narrativeNodesFilePath);
        string json = JsonUtility.ToJson(wrapper, true);
        System.IO.File.WriteAllText(path, json);
        Debug.Log($"[MessagesManager] Saved {_inspectorNarrativeNodes.Count} narrative nodes to '{path}'.");
#else
        Debug.LogWarning("[MessagesManager] Exporting JSON to StreamingAssets is only supported in the Unity Editor.");
#endif
    }

    private MessagesUI ResolveMessagesUI()
    {
        if (_messagesUI == null)
        {
            _messagesUI = GetComponent<MessagesUI>() ?? FindAnyObjectByType<MessagesUI>(FindObjectsInactive.Include);
        }
        return _messagesUI;
    }

    private PhoneStateMachine ResolvePhoneStateMachine()
    {
        if (_phoneStateMachine == null)
        {
            _phoneStateMachine = PhoneStateMachine.Instance ?? FindAnyObjectByType<PhoneStateMachine>(FindObjectsInactive.Include);
        }
        return _phoneStateMachine;
    }

    void Start()
    {
        _messagesUI = ResolveMessagesUI();
        _phoneStateMachine = ResolvePhoneStateMachine();
        _optionsChanger = GetComponent<OptionsChanger>();
        _galleryManager = FindAnyObjectByType<GalleryManager>(FindObjectsInactive.Include);

        if (EventBus.Instance != null)
        {
            EventBus.Instance.Subscribe("Campaign_Completed", OnNarrativeCompleted);
            EventBus.Instance.Subscribe("Choice7_Safe", OnNoahBlocked);
            EventBus.Instance.Subscribe("Choice8_Safe", OnNoahBlocked);
            EventBus.Instance.Subscribe("Choice8_Neutral", OnNoahBlocked);
            EventBus.Instance.Subscribe(GameEvents.D2PostCommentsViewed, OnDay2PostCommentsViewed);
            EventBus.Instance.Subscribe("Choice9_Safe", OnUnknownBlocked);
            EventBus.Instance.Subscribe("Choice11_Safe", OnRileyAccountReported);
            EventBus.Instance.Subscribe("ParentTold_UnknownBlocked", OnParentToldUnknownBlocked);
            EventBus.Instance.Subscribe("ParentTold_RileyReport", OnParentToldRileyReport);
            EventBus.Instance.Subscribe<int>(GameEvents.PhoneClosed, OnPhoneClosedBackgroundCheck);
        }
    }

    private void OnDestroy()
    {
        if (EventBus.Instance != null)
        {
            EventBus.Instance.Unsubscribe("Campaign_Completed", OnNarrativeCompleted);
            EventBus.Instance.Unsubscribe("Choice7_Safe", OnNoahBlocked);
            EventBus.Instance.Unsubscribe("Choice8_Safe", OnNoahBlocked);
            EventBus.Instance.Unsubscribe("Choice8_Neutral", OnNoahBlocked);
            EventBus.Instance.Unsubscribe(GameEvents.D2PostCommentsViewed, OnDay2PostCommentsViewed);
            EventBus.Instance.Unsubscribe("Choice9_Safe", OnUnknownBlocked);
            EventBus.Instance.Unsubscribe("Choice11_Safe", OnRileyAccountReported);
            EventBus.Instance.Unsubscribe("ParentTold_UnknownBlocked", OnParentToldUnknownBlocked);
            EventBus.Instance.Unsubscribe("ParentTold_RileyReport", OnParentToldRileyReport);
            EventBus.Instance.Unsubscribe<int>(GameEvents.PhoneClosed, OnPhoneClosedBackgroundCheck);
        }
    }

    private void OnNoahBlocked()
    {
        SetContactBlocked("Noah", true);
    }

    private void OnUnknownBlocked()
    {
        SetContactBlocked("Unknown", true);
        TryArmOptionalParentCheckIn("UnknownBlocked", OptionalMomUnknownBlockedNodeId);
    }

    private void OnRileyAccountReported()
    {
        TryArmOptionalParentCheckIn("RileyReport", OptionalMomRileyReportNodeId);
    }

    private void OnParentToldUnknownBlocked() => MarkParentIncidentTold("UnknownBlocked");
    private void OnParentToldRileyReport() => MarkParentIncidentTold("RileyReport");

    private void OnDay2PostCommentsViewed()
    {
        if (_suppressNextDay2CommentsViewedEvent || _day2Choice5Coroutine != null)
        {
            return;
        }

        if (SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame)
        {
            return;
        }

        if (DayManager.Instance != null && DayManager.Instance.TryGetRecordedChoice(5, out _))
        {
            return;
        }

        TriggerDay2CommentsChoice5Directly();
    }

    public void ScheduleDay2CommentsChoice5AfterDelay(float delaySeconds = Day2CommentsChoiceDelaySeconds)
    {
        if (SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame)
        {
            return;
        }

        if (DayManager.Instance != null && DayManager.Instance.TryGetRecordedChoice(5, out _))
        {
            return;
        }

        if (DecisionDataManager.Instance != null &&
            DecisionDataManager.Instance.GetIntVariable(ConnectAppManager.Day2CommentsViewedVar, 0) > 0)
        {
            return;
        }

        if (_day2Choice5Coroutine != null)
        {
            return;
        }

        _day2Choice5Coroutine = StartCoroutine(TriggerDay2CommentsChoice5AfterDelayRoutine(Mathf.Max(0f, delaySeconds)));
    }

    private void TriggerDay2CommentsChoice5Directly()
    {
        if (_day2Choice5Coroutine != null)
        {
            StopCoroutine(_day2Choice5Coroutine);
        }
        _day2Choice5Coroutine = StartCoroutine(TriggerDay2CommentsChoice5NextFrame());
    }

    private System.Collections.IEnumerator TriggerDay2CommentsChoice5AfterDelayRoutine(float delaySeconds)
    {
        float elapsed = 0f;
        while (elapsed < delaySeconds)
        {
            if ((SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame) ||
                (DayManager.Instance != null && DayManager.Instance.TryGetRecordedChoice(5, out _)))
            {
                _day2Choice5Coroutine = null;
                yield break;
            }

            bool pausedOrTransitioning =
                Time.timeScale <= 0f ||
                (TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning) ||
                (UIManager.Instance != null && (UIManager.Instance.GetCurrentState() == UIState.MENU || UIManager.Instance.IsScenarioSystemOpen));

            if (!pausedOrTransitioning)
            {
                elapsed += Time.unscaledDeltaTime;
            }

            yield return null;
        }

        while ((TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning) ||
               (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive) ||
               (UIManager.Instance != null && (UIManager.Instance.GetCurrentState() == UIState.MENU || UIManager.Instance.IsScenarioSystemOpen)))
        {
            if ((SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame) ||
                (DayManager.Instance != null && DayManager.Instance.TryGetRecordedChoice(5, out _)))
            {
                _day2Choice5Coroutine = null;
                yield break;
            }

            yield return null;
        }

        if ((SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame) ||
            (DayManager.Instance != null && DayManager.Instance.TryGetRecordedChoice(5, out _)))
        {
            _day2Choice5Coroutine = null;
            yield break;
        }

        _day2Choice5Coroutine = null;

        DecisionDataManager.Instance?.SetOrAddIntVariable(
            ConnectAppManager.Day2CommentsViewedVar,
            1,
            "Viewed Day 2 Connect comments on Emma and Sophie post");

        _suppressNextDay2CommentsViewedEvent = true;
        try
        {
            EventBus.Instance?.Publish(GameEvents.D2PostCommentsViewed);
        }
        finally
        {
            _suppressNextDay2CommentsViewedEvent = false;
        }

        OpenDay2CommentsChoice5Now();
    }

    private System.Collections.IEnumerator TriggerDay2CommentsChoice5NextFrame()
    {
        // Defer one frame so exiting Phone to Default finishes before locking movement/unlocking cursor for Choice 5.
        yield return null;
        _day2Choice5Coroutine = null;

        OpenDay2CommentsChoice5Now();
    }

    private void OpenDay2CommentsChoice5Now()
    {
        Contact jamie = GetContactByName("Jamie");
        NarrativeNode node24 = GetNarrativeNode(24);
        if (jamie == null || node24 == null)
        {
            return;
        }

        Action openPanel = () =>
        {
            _currentMessagingChannel = MessagingChannel.Connect;
            SetCurrentContact(jamie.Name());
            jamie.SetNarrativeNode(24);
            jamie.SetCurrentMessageIndex(node24.GetActiveDialogues().Count);
            jamie.SetHasNewMessages(false);
            jamie.ClearUnreadMessages();
            NotifyUnreadCountsChanged();
            _messagesUI?.RefreshContacts();

            if (_optionsChanger == null)
            {
                _optionsChanger = GetComponent<OptionsChanger>() ?? FindAnyObjectByType<OptionsChanger>(FindObjectsInactive.Include);
            }

            if (_optionsChanger != null)
            {
                _optionsChanger.SetCurrentNode(node24, jamie.Name());
                _optionsChanger.ActiveDecisionsPanel(true);
            }
        };

        List<Message> dlgs = node24.GetActiveDialogues();
        string thoughtText = dlgs.Count > 0 && !string.IsNullOrWhiteSpace(dlgs[0].Content())
            ? dlgs[0].Content()
            : "I can't believe they actually wrote that in front of everyone...";

        UIManager.Instance?.SetDecisionOverlayBlocking(true);
        bool shown = DialogueManager.Instance != null && DialogueManager.Instance.ShowInnerMonologue(thoughtText, openPanel);
        if (!shown)
        {
            openPanel();
        }
    }

    public static bool AreAllDialoguesOverlayLines(List<Message> messages)
    {
        if (messages == null || messages.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < messages.Count; i++)
        {
            if (!IsDialogueOverlayLine(messages[i]))
            {
                return false;
            }
        }

        return true;
    }

    public void PlayPhoneOutcomeOutsideChat(Contact contact, NarrativeNode outcomeNode)
    {
        if (contact == null || outcomeNode == null)
        {
            return;
        }

        if (_outsideChatOutcomeCoroutine != null)
        {
            StopCoroutine(_outsideChatOutcomeCoroutine);
        }

        _outsideChatOutcomeCoroutine = StartCoroutine(PlayPhoneOutcomeOutsideChatRoutine(contact, outcomeNode));
    }

    private System.Collections.IEnumerator PlayPhoneOutcomeOutsideChatRoutine(Contact contact, NarrativeNode outcomeNode)
    {
        List<Message> lines = outcomeNode.GetActiveDialogues();
        for (int i = 0; i < lines.Count; i++)
        {
            Message line = lines[i];
            if (line == null) continue;

            bool finished = false;
            bool opened = false;
            if (DialogueManager.Instance != null)
            {
                opened = IsThought(line)
                    ? DialogueManager.Instance.ShowInnerMonologue(line.Content(), () => finished = true)
                    : DialogueManager.Instance.ShowNarration(line.Content(), () => finished = true);
            }

            if (opened)
            {
                while (!finished)
                {
                    yield return null;
                }
            }
        }

        outcomeNode.ApplyEndReputationImpact();
        if (!string.IsNullOrEmpty(outcomeNode.EventOnEnd()) && EventBus.Instance != null)
        {
            EventBus.Instance.Publish(outcomeNode.EventOnEnd());
        }

        int nextNodeId = outcomeNode.IsLoop() ? outcomeNode.GetLoopTargetNodeId() : outcomeNode.ResolveNextNode();
        nextNodeId = ResolveEntryRedirects(nextNodeId);
        if (nextNodeId >= 0)
        {
            AdvanceContactNarrativeNodeByEvent(contact.Name(), nextNodeId);
        }
        else
        {
            contact.SetHasNewMessages(false);
            contact.SetNarrativeNode(-1);
        }

        _outsideChatOutcomeCoroutine = null;
    }

    private void OnPhoneClosedBackgroundCheck(int _)
    {
        SchedulePendingNpcDeliveryIfLeftChat();
    }

    public void SchedulePendingNpcDeliveryIfLeftChat(string explicitContactName = null)
    {
        string targetName = !string.IsNullOrEmpty(explicitContactName) ? explicitContactName : _currentContact;
        if (string.IsNullOrWhiteSpace(targetName))
        {
            return;
        }

        Contact contact = GetContactByName(targetName);
        if (contact == null || !contact.HasNewMessages())
        {
            return;
        }

        NarrativeNode node = GetNarrativeNode(ResolveEntryRedirects(contact.NarrativeNode()));
        if (node == null || node.DialogueType() != DialogueType.PHONE)
        {
            return;
        }

        List<Message> active = node.GetActiveDialogues();
        int idx = contact.CurrentMessageIndex();
        if (active == null || idx < 0)
        {
            return;
        }

        bool canContinueInBackground;
        if (idx < active.Count)
        {
            Message pendingMsg = active[idx];
            canContinueInBackground = pendingMsg != null &&
                                      pendingMsg.Sender() == Sender.NPC &&
                                      !IsDialogueOverlayLine(pendingMsg);
        }
        else
        {
            canContinueInBackground = !node.HasOptions() ||
                                      node.ResponseMode() == PhoneResponseMode.DecisionOverlay;
        }

        if (!canContinueInBackground)
        {
            return;
        }

        CancelBackgroundNpcDelivery(contact.Name());
        _pendingBackgroundNpcDeliveries[contact.Name()] =
            StartCoroutine(DeliverPendingNpcMessagesInBackground(contact.Name()));
    }

    private void CancelBackgroundNpcDelivery(string contactName)
    {
        if (string.IsNullOrEmpty(contactName))
        {
            return;
        }

        if (_pendingBackgroundNpcDeliveries.TryGetValue(contactName, out Coroutine running) && running != null)
        {
            StopCoroutine(running);
        }
        _pendingBackgroundNpcDeliveries.Remove(contactName);
    }

    private System.Collections.IEnumerator DeliverPendingNpcMessagesInBackground(string contactName)
    {
        yield return new WaitForSecondsRealtime(0.85f);

        _pendingBackgroundNpcDeliveries.Remove(contactName);

        if (IsCurrentlyViewingContact(contactName))
        {
            yield break;
        }

        Contact contact = GetContactByName(contactName);
        if (contact == null || !contact.HasNewMessages())
        {
            yield break;
        }

        NarrativeNode node = GetNarrativeNode(ResolveEntryRedirects(contact.NarrativeNode()));
        if (node == null || node.DialogueType() != DialogueType.PHONE)
        {
            yield break;
        }

        List<Message> dialogues = node.GetActiveDialogues();
        int idx = contact.CurrentMessageIndex();
        if (dialogues == null || idx < 0)
        {
            yield break;
        }

        int addedCount = 0;
        Message firstNpcMsg = null;
        while (idx < dialogues.Count)
        {
            Message m = dialogues[idx];
            if (m != null && m.Sender() == Sender.NPC && !IsDialogueOverlayLine(m))
            {
                if (firstNpcMsg == null)
                {
                    firstNpcMsg = m;
                }
                AddMessageToContact(contact.Name(), m);
                addedCount++;
                idx++;
            }
            else
            {
                break;
            }
        }

        bool reachedEnd = idx >= dialogues.Count;
        bool shouldCompleteNode = reachedEnd && !node.HasOptions();
        bool shouldHandOffOverlay = reachedEnd && node.HasOptions() && node.ResponseMode() == PhoneResponseMode.DecisionOverlay;

        if (addedCount <= 0 && !shouldCompleteNode && !shouldHandOffOverlay)
        {
            yield break;
        }

        contact.SetCurrentMessageIndex(idx);
        if (shouldCompleteNode)
        {
            CompletePhoneNodeInBackground(contact, node);
        }
        else if (shouldHandOffOverlay)
        {
            contact.SetHasNewMessages(false);
        }
        else
        {
            contact.SetHasNewMessages(true);
        }

        if (addedCount > 0)
        {
            contact.AddUnreadMessages(addedCount);
        }

        SortContacts();
        _messagesUI?.RefreshContacts();
        NotifyUnreadCountsChanged();

        PhoneApp notificationApp = GetChannelForContact(contact.Name()) == MessagingChannel.Connect
            ? PhoneApp.Connect
            : PhoneApp.Messages;

        if (firstNpcMsg != null)
        {
            string rawSender = !string.IsNullOrEmpty(firstNpcMsg.SpeakerName())
                ? firstNpcMsg.SpeakerName()
                : contact.Name();
            string body = $"{FormatContactNameForNotification(rawSender)}: {firstNpcMsg.Content()}";
            PhoneNotificationController.Instance?.ShowNotification(notificationApp, body);
        }

        if (shouldCompleteNode && contact.HasNewMessages())
        {
            SchedulePendingNpcDeliveryIfLeftChat(contact.Name());
        }
    }

    private void CompletePhoneNodeInBackground(Contact contact, NarrativeNode node)
    {
        if (contact == null || node == null)
        {
            return;
        }

        contact.SetHasNewMessages(false);
        node.ApplyEndReputationImpact();
        PublishNodeEndEvent(node);

        int nextNodeId = node.IsLoop() ? node.GetLoopTargetNodeId() : node.ResolveNextNode();
        nextNodeId = ResolveEntryRedirects(nextNodeId);

        contact.SetNarrativeNode(nextNodeId);
        contact.SetCurrentMessageIndex(0);

        if (nextNodeId < 0)
        {
            return;
        }

        NarrativeNode next = GetNarrativeNode(nextNodeId);
        if (next != null &&
            (next.GetActiveDialogues().Count > 0 ||
             (next.HasOptions() && next.ResponseMode() != PhoneResponseMode.DecisionOverlay)))
        {
            contact.SetHasNewMessages(true);
        }
    }

    public static void PublishNodeEndEvent(NarrativeNode node)
    {
        if (node == null || string.IsNullOrEmpty(node.EventOnEnd()) || EventBus.Instance == null)
        {
            return;
        }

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

    public bool HasUnreadMandatoryMessagesForHomeExit()
    {
        int currentDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : 1;
        if (currentDay <= 1 || _contacts == null)
        {
            return false;
        }

        for (int i = 0; i < _contacts.Count; i++)
        {
            Contact contact = _contacts[i];
            if (contact == null || string.IsNullOrEmpty(contact.Name()))
            {
                continue;
            }

            string cName = contact.Name();
            if (GetChannelForContact(cName) == MessagingChannel.Phone || IsContactBlocked(cName))
            {
                continue;
            }

            int nid = contact.NarrativeNode();
            if (contact.UnreadMessagesCount() > 0)
            {
                return true;
            }

            if (contact.HasNewMessages() && IsMandatoryMorningNodeForDay(cName, nid, currentDay))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsMandatoryMorningNodeForDay(string contactName, int nodeId, int day)
    {
        return day switch
        {
            2 => string.Equals(contactName, "Alex", StringComparison.OrdinalIgnoreCase) &&
                 (nodeId == 15 || nodeId == 108 || nodeId == 109),
            3 => string.Equals(contactName, "Noah", StringComparison.OrdinalIgnoreCase) &&
                 (nodeId == 29 || nodeId == 356 || nodeId == 146 || nodeId == 147 || nodeId == 148 || nodeId == 372 || nodeId == 373 || nodeId == 374),
            4 => (string.Equals(contactName, "Unknown", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(contactName, "Unknown Number", StringComparison.OrdinalIgnoreCase)) &&
                 (nodeId == 45 || nodeId == 355 || nodeId == 175 || nodeId == 176 || nodeId == 177),
            5 => string.Equals(contactName, "Riley", StringComparison.OrdinalIgnoreCase) &&
                 (nodeId == 57 || nodeId == 361 || nodeId == 186 || nodeId == 187 || nodeId == 188),
            _ => false
        };
    }

    private void TryArmOptionalParentCheckIn(string incidentKey, int optionalMomNodeId)
    {
        if (SaveManager.HasInstance && SaveManager.Instance.IsLoadingSavedGame)
        {
            return;
        }

        if (DecisionDataManager.Instance != null)
        {
            if (DecisionDataManager.Instance.GetIntVariable(ParentToldPrefix + incidentKey, 0) > 0 ||
                DecisionDataManager.Instance.GetIntVariable(ParentPromptArmedPrefix + incidentKey, 0) > 0)
            {
                return;
            }

            DecisionDataManager.Instance.SetOrAddIntVariable(
                ParentPromptArmedPrefix + incidentKey,
                1,
                $"Armed optional parent check-in for {incidentKey}");
        }

        AdvanceContactNarrativeNodeByEvent("Mom", optionalMomNodeId, notifyAndMarkUnread: false);
    }

    private static void MarkParentIncidentTold(string incidentKey)
    {
        DecisionDataManager.Instance?.SetOrAddIntVariable(
            ParentToldPrefix + incidentKey,
            1,
            $"Player informed Mom about {incidentKey}");
    }

    public static void SetContactBlocked(string contactName, bool blocked = true)
    {
        if (string.IsNullOrWhiteSpace(contactName))
        {
            return;
        }

        string trimmed = contactName.Trim();
        DecisionDataManager.Instance?.SetOrAddIntVariable(
            BlockedContactVarPrefix + trimmed,
            blocked ? 1 : 0,
            $"Whether contact {trimmed} is blocked");
    }

    public bool IsContactBlocked(string contactName)
    {
        if (string.IsNullOrWhiteSpace(contactName))
        {
            return false;
        }

        string trimmed = contactName.Trim();
        if (DecisionDataManager.Instance != null &&
            DecisionDataManager.Instance.GetIntVariable(BlockedContactVarPrefix + trimmed, 0) > 0)
        {
            return true;
        }

        if (string.Equals(trimmed, "Noah", StringComparison.OrdinalIgnoreCase))
        {
            Contact noah = GetContactByName("Noah");
            if (noah != null && !noah.HasNewMessages())
            {
                int nid = noah.NarrativeNode();
                if (nid == 37 || nid == 41 || nid == 42)
                {
                    return true;
                }
            }

            if (DayManager.Instance != null && DayManager.Instance.GetCurrentDay() >= 4)
            {
                if (DayManager.Instance.TryGetRecordedChoice(7, out DayManager.TestRoute r7) &&
                    r7 == DayManager.TestRoute.Safe)
                {
                    return true;
                }

                if (DayManager.Instance.TryGetRecordedChoice(8, out DayManager.TestRoute r8) &&
                    (r8 == DayManager.TestRoute.Safe || r8 == DayManager.TestRoute.Neutral))
                {
                    return true;
                }
            }
        }
        else if (string.Equals(trimmed, "Unknown", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(trimmed, "Unknown Number", StringComparison.OrdinalIgnoreCase))
        {
            Contact unknown = GetContactByName("Unknown") ?? GetContactByName("Unknown Number");
            if (unknown != null && !unknown.HasNewMessages())
            {
                if (unknown.NarrativeNode() == 49)
                {
                    return true;
                }

                if (DayManager.Instance != null && DayManager.Instance.GetCurrentDay() >= 4 &&
                    DayManager.Instance.TryGetRecordedChoice(9, out DayManager.TestRoute r9) &&
                    r9 == DayManager.TestRoute.Safe)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void OnNarrativeCompleted()
    {
        if (SaveManager.HasInstance)
        {
            SaveManager.Instance.RecordCurrentRunScenarioProgress(incrementCompletedPlaythrough: false);
            if (SaveManager.Instance.HasActiveSlot)
            {
                SaveManager.Instance.SaveCurrentSlot();
            }
        }

        PhoneNotificationController.Instance?.ShowNotification(
            PhoneApp.Connect,
            "Before You Send - Story Complete",
            null,
            5f);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowTemporaryMessage(
                PlayerNameService.FormatText("You reached the end of {playerName}'s five-day story."),
                new Color(1f, 0.92f, 0.35f),
                8f);
        }

        UIManager.Instance?.ShowScenarioSystem();
    }

    public List<Contact> GetContacts()
    {
        SortContacts();

        List<Contact> contactsList = _contacts
            .Where(contact => contact != null && GetChannelForContact(contact.Name()) == _currentMessagingChannel)
            .ToList();
        return contactsList;
    }

    public void SetMessagingChannel(MessagingChannel channel)
    {
        _currentMessagingChannel = channel;
        _currentContact = null;
        ResolveMessagesUI();
        _messagesUI?.RefreshContacts();
        GetPhoneStateMachine()?.UpdatePhoneBackground();
    }

    public MessagingChannel GetMessagingChannel()
    {
        return _currentMessagingChannel;
    }

    public bool IsCurrentlyViewingContact(string contactName)
    {
        if (string.IsNullOrEmpty(contactName)) return false;
        if (UIManager.Instance != null && UIManager.Instance.GetCurrentState() != UIState.PHONE) return false;

        PhoneStateMachine sm = GetPhoneStateMachine();
        if (sm == null || sm.GetCurrentState() != PhoneState.MESSAGING) return false;

        return string.Equals(_currentContact, contactName, StringComparison.OrdinalIgnoreCase) &&
               GetChannelForContact(contactName) == _currentMessagingChannel;
    }

    public void MarkContactNotificationsAsRead(string contactName)
    {
        if (string.IsNullOrEmpty(contactName)) return;

        Contact contact = GetContactByName(contactName);
        if (contact != null && contact.UnreadMessagesCount() > 0)
        {
            contact.ClearUnreadMessages();
            NotifyUnreadCountsChanged();
        }
    }

    public int GetContactUnreadCount(string contactName)
    {
        if (string.IsNullOrEmpty(contactName)) return 0;
        Contact contact = GetContactByName(contactName);
        return contact != null ? contact.UnreadMessagesCount() : 0;
    }

    public int GetChannelUnreadCount(MessagingChannel channel)
    {
        if (channel == MessagingChannel.Connect &&
            UIManager.Instance != null &&
            !UIManager.Instance.IsConnectInstalled)
        {
            return 0;
        }

        int total = 0;
        if (_contacts != null)
        {
            for (int i = 0; i < _contacts.Count; i++)
            {
                Contact contact = _contacts[i];
                if (contact == null || string.IsNullOrEmpty(contact.Name())) continue;
                if (GetChannelForContact(contact.Name()) == channel)
                {
                    total += contact.UnreadMessagesCount();
                }
            }
        }
        return total;
    }

    public void NotifyUnreadCountsChanged()
    {
        OnUnreadCountsChanged?.Invoke();
        GetPhoneStateMachine()?.UpdateNotificationBadges();
    }

    public static MessagingChannel GetChannelForContact(string contactName)
    {
        if (string.Equals(contactName, "Mom", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(contactName, "Dad", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(contactName, "Maya", StringComparison.OrdinalIgnoreCase))
        {
            return MessagingChannel.Phone;
        }

        return MessagingChannel.Connect;
    }

    public static bool IsNarration(Message message)
    {
        return message != null &&
               (string.Equals(message.SpeakerName(), "Narration", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(message.SpeakerName(), "Narrator", StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsThought(Message message)
    {
        return message != null &&
               string.Equals(message.SpeakerName(), "Thought", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsDialogueOverlayLine(Message message)
    {
        return IsNarration(message) || IsThought(message);
    }

    private Dictionary<Name, List<Message>> GetMessageStore(string contactName)
    {
        return GetChannelForContact(contactName) == MessagingChannel.Phone
            ? _contactsMessages
            : _connectMessages;
    }

    public void SetCurrentContact(string contactName)
    {
        _currentContact = contactName;
    }

    public Contact GetCurrentContact()
    {
        return GetContactByName(_currentContact);
    }

    public Contact GetContactByName(string contactName)
    {
        if (string.IsNullOrEmpty(contactName)) return null;

        var found = _contacts.Find(contact => contact != null && string.Equals(contact.Name(), contactName, StringComparison.OrdinalIgnoreCase));
        if (found == null)
        {
            string normalized = contactName.Replace(" ", "").ToLower().Replace("unkown", "unknown");
            found = _contacts.Find(contact => contact != null && contact.Name().Replace(" ", "").ToLower().Replace("unkown", "unknown") == normalized);
        }
        return found;
    }

    public string GetCurrentContactName()
    {
        return _currentContact;
    }

    public List<Message> GetCurrentContactMessages()
    {
        if (string.IsNullOrEmpty(_currentContact)) return new List<Message>();

        Contact currentContact = GetContactByName(_currentContact);
        if (currentContact != null)
        {
            Dictionary<Name, List<Message>> messageStore = GetMessageStore(currentContact.Name());
            if (!messageStore.ContainsKey(currentContact.Name()))
            {
                messageStore[currentContact.Name()] = new List<Message>();
            }
            return messageStore[currentContact.Name()];
        }
        return new List<Message>();
    }

    public List<Message> GetContactMessages(string contactName)
    {
        if (string.IsNullOrEmpty(contactName)) return new List<Message>();

        Contact contact = GetContactByName(contactName);
        string keyName = contact != null ? contact.Name() : contactName;

        Dictionary<Name, List<Message>> messageStore = GetMessageStore(keyName);
        if (messageStore.TryGetValue(keyName, out List<Message> messages) && messages != null)
        {
            return messages;
        }

        return new List<Message>();
    }

    public void AddMessageToContact(string contactName, Message message)
    {
        if (string.IsNullOrEmpty(contactName) || message == null) return;

        Contact contact = GetContactByName(contactName);
        string keyName = contact != null ? contact.Name() : contactName;

        Dictionary<Name, List<Message>> messageStore = GetMessageStore(keyName);
        if (!messageStore.ContainsKey(keyName))
        {
            messageStore[keyName] = new List<Message>();
        }

        messageStore[keyName].Add(message);

        if (contact != null)
        {
            contact.SetLastMessageDate(message.Timestamp());
        }

        SortContacts();

        if (message.HasImage() && !string.IsNullOrEmpty(message.ImagePath()))
        {
            GetGalleryManager()?.NotifyChatImageReceived(message.ImagePath());
        }

        ResolveMessagesUI();

        if (_currentContact != null &&
            string.Equals(_currentContact, keyName, StringComparison.OrdinalIgnoreCase) &&
            GetChannelForContact(keyName) == _currentMessagingChannel &&
            _messagesUI != null)
        {
            _messagesUI.AddMessage(message);
        }
    }

    public void AdvanceContactNarrativeNodeByEvent(string contactName, int newNarrativeNodeId, bool notifyAndMarkUnread = true)
    {
        Contact contact = GetContactByName(contactName);
        if (contact == null)
        {
            Debug.Log($"[MessagesManager] Contact '{contactName}' not found in contacts list. Creating new Contact.");
            contact = new Contact();
            contact.SetName(contactName);
            contact.SetImagePath(string.Empty);
            _contacts.Add(contact);
            GetMessageStore(contact.Name())[contact.Name()] = new List<Message>();
        }

        int resolvedNodeId = ResolveEntryRedirects(newNarrativeNodeId);
        NarrativeNode entryNode = GetNarrativeNode(resolvedNodeId);
        if (entryNode != null && entryNode.ConversationStartNode() >= 0)
        {
            resolvedNodeId = ResolveEntryRedirects(entryNode.ConversationStartNode());
        }
        contact.SetNarrativeNode(resolvedNodeId);
        contact.SetCurrentMessageIndex(0);

        NarrativeNode newNode = GetNarrativeNode(resolvedNodeId);
        if (newNode == null)
        {
            Debug.LogWarning($"[MessagesManager] NarrativeNode '{resolvedNodeId}' not found for contact '{contactName}'.");
            contact.SetHasNewMessages(false);
            contact.ClearUnreadMessages();
            NotifyUnreadCountsChanged();
            return;
        }

        bool isPhoneConversation = newNode.DialogueType() == DialogueType.PHONE;
        if (!isPhoneConversation && (string.Equals(contact.Name(), "Unknown Number", StringComparison.OrdinalIgnoreCase) ||
                                     string.Equals(contact.Name(), "Unkown Number", StringComparison.OrdinalIgnoreCase)))
        {
            isPhoneConversation = true;
        }

        if (isPhoneConversation)
        {
            List<Message> dialogues = newNode.GetActiveDialogues();
            if (dialogues != null && dialogues.Count > 0 && dialogues[0].Sender() == Sender.NPC)
            {
                int addedCount = 0;
                Message firstNpcMessage = null;
                int nextIndex = 0;

                for (int i = 0; i < dialogues.Count; i++)
                {
                    Message msg = dialogues[i];
                    if (msg.Sender() == Sender.NPC && !IsDialogueOverlayLine(msg))
                    {
                        if (firstNpcMessage == null)
                        {
                            firstNpcMessage = msg;
                        }
                        AddMessageToContact(contact.Name(), msg);
                        addedCount++;
                        nextIndex = i + 1;
                    }
                    else
                    {
                        nextIndex = i;
                        break;
                    }
                }

                contact.SetCurrentMessageIndex(nextIndex);

                // Keep the conversation pending even when all NPC lines were preloaded into history so
                // opening the contact allows DialogueButton to complete the node and publish EventOnEnd.
                bool hasMore = addedCount > 0 || (nextIndex < dialogues.Count) || newNode.HasOptions();
                contact.SetHasNewMessages(hasMore);

                if (notifyAndMarkUnread && !IsCurrentlyViewingContact(contact.Name()))
                {
                    if (addedCount > 0)
                    {
                        contact.AddUnreadMessages(addedCount);
                    }
                    else if (hasMore)
                    {
                        contact.AddUnreadMessages(1);
                    }
                }

                SortContacts();

                PhoneApp notificationApp = GetChannelForContact(contact.Name()) == MessagingChannel.Connect
                    ? PhoneApp.Connect
                    : PhoneApp.Messages;

                if (notifyAndMarkUnread && addedCount >= 1 && firstNpcMessage != null)
                {
                    string rawSenderName = !string.IsNullOrEmpty(firstNpcMessage.SpeakerName())
                        ? firstNpcMessage.SpeakerName()
                        : (!string.IsNullOrEmpty(contact.Name()) ? contact.Name() : contactName);

                    string formattedContactName = FormatContactNameForNotification(rawSenderName);
                    string notificationBody = $"{formattedContactName}: {firstNpcMessage.Content()}";

                    PhoneNotificationController.Instance?.ShowNotification(notificationApp, notificationBody);
                }
            }
            else
            {
                contact.SetCurrentMessageIndex(0);
                bool hasMore = (dialogues != null && dialogues.Count > 0) || newNode.HasOptions();
                contact.SetHasNewMessages(hasMore);

                if (notifyAndMarkUnread && hasMore && !IsCurrentlyViewingContact(contact.Name()))
                {
                    contact.AddUnreadMessages(1);
                }
            }
        }
        else
        {
            contact.SetHasNewMessages(false);
            contact.ClearUnreadMessages();
        }

        SortContacts();

        ResolveMessagesUI();
        _messagesUI?.RefreshContacts();
        NotifyUnreadCountsChanged();

        if (IsCurrentlyViewingContact(contact.Name()))
        {
            PhoneStateMachine stateMachine = GetPhoneStateMachine();
            if (contact.HasNewMessages())
            {
                stateMachine?.ShowDialogueTab();
            }
            else if (newNode.DialogueType() == DialogueType.PHONE &&
                     newNode.HasOptions() &&
                     newNode.ResponseMode() == PhoneResponseMode.DecisionOverlay)
            {
                if (_optionsChanger == null)
                {
                    _optionsChanger = GetComponent<OptionsChanger>();
                }
                _optionsChanger?.SetCurrentNode(newNode);
                _optionsChanger?.ActiveDecisionsPanel(true);
                stateMachine?.ShowDecisionsTab();
            }
        }

        Debug.Log($"[MessagesManager] Successfully advanced contact '{contactName}' to node {resolvedNodeId} by event.");
    }

    public void SetContactNarrativeStateSilently(string contactName, int narrativeNodeId)
    {
        Contact contact = GetContactByName(contactName);
        if (contact == null)
        {
            contact = new Contact();
            contact.SetName(contactName);
            contact.SetImagePath(string.Empty);
            _contacts.Add(contact);
            GetMessageStore(contact.Name())[contact.Name()] = new List<Message>();
        }

        contact.SetNarrativeNode(narrativeNodeId);

        NarrativeNode node = GetNarrativeNode(narrativeNodeId);
        int completedMessageIndex = node?.GetActiveDialogues()?.Count ?? 0;
        contact.SetCurrentMessageIndex(completedMessageIndex);
        contact.SetHasNewMessages(false);
        contact.ClearUnreadMessages();

        SortContacts();

        ResolveMessagesUI();

        _messagesUI?.RefreshContacts();
        NotifyUnreadCountsChanged();
        Debug.Log($"[MessagesManager] Silently set '{contactName}' to completed node {narrativeNodeId}.");
    }

    public void BeginTestSkipHistoryRebuild()
    {
        _connectMessages.Clear();

        foreach (Contact contact in _contacts)
        {
            if (contact == null || GetChannelForContact(contact.Name()) != MessagingChannel.Connect) continue;

            _connectMessages[contact.Name()] = new List<Message>();
            contact.SetLastMessageDate(default);
            contact.SetHasNewMessages(false);
            contact.ClearUnreadMessages();
            contact.SetCurrentMessageIndex(0);
        }
    }

    public void AppendTestSkipHistory(string contactName, int storyDay, params int[] narrativeNodeIds)
    {
        if (string.IsNullOrWhiteSpace(contactName) || narrativeNodeIds == null) return;

        Contact contact = GetContactByName(contactName);
        if (contact == null)
        {
            contact = new Contact();
            contact.SetName(contactName);
            contact.SetImagePath(string.Empty);
            _contacts.Add(contact);
        }

        Dictionary<Name, List<Message>> messageStore = GetMessageStore(contact.Name());
        if (!messageStore.TryGetValue(contact.Name(), out List<Message> history))
        {
            history = new List<Message>();
            messageStore[contact.Name()] = history;
        }

        foreach (int nodeId in narrativeNodeIds)
        {
            NarrativeNode node = GetNarrativeNode(nodeId);
            if (node == null || node.DialogueType() != DialogueType.PHONE) continue;

            if (node.ConversationStartNode() >= 0)
            {
                AppendSubChainToHistory(history, contact, storyDay, node.ConversationStartNode(), nodeId);
            }

            AppendNodeDialoguesToHistory(history, contact, storyDay, node);

            int nextExplicitId = GetNextExplicitNodeId(narrativeNodeIds, nodeId);
            if (node.HasOptions())
            {
                Option matchedOption = FindOptionLeadingTo(node, nextExplicitId);
                if (matchedOption != null)
                {
                    AppendMessagesArrayToHistory(history, contact, storyDay, matchedOption.messagesToSend);
                }
                else if (node.ResponseMode() != PhoneResponseMode.DecisionOverlay)
                {
                    int defaultIdx = GetDefaultSubOptionIndex(node);
                    Option[] opts = node.Options();
                    if (opts != null && defaultIdx >= 0 && defaultIdx < opts.Length && opts[defaultIdx] != null)
                    {
                        AppendMessagesArrayToHistory(history, contact, storyDay, opts[defaultIdx].messagesToSend);
                        int branchNext = opts[defaultIdx].ResolveNextNode();
                        if (branchNext >= 0 && branchNext != nextExplicitId)
                        {
                            AppendSubChainToHistory(history, contact, storyDay, branchNext, nextExplicitId);
                        }
                    }
                }
            }
            else if (node.NextNode() >= 0 && node.NextNode() != nextExplicitId)
            {
                AppendSubChainToHistory(history, contact, storyDay, node.NextNode(), nextExplicitId);
            }
        }

        contact.SetHasNewMessages(false);
        contact.ClearUnreadMessages();
    }

    private static int GetNextExplicitNodeId(int[] narrativeNodeIds, int currentId)
    {
        for (int i = 0; i < narrativeNodeIds.Length - 1; i++)
        {
            if (narrativeNodeIds[i] == currentId)
            {
                return narrativeNodeIds[i + 1];
            }
        }
        return -1;
    }

    private static Option FindOptionLeadingTo(NarrativeNode node, int targetNodeId)
    {
        if (node == null || targetNodeId < 0 || node.Options() == null)
        {
            return null;
        }

        Option[] options = node.Options();
        for (int i = 0; i < options.Length; i++)
        {
            if (options[i] != null && options[i].nextNode == targetNodeId)
            {
                return options[i];
            }
        }
        return null;
    }

    private static int GetDefaultSubOptionIndex(NarrativeNode node)
    {
        if (node == null || node.Options() == null || node.Options().Length == 0)
        {
            return -1;
        }

        if (node.ResponseMode() == PhoneResponseMode.FreeText && node.Options().Length > 1)
        {
            return 1;
        }

        return 0;
    }

    private void AppendSubChainToHistory(List<Message> history, Contact contact, int storyDay, int startNodeId, int stopBeforeNodeId)
    {
        HashSet<int> visited = new HashSet<int>();
        int currentId = startNodeId;
        const int maxHops = 16;

        for (int hop = 0; hop < maxHops && currentId >= 0 && currentId != stopBeforeNodeId; hop++)
        {
            if (!visited.Add(currentId))
            {
                break;
            }

            NarrativeNode subNode = GetNarrativeNode(currentId);
            if (subNode == null || subNode.DialogueType() != DialogueType.PHONE)
            {
                break;
            }

            if (subNode.HasOptions() && subNode.ResponseMode() == PhoneResponseMode.DecisionOverlay)
            {
                break;
            }

            AppendNodeDialoguesToHistory(history, contact, storyDay, subNode);

            if (subNode.HasOptions())
            {
                int optIdx = GetDefaultSubOptionIndex(subNode);
                Option[] opts = subNode.Options();
                if (opts == null || optIdx < 0 || optIdx >= opts.Length || opts[optIdx] == null)
                {
                    break;
                }

                AppendMessagesArrayToHistory(history, contact, storyDay, opts[optIdx].messagesToSend);
                currentId = opts[optIdx].ResolveNextNode();
            }
            else
            {
                currentId = subNode.ResolveNextNode();
            }
        }
    }

    private static void AppendNodeDialoguesToHistory(List<Message> history, Contact contact, int storyDay, NarrativeNode node)
    {
        if (node == null) return;
        List<Message> dialogues = node.GetActiveDialogues();
        if (dialogues == null) return;

        for (int i = 0; i < dialogues.Count; i++)
        {
            AppendSingleMessageToHistory(history, contact, storyDay, dialogues[i]);
        }
    }

    private static void AppendMessagesArrayToHistory(List<Message> history, Contact contact, int storyDay, Message[] messages)
    {
        if (messages == null) return;
        for (int i = 0; i < messages.Length; i++)
        {
            AppendSingleMessageToHistory(history, contact, storyDay, messages[i]);
        }
    }

    private static void AppendSingleMessageToHistory(List<Message> history, Contact contact, int storyDay, Message sourceMessage)
    {
        if (sourceMessage == null || IsDialogueOverlayLine(sourceMessage)) return;

        int messageNumber = history.Count;
        Date timestamp = sourceMessage.Timestamp().year != 0
            ? sourceMessage.Timestamp()
            : new()
            {
                day = Mathf.Clamp(storyDay, 1, 31),
                month = 10,
                year = 2026,
                hour = 8 + Mathf.Min(14, messageNumber / 6),
                minute = (messageNumber * 7) % 60
            };

        Message historicalMessage = new(
            sourceMessage.Content(),
            sourceMessage.Sender(),
            sourceMessage.SpeakerName(),
            timestamp,
            sourceMessage.ImagePath(),
            sourceMessage.Type());

        history.Add(historicalMessage);
        contact.SetLastMessageDate(timestamp);
    }

    public void CompleteTestSkipHistoryRebuild()
    {
        SortContacts();

        ResolveMessagesUI();

        _messagesUI?.RefreshContacts();
        NotifyUnreadCountsChanged();
        Debug.Log("[MessagesManager] Rebuilt completed chat history for debug day skip.");
    }

    private string FormatContactNameForNotification(string name)
    {
        if (string.IsNullOrEmpty(name)) return "Unknown";
        string trimmed = name.Trim();
        if (trimmed.Length > 10)
        {
            return trimmed.Substring(0, 9) + "-";
        }
        return trimmed;
    }

    public IReadOnlyDictionary<int, NarrativeNode> GetAllNarrativeNodes() => _narrativeNodes;

    public IReadOnlyList<Contact> GetAllContacts() => _contacts;

    public NarrativeNode GetNarrativeNode(int nodeId)
    {
        if (nodeId < 0)
        {
            return null;
        }

        if (_narrativeNodes.ContainsKey(nodeId))
        {
            return _narrativeNodes[nodeId];
        }
        else
        {
            Debug.LogWarning($"Narrative node with ID {nodeId} not found.");
            return null;
        }
    }

    public int ResolveEntryRedirects(int startNodeId)
    {
        if (startNodeId < 0) return startNodeId;

        int currentId = startNodeId;
        const int maxHops = 8;

        for (int hop = 0; hop < maxHops; hop++)
        {
            if (!_narrativeNodes.TryGetValue(currentId, out NarrativeNode node) || node == null)
            {
                break;
            }

            int redirectedId = node.ResolveEntryNodeId();
            if (redirectedId == currentId || redirectedId < 0)
            {
                break;
            }

            currentId = redirectedId;
        }

        return currentId;
    }

    public NarrativeNode ResolveAndGetCurrentContactNode()
    {
        Contact currentContact = GetCurrentContact();
        if (currentContact == null)
        {
            Debug.LogWarning("No current contact selected.");
            return null;
        }

        int originalId = currentContact.NarrativeNode();
        int resolvedId = ResolveEntryRedirects(originalId);
        if (resolvedId != originalId)
        {
            currentContact.SetNarrativeNode(resolvedId);
            currentContact.SetCurrentMessageIndex(0);
        }

        return GetNarrativeNode(resolvedId);
    }

    public NarrativeNode GetCurrentContactNarrativeNode()
    {
        Contact currentContact = GetCurrentContact();
        if (currentContact != null)
        {
            return GetNarrativeNode(currentContact.NarrativeNode());
        }
        else
        {
            Debug.LogWarning("No current contact selected.");
            return null;
        }
    }

    public bool ContactHasMessages(string contactName)
    {
        if (string.IsNullOrEmpty(contactName)) return false;

        Dictionary<Name, List<Message>> messageStore = GetMessageStore(contactName);
        if (messageStore.TryGetValue(contactName, out List<Message> messages) && messages != null)
        {
            return messages.Count > 0;
        }
        return false;
    }

    public bool ContactHasReceivedMessages(string contactName)
    {
        if (string.IsNullOrEmpty(contactName)) return false;

        Contact contact = GetContactByName(contactName);
        string keyName = contact != null ? contact.Name() : contactName;

        Dictionary<Name, List<Message>> messageStore = GetMessageStore(keyName);
        if (messageStore.TryGetValue(keyName, out List<Message> messages) && messages != null)
        {
            for (int i = 0; i < messages.Count; i++)
            {
                if (messages[i] != null && messages[i].Sender() == Sender.NPC)
                {
                    return true;
                }
            }
        }

        return false;
    }

    public List<Contact> GetWritableContacts(bool onlyWithReceivedMessages = true)
    {
        SortContacts();
        List<Contact> writable = new List<Contact>();
        bool connectAvailable = UIManager.Instance == null || UIManager.Instance.IsConnectInstalled;

        for (int i = 0; i < _contacts.Count; i++)
        {
            Contact contact = _contacts[i];
            if (contact == null) continue;
            if (string.Equals(contact.Name(), "Connect", StringComparison.OrdinalIgnoreCase)) continue;

            if (GetChannelForContact(contact.Name()) == MessagingChannel.Connect && !connectAvailable)
            {
                continue;
            }

            bool isValid = onlyWithReceivedMessages
                ? ContactHasReceivedMessages(contact.Name())
                : ContactHasMessages(contact.Name());

            if (isValid)
            {
                writable.Add(contact);
            }
        }

        return writable;
    }

    public Date GenerateNextMessageTimestamp()
    {
        int currentDay = DayManager.Instance != null ? Mathf.Max(1, DayManager.Instance.GetCurrentDay()) : 1;
        Date candidate = new Date
        {
            year = 2026,
            month = 10,
            day = currentDay,
            hour = 12,
            minute = 0
        };

        for (int i = 0; i < _contacts.Count; i++)
        {
            Contact c = _contacts[i];
            if (c != null && c.LastMessageDate().year == 2026 && c.LastMessageDate().day <= currentDay && c.LastMessageDate().CompareTo(candidate) >= 0)
            {
                candidate = c.LastMessageDate();
            }
        }

        candidate.minute += 1;
        if (candidate.minute >= 60)
        {
            candidate.minute = 0;
            candidate.hour += 1;
            if (candidate.hour >= 24)
            {
                candidate.hour = 0;
                candidate.day += 1;
            }
        }

        return candidate;
    }

    public void OpenContactConversation(string contactName)
    {
        if (string.IsNullOrEmpty(contactName)) return;

        if (_optionsChanger == null)
        {
            _optionsChanger = GetComponent<OptionsChanger>();
        }
        if (_optionsChanger != null && _optionsChanger.IsDecisionsPanelActive())
        {
            return;
        }

        Contact contact = GetContactByName(contactName);
        string resolvedName = contact != null ? contact.Name() : contactName;

        CancelBackgroundNpcDelivery(resolvedName);
        _currentMessagingChannel = GetChannelForContact(resolvedName);
        SetCurrentContact(resolvedName);
        MarkContactNotificationsAsRead(resolvedName);

        PhoneStateMachine stateMachine = GetPhoneStateMachine();
        if (stateMachine != null)
        {
            stateMachine.ChangeState((int)PhoneState.MESSAGING);
            stateMachine.SetBackButtonState(
                _currentMessagingChannel == MessagingChannel.Connect
                    ? (int)PhoneState.CONNECT
                    : (int)PhoneState.CONTACTS);
        }

        ResolveMessagesUI();

        if (_messagesUI != null)
        {
            _messagesUI.RefreshContacts();
            _messagesUI.SetContactName(resolvedName);
            _messagesUI.CreateMessages();
        }

        NarrativeNode currentNode = GetCurrentContactNarrativeNode();
        if (_optionsChanger == null)
        {
            _optionsChanger = GetComponent<OptionsChanger>();
        }

        if (_optionsChanger != null)
        {
            _optionsChanger.SetCurrentNode(currentNode);
        }

        if (contact != null && contact.HasNewMessages())
        {
            stateMachine?.ShowDialogueTab();
        }
        else if (currentNode != null &&
                 currentNode.DialogueType() == DialogueType.PHONE &&
                 currentNode.HasOptions() &&
                 currentNode.ResponseMode() == PhoneResponseMode.DecisionOverlay)
        {
            _optionsChanger?.ActiveDecisionsPanel(true);
            stateMachine?.ShowDecisionsTab();
        }
    }

    public bool CanSendPhotoToContact(string contactName)
    {
        if (string.IsNullOrEmpty(contactName)) return false;
        if (_messagesUI != null && _messagesUI.IsAnimating) return false;

        Contact contact = GetContactByName(contactName);
        if (contact == null) return false;

        NarrativeNode node = GetNarrativeNode(contact.NarrativeNode());
        if (node == null || node.DialogueType() != DialogueType.PHONE || !node.RequiresPhoto())
        {
            return false;
        }

        List<Message> activeDialogues = node.GetActiveDialogues();
        int dialogueCount = activeDialogues != null ? activeDialogues.Count : 0;
        return contact.CurrentMessageIndex() >= dialogueCount;
    }

    public bool CanSendPhotoToCurrentContact()
    {
        return CanSendPhotoToContact(_currentContact);
    }

    public bool HasAnyContactRequiringPhoto()
    {
        if (_contacts == null) return false;

        for (int i = 0; i < _contacts.Count; i++)
        {
            Contact contact = _contacts[i];
            if (contact != null && CanSendPhotoToContact(contact.Name()))
            {
                return true;
            }
        }

        return false;
    }

    public void TriggerBlockedPhotoSendMonologue()
    {
        if (BlockedPhotoMonologues.Length == 0) return;

        int index = UnityEngine.Random.Range(0, BlockedPhotoMonologues.Length);
        if (BlockedPhotoMonologues.Length > 1 && index == _lastBlockedPhotoMonologueIndex)
        {
            index = (index + 1) % BlockedPhotoMonologues.Length;
        }
        _lastBlockedPhotoMonologueIndex = index;

        string line = BlockedPhotoMonologues[index];
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.ShowInnerMonologue(line, null);
        }
        else
        {
            Debug.Log($"[MessagesManager] Inner thought (blocked photo): {line}");
        }
    }

    public void SendImageMessageToContactAndOpenChat(string contactName, string imageKey, Sprite sprite = null, string caption = "")
    {
        if (string.IsNullOrEmpty(contactName) || string.IsNullOrEmpty(imageKey))
        {
            Debug.LogWarning("[MessagesManager] Cannot send image message: invalid contact name or image key.");
            return;
        }

        if (sprite != null)
        {
            MessagesUI.RegisterSpriteInCache(imageKey, sprite);
        }

        OpenContactConversation(contactName);

        string playerName = PlayerNameService.GetActivePlayerName();
        Date timestamp = GenerateNextMessageTimestamp();
        Message imageMessage = new Message(
            caption ?? "",
            Sender.Player,
            playerName,
            timestamp,
            imageKey,
            MessageType.IMAGE);

        SendMessageToCurrentContact(imageMessage);
    }

    public void SendMessageToCurrentContact(Message message)
    {
        if (string.IsNullOrEmpty(_currentContact) || message == null)
        {
            Debug.LogWarning("No current contact selected or null message.");
            return;
        }

        Contact contact = GetContactByName(_currentContact);
        string keyName = contact != null ? contact.Name() : _currentContact;

        Dictionary<Name, List<Message>> messageStore = GetMessageStore(keyName);
        if (!messageStore.ContainsKey(keyName))
        {
            messageStore[keyName] = new List<Message>();
        }
        messageStore[keyName].Add(message);

        if (contact != null)
        {
            contact.SetLastMessageDate(message.Timestamp());
        }

        ResolveMessagesUI();

        _messagesUI?.AddMessage(message);
        SortContacts();
        _messagesUI?.RefreshContacts();
    }

    private void SortContacts()
    {
        if (_contacts == null) return;
        _contacts = _contacts
            .Where(val => val != null)
            .OrderByDescending(val => val.LastMessageDate())
            .ToList();
    }

    public PhoneStateMachine GetPhoneStateMachine()
    {
        if (_phoneStateMachine == null)
        {
            _phoneStateMachine = PhoneStateMachine.Instance ?? FindAnyObjectByType<PhoneStateMachine>(FindObjectsInactive.Include);
        }
        return _phoneStateMachine;
    }

    public GalleryManager GetGalleryManager()
    {
        if (_galleryManager == null)
        {
            _galleryManager = GalleryManager.Instance != null
                ? GalleryManager.Instance
                : FindAnyObjectByType<GalleryManager>(FindObjectsInactive.Include);
        }
        return _galleryManager;
    }

    public MessagesUI GetMessagesUI()
    {
        ResolveMessagesUI();
        return _messagesUI;
    }

    public OptionsChanger GetOptionsChanger()
    {
        if (_optionsChanger == null)
        {
            _optionsChanger = GetComponent<OptionsChanger>();
        }
        return _optionsChanger;
    }

    private void CreateContacts()
    {
        _contacts = DataLoader.LoadContacts(contactsFilePath) ?? new List<Contact>();
    }

    private void CreateMessages()
    {
        List<ContactPhoneMessages> contactPhoneMessages = DataLoader.LoadPhoneMessages(phoneMessagesFilePath);

        if (contactPhoneMessages != null)
        {
            foreach (ContactPhoneMessages contactMessages in contactPhoneMessages)
            {
                if (contactMessages == null || string.IsNullOrEmpty(contactMessages.ContactName())) continue;

                Dictionary<Name, List<Message>> messageStore = GetMessageStore(contactMessages.ContactName());
                messageStore[contactMessages.ContactName()] = contactMessages.Messages() ?? new List<Message>();
                if (contactMessages.Messages() != null && contactMessages.Messages().Count > 0)
                {
                    Message lastMsg = contactMessages.Messages()[contactMessages.Messages().Count - 1];
                    Contact contact = GetContactByName(contactMessages.ContactName());
                    if (contact != null && lastMsg != null)
                    {
                        contact.SetLastMessageDate(lastMsg.Timestamp());
                    }
                }
            }
        }

        if (_contacts != null)
        {
            foreach (Contact contact in _contacts)
            {
                if (contact == null || string.IsNullOrEmpty(contact.Name())) continue;

                Dictionary<Name, List<Message>> messageStore = GetMessageStore(contact.Name());
                if (!messageStore.ContainsKey(contact.Name()))
                {
                    messageStore[contact.Name()] = new List<Message>();
                }
            }
        }
    }

    private void CancelBackgroundCoroutines()
    {
        foreach (Coroutine c in _pendingBackgroundNpcDeliveries.Values)
        {
            if (c != null) StopCoroutine(c);
        }
        _pendingBackgroundNpcDeliveries.Clear();

        if (_outsideChatOutcomeCoroutine != null)
        {
            StopCoroutine(_outsideChatOutcomeCoroutine);
            _outsideChatOutcomeCoroutine = null;
        }

        if (_day2Choice5Coroutine != null)
        {
            StopCoroutine(_day2Choice5Coroutine);
            _day2Choice5Coroutine = null;
        }
        _suppressNextDay2CommentsViewedEvent = false;
    }

    public void ResetToInitialState()
    {
        CancelBackgroundCoroutines();

        _currentContact = null;
        _currentMessagingChannel = MessagingChannel.Phone;
        _contactsMessages.Clear();
        _connectMessages.Clear();
        CreateContacts();
        CreateMessages();
        SortContacts();

        if (_optionsChanger == null)
        {
            _optionsChanger = GetComponent<OptionsChanger>();
        }
        if (_optionsChanger != null && _optionsChanger.IsDecisionsPanelActive())
        {
            _optionsChanger.ActiveDecisionsPanel(false);
        }

        ResolveMessagesUI();
        _messagesUI?.RefreshContacts();
        NotifyUnreadCountsChanged();
    }

    public List<ContactNarrativeSaveData> ExportContactsSaveData()
    {
        List<ContactNarrativeSaveData> savedList = new List<ContactNarrativeSaveData>();
        if (_contacts == null) return savedList;

        for (int i = 0; i < _contacts.Count; i++)
        {
            Contact contact = _contacts[i];
            if (contact == null || string.IsNullOrEmpty(contact.Name())) continue;

            List<Message> historyCopy = new List<Message>();
            Dictionary<Name, List<Message>> messageStore = GetMessageStore(contact.Name());
            if (messageStore.TryGetValue(contact.Name(), out List<Message> history) && history != null)
            {
                historyCopy.AddRange(history);
            }

            savedList.Add(new ContactNarrativeSaveData
            {
                contactName = contact.Name(),
                currentNarrativeNodeId = contact.NarrativeNode(),
                currentMessageIndex = contact.CurrentMessageIndex(),
                hasNewMessages = contact.HasNewMessages(),
                unreadMessagesCount = contact.UnreadMessagesCount(),
                lastMessageDate = contact.LastMessageDate(),
                contactImagePath = contact.ImagePath(),
                chatHistory = historyCopy
            });
        }

        return savedList;
    }

    public void RestoreContactsSaveData(List<ContactNarrativeSaveData> savedContacts)
    {
        CancelBackgroundCoroutines();
        _currentContact = null;
        _currentMessagingChannel = MessagingChannel.Phone;
        _contactsMessages.Clear();
        _connectMessages.Clear();
        CreateContacts();
        CreateMessages();

        if (savedContacts != null)
        {
            for (int i = 0; i < savedContacts.Count; i++)
            {
                ContactNarrativeSaveData entry = savedContacts[i];
                if (entry == null || string.IsNullOrEmpty(entry.contactName)) continue;

                Contact contact = GetContactByName(entry.contactName);
                if (contact == null)
                {
                    contact = new Contact();
                    contact.SetName(entry.contactName);
                    contact.SetImagePath(!string.IsNullOrEmpty(entry.contactImagePath)
                        ? entry.contactImagePath
                        : string.Empty);
                    _contacts.Add(contact);
                }
                else if (!string.IsNullOrEmpty(entry.contactImagePath))
                {
                    contact.SetImagePath(entry.contactImagePath);
                }

                contact.SetNarrativeNode(entry.currentNarrativeNodeId);
                contact.SetCurrentMessageIndex(entry.currentMessageIndex);
                contact.SetHasNewMessages(entry.hasNewMessages);
                contact.SetUnreadMessagesCount(entry.unreadMessagesCount);
                contact.SetLastMessageDate(entry.lastMessageDate);

                if (entry.chatHistory != null)
                {
                    Dictionary<Name, List<Message>> messageStore = GetMessageStore(contact.Name());
                    messageStore[contact.Name()] = new List<Message>(entry.chatHistory);

                    for (int m = 0; m < entry.chatHistory.Count; m++)
                    {
                        Message msg = entry.chatHistory[m];
                        if (msg != null && msg.HasImage() && !string.IsNullOrEmpty(msg.ImagePath()))
                        {
                            GetGalleryManager()?.NotifyChatImageReceived(msg.ImagePath());
                        }
                    }
                }
            }
        }

        SortContacts();

        if (_optionsChanger == null)
        {
            _optionsChanger = GetComponent<OptionsChanger>();
        }
        if (_optionsChanger != null && _optionsChanger.IsDecisionsPanelActive())
        {
            _optionsChanger.ActiveDecisionsPanel(false);
        }

        ResolveMessagesUI();
        _messagesUI?.RefreshContacts();
        NotifyUnreadCountsChanged();
    }

}
