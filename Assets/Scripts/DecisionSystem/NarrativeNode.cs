using System;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public enum DialogueType
{
    IN_PERSON,
    PHONE
}

[System.Serializable]
public enum PhoneResponseMode
{
    DecisionOverlay = 0,
    FreeText = 1,
    TwoOptions = 2
}

[System.Serializable]
public enum UnavailableOptionBehavior
{
    Hide = 0,
    DisableButton = 1
}

[System.Serializable]
public class ConditionalNodeBranch
{
    [Tooltip("Optional descriptive note to identify the branch in the Inspector (e.g., 'High Reputation >= 70').")]
    public string description;

    [Tooltip("List of conditions (logical AND) that must be met to take this branch.")]
    public List<Condition> conditions = new List<Condition>();

    [Tooltip("Node ID of the destination NarrativeNode if all conditions are met.")]
    public int nextNode = -1;
}

[System.Serializable]
public class NarrativeNode
{
    [SerializeField]
    private int _id;

    [SerializeField]
    private int _nextNode = -1;

    [SerializeField]
    private Option[] _options = new Option[2];

    [SerializeField]
    private List<Message> _dialogues = new List<Message>(); 

    [SerializeField]
    private bool _isEndNode = false;

    [Tooltip("If true, finishing the interaction with this node will return to this node (or _loopNode), allowing NPCs to repeat default phrases.")]
    [SerializeField]
    private bool _loop = false;

    [SerializeField]
    private int _loopNode = -1;

    [SerializeField]
    private DialogueType _dialogueType;

    [SerializeField]
    private PhoneResponseMode _phoneResponseMode = PhoneResponseMode.DecisionOverlay;

    [SerializeField]
    private int _conversationStartNode = -1;

    [SerializeField]
    private bool _hasOptions = false;

    [SerializeField]
    private bool _requiresPhoto = false;

    [Tooltip("When false, generic stranger-privacy heuristics in PhoneTextClassifier are skipped (e.g. Mom check-ins).")]
    [SerializeField]
    private bool _applyOnlineSafetyHeuristics = true;

    [SerializeField]
    private string _eventOnEnd;

    [SerializeField]
    private EventDataType _eventDataType;
    [SerializeField]
    private string _eventDataRawValue;

    [Header("Reputation / Safety - Impact on Finishing the Node")]
    [Tooltip("Optional operation on Reputation/Safety when finishing this narrative node.")]
    [SerializeField]
    private ReputationOperation _reputationOperationOnEnd = ReputationOperation.None;

    [Tooltip("Value of Reputation/Safety to add, subtract or set when finishing this node.")]
    [SerializeField]
    private int _reputationAmountOnEnd = 0;

    [Header("Reputation / Safety - Conditional Branches")]
    [Tooltip("Optional: Redirects immediately to another node BEFORE playing this node if the conditions are met (useful when starting a conversation with an NPC).")]
    [SerializeField]
    private List<ConditionalNodeBranch> _entryBranches = new List<ConditionalNodeBranch>();

    [Tooltip("Optional: Evaluates these branches in order when finishing the node. If none match, jumps to '_nextNode'.")]
    [SerializeField]
    private List<ConditionalNodeBranch> _conditionalNextNodes = new List<ConditionalNodeBranch>();

    [Header("Scenario System (Endgame Summary Tree)")]
    [Tooltip("If true, this narrative decision node is included in the endgame ScenarioSystem summary flowchart.")]
    [SerializeField]
    private bool _showInScenarioTree = true;
    [SerializeField]
    private bool showInScenarioTree = true;

    [Tooltip("Optional short title displayed for this decision stage in the ScenarioSystem summary flowchart.")]
    [SerializeField]
    private string _scenarioTitle = "";
    [SerializeField]
    private string scenarioTitle = "";

    [Tooltip("Optional context note displayed when hovering over this node in the ScenarioSystem summary flowchart.")]
    [SerializeField, TextArea(2, 4)]
    private string _scenarioAnnotation = "";
    [SerializeField, TextArea(2, 4)]
    private string scenarioAnnotation = "";

    [Tooltip("Optional custom sprite for this narrative decision stage in the ScenarioSystem summary flowchart.")]
    [SerializeField]
    private Sprite _scenarioCustomSprite;
    [SerializeField]
    private Sprite scenarioCustomSprite;

    public int ID() { return _id; }

    public bool ShowInScenarioTree() { return _showInScenarioTree && showInScenarioTree; }

    public string ScenarioTitle() { return !string.IsNullOrWhiteSpace(_scenarioTitle) ? _scenarioTitle : scenarioTitle; }

