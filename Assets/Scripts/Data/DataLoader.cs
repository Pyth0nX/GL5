using UnityEngine;
using System.Collections.Generic;
using System.IO;

public class DataLoader
{
    private static string ReadJsonText(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

#if !UNITY_WEBGL || UNITY_EDITOR
        string path = Path.Combine(Application.streamingAssetsPath, fileName);
        if (File.Exists(path))
        {
            return File.ReadAllText(path);
        }
#endif

        string nameNoExt = Path.GetFileNameWithoutExtension(fileName);
        TextAsset asset = Resources.Load<TextAsset>($"GameData/{nameNoExt}");
        return asset != null ? asset.text : null;
    }

    public static List<Contact> LoadContacts(string fileName)
    {
        string json = ReadJsonText(fileName);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<Contact>();
        }

        ContactListWrapper wrapper = JsonUtility.FromJson<ContactListWrapper>(json);

        return wrapper != null ? wrapper.contacts : new List<Contact>();
    }

    public static List<ContactPhoneMessages> LoadPhoneMessages(string fileName)
    {
        string json = ReadJsonText(fileName);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<ContactPhoneMessages>();
        }

        PhoneMessageListWrapper wrapper = JsonUtility.FromJson<PhoneMessageListWrapper>(json);
        return wrapper != null ? wrapper.contactPhoneMessages : new List<ContactPhoneMessages>();
    }

    public static List<NarrativeNode> LoadNarrativeNodes(string fileName)
    {
        string json = ReadJsonText(fileName);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<NarrativeNode>();
        }

        NarrativeNodeListWrapper wrapper = JsonUtility.FromJson<NarrativeNodeListWrapper>(json);
        List<NarrativeNode> nodes = wrapper != null && wrapper.narrativeNodes != null
            ? wrapper.narrativeNodes
            : new List<NarrativeNode>();

        EnsureChoiceReputationLinks(nodes);
        return nodes;
    }

    private static void EnsureChoiceReputationLinks(List<NarrativeNode> nodes)
    {
        if (nodes == null) return;

        const int defaultChoiceReputationDelta = 12;
        const int defaultFreeTextReputationDelta = 4;

        for (int i = 0; i < nodes.Count; i++)
        {
            NarrativeNode node = nodes[i];
            if (node == null || node.Options() == null) continue;

            Option[] options = node.Options();
            if (node.ResponseMode() == PhoneResponseMode.FreeText && options.Length >= 3)
            {
                if (options[0] != null && options[0].reputationOperation == ReputationOperation.None)
                {
                    options[0].reputationOperation = ReputationOperation.Add;
                    options[0].reputationAmount = defaultFreeTextReputationDelta;
                }

                if (options[2] != null && options[2].reputationOperation == ReputationOperation.None)
                {
                    options[2].reputationOperation = ReputationOperation.Subtract;
                    options[2].reputationAmount = defaultFreeTextReputationDelta;
                }
            }

            for (int j = 0; j < options.Length; j++)
            {
                Option opt = options[j];
                if (opt == null || opt.reputationOperation != ReputationOperation.None) continue;
                if (string.IsNullOrEmpty(opt.eventToPublish)) continue;

                if (opt.eventToPublish.StartsWith("Choice", System.StringComparison.OrdinalIgnoreCase))
                {
                    if (opt.eventToPublish.EndsWith("_Safe", System.StringComparison.OrdinalIgnoreCase))
                    {
                        opt.reputationOperation = ReputationOperation.Add;
                        opt.reputationAmount = defaultChoiceReputationDelta;
                    }
                    else if (opt.eventToPublish.EndsWith("_Risky", System.StringComparison.OrdinalIgnoreCase))
                    {
                        opt.reputationOperation = ReputationOperation.Subtract;
                        opt.reputationAmount = defaultChoiceReputationDelta;
                    }
                }
            }
        }
    }

    public static List<Objective> LoadObjectives(string fileName)
    {
        string json = ReadJsonText(fileName);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<Objective>();
        }

        ObjectiveListWrapper wrapper = JsonUtility.FromJson<ObjectiveListWrapper>(json);
        return wrapper != null ? wrapper.objectives : new List<Objective>();
    }
}
