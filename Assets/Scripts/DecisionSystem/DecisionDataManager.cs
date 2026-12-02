using System;
using System.Collections.Generic;
using UnityEngine;

public class DecisionDataManager : MonoBehaviour
{
    public static DecisionDataManager Instance { get; private set; }

    public event Action<string, object> OnVariableChanged;

    private Dictionary<DataType, List<DecisionVariable>> _decisionData = new Dictionary<DataType, List<DecisionVariable>>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    public object GetDecisionVariableValue(DataType type, string name)
    {
        if (string.IsNullOrEmpty(name)) return null;

        var result = FindDecisionVariableIndex(type, name);
        if (result.found)
        {
            return _decisionData[type][result.index].value;
        }
        return null;
    }

    public int GetIntVariable(string name, int defaultValue = 0)
    {
        object raw = GetDecisionVariableValue(DataType.Integer, name);
        if (raw is int intVal)
        {
            return intVal;
        }
        if (raw != null && int.TryParse(raw.ToString(), out int parsed))
        {
            return parsed;
        }
        return defaultValue;
    }

    public bool TryGetIntVariable(string name, out int value)
    {
        object raw = GetDecisionVariableValue(DataType.Integer, name);
        if (raw is int intVal)
        {
            value = intVal;
            return true;
        }
        if (raw != null && int.TryParse(raw.ToString(), out int parsed))
        {
            value = parsed;
            return true;
        }
        value = 0;
        return false;
    }

    public void SetOrAddIntVariable(string name, int newValue, string description = "")
    {
        if (string.IsNullOrEmpty(name)) return;

        if (!ModifyVariable(DataType.Integer, name, newValue))
        {
            AddVariable(DataType.Integer, new DecisionVariable(name, newValue, description));
        }
    }

    private (bool found, int index) FindDecisionVariableIndex(DataType type, string name)
    {
        if (_decisionData.ContainsKey(type))
        {
            int index = _decisionData[type].FindIndex(v => string.Equals(v.name, name, StringComparison.OrdinalIgnoreCase));
            if (index != -1)
            {
                return (true, index);
            }
        }
        return (false, -1);
    }

    public bool ModifyVariable(DataType type, string name, object newValue)
    {
        var result = FindDecisionVariableIndex(type, name);
        if (result.found)
        {
            // We modify it directly from the dictionary list reference
            DecisionVariable variable = _decisionData[type][result.index];
            variable.value = newValue;
            _decisionData[type][result.index] = variable;
            OnVariableChanged?.Invoke(variable.name, newValue);
            return true;
        }
        return false;
    }

    public void AddVariable(DataType type, DecisionVariable variable)
    {
        if (!_decisionData.ContainsKey(type))
        {
            _decisionData[type] = new List<DecisionVariable>();
        }

        int existingIndex = _decisionData[type].FindIndex(v => string.Equals(v.name, variable.name, StringComparison.OrdinalIgnoreCase));
        if (existingIndex == -1)
        {
            _decisionData[type].Add(variable);
            OnVariableChanged?.Invoke(variable.name, variable.value);
        }
    }

    public void ResetVariables()
    {
        _decisionData.Clear();
    }

    public List<DecisionVariableSaveData> ExportVariables()
    {
        List<DecisionVariableSaveData> exported = new List<DecisionVariableSaveData>();

        foreach (var kvp in _decisionData)
        {
            DataType type = kvp.Key;
            List<DecisionVariable> list = kvp.Value;
            if (list == null) continue;

            for (int i = 0; i < list.Count; i++)
            {
                DecisionVariable variable = list[i];
                if (string.IsNullOrEmpty(variable.name) || variable.value == null) continue;

                string serializedValue = type switch
                {
                    DataType.Float => Convert.ToSingle(variable.value, System.Globalization.CultureInfo.InvariantCulture)
                        .ToString(System.Globalization.CultureInfo.InvariantCulture),
                    _ => variable.value.ToString()
                };

                exported.Add(new DecisionVariableSaveData
                {
                    name = variable.name,
                    dataType = type,
                    serializedValue = serializedValue,
                    description = variable.description ?? string.Empty
                });
            }
        }

        return exported;
    }

    public void RestoreVariables(List<DecisionVariableSaveData> savedVariables)
    {
        _decisionData.Clear();
        if (savedVariables == null) return;

        for (int i = 0; i < savedVariables.Count; i++)
        {
            DecisionVariableSaveData entry = savedVariables[i];
            if (string.IsNullOrEmpty(entry.name)) continue;

            object parsedValue = null;
            switch (entry.dataType)
            {
                case DataType.Integer:
                    if (int.TryParse(entry.serializedValue, out int intVal)) parsedValue = intVal;
                    break;
                case DataType.Float:
                    if (float.TryParse(entry.serializedValue, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float floatVal))
                        parsedValue = floatVal;
                    break;
                case DataType.Boolean:
                    if (bool.TryParse(entry.serializedValue, out bool boolVal)) parsedValue = boolVal;
                    break;
                case DataType.String:
                case DataType.Custom:
                    parsedValue = entry.serializedValue ?? string.Empty;
                    break;
            }

            if (parsedValue != null)
            {
                AddVariable(entry.dataType, new DecisionVariable(entry.name, parsedValue, entry.description));
            }
        }
    }

}