    public string ScenarioAnnotation() { return !string.IsNullOrWhiteSpace(_scenarioAnnotation) ? _scenarioAnnotation : scenarioAnnotation; }

    public Sprite ScenarioCustomSprite() { return _scenarioCustomSprite != null ? _scenarioCustomSprite : scenarioCustomSprite; }

    public string EventOnEnd() { return _eventOnEnd; }

    public EventDataType EndEventDataType() { return _eventDataType; }

    public int NextNode() { return _nextNode; }

    public Option[] Options() { return _options; }

    public bool HasOptions() { return _hasOptions; }

    public bool ApplyOnlineSafetyHeuristics() { return _applyOnlineSafetyHeuristics; }

    public List<Message> Dialogues() { return _dialogues; }

    public List<Message> GetActiveDialogues()
    {
        if (_dialogues == null || _dialogues.Count == 0)
        {
            return new List<Message>();
        }

        bool anyConditional = false;
        for (int i = 0; i < _dialogues.Count; i++)
        {
            var msg = _dialogues[i];
            if (msg != null && msg.Conditions() != null && msg.Conditions().Count > 0)
            {
                anyConditional = true;
                break;
            }
        }

        if (!anyConditional)
        {
            return _dialogues;
        }

        List<Message> filtered = new List<Message>(_dialogues.Count);
        for (int i = 0; i < _dialogues.Count; i++)
        {
            var msg = _dialogues[i];
            if (msg != null && msg.AreConditionsMet())
            {
                filtered.Add(msg);
            }
        }
        return filtered;
    }

    public bool IsEndNode() { return _isEndNode; }

    public bool Loop() { return _loop || _loopNode >= 0; }

    public bool IsLoop() { return _loop || _loopNode >= 0; }

    public int LoopNode() { return _loopNode; }

    public int GetLoopTargetNodeId()
    {
        if (_loopNode >= 0) return _loopNode;
        if (_nextNode >= 0) return _nextNode;
        return _id;
    }

    public DialogueType DialogueType() { return _dialogueType; }

    public PhoneResponseMode ResponseMode() { return _phoneResponseMode; }

    public bool RequiresPhoto() { return _requiresPhoto; }

    public int ConversationStartNode() { return _conversationStartNode; }

    public ReputationOperation ReputationOperationOnEnd() { return _reputationOperationOnEnd; }

    public int ReputationAmountOnEnd() { return _reputationAmountOnEnd; }

    public List<ConditionalNodeBranch> EntryBranches() { return _entryBranches; }

    public List<ConditionalNodeBranch> ConditionalNextNodes() { return _conditionalNextNodes; }

    public int ResolveEntryNodeId()
    {
        if (_entryBranches != null)
        {
            for (int i = 0; i < _entryBranches.Count; i++)
            {
                var branch = _entryBranches[i];
                if (branch != null && branch.nextNode >= 0 && ConditionsChecker.AreConditionsMet(branch.conditions))
                {
                    return branch.nextNode;
                }
            }
        }
        return _id;
    }

    public int ResolveNextNode()
    {
        if (_conditionalNextNodes != null)
        {
            for (int i = 0; i < _conditionalNextNodes.Count; i++)
            {
                var branch = _conditionalNextNodes[i];
                if (branch != null && ConditionsChecker.AreConditionsMet(branch.conditions))
                {
                    return branch.nextNode;
                }
            }
        }
        return _nextNode;
    }

    public void ApplyEndReputationImpact()
    {
        if (_reputationOperationOnEnd != ReputationOperation.None && ReputationManager.Instance != null)
        {
            ReputationManager.Instance.ApplyOperation(_reputationOperationOnEnd, _reputationAmountOnEnd);
        }
    }

    public object EventDataValue()
    {
        return _eventDataType switch
        {
            EventDataType.INT => int.Parse(_eventDataRawValue),
            EventDataType.FLOAT => float.Parse(_eventDataRawValue, System.Globalization.CultureInfo.InvariantCulture),
            EventDataType.BOOL => bool.Parse(_eventDataRawValue),
            EventDataType.STRING => _eventDataRawValue,
            EventDataType.NONE => null,
            _ => null
        };
    }

    public void SetLoop(bool value)
    {
        _loop = value;
    }

    public void SetLoopNode(int node)
    {
        _loopNode = node;
    }

    public void SetShowInScenarioTree(bool value)
    {
        _showInScenarioTree = value;
    }

    public void SetScenarioTitle(string title)
    {
        _scenarioTitle = title;
    }

    public void SetScenarioAnnotation(string annotation)
    {
        _scenarioAnnotation = annotation;
    }

