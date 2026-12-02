using System;
using System.Collections.Generic;
using UnityEngine;

public enum EventDataType
{
    NONE,
    STRING,
    INT,
    FLOAT,
    BOOL
}

[System.Serializable]
public class EventPayload
{
    [SerializeField] private string _eventName;
    [SerializeField] private EventDataType _dataType = EventDataType.NONE;

    [SerializeField] private string _stringValue;
    [SerializeField] private int _intValue;
    [SerializeField] private float _floatValue;
    [SerializeField] private bool _boolValue;

    public string EventName() { return _eventName; }
    public EventDataType DataType() { return _dataType; }

    public object GetValue()
    {
        switch (_dataType)
        {
            case EventDataType.NONE:
                return null;
            case EventDataType.STRING:
                return _stringValue;
            case EventDataType.INT:
                return _intValue;
            case EventDataType.FLOAT:
                return _floatValue;
            case EventDataType.BOOL:
                return _boolValue;
            default:
                return null;
        }
    }
}

public class EventInteractable : IInteractable
{
    [Tooltip("The names of the events to publish when this object is interacted with.")]
    [SerializeField] private List<EventPayload> _eventsToPublish = new List<EventPayload>();

    [Tooltip("If true, the player state won't be stuck in 'Interacting' because we immediately revert it (useful for instant actions like turning on a light).")]
    [SerializeField] private bool _instantAction = true;

    [Header("Conditions")]

    [Tooltip("Events that enable this interactable.")]
    [SerializeField] private List<string> _enableEvents = new List<string>();

    [Tooltip("Events that disable this interactable.")]
    [SerializeField] private List<string> _disableEvents = new List<string>();

    [Tooltip("Events to publish if interacted when disabled.")]
    [SerializeField] private List<EventPayload> _disabledEventsToPublish = new List<EventPayload>();

    private const string LeaveDoorInteractMessage = "Press [E] to leave.";

    protected override void Awake()
    {
        base.Awake();
        NormalizeLeaveInteractMessage();
    }

    protected override void Start()
    {
        base.Start();
        NormalizeLeaveInteractMessage();

        if (EventBus.Instance != null)
        {
            if (_enableEvents != null)
            {
                foreach (var ev in _enableEvents)
                {
                    if (!string.IsNullOrEmpty(ev)) EventBus.Instance.Subscribe(ev, EnableInteraction);
                }
            }

            if (_disableEvents != null)
            {
                foreach (var ev in _disableEvents)
                {
                    if (!string.IsNullOrEmpty(ev)) EventBus.Instance.Subscribe(ev, DisableInteraction);
                }
            }
        }

        if (ObjectivesManager.Instance != null)
        {
            ObjectivesManager.Instance.OnObjectiveUpdated += SyncWithCurrentObjective;
            SyncWithCurrentObjective(
                ObjectivesManager.Instance.GetCurrentObjective(),
                ObjectivesManager.Instance.GetCurrentProgress());
        }
    }

    private void OnDestroy()
    {
        SetOutlineActive(false);

        if (ObjectivesManager.Instance != null)
        {
            ObjectivesManager.Instance.OnObjectiveUpdated -= SyncWithCurrentObjective;
        }

        if (EventBus.Instance != null)
        {
            if (_enableEvents != null)
            {
                foreach (var ev in _enableEvents)
                {
                    if (!string.IsNullOrEmpty(ev)) EventBus.Instance.Unsubscribe(ev, EnableInteraction);
                }
            }

            if (_disableEvents != null)
            {
                foreach (var ev in _disableEvents)
                {
                    if (!string.IsNullOrEmpty(ev)) EventBus.Instance.Unsubscribe(ev, DisableInteraction);
                }
            }
        }
    }

    private void SyncWithCurrentObjective(Objective objective, int currentProgress)
    {
        if (objective == null || _eventsToPublish == null) return;

        string requiredEvent = objective.EventToListen();
        if (string.IsNullOrEmpty(requiredEvent)) return;

        bool isHomeGoToSchoolObjective =
            requiredEvent == GameEvents.GoToSchool &&
            string.Equals(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, GameScenes.Home, StringComparison.OrdinalIgnoreCase);

        foreach (EventPayload payload in _eventsToPublish)
        {
            if (payload == null) continue;

            if (payload.EventName() == requiredEvent ||
                (isHomeGoToSchoolObjective && payload.EventName() == "OpenMap"))
            {
                EnableInteraction();
                return;
            }
        }
    }

    public void EnableInteraction()
    {
        _canInteract = true;
        UpdateHoveredOutlineColor();
    }

    public void DisableInteraction()
    {
        _canInteract = false;
        UpdateHoveredOutlineColor();
    }

