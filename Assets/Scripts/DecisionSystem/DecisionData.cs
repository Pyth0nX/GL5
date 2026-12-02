using System;
using UnityEngine;

public enum DataType
{
    Integer,
    Float,
    String,
    Boolean,
    Custom
}

[Serializable]
public struct DecisionVariable
{
    public string name;

    public string description;

    [NonSerialized]
    public object value;

    public DecisionVariable(string name, object value, string description = "")
    {
        this.name = name;
        this.description = description;
        this.value = value;
    }
}
