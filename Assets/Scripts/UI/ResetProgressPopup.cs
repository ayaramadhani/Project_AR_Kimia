
using UnityEngine;

public class ResetProgressPopup : MonoBehaviour
{
    [Header("Popup Settings")]
    [SerializeField] private GameObject popupPanel;

    public void ShowPopup()
    {
        popupPanel.SetActive(true);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPopUp();
    }

    public void HidePopup()
    {
        popupPanel.SetActive(false);
    }

    public void ConfirmResetProgress()
    {
        ProgressSaveManager.ResetAllProgress();

        if (ARKimia.Gameplay.ElementCombinationManager.Instance != null)
        ARKimia.Gameplay.ElementCombinationManager.Instance.ReloadProgressFromSave();

        popupPanel.SetActive(false);

        Debug.Log("Progress berhasil di-reset.");
    }
}
