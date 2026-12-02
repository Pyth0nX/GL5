using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ContactButtonHelper : MonoBehaviour
{
    private string _contactName;
    private bool _listenersConfigured;

    void Start()
    {
        if (!_listenersConfigured)
        {
            SetButtonActions();
        }
    }

    public void Configure(string contactName)
    {
        _contactName = contactName;
        SetButtonActions();
    }

    private string ResolveContactName()
    {
        if (!string.IsNullOrEmpty(_contactName))
        {
            return _contactName;
        }

        Transform nameChild = transform.Find("Text (TMP)");
        TextMeshProUGUI nameTmp = nameChild != null
            ? nameChild.GetComponent<TextMeshProUGUI>()
            : GetComponentInChildren<TextMeshProUGUI>();

        return nameTmp != null ? nameTmp.text : string.Empty;
    }

    private void SetButtonActions()
    {
        Button button = GetComponent<Button>();
        if (button == null || _listenersConfigured) return;

        _listenersConfigured = true;
        button.onClick.AddListener(OnContactClicked);
    }

    private void OnContactClicked()
    {
        if (MessagesManager.Instance == null) return;

        string contactName = ResolveContactName();
        MessagesManager.Instance.MarkContactNotificationsAsRead(contactName);
        MessagesManager.Instance.GetPhoneStateMachine()?.ChangeState((int)PhoneState.MESSAGING);
        MessagesManager.Instance.SetCurrentContact(contactName);

        MessagesUI ui = MessagesManager.Instance.GetMessagesUI();
        if (ui != null)
        {
            ui.SetContactName(contactName);
            ui.CreateMessages();
        }

        OptionsChanger optionsChanger = MessagesManager.Instance.GetOptionsChanger();
        if (optionsChanger != null)
        {
            optionsChanger.SetCurrentNode(MessagesManager.Instance.GetCurrentContactNarrativeNode());
        }

        ShowDecisionAvailable();
        ShowDialogueAvailable();
    }

    private void ShowDecisionAvailable()
    {
        Contact current = MessagesManager.Instance.GetCurrentContact();
        if (current != null && current.HasNewMessages()) return;

        NarrativeNode node = MessagesManager.Instance.GetCurrentContactNarrativeNode();
        if (node != null && node.HasOptions() && node.ResponseMode() == PhoneResponseMode.DecisionOverlay)
        {
            MessagesManager.Instance.GetOptionsChanger()?.ActiveDecisionsPanel(true);
            MessagesManager.Instance.GetPhoneStateMachine()?.ShowDecisionsTab();
        }
    }

    private void ShowDialogueAvailable()
    {
        Contact current = MessagesManager.Instance.GetCurrentContact();
        if (current != null && current.HasNewMessages())
        {
            MessagesManager.Instance.GetPhoneStateMachine()?.ShowDialogueTab();
        }
    }
}
