using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonSFX : MonoBehaviour
{
    public enum SfxType { Accept, Cancel, Select, PopUp }

    [SerializeField] private SfxType type = SfxType.Accept;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(PlaySound);
    }

    private void PlaySound()
    {
        if (AudioManager.Instance == null) return;

        switch (type)
        {
            case SfxType.Accept: AudioManager.Instance.PlayAccept(); break;
            case SfxType.Cancel: AudioManager.Instance.PlayCancel(); break;
            case SfxType.Select: AudioManager.Instance.PlaySelect(); break;
            case SfxType.PopUp:  AudioManager.Instance.PlayPopUp();  break;
        }
    }
}