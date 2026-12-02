using UnityEngine;
using System.Collections.Generic;

public class UIEventPublisher : MonoBehaviour
{
    [Header("Dynamic Event Settings")]
    [Tooltip("The event that this button will publish by default if you use PublishConfiguredEvent()")]
    [SerializeField] private string _currentEventToPublish;

    [System.Serializable]
    public struct EventChanger
    {
        [Tooltip("When this event is heard on the EventBus...")]
        public string eventToListen;
        [Tooltip("...Change the button so it now publishes THIS event instead.")]
        public string newEventToPublish;
    }

    [Tooltip("List of rules to change what this button does dynamically based on the story.")]
    [SerializeField] private List<EventChanger> _eventChangers;

    private readonly List<KeyValuePair<string, System.Action>> _subscriptions = new List<KeyValuePair<string, System.Action>>();

    private void OnEnable()
    {
        if (_eventChangers == null || EventBus.Instance == null) return;

        for (int i = 0; i < _eventChangers.Count; i++)
        {
            EventChanger changer = _eventChangers[i];
            if (string.IsNullOrEmpty(changer.eventToListen)) continue;

            string newEvent = changer.newEventToPublish;
            System.Action action = () => ChangeEventToPublish(newEvent);
            _subscriptions.Add(new KeyValuePair<string, System.Action>(changer.eventToListen, action));
            EventBus.Instance.Subscribe(changer.eventToListen, action);
        }
    }

    private void OnDisable()
    {
        if (EventBus.Instance != null)
        {
            for (int i = 0; i < _subscriptions.Count; i++)
            {
                EventBus.Instance.Unsubscribe(_subscriptions[i].Key, _subscriptions[i].Value);
            }
        }
        _subscriptions.Clear();
    }

    private void ChangeEventToPublish(string newEvent)
    {
        _currentEventToPublish = newEvent;
        Debug.Log($"[UIEventPublisher] {gameObject.name} button will now publish: {newEvent}");
    }

    public void PublishConfiguredEvent()
    {
        if (!string.IsNullOrEmpty(_currentEventToPublish))
        {
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Publish(_currentEventToPublish);
                Debug.Log($"[UIEventPublisher] Button published event: {_currentEventToPublish}");
            }
        }
    }

    public void PublishEvent(string eventName)
    {
        if (!string.IsNullOrEmpty(eventName))
        {
            if (EventBus.Instance != null)
            {
                EventBus.Instance.Publish(eventName);
                Debug.Log($"[UIEventPublisher] Button force-published event: {eventName}");
            }
        }
    }
}
