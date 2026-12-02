using UnityEngine;

public class ClassDesk : IInteractable
{
    [Header("Legacy Test Scene")]
    public SchoolQuestManager schoolQuest;

    [Header("Class Availability Prompts")]
    [SerializeField] private string _beforeClassNotAvailableMessage = "Classes haven't started yet";
    [SerializeField] private string _afterClassNotAvailableMessage = "You've already attended classes today, go back home";

    private const string EncounterFinished = "SchoolEncounterComplete";
    private const string ClassFinished = "SchoolClassFinished";
    private const string GoToSchoolEvent = "Day1_GoToSchool";
    private const string NextDayEvent = "NextDay";
    private const string InteractToAttendMessage = "interact to attend classes";

    private bool _classAttendedToday;

    protected override void Start()
    {
        base.Start();

        _canInteract = false;
        if (string.IsNullOrEmpty(_interactMessage) ||
            string.Equals(_interactMessage.Trim(), "Sit at your desk and attend class", System.StringComparison.OrdinalIgnoreCase))
        {
            _interactMessage = InteractToAttendMessage;
        }

        if (string.IsNullOrEmpty(_beforeClassNotAvailableMessage))
        {
            _beforeClassNotAvailableMessage = "Classes haven't started yet";
        }

        if (string.IsNullOrEmpty(_afterClassNotAvailableMessage))
        {
            _afterClassNotAvailableMessage = "You've already attended classes today, go back home";
        }

        if (EventBus.Instance != null)
        {
            EventBus.Instance.Subscribe(EncounterFinished, EnableDesk);
            EventBus.Instance.Subscribe(ClassFinished, OnClassFinished);
            EventBus.Instance.Subscribe(GoToSchoolEvent, ResetDailyClassState);
            EventBus.Instance.Subscribe(NextDayEvent, ResetDailyClassState);
            for (int day = 1; day <= 5; day++)
            {
                EventBus.Instance.Subscribe($"Start_Day{day}", ResetDailyClassState);
            }
        }

        if (ObjectivesManager.Instance != null)
        {
            ObjectivesManager.Instance.OnObjectiveUpdated += SyncWithCurrentObjective;
            SyncWithCurrentObjective(
                ObjectivesManager.Instance.GetCurrentObjective(),
                ObjectivesManager.Instance.GetCurrentProgress());
        }
        else
        {
            RefreshNotAvailableMessage();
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
            EventBus.Instance.Unsubscribe(EncounterFinished, EnableDesk);
            EventBus.Instance.Unsubscribe(ClassFinished, OnClassFinished);
            EventBus.Instance.Unsubscribe(GoToSchoolEvent, ResetDailyClassState);
            EventBus.Instance.Unsubscribe(NextDayEvent, ResetDailyClassState);
            for (int day = 1; day <= 5; day++)
            {
                EventBus.Instance.Unsubscribe($"Start_Day{day}", ResetDailyClassState);
            }
        }
    }

    private void SyncWithCurrentObjective(Objective objective, int currentProgress)
    {
        bool canAttend = objective != null && objective.EventToListen() == ClassFinished;
        if (canAttend)
        {
            _classAttendedToday = false;
        }

        SetCanInteract(canAttend);
        RefreshNotAvailableMessage();
    }

    private void EnableDesk()
    {
        _classAttendedToday = false;
        SetCanInteract(true);
        RefreshNotAvailableMessage();
    }

    private void OnClassFinished()
    {
        _classAttendedToday = true;
        SetCanInteract(false);
        RefreshNotAvailableMessage();
    }

    private void ResetDailyClassState()
    {
        _classAttendedToday = false;
        RefreshNotAvailableMessage();
    }

    private void RefreshNotAvailableMessage()
    {
        bool finishedToday = _classAttendedToday || NPCData.IsSchoolClassFinished();
        _notAvailableMessage = finishedToday
            ? _afterClassNotAvailableMessage
            : _beforeClassNotAvailableMessage;
    }

    public override void Interact()
    {
        RefreshNotAvailableMessage();
        if (!_canInteract)
        {
            if (UIManager.Instance != null && !string.IsNullOrEmpty(_notAvailableMessage))
            {
                UIManager.Instance.ShowTemporaryMessage(
                    _notAvailableMessage,
                    UIManager.UnavailableInteractionColor,
                    2f);
            }
            ReturnPlayerToIdle();
            return;
        }

        _classAttendedToday = true;
        SetCanInteract(false);
        RefreshNotAvailableMessage();
        string completionEvent = ClassFinished;

        if (TransitionManager.Instance != null)
        {
            TransitionManager.Instance.PlaySchoolClass(completionEvent);
            return;
        }

        if (schoolQuest != null)
        {
            schoolQuest.StartClass();
        }

        EventBus.Instance?.Publish(completionEvent);
        ReturnPlayerToIdle();
    }

    private static void ReturnPlayerToIdle()
    {
        PlayerStateMachine playerState = PlayerStateMachine.Instance ?? FindAnyObjectByType<PlayerStateMachine>();
        if (playerState != null)
        {
            playerState.ChangeState(PlayerState.Idle);
        }
    }
}
