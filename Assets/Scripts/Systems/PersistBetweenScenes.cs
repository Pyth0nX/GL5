using UnityEngine;

public class PersistBetweenScenes : MonoBehaviour
{
    private void Awake()
    {
        if (transform.parent != null)
        {
            Debug.LogWarning($"[PersistBetweenScenes] {gameObject.name} has a parent! DontDestroyOnLoad only works on root objects. Unparenting it now.");
            transform.SetParent(null);
        }

        DontDestroyOnLoad(gameObject);
    }
}