    public void AddDialogue(Message message)
    {
        if (_dialogues == null) _dialogues = new List<Message>();
        _dialogues.Add(message);
    }

    public void AddImageDialogue(string imagePath, Sender sender, string caption = "", string speakerName = "")
    {
        if (_dialogues == null) _dialogues = new List<Message>();
        _dialogues.Add(new Message(caption, sender, speakerName, new Date(), imagePath, MessageType.IMAGE));
    }
}

[System.Serializable]
public class Option
{
    public string text;
    public int nextNode;

    public Message[] messagesToSend;
    public string[] matchKeywords;
    public string eventToPublish;
    public EventDataType eventDataType = EventDataType.NONE;
    public string eventDataRawValue;

    [Header("Reputation / Safety - Impact on Choosing Option")]
    [Tooltip("Operation on Reputation/Safety when choosing this decision (None, Add, Subtract, Set).")]
    public ReputationOperation reputationOperation = ReputationOperation.None;

    [Tooltip("Numeric value to add, subtract or set in Reputation/Safety.")]
    public int reputationAmount = 0;

    [Header("Reputation / Safety - Conditions for Unlocking")]
    [Tooltip("Conditions necessary for this option to be available. Empty = always available.")]
    public List<Condition> conditions = new List<Condition>();

    [Tooltip("What happens if the conditions are not met: Hide (hides the button) or DisableButton (shows as blocked).")]
    public UnavailableOptionBehavior unavailableBehavior = UnavailableOptionBehavior.Hide;

    [Tooltip("Alternative text optional when unavailableBehavior == DisableButton and the option is locked.")]
    public string lockedText;

    [Header("Reputation / Safety - Conditional Branches")]
    [Tooltip("Optional: Allows choosing this same option to lead to different nodes based on current Reputation. If no branch matches, uses 'nextNode'.")]
    public List<ConditionalNodeBranch> conditionalNextNodes = new List<ConditionalNodeBranch>();

    [Header("Scenario System (Endgame Summary Tree)")]
    [Tooltip("If true, this option appears as a decision branch node in the endgame ScenarioSystem summary flowchart.")]
    public bool showInScenarioTree = true;
    public bool _showInScenarioTree = true;

    [Tooltip("Optional custom short label displayed inside the option node in the ScenarioSystem summary flowchart.")]
    public string scenarioLabel = "";
    public string _scenarioLabel = "";

    [Tooltip("Optional custom context note displayed on hover when the player selected this option during their playthrough.")]
    [TextArea(2, 4)]
    public string scenarioAnnotation = "";
    [TextArea(2, 4)]
    public string _scenarioAnnotation = "";

    [Tooltip("Optional custom sprite for this decision branch node in the endgame ScenarioSystem summary flowchart.")]
    public Sprite scenarioCustomSprite;
    public Sprite _scenarioCustomSprite;

    public bool ShowInScenarioTree() => showInScenarioTree && _showInScenarioTree;

    public string GetScenarioLabel() => !string.IsNullOrWhiteSpace(scenarioLabel) ? scenarioLabel : _scenarioLabel;

    public string GetScenarioAnnotation() => !string.IsNullOrWhiteSpace(scenarioAnnotation) ? scenarioAnnotation : _scenarioAnnotation;

    public Sprite GetScenarioCustomSprite() => scenarioCustomSprite != null ? scenarioCustomSprite : _scenarioCustomSprite;

    public bool AreConditionsMet()
    {
        return ConditionsChecker.AreConditionsMet(conditions);
    }

    public void ApplyReputationImpact()
    {
        if (reputationOperation != ReputationOperation.None && ReputationManager.Instance != null)
        {
            ReputationManager.Instance.ApplyOperation(reputationOperation, reputationAmount);
        }
    }

    public int ResolveNextNode()
    {
        if (conditionalNextNodes != null)
        {
            for (int i = 0; i < conditionalNextNodes.Count; i++)
            {
                var branch = conditionalNextNodes[i];
                if (branch != null && ConditionsChecker.AreConditionsMet(branch.conditions))
                {
                    return branch.nextNode;
                }
            }
        }
        return nextNode;
    }

    public object EventDataValue()
    {
        return eventDataType switch
        {
            EventDataType.INT => int.Parse(eventDataRawValue),
            EventDataType.FLOAT => float.Parse(eventDataRawValue, System.Globalization.CultureInfo.InvariantCulture),
            EventDataType.BOOL => bool.Parse(eventDataRawValue),
            EventDataType.STRING => eventDataRawValue,
            EventDataType.NONE => null,
            _ => null
        };
    }
}
