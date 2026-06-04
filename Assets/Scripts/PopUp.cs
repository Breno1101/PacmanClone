using UnityEngine;

public class TutorialPopup : MonoBehaviour
{
    public GameObject popup;
    public GameObject blur;

    void Start()
    {
        if (gameObject.name != "TutorialPopUp")
            return;

        if (TutorialState.skipTutorial)
        {
            popup.SetActive(false);
            SetBlurActive(false);
            Time.timeScale = 1f;
            TutorialState.skipTutorial = false;
            return;
        }

        popup.SetActive(true);
        SetBlurActive(true);
        Time.timeScale = 0f;
    }

    public void ClosePopup()
    {
        popup.SetActive(false);
        SetBlurActive(false);
        Time.timeScale = 1f;
    }

    public void ShowOverlay()
    {
        if (blur != null)
            blur.SetActive(true);
    }

    void SetBlurActive(bool active)
    {
        if (blur != null)
            blur.SetActive(active);
    }
}