    private void NormalizeLeaveInteractMessage()
    {
        if (PublishesEvent("OpenMap"))
        {
            _interactMessage = LeaveDoorInteractMessage;
        }
    }

    public bool PublishesEvent(string eventName)
    {
        if (string.IsNullOrEmpty(eventName) || _eventsToPublish == null)
        {
            return false;
        }

        for (int i = 0; i < _eventsToPublish.Count; i++)
        {
            if (_eventsToPublish[i] != null &&
                string.Equals(_eventsToPublish[i].EventName(), eventName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    public override void Interact()
    {
        bool blockedByMandatoryMorningMessages =
            PublishesEvent("OpenMap") &&
            DayManager.Instance != null &&
            DayManager.Instance.GetCurrentDay() >= 2 &&
            string.Equals(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, GameScenes.Home, StringComparison.OrdinalIgnoreCase) &&
            MessagesManager.Instance != null &&
            MessagesManager.Instance.HasUnreadMandatoryMessagesForHomeExit();

        if (!_canInteract || blockedByMandatoryMorningMessages)
        {
            PublishEventList(_disabledEventsToPublish);

            if (TryShowHomeBlockedInnerMonologue())
            {
                if (_instantAction) Invoke(nameof(RevertPlayerState), 0.1f);
                return;
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowTemporaryMessage(
                    ResolveUnavailableMessage(),
                    UIManager.UnavailableInteractionColor,
                    2f);
            }

            if (_instantAction) Invoke(nameof(RevertPlayerState), 0.1f);
            return;
        }

        PublishEventList(_eventsToPublish);

        if (_instantAction)
        {
            Invoke(nameof(RevertPlayerState), 0.1f);
        }
    }

    private bool TryShowHomeBlockedInnerMonologue()
    {
        if (DialogueManager.Instance == null)
        {
            return false;
        }

        if (PublishesEvent("OpenMap") &&
            DayManager.Instance != null &&
            DayManager.Instance.GetCurrentDay() >= 2)
        {
            return DialogueManager.Instance.ShowInnerMonologue(
                "I should maybe check my messages before going to school.");
        }

        if (PublishesEvent("SleepTransition"))
        {
            return DialogueManager.Instance.ShowInnerMonologue(
                "Maybe I should check my messages before sleeping.");
        }

        return false;
    }

    private string ResolveUnavailableMessage()
    {
        if (_enableEvents != null &&
            _enableEvents.Contains("D1_TutorialItemsPicked") &&
            ObjectivesManager.Instance != null)
        {
            Objective activeObj = ObjectivesManager.Instance.GetCurrentObjective();
            if (activeObj != null && activeObj.IsActive())
            {
                string listenEvent = activeObj.EventToListen();
                if (string.Equals(listenEvent, "D1_TutorialMessageComplete", StringComparison.OrdinalIgnoreCase))
                {
                    return "Check your messages first";
                }

                if (string.Equals(listenEvent, "D1_SchoolItemPicked", StringComparison.OrdinalIgnoreCase))
                {
                    return "Grab your laptop before leaving for school";
                }
            }
        }

        return _notAvailableMessage;
    }

    private void RevertPlayerState()
    {
        PlayerStateMachine playerState = PlayerStateMachine.Instance ?? FindAnyObjectByType<PlayerStateMachine>();
        if (playerState != null && playerState.GetCurrentState() == PlayerState.Interacting)
        {
            playerState.ChangeState(PlayerState.Idle);
        }
    }

    private void PublishEventList(List<EventPayload> eventList)
    {
        if (eventList == null || EventBus.Instance == null) return;

        bool defersStoryDaySleep = false;
        foreach (var candidate in eventList)
        {
            if (candidate.EventName() == "SleepTransition")
            {
                defersStoryDaySleep = true;
                break;
            }
        }

        foreach (var item in eventList)
        {
            if (string.IsNullOrEmpty(item.EventName())) continue;
            // TransitionManager publishes StoryDaySleep after the black screen hold completes
            if (defersStoryDaySleep && item.EventName() == "StoryDaySleep") continue;

            switch (item.DataType())
            {
                case EventDataType.NONE:
                    EventBus.Instance.Publish(item.EventName());
                    break;

                case EventDataType.STRING:
                    EventBus.Instance.Publish<string>(item.EventName(), (string)item.GetValue());
                    break;

                case EventDataType.INT:
                    EventBus.Instance.Publish<int>(item.EventName(), (int)item.GetValue());
                    break;

                case EventDataType.FLOAT:
                    EventBus.Instance.Publish<float>(item.EventName(), (float)item.GetValue());
                    break;

                case EventDataType.BOOL:
                    EventBus.Instance.Publish<bool>(item.EventName(), (bool)item.GetValue());
                    break;
            }
        }
    }
}
