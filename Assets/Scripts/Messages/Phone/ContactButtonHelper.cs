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

        OptionsChanger optionsChanger = MessagesManager.Instance.GetOptionsChanger();
        if (optionsChanger != null && optionsChanger.IsDecisionsPanelActive())
        {
            return;
        }

        string contactName = ResolveContactName();
        MessagesManager.Instance.OpenContactConversation(contactName);
    }
}
