using UnityEngine;

public enum PlayerState
{
    Idle,
    Phone,
    Running,
    Interacting
}

public class PlayerStateMachine : MonoBehaviour
{
    public static PlayerStateMachine Instance { get; private set; }

    private PlayerState _currentState = PlayerState.Idle;

    private bool _isPhoneOpen = false;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void ChangeState(PlayerState newState)
    {
        if (_currentState != newState)
        {
            _currentState = newState;
            if (newState == PlayerState.Idle && DialogueManager.Instance != null)
            {
                DialogueManager.Instance.EnsureClosedOnPlayerIdle();
            }
        }
    }

    public PlayerState GetCurrentState()
    {
        return _currentState;
    }

    public void SetPhoneOpen(bool isOpen)
    {
        _isPhoneOpen = isOpen;
    }

    public bool IsPhoneOpen()
    {
        return _isPhoneOpen;
    }
}
