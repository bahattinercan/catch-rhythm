using UnityEngine;

public class PausePanel : MonoBehaviour
{
    private GameObject pauseButton;
    private GameObject pausePanel;

    private void Start()
    {
        foreach (Transform child in transform)
        {
            if (child.name == "panel")
                pausePanel = child.gameObject;
            else if (child.name == "pauseButton")
                pauseButton = child.gameObject;
        }
        pausePanel.SetActive(false);
        GameManager.instance.OnGameFinished += GameManager_OnGameFinished;

        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas != null && canvas.GetComponentInChildren<SettingsModalUI>() == null)
        {
            canvas.gameObject.AddComponent<SettingsModalUI>();
        }
    }

    public void OpenSettings()
    {
        SoundFeedback.Instance?.PlayUIClick();
        SettingsModalUI.Instance?.Open();
    }

    private void GameManager_OnGameFinished(int obj)
    {
        Hide();
    }

    public void Pause()
    {
        SoundFeedback.Instance?.PlayUIClick();
        GameManager.instance.PauseGame();
        pauseButton.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void Resume()
    {
        SoundFeedback.Instance?.PlayUIClick();
        GameManager.instance.ResumeGame();
        pauseButton.SetActive(true);
        pausePanel.SetActive(false);
    }

    private void Hide()
    {
        pauseButton.SetActive(false);
        pausePanel.SetActive(false);
    }
}