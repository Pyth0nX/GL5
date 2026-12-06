using UnityEngine;
using UnityEngine.SceneManagement;

public class QuitGame : MonoBehaviour
{
    public void Quit()
    {
        if (SaveManager.HasInstance)
        {
            SaveManager.Instance.TryAutoSaveBeforeQuit();
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        string activeScene = SceneManager.GetActiveScene().name;
        if (!string.Equals(activeScene, GameScenes.MainMenu, System.StringComparison.OrdinalIgnoreCase))
        {
            Time.timeScale = 1f;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UnlockMouse();
                UIManager.Instance.ChangeState((int)UIState.MAIN_MENU);
            }
            SceneManager.LoadScene(GameScenes.MainMenu);
        }
#else
        Application.Quit();
#endif
    }
}
