
using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitConfirmation : MonoBehaviour
{
    [Header("Popup Settings")]
    [SerializeField] private GameObject popupPanel;

    public GameObject PopupPanel => popupPanel;
    public bool IsPopupOpen => popupPanel != null && popupPanel.activeSelf;

    public event System.Action OnPopupOpened;
    public event System.Action OnPopupClosed;
    public event System.Action OnExitConfirmed;

    public void ConfigureReferences(GameObject panel)
    {
        popupPanel = panel;
    }

    // Menampilkan popup konfirmasi
   public void ShowPopup()
    {
        if (popupPanel != null)
            popupPanel.SetActive(true);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPopUp();

        OnPopupOpened?.Invoke();
        
    }

    // Menutup popup ketika pengguna memilih Tidak
    public void HidePopup()
    {
        if (popupPanel != null)
            popupPanel.SetActive(false);

        OnPopupClosed?.Invoke();
    }

    // Kembali ke MainMenu ketika pengguna memilih Ya
    public void ConfirmExit()
    {
        OnExitConfirmed?.Invoke();

        Debug.Log("Pengguna memilih kembali ke MainMenu.");

        SceneManager.LoadScene("MainMenu");
    }
}
