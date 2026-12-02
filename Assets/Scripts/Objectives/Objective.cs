using System;
using UnityEngine;
using System.Collections.Generic;

[Serializable]
public class Objective
{
    [SerializeField]
    private int id;
    [SerializeField]
    private int nextObjectiveId = -1;
    [SerializeField]
    private string description;
    [SerializeField]
    private bool isActive = true;
    [SerializeField]
    private int targetCount;
    [SerializeField]
    private string eventToListen;
    [SerializeField]
    private string eventToActivate;
    [SerializeField]
    private string eventOnComplete;

    public bool IsActive() { return isActive; }

    public bool Activate() { return isActive = true; }

    public void SetActiveState(bool active) { isActive = active; }

    public int Id() { return id; }
    public int NextObjective() { return nextObjectiveId; }
    public int TargetCount() { return targetCount; }
    public void SetTargetCount(int count) { targetCount = Mathf.Max(1, count); }
    public string Description() { return description; }
    public string EventToListen() { return eventToListen; }
    public string EventToActivate() { return eventToActivate; }
    public string EventOnComplete() { return eventOnComplete; }
}

[Serializable]
public class ObjectiveListWrapper
{
    public List<Objective> objectives;
}
