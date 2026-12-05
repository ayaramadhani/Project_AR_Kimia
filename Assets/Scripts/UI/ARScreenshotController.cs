
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ARScreenshotController : MonoBehaviour
{
    private const float ReferenceStageWidth = 1920f;
    private const float ReferenceStageHeight = 1080f;

    [Header("UI yang Disembunyikan Saat Screenshot")]
    [SerializeField] private GameObject[] uiToHide;

    [Header("UI References")]
    [SerializeField] private GameObject leftSidebar;
    [SerializeField] private GameObject[] additionalHudRoots;

    [Header("Screenshot Preview")]
    [SerializeField] private GameObject screenshotPanel;
    [SerializeField] private RectTransform screenshotStage;
    [SerializeField] private RawImage screenshotPreview;
    [SerializeField] private AspectRatioFitter aspectRatioFitter;

    [Header("Kamera AR")]
    [SerializeField] private Camera arCamera;

    [Header("UI yang Disembunyikan Selama Panel Screenshot Terbuka")]
    [SerializeField] private GameObject[] uiHiddenWhilePanelOpen;

    [Header("Save Notification Toast")]
    [SerializeField] private GameObject saveToastRoot;
    [SerializeField] private TMP_Text saveToastText;
    [SerializeField] private float saveToastDuration = 2.5f;

    private Texture2D currentScreenshot;
    private bool isCapturing = false;

    private bool[] panelHiddenStates;
    private bool isPanelUIHidden = false;

    private float saveToastTimer = 0f;
    private volatile string pendingToastMessage;

    private int lastScreenWidth = -1;
    private int lastScreenHeight = -1;

    public GameObject ScreenshotPanel => screenshotPanel;
    public RectTransform ScreenshotStage => screenshotStage;
    public GameObject SaveToastRoot => saveToastRoot;
    public TMP_Text SaveToastText => saveToastText;

    // =====================================
    // KONFIGURASI REFERENSI
    // =====================================

    public void ConfigureReferences(
        GameObject sidebar,
        GameObject[] extraHudRoots,
        GameObject panel,
        RawImage preview,
        AspectRatioFitter fitter,
        RectTransform stage = null,
        GameObject toastRoot = null,
        TMP_Text toastText = null)
    {
        leftSidebar = sidebar;
        additionalHudRoots = extraHudRoots;
        screenshotPanel = panel;
        screenshotPreview = preview;
        aspectRatioFitter = fitter;
        screenshotStage = stage;
        saveToastRoot = toastRoot;
        saveToastText = toastText;
    }

    // =====================================
    // UPDATE
    // =====================================

    private void Update()
    {
        if (!string.IsNullOrEmpty(pendingToastMessage))
        {
            string msg = pendingToastMessage;
            pendingToastMessage = null;

            ApplyToastImmediate(msg);
        }

        if (saveToastRoot != null && saveToastRoot.activeSelf)
        {
            saveToastTimer -= Time.unscaledDeltaTime;

            if (saveToastTimer <= 0f)
                HideSaveToastImmediate();
        }
    }

    private void LateUpdate()
    {
        if (screenshotPanel != null &&
            screenshotPanel.activeInHierarchy &&
            (Screen.width != lastScreenWidth ||
             Screen.height != lastScreenHeight))
        {
            FitStageToViewport();
        }
    }

    // =====================================
    // MENYESUAIKAN UKURAN SCREENSHOT STAGE
    // =====================================

    public void FitStageToViewport()
    {
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        if (screenshotStage == null)
            return;

        RectTransform parentRt =
            screenshotStage.parent as RectTransform;

        if (parentRt == null ||
            parentRt.rect.width <= 0f ||
            parentRt.rect.height <= 0f)
            return;

        float scale = Mathf.Min(
            parentRt.rect.width / ReferenceStageWidth,
            parentRt.rect.height / ReferenceStageHeight
        );

        if (scale <= 0f)
            return;

        screenshotStage.localScale =
            new Vector3(scale, scale, 1f);
    }

    // =====================================
    // SAVE NOTIFICATION TOAST
    // =====================================

    public void ShowSaveToast(string message)
    {
        if (string.IsNullOrEmpty(message))
            return;

        // Diproses pada Update jika dipanggil dari thread callback native.
        pendingToastMessage = message;
        try
        {
            ApplyToastImmediate(message);
            pendingToastMessage = null;
        }
        catch
        {
        }
    }

    public void HideSaveToastImmediate()
    {
        pendingToastMessage = null;
        saveToastTimer = 0f;

        if (saveToastRoot != null)
            saveToastRoot.SetActive(false);
    }

    private void ApplyToastImmediate(string message)
    {
        if (saveToastText != null)
            saveToastText.text = message;

        if (saveToastRoot != null)
        {
            saveToastTimer = saveToastDuration;
            saveToastRoot.SetActive(true);
        }

        if (AudioManager.Instance != null)
        {
            if (message.StartsWith("Gagal")) AudioManager.Instance.PlayCancel();
            else AudioManager.Instance.PlayAccept();
        }
    }

    // =====================================
    // 1. MENGAMBIL SCREENSHOT
    // =====================================

    public void TakeScreenshot()
    {
        if (!isActiveAndEnabled)
        {
            Debug.LogError(
                "ARScreenshotController harus berada pada GameObject aktif."
            );
            return;
        }

        if (isCapturing)
            return;

        if (screenshotPanel == null)
        {
            Debug.LogError("Screenshot Panel belum diatur!");
            return;
        }

        if (screenshotPreview == null)
        {
            Debug.LogError("Screenshot Preview belum diatur!");
            return;
        }

        if (arCamera == null)
        {
            Debug.LogError("AR Camera belum diatur!");
            return;
        }

        HideSaveToastImmediate();

        StartCoroutine(CaptureARScreen());
    }

    private IEnumerator CaptureARScreen()
    {
        isCapturing = true;

        Texture2D newScreenshot = null;

        Dictionary<GameObject, bool> previousStates =
            new Dictionary<GameObject, bool>();

        RenderTexture rt = null;
        RenderTexture previousTarget = null;
        RenderTexture previousActive = null;

        try
        {
            // Sembunyikan UI yang tidak boleh masuk screenshot.

            if (uiToHide != null)
            {
                foreach (GameObject ui in uiToHide)
                    HideAndRemember(ui, previousStates);
            }

            HideAndRemember(leftSidebar, previousStates);

            if (additionalHudRoots != null)
            {
                foreach (GameObject hud in additionalHudRoots)
                    HideAndRemember(hud, previousStates);
            }

            HideAndRemember(screenshotPanel, previousStates);

            Canvas.ForceUpdateCanvases();

            // Tunggu sampai UI selesai diperbarui.

            yield return new WaitForEndOfFrame();

            int width = Screen.width;
            int height = Screen.height;

            if (width <= 0 || height <= 0)
            {
                Debug.LogError("Resolusi layar tidak valid!");
                yield break;
            }

            // Buat RenderTexture sementara.

            rt = new RenderTexture(
                width,
                height,
                24,
                RenderTextureFormat.ARGB32
            );

            previousTarget = arCamera.targetTexture;
            previousActive = RenderTexture.active;

            // Render khusus dari AR Camera.

            arCamera.targetTexture = rt;
            arCamera.Render();

            RenderTexture.active = rt;

            newScreenshot = new Texture2D(
                width,
                height,
                TextureFormat.RGB24,
                false
            );

            newScreenshot.ReadPixels(
                new Rect(0, 0, width, height),
                0,
                0
            );

            newScreenshot.Apply();

            Debug.Log("Screenshot berhasil dibuat.");
            Debug.Log("Resolusi: " + width + " x " + height);
        }
        finally
        {
            // Kembalikan target kamera.

            if (arCamera != null)
                arCamera.targetTexture = previousTarget;

            RenderTexture.active = previousActive;

            // Hapus RenderTexture sementara.

            if (rt != null)
            {
                rt.Release();
                Destroy(rt);
            }

            // Kembalikan UI ke kondisi sebelumnya.

            RestoreCaptureUI(previousStates);

            isCapturing = false;
        }

        // Periksa hasil screenshot.

        if (newScreenshot == null)
        {
            Debug.LogError("Screenshot gagal diambil!");
            yield break;
        }

        if (newScreenshot.width <= 0 ||
            newScreenshot.height <= 0)
        {
            Debug.LogError("Resolusi screenshot tidak valid!");
            Destroy(newScreenshot);
            yield break;
        }

        // Hapus screenshot sebelumnya.

        if (currentScreenshot != null)
            Destroy(currentScreenshot);

        currentScreenshot = newScreenshot;

        // =====================================
        // 2. MENAMPILKAN SCREENSHOT PREVIEW
        // =====================================

        screenshotPanel.SetActive(true);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPopUp();

        HideUIWhilePanelOpen();

        Canvas.ForceUpdateCanvases();

        screenshotPreview.gameObject.SetActive(true);
        screenshotPreview.enabled = true;
        screenshotPreview.color = Color.white;
        screenshotPreview.texture = currentScreenshot;

        // Sesuaikan rasio gambar.

        if (aspectRatioFitter != null)
        {
            aspectRatioFitter.aspectMode =
                AspectRatioFitter.AspectMode.FitInParent;

            aspectRatioFitter.aspectRatio =
                (float)currentScreenshot.width /
                currentScreenshot.height;
        }

        FitStageToViewport();

        screenshotPreview.SetAllDirty();
        Canvas.ForceUpdateCanvases();

        Debug.Log("Screenshot Preview berhasil ditampilkan.");
    }

    // =====================================
    // HELPER: MENYEMBUNYIKAN UI
    // =====================================

    private void HideAndRemember(
        GameObject ui,
        Dictionary<GameObject, bool> previousStates)
    {
        if (ui == null || previousStates.ContainsKey(ui))
            return;

        previousStates.Add(ui, ui.activeSelf);
        ui.SetActive(false);
    }

    // =====================================
    // HELPER: MENGEMBALIKAN UI
    // =====================================

    private void RestoreCaptureUI(
        Dictionary<GameObject, bool> previousStates)
    {
        foreach (KeyValuePair<GameObject, bool> item in previousStates)
        {
            if (item.Key != null)
                item.Key.SetActive(item.Value);
        }
    }

    // =====================================
    // 3. UI SELAMA PANEL SCREENSHOT TERBUKA
    // =====================================

    private void HideUIWhilePanelOpen()
    {
        if (isPanelUIHidden ||
            uiHiddenWhilePanelOpen == null)
            return;

        panelHiddenStates =
            new bool[uiHiddenWhilePanelOpen.Length];

        for (int i = 0; i < uiHiddenWhilePanelOpen.Length; i++)
        {
            GameObject ui = uiHiddenWhilePanelOpen[i];

            if (ui != null)
            {
                panelHiddenStates[i] = ui.activeSelf;
                ui.SetActive(false);
            }
        }

        isPanelUIHidden = true;
    }

    private void RestoreUIAfterPanelClosed()
    {
        if (!isPanelUIHidden ||
            uiHiddenWhilePanelOpen == null)
            return;

        for (int i = 0; i < uiHiddenWhilePanelOpen.Length; i++)
        {
            GameObject ui = uiHiddenWhilePanelOpen[i];

            if (ui != null &&
                panelHiddenStates != null &&
                i < panelHiddenStates.Length)
            {
                ui.SetActive(panelHiddenStates[i]);
            }
        }

        isPanelUIHidden = false;
    }

    // =====================================
    // 4. DOWNLOAD SCREENSHOT
    // =====================================

    public void DownloadScreenshot()
    {
        if (currentScreenshot == null)
        {
            Debug.LogWarning("Belum ada screenshot.");
            return;
        }

        string fileName = "AR_Kimia_" +
            DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";

        byte[] imageBytes = currentScreenshot.EncodeToPNG();

#if UNITY_EDITOR

        string folderPath = Path.Combine(
            Application.dataPath,
            "../ScreenshotTest"
        );

        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        string filePath = Path.Combine(folderPath, fileName);

        File.WriteAllBytes(filePath, imageBytes);

        Debug.Log("Screenshot tersimpan di: " + filePath);

        ShowSaveToast("Screenshot berhasil disimpan!");

#elif UNITY_ANDROID || UNITY_IOS

        NativeGallery.SaveImageToGallery(
            imageBytes,
            "AR_Kimia",
            fileName,
            (success, path) =>
            {
                if (success)
                {
                    Debug.Log("Berhasil disimpan: " + path);
                    ShowSaveToast("Screenshot berhasil disimpan ke galeri!");
                }
                else
                {
                    Debug.LogError("Gagal menyimpan screenshot.");
                    ShowSaveToast("Gagal menyimpan screenshot.");
                }
            }
        );

#else

        string folderPath = Path.Combine(
            Application.persistentDataPath,
            "Screenshots"
        );

        if (!Directory.Exists(folderPath))
            Directory.CreateDirectory(folderPath);

        string filePath = Path.Combine(folderPath, fileName);

        File.WriteAllBytes(filePath, imageBytes);

        Debug.Log("Screenshot tersimpan di: " + filePath);

        ShowSaveToast("Screenshot berhasil disimpan!");

#endif
    }

    // =====================================
    // 5. SHARE SCREENSHOT
    // =====================================

    public void ShareScreenshot()
    {
        if (currentScreenshot == null)
        {
            Debug.LogWarning(
                "Belum ada screenshot untuk dibagikan."
            );
            return;
        }

        byte[] imageBytes = currentScreenshot.EncodeToPNG();

        string fileName = "AR_Kimia_" +
            DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png";

        string filePath = Path.Combine(
            Application.temporaryCachePath,
            fileName
        );

        File.WriteAllBytes(filePath, imageBytes);

#if UNITY_ANDROID || UNITY_IOS

        new NativeShare()
            .AddFile(filePath)
            .SetSubject("Screenshot AR Kimia")
            .SetText("Lihat hasil eksplorasi AR Kimia saya!")
            .Share();

#else

        Debug.LogWarning(
            "Fitur share hanya dikonfigurasi untuk Android dan iOS."
        );

#endif
    }

    // =====================================
    // 6. KEMBALI KE AR CAMERA
    // =====================================

    public void CloseScreenshotPanel()
    {
        if (screenshotPanel != null)
            screenshotPanel.SetActive(false);

        RestoreUIAfterPanelClosed();

        Debug.Log("Kembali ke halaman AR Camera.");
    }

    // =====================================
    // 7. MEMBERSIHKAN MEMORI
    // =====================================

    private void OnDestroy()
    {
        RestoreUIAfterPanelClosed();

        HideSaveToastImmediate();

        if (screenshotPreview != null)
            screenshotPreview.texture = null;

        if (currentScreenshot != null)
        {
            Destroy(currentScreenshot);
            currentScreenshot = null;
        }
    }
}
