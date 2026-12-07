using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ARKimia.Data;
using ARKimia.Gameplay;
using ARKimia.Quiz;
using ARKimia.Tracking;
using ARKimia.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Vuforia;

namespace ARKimia.Tests.BlackBox
{
    public abstract class BlackBoxTestBase
    {
        protected const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        protected const string GameModeScenePath = "Assets/Scenes/GameMode.unity";
        protected const string ARScenePath = "Assets/Scenes/ARScene.unity";
        protected const string QuizScenePath = "Assets/Scenes/QuizScene.unity";

        protected const string ProgressPrefsKey = "AR_KIMIA_PROGRESS_V1";
        protected const string MusicPrefsKey = "MusicVolume";
        protected const string SoundPrefsKey = "SoundVolume";

        private bool hadProgress;
        private string prevProgress;
        private bool hadMusic;
        private float prevMusic;
        private bool hadSound;
        private float prevSound;

        [SetUp]
        public void BaseSetUp()
        {
            hadProgress = PlayerPrefs.HasKey(ProgressPrefsKey);
            prevProgress = hadProgress ? PlayerPrefs.GetString(ProgressPrefsKey, string.Empty) : string.Empty;
            hadMusic = PlayerPrefs.HasKey(MusicPrefsKey);
            prevMusic = PlayerPrefs.GetFloat(MusicPrefsKey, 100f);
            hadSound = PlayerPrefs.HasKey(SoundPrefsKey);
            prevSound = PlayerPrefs.GetFloat(SoundPrefsKey, 100f);
        }

        [TearDown]
        public void BaseTearDown()
        {
            ProgressSaveManager.ResetAllProgress();
            if (hadProgress)
                PlayerPrefs.SetString(ProgressPrefsKey, prevProgress);

            if (hadMusic)
                PlayerPrefs.SetFloat(MusicPrefsKey, prevMusic);
            else
                PlayerPrefs.DeleteKey(MusicPrefsKey);

            if (hadSound)
                PlayerPrefs.SetFloat(SoundPrefsKey, prevSound);
            else
                PlayerPrefs.DeleteKey(SoundPrefsKey);

            PlayerPrefs.Save();
        }

        protected static void OpenSceneClean(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        }

        protected static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"Method '{methodName}' not found on {target.GetType().Name}.");
            method.Invoke(target, args);
        }

        protected static T InvokePrivate<T>(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"Method '{methodName}' not found on {target.GetType().Name}.");
            return (T)method.Invoke(target, args);
        }

        protected static int CountPersistentBindings(UnityEngine.Object targetObj, string methodName)
        {
            int count = 0;
            Button[] buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                int persistentCount = btn.onClick.GetPersistentEventCount();
                for (int p = 0; p < persistentCount; p++)
                {
                    if (btn.onClick.GetPersistentTarget(p) == targetObj &&
                        btn.onClick.GetPersistentMethodName(p) == methodName)
                    {
                        count++;
                    }
                }
            }
            return count;
        }
    }

    [TestFixture]
    public class Modul1_MainMenuAudioPengaturan : BlackBoxTestBase
    {
        [Test]
        public void BB01_AudioManagerDanMainMixerTerhubungLengkap()
        {
            OpenSceneClean(MainMenuScenePath);
            AudioManager am = UnityEngine.Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            Assert.IsNotNull(am, "AudioManager tidak ditemukan di MainMenu.");

            var so = new SerializedObject(am);
            Assert.IsNotNull(so.FindProperty("musicSource").objectReferenceValue, "musicSource kosong.");
            Assert.IsNotNull(so.FindProperty("sfxSource").objectReferenceValue, "sfxSource kosong.");

            AudioMixer mixer = so.FindProperty("mixer").objectReferenceValue as AudioMixer;
            Assert.IsNotNull(mixer, "MainMixer tidak terpasang pada AudioManager.");
            Assert.IsTrue(mixer.GetFloat("MusicVolume", out _), "Parameter MusicVolume tidak terekspos.");
            Assert.IsTrue(mixer.GetFloat("SFXVolume", out _), "Parameter SFXVolume tidak terekspos.");

            Assert.AreEqual("Main menu", so.FindProperty("musicMainMenu").objectReferenceValue?.name);
            Assert.AreEqual("AR", so.FindProperty("musicARScene").objectReferenceValue?.name);
            Assert.AreEqual("Quiz", so.FindProperty("musicQuizScene").objectReferenceValue?.name);

            Assert.AreEqual("Accept-button", so.FindProperty("sfxAccept").objectReferenceValue?.name);
            Assert.AreEqual("Cancel-button", so.FindProperty("sfxCancel").objectReferenceValue?.name);
            Assert.AreEqual("Drag-object", so.FindProperty("sfxDrag").objectReferenceValue?.name);
            Assert.AreEqual("Drop-object", so.FindProperty("sfxDrop").objectReferenceValue?.name);
            Assert.AreEqual("Gabungkan", so.FindProperty("sfxGabungkan").objectReferenceValue?.name);
            Assert.AreEqual("Pop-up", so.FindProperty("sfxPopUp").objectReferenceValue?.name);
            Assert.AreEqual("Select", so.FindProperty("sfxSelect").objectReferenceValue?.name);
        }

        [Test]
        public void BB02_TombolMulaiTerikatKePlayGame()
        {
            OpenSceneClean(MainMenuScenePath);
            MainMenuController ctrl = UnityEngine.Object.FindAnyObjectByType<MainMenuController>(FindObjectsInactive.Include);
            Assert.IsNotNull(ctrl, "MainMenuController tidak ditemukan.");
            Assert.AreEqual(1, CountPersistentBindings(ctrl, "PlayGame"), "Binding tombol PlayGame harus tepat 1.");
        }

        [Test]
        public void BB03_PopupPengaturanBukaDanTutup()
        {
            OpenSceneClean(MainMenuScenePath);
            SettingsController settings = UnityEngine.Object.FindAnyObjectByType<SettingsController>(FindObjectsInactive.Include);
            Assert.IsNotNull(settings, "SettingsController tidak ditemukan.");

            InvokePrivate(settings, "Start");
            Assert.IsFalse(settings.settingsPanel.activeSelf);

            settings.OpenSettings();
            Assert.IsTrue(settings.settingsPanel.activeSelf, "Panel pengaturan harus aktif saat dibuka.");
            if (settings.settingsBackdrop != null)
                Assert.IsTrue(settings.settingsBackdrop.activeSelf, "Dim backdrop harus aktif saat dibuka.");

            settings.CloseSettings();
            Assert.IsFalse(settings.settingsPanel.activeSelf, "Panel pengaturan harus nonaktif saat ditutup.");
            if (settings.settingsBackdrop != null)
                Assert.IsFalse(settings.settingsBackdrop.activeSelf, "Dim backdrop harus nonaktif saat ditutup.");
        }

        [Test]
        public void BB04_SliderVolumeMusikDanKurvaDesibel()
        {
            OpenSceneClean(MainMenuScenePath);
            SettingsController settings = UnityEngine.Object.FindAnyObjectByType<SettingsController>(FindObjectsInactive.Include);
            AudioManager am = UnityEngine.Object.FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            Assert.IsNotNull(settings);
            Assert.IsNotNull(am);

            InvokePrivate(settings, "Start");
            settings.OpenSettings();
            settings.UpdateMusicValue(42f);

            Assert.AreEqual("42", settings.musicValueText.text);
            Assert.AreEqual(42f, PlayerPrefs.GetFloat(MusicPrefsKey, -1f), 0.01f);

            Assert.AreEqual(0f, InvokePrivate<float>(am, "ToDecibel", 1f), 0.01f);
            Assert.AreEqual(-6.0206f, InvokePrivate<float>(am, "ToDecibel", 0.5f), 0.02f);
            Assert.AreEqual(-80f, InvokePrivate<float>(am, "ToDecibel", 0f), 0.01f);
        }

        [Test]
        public void BB05_SliderVolumeSfxTersimpan()
        {
            OpenSceneClean(MainMenuScenePath);
            SettingsController settings = UnityEngine.Object.FindAnyObjectByType<SettingsController>(FindObjectsInactive.Include);
            Assert.IsNotNull(settings);

            InvokePrivate(settings, "Start");
            settings.OpenSettings();
            settings.UpdateSoundValue(73f);

            Assert.AreEqual("73", settings.soundValueText.text);
            Assert.AreEqual(73f, PlayerPrefs.GetFloat(SoundPrefsKey, -1f), 0.01f);
        }

        [Test]
        public void BB06_PopupResetProgressMenghapusDataKimiaTanpaAudio()
        {
            OpenSceneClean(MainMenuScenePath);
            ResetProgressPopup resetPopup = UnityEngine.Object.FindAnyObjectByType<ResetProgressPopup>(FindObjectsInactive.Include);
            Assert.IsNotNull(resetPopup, "ResetProgressPopup tidak ditemukan.");

            var so = new SerializedObject(resetPopup);
            GameObject popupPanel = so.FindProperty("popupPanel").objectReferenceValue as GameObject;
            Assert.IsNotNull(popupPanel, "popupPanel pada ResetProgressPopup kosong.");

            ProgressSaveManager.ResetAllProgress();
            ProgressSaveManager.MarkElementDiscovered("H");
            ProgressSaveManager.MarkCompoundDiscovered("H2O");
            ProgressSaveManager.TryUpdateQuizHighScore(85);
            PlayerPrefs.SetFloat(MusicPrefsKey, 42f);
            PlayerPrefs.SetFloat(SoundPrefsKey, 73f);
            PlayerPrefs.Save();

            resetPopup.ShowPopup();
            Assert.IsTrue(popupPanel.activeSelf, "Pop-up konfirmasi reset harus tampil.");

            resetPopup.ConfirmResetProgress();
            Assert.IsFalse(popupPanel.activeSelf, "Pop-up konfirmasi reset harus tertutup setelah konfirmasi.");
            Assert.AreEqual(0, ProgressSaveManager.GetDiscoveredElements().Count);
            Assert.AreEqual(0, ProgressSaveManager.GetDiscoveredCompounds().Count);
            Assert.AreEqual(0, ProgressSaveManager.GetQuizHighScore());
            Assert.AreEqual(42f, PlayerPrefs.GetFloat(MusicPrefsKey, -1f), 0.01f);
            Assert.AreEqual(73f, PlayerPrefs.GetFloat(SoundPrefsKey, -1f), 0.01f);
        }

        [Test]
        public void BB07_PopupKonfirmasiKeluarAplikasiTerikat()
        {
            OpenSceneClean(MainMenuScenePath);
            MainMenuController ctrl = UnityEngine.Object.FindAnyObjectByType<MainMenuController>(FindObjectsInactive.Include);
            Assert.IsNotNull(ctrl);

            Assert.GreaterOrEqual(CountPersistentBindings(ctrl, "ShowExitPopup"), 1);
            Assert.GreaterOrEqual(CountPersistentBindings(ctrl, "CancelExit"), 1);
            Assert.GreaterOrEqual(CountPersistentBindings(ctrl, "ExitGame"), 1);
        }

        [Test]
        public void BB08_KonsistensiButtonSfxDiMainMenu()
        {
            OpenSceneClean(MainMenuScenePath);
            ButtonSFX[] sfxButtons = UnityEngine.Object.FindObjectsByType<ButtonSFX>(FindObjectsInactive.Include);
            Assert.GreaterOrEqual(sfxButtons.Length, 9, "Minimal 9 komponen ButtonSFX aktif di MainMenu.");
            for (int i = 0; i < sfxButtons.Length; i++)
            {
                Assert.IsNotNull(sfxButtons[i].GetComponent<Button>(), $"ButtonSFX '{sfxButtons[i].name}' tidak memiliki komponen Button.");
            }
        }
    }

    [TestFixture]
    public class Modul2_GameModeEnsiklopedia : BlackBoxTestBase
    {
        [Test]
        public void BB09_NavigasiTombolPemilihanModeDanSfx()
        {
            OpenSceneClean(GameModeScenePath);
            GameModeController ctrl = UnityEngine.Object.FindAnyObjectByType<GameModeController>(FindObjectsInactive.Include);
            Assert.IsNotNull(ctrl, "GameModeController tidak ditemukan.");

            Assert.GreaterOrEqual(CountPersistentBindings(ctrl, "OpenAR"), 1);
            Assert.GreaterOrEqual(CountPersistentBindings(ctrl, "OpenQuiz"), 1);
            Assert.GreaterOrEqual(CountPersistentBindings(ctrl, "OpenEncyclopedia"), 1);
            Assert.GreaterOrEqual(CountPersistentBindings(ctrl, "BackToMainMenu"), 1);

            ButtonSFX[] sfxButtons = UnityEngine.Object.FindObjectsByType<ButtonSFX>(FindObjectsInactive.Include);
            Assert.GreaterOrEqual(sfxButtons.Length, 4);
            for (int i = 0; i < sfxButtons.Length; i++)
            {
                Assert.IsNotNull(sfxButtons[i].GetComponent<Button>());
            }
        }

        [Test]
        public void BB10_BukaEnsiklopediaMandiriDiGameMode()
        {
            OpenSceneClean(GameModeScenePath);
            EncyclopediaBookUI bookUi = UnityEngine.Object.FindAnyObjectByType<EncyclopediaBookUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(bookUi);

            InvokePrivate(bookUi, "Awake");
            InvokePrivate(bookUi, "OnEnable");
            bookUi.Open(EncyclopediaBookUI.BookTab.Index);

            Assert.IsTrue(bookUi.PanelRoot.activeSelf);
            Assert.AreEqual(EncyclopediaBookUI.BookTab.Index, bookUi.CurrentTab);
            Assert.AreEqual(15, bookUi.SpawnedSlots.Count);
        }

        [Test]
        public void BB11_StatusTerkunciVsTerbukaPadaEnsiklopedia()
        {
            ProgressSaveManager.ResetAllProgress();
            OpenSceneClean(GameModeScenePath);
            EncyclopediaBookUI bookUi = UnityEngine.Object.FindAnyObjectByType<EncyclopediaBookUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(bookUi);

            InvokePrivate(bookUi, "Awake");
            InvokePrivate(bookUi, "OnEnable");
            bookUi.Open(EncyclopediaBookUI.BookTab.Index);

            Assert.IsFalse(bookUi.SpawnedSlots[0].IsUnlocked);
            Assert.AreEqual("???", bookUi.SpawnedSlots[0].LabelText.text);
            bookUi.SpawnedSlots[0].SlotButton.onClick.Invoke();
            Assert.IsNull(bookUi.SelectedSlot);
            Assert.IsFalse(bookUi.RightDetailRoot.activeSelf);

            ProgressSaveManager.MarkCompoundDiscovered("H2O");
            bookUi.RefreshIndexSlotStates();

            EncyclopediaBookSlotUI slotH2O = null;
            EncyclopediaBookSlotUI slotFe = null;
            for (int i = 0; i < bookUi.SpawnedSlots.Count; i++)
            {
                if (bookUi.SpawnedSlots[i].EntryKey == "H2O") slotH2O = bookUi.SpawnedSlots[i];
                if (bookUi.SpawnedSlots[i].EntryKey == "Fe") slotFe = bookUi.SpawnedSlots[i];
            }

            Assert.IsNotNull(slotH2O);
            Assert.IsTrue(slotH2O.IsUnlocked);
            Assert.IsTrue(slotH2O.LabelText.text.Contains("<sub>2</sub>"));
            Assert.IsNotNull(slotFe);
            Assert.IsFalse(slotFe.IsUnlocked);
            Assert.AreEqual("???", slotFe.LabelText.text);

            slotH2O.SlotButton.onClick.Invoke();
            Assert.AreSame(slotH2O, bookUi.SelectedSlot);
            Assert.IsTrue(bookUi.RightDetailRoot.activeSelf);
            Assert.AreEqual("Air", bookUi.RightDetailTitleText.text);
        }

        [Test]
        public void BB12_LencanaUnreadBadgeDanPenandaanTerbaca()
        {
            ProgressSaveManager.ResetAllProgress();
            OpenSceneClean(ARScenePath);
            ElementCombinationManager manager = UnityEngine.Object.FindAnyObjectByType<ElementCombinationManager>(FindObjectsInactive.Include);
            EncyclopediaBookUI bookUi = UnityEngine.Object.FindAnyObjectByType<EncyclopediaBookUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(manager);
            Assert.IsNotNull(bookUi);

            InvokePrivate(manager, "Awake");
            InvokePrivate(manager, "OnEnable");
            InvokePrivate(bookUi, "Awake");
            InvokePrivate(bookUi, "OnEnable");
            bookUi.EnsureInitialized();

            ElementSO elemO = manager.Database.GetElementBySymbol("O");
            CompoundSO compH2O = manager.Database.GetCompoundByFormula("H2O");
            Assert.IsNotNull(elemO);
            Assert.IsNotNull(compH2O);

            manager.RegisterElementDiscovery(elemO);
            Assert.IsTrue(manager.IsElementUnread(elemO), "Unsur baru ditemukan harus berstatus unread.");
            bookUi.OpenElement(elemO);
            Assert.IsFalse(manager.IsElementUnread(elemO), "Membuka entri unsur harus menghapus status unread.");
            bookUi.Close();

            manager.RegisterCompoundDiscovery(compH2O);
            Assert.IsTrue(manager.IsCompoundUnread(compH2O), "Senyawa baru ditemukan harus berstatus unread.");
            bookUi.OpenCompound(compH2O);
            Assert.IsFalse(manager.IsCompoundUnread(compH2O), "Membuka entri senyawa harus menghapus status unread.");
            bookUi.Close();
        }

        [Test]
        public void BB13_TabGlosariumIstilahKimia()
        {
            OpenSceneClean(GameModeScenePath);
            EncyclopediaBookUI bookUi = UnityEngine.Object.FindAnyObjectByType<EncyclopediaBookUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(bookUi);

            InvokePrivate(bookUi, "Awake");
            InvokePrivate(bookUi, "OnEnable");
            bookUi.Open(EncyclopediaBookUI.BookTab.Index);
            bookUi.SetTab(EncyclopediaBookUI.BookTab.Glosarium);

            Assert.AreEqual(EncyclopediaBookUI.BookTab.Glosarium, bookUi.CurrentTab);
            Assert.AreEqual("Glosarium", bookUi.CornerRibbonText.text);
            Assert.IsNotNull(bookUi.GlossaryItemsParent.Find("Section_A"), "Header seksi alfabet Section_A harus tampil.");
            Assert.GreaterOrEqual(bookUi.SpawnedGlossaryItems.Count, 10);
            Assert.IsTrue(bookUi.RightPromptRoot.activeSelf);
            Assert.Less(Mathf.Abs(bookUi.RightScrollRect.content.anchoredPosition.y), 1f);
        }

        [Test]
        public void BB14_MenutupBukuEnsiklopedia()
        {
            OpenSceneClean(GameModeScenePath);
            EncyclopediaBookUI bookUi = UnityEngine.Object.FindAnyObjectByType<EncyclopediaBookUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(bookUi);

            InvokePrivate(bookUi, "Awake");
            InvokePrivate(bookUi, "OnEnable");
            bookUi.Open(EncyclopediaBookUI.BookTab.Index);
            Assert.IsTrue(bookUi.PanelRoot.activeSelf);

            bookUi.Close();
            Assert.IsFalse(bookUi.PanelRoot.activeSelf);
        }
    }

    [TestFixture]
    public class Modul3_ModeAR : BlackBoxTestBase
    {
        private static readonly string[] ElementSymbols = { "H", "O", "C", "N", "Na", "Cl", "S", "Mg", "Ca", "Fe" };

        private static void InitARScene(
            out ElementCombinationManager manager,
            out MixingCartUI ui,
            out Transform safeArea,
            out GameObject frame49,
            out GameObject frame52,
            out GameObject gabungRoot,
            out GameObject popupRoot)
        {
            ProgressSaveManager.ResetAllProgress();
            OpenSceneClean(ARScenePath);

            manager = UnityEngine.Object.FindAnyObjectByType<ElementCombinationManager>(FindObjectsInactive.Include);
            ui = UnityEngine.Object.FindAnyObjectByType<MixingCartUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(manager, "ElementCombinationManager tidak ditemukan di ARScene.");
            Assert.IsNotNull(ui, "MixingCartUI tidak ditemukan di ARScene.");

            InvokePrivate(manager, "Awake");
            InvokePrivate(manager, "OnEnable");
            InvokePrivate(ui, "Awake");
            InvokePrivate(ui, "OnEnable");

            safeArea = ui.transform.Find("SafeArea");
            Assert.IsNotNull(safeArea, "SafeArea missing in MixingCartCanvas.");
            frame49 = safeArea.Find("Frame49_Minimized").gameObject;
            frame52 = safeArea.Find("Frame52_Expanded").gameObject;
            gabungRoot = safeArea.Find("GabungkanRoot").gameObject;
            popupRoot = safeArea.Find("DiscoveryPopup").gameObject;
        }

        [Test]
        public void BB15_Konfigurasi10TargetKartuUnsurVuforia()
        {
            OpenSceneClean(ARScenePath);

            VuforiaConfiguration cfg = Resources.Load<VuforiaConfiguration>("VuforiaConfiguration");
            Assert.IsNotNull(cfg, "VuforiaConfiguration.asset tidak ditemukan di Resources.");
            Assert.AreEqual(4, cfg.Vuforia.MaxSimultaneousImageTargets);

            for (int i = 0; i < ElementSymbols.Length; i++)
            {
                string sym = ElementSymbols[i];
                GameObject targetGo = GameObject.Find($"ImageTarget_{sym}");
                Assert.IsNotNull(targetGo, $"ImageTarget_{sym} missing.");

                ElementTargetHandler handler = targetGo.GetComponent<ElementTargetHandler>();
                Assert.IsNotNull(handler);
                Assert.AreEqual(sym, handler.ElementData.Symbol);

                ImageTargetBehaviour itb = targetGo.GetComponent<ImageTargetBehaviour>();
                Assert.IsNotNull(itb);

                var so = new SerializedObject(itb);
                Assert.AreEqual(3, so.FindProperty("mImageTargetType").intValue, $"{sym} harus bertipe From Image (3).");
                Assert.AreEqual($"Marker_{sym}", so.FindProperty("mTrackableName").stringValue);
                Assert.AreEqual(0.1f, so.FindProperty("mWidth").floatValue, 0.001f);
                Assert.AreEqual(0.15f, so.FindProperty("mHeight").floatValue, 0.001f);

                Texture2D tex = so.FindProperty("mRuntimeTexture").objectReferenceValue as Texture2D;
                Assert.IsNotNull(tex);
                string texPath = AssetDatabase.GetAssetPath(tex);
                Assert.AreEqual($"Assets/TestMarkers/Unsur/{sym}.png", texPath);
                Assert.AreEqual(1200, tex.width);
                Assert.AreEqual(1800, tex.height);

                TextureImporter importer = AssetImporter.GetAtPath(texPath) as TextureImporter;
                Assert.IsNotNull(importer);
                Assert.IsTrue(importer.isReadable, $"{texPath} harus isReadable.");
                Assert.AreEqual(TextureImporterNPOTScale.None, importer.npotScale);
            }
        }

        [Test]
        public void BB16_PoseSmoothingMenahanJitterJarakJauh090m()
        {
            OpenSceneClean(ARScenePath);
            GameObject targetH = GameObject.Find("ImageTarget_H");
            Assert.IsNotNull(targetH);
            ElementTargetHandler handler = targetH.GetComponent<ElementTargetHandler>();
            Assert.IsNotNull(handler);

            Vector3 origPos = targetH.transform.position;
            Quaternion origRot = targetH.transform.rotation;
            GameObject camGo = new GameObject("TempPoseTestCam");
            try
            {
                Camera cam = camGo.AddComponent<Camera>();
                camGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                targetH.transform.SetPositionAndRotation(new Vector3(0f, 0f, 0.90f), Quaternion.identity);
                InvokePrivate(handler, "Awake");
                Assert.IsNotNull(handler.VisualRoot);
                handler.SetTrackingCameraForTest(cam);
                handler.VisualRoot.SetActive(true);
                InvokePrivate(handler, "SnapSmoothedPose");

                Vector3 lockedPos = handler.VisualRoot.transform.position;
                Quaternion lockedRot = handler.VisualRoot.transform.rotation;

                for (int frame = 0; frame < 60; frame++)
                {
                    float sign = (frame % 2 == 0) ? 1f : -1f;
                    targetH.transform.SetPositionAndRotation(
                        new Vector3(0f, 0f, 0.90f + sign * 0.012f),
                        Quaternion.Euler(sign * 5f, 0f, 0f));
                    handler.StepPoseSmoothingForTest(1f / 60f);
                }

                float posDrift = Vector3.Distance(lockedPos, handler.VisualRoot.transform.position);
                float rotDrift = Quaternion.Angle(lockedRot, handler.VisualRoot.transform.rotation);
                Assert.LessOrEqual(posDrift, 1e-4f, $"Jitter posisi jarak 0.90m tidak tertahan deadzone (drift={posDrift}).");
                Assert.LessOrEqual(rotDrift, 0.05f, $"Jitter rotasi jarak 0.90m tidak tertahan deadzone (drift={rotDrift}).");
            }
            finally
            {
                targetH.transform.SetPositionAndRotation(origPos, origRot);
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void BB17_PoseSmoothingKonvergensiGerakNyataDanDragLock()
        {
            OpenSceneClean(ARScenePath);
            GameObject targetH = GameObject.Find("ImageTarget_H");
            Assert.IsNotNull(targetH);
            ElementTargetHandler handler = targetH.GetComponent<ElementTargetHandler>();
            Assert.IsNotNull(handler);

            Vector3 origPos = targetH.transform.position;
            Quaternion origRot = targetH.transform.rotation;
            GameObject camGo = new GameObject("TempPoseConvCam");
            try
            {
                Camera cam = camGo.AddComponent<Camera>();
                camGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

                targetH.transform.SetPositionAndRotation(new Vector3(0f, 0f, 0.30f), Quaternion.identity);
                InvokePrivate(handler, "Awake");
                Assert.IsNotNull(handler.VisualRoot);
                handler.SetTrackingCameraForTest(cam);
                handler.VisualRoot.SetActive(true);
                InvokePrivate(handler, "SnapSmoothedPose");

                Vector3 movePos = new Vector3(0.03f, 0f, 0.30f);
                Quaternion moveRot = Quaternion.Euler(0f, 25f, 0f);
                targetH.transform.SetPositionAndRotation(movePos, moveRot);
                for (int frame = 0; frame < 120; frame++)
                {
                    handler.StepPoseSmoothingForTest(1f / 60f);
                }

                Vector3 expectedVisualPos = movePos + moveRot * Vector3.Scale(new Vector3(0f, 0.045f, 0f), targetH.transform.lossyScale);
                Assert.LessOrEqual(Vector3.Distance(handler.VisualRoot.transform.position, expectedVisualPos), 0.002f);
                Assert.LessOrEqual(Quaternion.Angle(handler.VisualRoot.transform.rotation, moveRot), 1.0f);

                ARDraggable3D draggable = handler.VisualRoot.GetComponent<ARDraggable3D>();
                Assert.IsNotNull(draggable);
                Vector3 dragPos = new Vector3(-0.08f, 0.05f, 0.28f);
                typeof(ARDraggable3D).GetProperty("IsDragging").SetValue(draggable, true);
                typeof(ARDraggable3D).GetProperty("DragWorldPosition").SetValue(draggable, dragPos);

                targetH.transform.position = movePos + new Vector3(0.04f, 0.02f, -0.05f);
                handler.StepPoseSmoothingForTest(1f / 60f);
                Assert.LessOrEqual(Vector3.Distance(handler.VisualRoot.transform.position, dragPos), 1e-5f);
            }
            finally
            {
                targetH.transform.SetPositionAndRotation(origPos, origRot);
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void BB18_InisialisasiAwalMixingCartTersembunyi()
        {
            InitARScene(out ElementCombinationManager manager, out _, out _, out GameObject frame49, out GameObject frame52, out GameObject gabungRoot, out _);
            manager.ResetCart();
            Assert.IsFalse(frame49.activeSelf);
            Assert.IsFalse(frame52.activeSelf);
            Assert.IsFalse(gabungRoot.activeSelf);
        }

        [Test]
        public void BB19_TambahUnsurViaQuickDropAutoExpand()
        {
            InitARScene(out ElementCombinationManager manager, out _, out _, out GameObject frame49, out GameObject frame52, out GameObject gabungRoot, out _);
            manager.ResetCart();
            ElementSO elemO = manager.Database.GetElementBySymbol("O");

            Assert.IsTrue(manager.TryAddFromQuickDrop(elemO));
            Assert.AreEqual(1, manager.GetQuantity(elemO));
            Assert.IsTrue(frame52.activeSelf);
            Assert.IsFalse(frame49.activeSelf);
            Assert.IsFalse(gabungRoot.activeSelf);
        }

        [Test]
        public void BB20_BatasMaksimumKuantitasAtomBva10()
        {
            InitARScene(out ElementCombinationManager manager, out _, out _, out _, out GameObject frame52, out _, out _);
            manager.ResetCart();
            ElementSO elemO = manager.Database.GetElementBySymbol("O");

            manager.TryAddFromQuickDrop(elemO);
            manager.SetQuantity(elemO, 15);
            Assert.AreEqual(10, manager.GetQuantity(elemO));
            Assert.IsFalse(manager.CanIncrement(elemO));

            MixingCartRowUI rowO = frame52.GetComponentInChildren<MixingCartRowUI>(false);
            Assert.IsNotNull(rowO);
            Button plusBtn = rowO.transform.Find("CounterBar/PlusButton").GetComponent<Button>();
            Assert.IsFalse(plusBtn.interactable);
        }

        [Test]
        public void BB21_MinimizeDanExpandPanelMixingCart()
        {
            InitARScene(out ElementCombinationManager manager, out _, out _, out GameObject frame49, out GameObject frame52, out _, out _);
            manager.ResetCart();
            ElementSO elemO = manager.Database.GetElementBySymbol("O");
            manager.TryAddFromQuickDrop(elemO);

            Button expandBtn = frame49.GetComponent<Button>();
            Text badgeTxt = frame49.transform.Find("ActiveCountBadge/CountText").GetComponent<Text>();
            Button closeBtn = frame52.transform.Find("MinimizeButton_X").GetComponent<Button>();

            closeBtn.onClick.Invoke();
            Assert.IsFalse(frame52.activeSelf);
            Assert.IsTrue(frame49.activeSelf);
            Assert.AreEqual("1", badgeTxt.text);
            Assert.AreEqual(1, manager.GetQuantity(elemO));

            expandBtn.onClick.Invoke();
            Assert.IsTrue(frame52.activeSelf);
            Assert.IsFalse(frame49.activeSelf);
        }

        [Test]
        public void BB22_DekremenUnsurVirtualKeNolMenghapusBaris()
        {
            InitARScene(out ElementCombinationManager manager, out _, out _, out GameObject frame49, out GameObject frame52, out GameObject gabungRoot, out _);
            manager.ResetCart();
            ElementSO elemO = manager.Database.GetElementBySymbol("O");
            manager.TryAddFromQuickDrop(elemO);

            manager.SetQuantity(elemO, 0);
            Assert.AreEqual(0, manager.GetQuantity(elemO));
            Assert.IsFalse(frame52.activeSelf);
            Assert.IsFalse(frame49.activeSelf);
            Assert.IsFalse(gabungRoot.activeSelf);
        }

        [Test]
        public void BB23_ZeroCountTogglePadaKartuFisik()
        {
            InitARScene(out ElementCombinationManager manager, out _, out _, out _, out GameObject frame52, out _, out _);
            manager.ResetCart();

            ElementTargetHandler hH = GameObject.Find("ImageTarget_H").GetComponent<ElementTargetHandler>();
            ElementTargetHandler hO = GameObject.Find("ImageTarget_O").GetComponent<ElementTargetHandler>();
            ElementTargetHandler hNa = GameObject.Find("ImageTarget_Na").GetComponent<ElementTargetHandler>();

            InvokePrivate(manager, "HandleTargetDetected", hH);
            InvokePrivate(manager, "HandleTargetDetected", hO);
            InvokePrivate(manager, "HandleTargetDetected", hNa);

            MixingCartRowUI rowNa = null;
            MixingCartRowUI[] rows = frame52.GetComponentsInChildren<MixingCartRowUI>(false);
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i].BoundElement == hNa.ElementData) rowNa = rows[i];
            }
            Assert.IsNotNull(rowNa);

            Button minusNa = rowNa.transform.Find("CounterBar/MinusButton").GetComponent<Button>();
            Button plusNa = rowNa.transform.Find("CounterBar/PlusButton").GetComponent<Button>();
            minusNa.onClick.Invoke();

            Assert.AreEqual(0, manager.GetQuantity(hNa.ElementData));
            Assert.IsTrue(hNa.IsVisualSuppressed);
            Assert.IsTrue(rowNa.gameObject.activeSelf);

            manager.AddQuantity(hH.ElementData, 1);
            CompoundSO matched = manager.EvaluateCurrentCombination();
            Assert.IsNotNull(matched);
            Assert.AreEqual("H2O", matched.ChemicalFormula);

            plusNa.onClick.Invoke();
            Assert.AreEqual(1, manager.GetQuantity(hNa.ElementData));
            Assert.IsFalse(hNa.IsVisualSuppressed);
        }

        [Test]
        public void BB24_Validasi5ResepSenyawaKimiaValid()
        {
            InitARScene(out ElementCombinationManager manager, out _, out _, out _, out _, out GameObject gabungRoot, out GameObject popupRoot);
            Button combineBtn = gabungRoot.transform.Find("GabungkanButton").GetComponent<Button>();
            GameObject glowObj = gabungRoot.transform.Find("GlowBackplate").gameObject;
            Button continueBtn = popupRoot.transform.Find("PopupInner/ContinueButton").GetComponent<Button>();

            string[] formulas = { "H2O", "CO2", "NaCl", "NH3", "CH4" };
            for (int i = 0; i < formulas.Length; i++)
            {
                string formula = formulas[i];
                manager.ResetCart();
                CompoundSO comp = manager.Database.GetCompoundByFormula(formula);
                Assert.IsNotNull(comp, $"Compound {formula} missing.");

                for (int k = 0; k < comp.Ingredients.Count; k++)
                {
                    manager.SetQuantity(comp.Ingredients[k].element, comp.Ingredients[k].quantity);
                }

                CompoundSO match = manager.EvaluateCurrentCombination();
                Assert.IsNotNull(match, $"Resep {formula} harus cocok.");
                Assert.AreEqual(formula, match.ChemicalFormula);
                Assert.IsTrue(combineBtn.interactable && glowObj.activeSelf);

                combineBtn.onClick.Invoke();
                Assert.IsTrue(manager.IsReactionLocked);
                Assert.IsNotNull(manager.ActiveCompoundVisual);
                Assert.IsTrue(popupRoot.activeSelf);

                continueBtn.onClick.Invoke();
                Assert.IsFalse(popupRoot.activeSelf);
                Assert.IsFalse(manager.IsReactionLocked);
                manager.ClearActiveCompoundVisual();
            }
        }

        [Test]
        public void BB25_PenolakanKombinasiTidakValid()
        {
            InitARScene(out ElementCombinationManager manager, out _, out _, out _, out _, out GameObject gabungRoot, out _);
            manager.ResetCart();

            manager.SetQuantity(manager.Database.GetElementBySymbol("H"), 2);
            manager.SetQuantity(manager.Database.GetElementBySymbol("O"), 1);
            manager.SetQuantity(manager.Database.GetElementBySymbol("Na"), 1);

            Assert.IsNull(manager.EvaluateCurrentCombination());
            Assert.IsFalse(gabungRoot.activeSelf);
        }

        [Test]
        public void BB26_ResetCartDanSinkronisasiQuickDrop()
        {
            InitARScene(out ElementCombinationManager manager, out _, out _, out _, out GameObject frame52, out GameObject gabungRoot, out _);
            manager.ResetCart();

            ElementSO elemO = manager.Database.GetElementBySymbol("O");
            manager.TryAddFromQuickDrop(elemO);
            Assert.IsTrue(frame52.activeSelf);

            Button resetBtn = frame52.transform.Find("ResetButton").GetComponent<Button>();
            resetBtn.onClick.Invoke();

            Assert.AreEqual(0, manager.ActiveElementTypeCount);
            Assert.IsFalse(frame52.activeSelf);
            Assert.IsFalse(gabungRoot.activeSelf);
        }

        [Test]
        public void BB27_DragRemoveObjek3DKeArDropZone()
        {
            InitARScene(out ElementCombinationManager manager, out MixingCartUI ui, out _, out _, out _, out _, out _);
            Assert.IsNotNull(ui.GetComponentInChildren<ARDropZone>(true), "ARDropZone tidak ditemukan di MixingCartCanvas.");

            ElementTargetHandler hH = GameObject.Find("ImageTarget_H").GetComponent<ElementTargetHandler>();
            InvokePrivate(manager, "HandleTargetDetected", hH);
            Assert.AreEqual(1, manager.GetQuantity(hH.ElementData));

            manager.RemovePhysicalElementFromCart(hH.ElementData);
            Assert.AreEqual(0, manager.GetQuantity(hH.ElementData));
            Assert.IsTrue(hH.IsVisualSuppressed);
        }

        [Test]
        public void BB28_PanelKananSidebarTabUrutanPencarianDanCollapse()
        {
            InitARScene(out ElementCombinationManager manager, out MixingCartUI ui, out _, out _, out _, out _, out _);

            ElementSidebarUI sidebar = ui.GetComponentInChildren<ElementSidebarUI>(true);
            SidebarCollapse collapse = ui.GetComponentInChildren<SidebarCollapse>(true);
            Assert.IsNotNull(sidebar);
            Assert.IsNotNull(collapse);

            InvokePrivate(collapse, "Awake");
            InvokePrivate(collapse, "Start");
            InvokePrivate(sidebar, "Start");

            foreach (ElementSO e in manager.Database.Elements)
                manager.RegisterElementDiscovery(e);
            manager.RegisterCompoundDiscovery(manager.Database.GetCompoundByFormula("H2O"));

            sidebar.SetTab(ElementSidebarUI.Tab.Unsur);
            ElementListItemUI[] unsurItems = sidebar.listParent.GetComponentsInChildren<ElementListItemUI>(false);
            Assert.AreEqual(10, unsurItems.Length);
            for (int i = 1; i < unsurItems.Length; i++)
            {
                Assert.Greater(unsurItems[i].Element.AtomicNumber, unsurItems[i - 1].Element.AtomicNumber);
            }

            sidebar.SetTab(ElementSidebarUI.Tab.Senyawa);
            sidebar.searchInput.text = "Air";
            sidebar.Refresh();
            ElementListItemUI[] filtered = sidebar.listParent.GetComponentsInChildren<ElementListItemUI>(false);
            Assert.AreEqual(1, filtered.Length);
            Assert.AreEqual("H2O", filtered[0].Compound.ChemicalFormula);

            collapse.SetCollapsed(true, instant: true);
            Assert.IsTrue(collapse.IsCollapsed);
            collapse.SetCollapsed(false, instant: true);
            Assert.IsFalse(collapse.IsCollapsed);
        }

        [Test]
        public void BB29_PanelScreenshotDanToastNotifikasiSimpan()
        {
            InitARScene(out _, out MixingCartUI ui, out _, out _, out _, out _, out _);
            ARScreenshotController ss = ui.GetComponentInChildren<ARScreenshotController>(true);
            Assert.IsNotNull(ss);

            var so = new SerializedObject(ss);
            Assert.IsNotNull(so.FindProperty("arCamera").objectReferenceValue);
            Assert.IsNotNull(so.FindProperty("screenshotPanel").objectReferenceValue);
            Assert.IsNotNull(so.FindProperty("screenshotPreview").objectReferenceValue);
            Assert.GreaterOrEqual(so.FindProperty("additionalHudRoots").arraySize, 8);

            ss.ShowSaveToast("Screenshot tersimpan!");
            Assert.IsTrue(ss.SaveToastRoot.activeSelf);
            Assert.AreEqual("Screenshot tersimpan!", ss.SaveToastText.text);

            ss.HideSaveToastImmediate();
            Assert.IsFalse(ss.SaveToastRoot.activeSelf);

            ss.CloseScreenshotPanel();
            Assert.IsFalse(ss.ScreenshotPanel.activeSelf);
        }

        [Test]
        public void BB30_SinkronisasiPosisiFrame49Dan52Draggable()
        {
            InitARScene(out _, out _, out _, out GameObject frame49, out GameObject frame52, out _, out _);

            RectTransform f49Rt = frame49.GetComponent<RectTransform>();
            RectTransform f52Rt = frame52.GetComponent<RectTransform>();
            UIDraggablePanel drag49 = frame49.GetComponent<UIDraggablePanel>();
            Assert.IsNotNull(drag49);

            Vector2 initialPos = f49Rt.anchoredPosition;
            var evt = new PointerEventData(EventSystem.current)
            {
                position = new Vector2(300f, 300f),
                delta = Vector2.zero
            };

            drag49.OnPointerDown(evt);
            evt.position = new Vector2(420f, 380f);
            evt.delta = new Vector2(120f, 80f);
            drag49.OnBeginDrag(evt);
            drag49.OnDrag(evt);
            drag49.OnEndDrag(evt);

            Assert.AreNotEqual(initialPos, f49Rt.anchoredPosition);
            Assert.AreEqual(f49Rt.anchoredPosition, f52Rt.anchoredPosition);
        }
    }

    [TestFixture]
    public class Modul4_ModeQuiz : BlackBoxTestBase
    {
        private static void InitQuizScene(out QuizSessionController session, out QuizUIController ui, out ExitConfirmation exitCtrl)
        {
            ProgressSaveManager.ResetAllProgress();
            OpenSceneClean(QuizScenePath);

            session = UnityEngine.Object.FindAnyObjectByType<QuizSessionController>(FindObjectsInactive.Include);
            ui = UnityEngine.Object.FindAnyObjectByType<QuizUIController>(FindObjectsInactive.Include);
            exitCtrl = UnityEngine.Object.FindAnyObjectByType<ExitConfirmation>(FindObjectsInactive.Include);

            Assert.IsNotNull(session);
            Assert.IsNotNull(ui);
            Assert.IsNotNull(exitCtrl);

            InvokePrivate(ui, "Awake");
            InvokePrivate(ui, "OnEnable");
        }

        private static void CompleteSession(QuizSessionController session, QuizUIController ui, int correctCount)
        {
            for (int q = 0; q < 15; q++)
            {
                QuizQuestionData data = session.CurrentQuestion;
                int pick = q < correctCount ? data.correctOptionIndex : (data.correctOptionIndex + 1) % 4;
                ui.OptionButtons[pick].Button.onClick.Invoke();
                session.TickFeedbackTimer(session.AutoAdvanceDelaySeconds + 0.05f);
            }
        }

        [Test]
        public void BB31_IntegritasBankSoal25PertanyaanUnik()
        {
            InitQuizScene(out QuizSessionController session, out _, out _);
            List<QuizQuestionData> valid = session.QuestionBank.GetValidQuestions();
            Assert.AreEqual(25, valid.Count);

            var unique = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < valid.Count; i++)
            {
                Assert.IsTrue(unique.Add(valid[i].questionText.Trim()), $"Soal duplikat pada indeks {i}.");
            }
        }

        [Test]
        public void BB32_Pengacakan15SoalDanVariasiAntarSeed()
        {
            InitQuizScene(out QuizSessionController session, out _, out _);
            string firstOrder = null;
            bool sawDiff = false;

            for (int seed = 100; seed < 110; seed++)
            {
                session.StartNewSession(new System.Random(seed));
                Assert.AreEqual(15, session.TotalQuestionsInSession);

                var seen = new HashSet<string>(StringComparer.Ordinal);
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < session.SessionQuestions.Count; i++)
                {
                    string q = session.SessionQuestions[i].questionText;
                    Assert.IsTrue(seen.Add(q));
                    sb.Append(q.GetHashCode()).Append(',');
                }

                string sig = sb.ToString();
                if (firstOrder == null) firstOrder = sig;
                else if (sig != firstOrder) sawDiff = true;
            }
            Assert.IsTrue(sawDiff);
        }

        [Test]
        public void BB33_JawabanBenarDanSfxAccept()
        {
            InitQuizScene(out QuizSessionController session, out QuizUIController ui, out _);
            session.StartNewSession(new System.Random(42));
            int correctIdx = session.CurrentQuestion.correctOptionIndex;

            ui.OptionButtons[correctIdx].Button.onClick.Invoke();
            Assert.AreEqual(QuizState.Feedback, session.CurrentState);
            Assert.AreEqual(1, session.CorrectCount);
            Assert.AreEqual("option_correct", ui.OptionButtons[correctIdx].BackgroundImage.sprite.name);
            Assert.AreEqual("Accept-button", ui.LastPlayedSfxClip.name);
        }

        [Test]
        public void BB34_JawabanSalahDanSfxCancel()
        {
            InitQuizScene(out QuizSessionController session, out QuizUIController ui, out _);
            session.StartNewSession(new System.Random(42));
            int correctIdx = session.CurrentQuestion.correctOptionIndex;
            int wrongIdx = (correctIdx + 1) % 4;

            ui.OptionButtons[wrongIdx].Button.onClick.Invoke();
            Assert.AreEqual(QuizState.Feedback, session.CurrentState);
            Assert.AreEqual(0, session.CorrectCount);
            Assert.AreEqual(1, session.WrongCount);
            Assert.AreEqual("option_wrong", ui.OptionButtons[wrongIdx].BackgroundImage.sprite.name);
            Assert.IsTrue(ui.OptionButtons[correctIdx].CheckIcon.activeSelf);
            Assert.IsTrue(ui.OptionButtons[wrongIdx].WrongIcon.activeSelf);
            Assert.AreEqual("Cancel-button", ui.LastPlayedSfxClip.name);
        }

        [Test]
        public void BB35_AutoAdvanceDanAntiDoubleInputSaatFeedback()
        {
            InitQuizScene(out QuizSessionController session, out QuizUIController ui, out _);
            session.StartNewSession(new System.Random(42));
            int wrongIdx = (session.CurrentQuestion.correctOptionIndex + 1) % 4;

            ui.OptionButtons[wrongIdx].Button.onClick.Invoke();
            Assert.IsFalse(session.SubmitAnswer(session.CurrentQuestion.correctOptionIndex));
            Assert.AreEqual(1, session.WrongCount);

            session.TickFeedbackTimer(1.0f);
            Assert.AreEqual(QuizState.Feedback, session.CurrentState);
            Assert.AreEqual(1, session.CurrentQuestionNumber);

            session.TickFeedbackTimer(1.0f);
            Assert.AreEqual(QuizState.Question, session.CurrentState);
            Assert.AreEqual(2, session.CurrentQuestionNumber);
        }

        [Test]
        public void BB36_LayarHasilHighScoreDanMainLagi()
        {
            InitQuizScene(out QuizSessionController session, out QuizUIController ui, out _);

            session.StartNewSession(new System.Random(1));
            CompleteSession(session, ui, 8);
            Assert.IsTrue(ui.ResultViewRoot.activeSelf);
            Assert.AreEqual("53/100", ui.ScoreValueText.text);
            Assert.AreEqual("53/100", ui.HighScoreValueText.text);

            ui.PlayAgainButton.onClick.Invoke();
            CompleteSession(session, ui, 5);
            Assert.AreEqual("33/100", ui.ScoreValueText.text);
            Assert.AreEqual("53/100", ui.HighScoreValueText.text);

            ui.PlayAgainButton.onClick.Invoke();
            CompleteSession(session, ui, 14);
            Assert.AreEqual("93/100", ui.ScoreValueText.text);
            Assert.AreEqual("93/100", ui.HighScoreValueText.text);

            ui.PlayAgainButton.onClick.Invoke();
            Assert.AreEqual(1, session.CurrentQuestionNumber);
            Assert.AreEqual("1/15", ui.ProgressText.text);
        }

        [Test]
        public void BB37_PopupKonfirmasiKeluarQuizDanSfx()
        {
            InitQuizScene(out QuizSessionController session, out QuizUIController ui, out ExitConfirmation exitCtrl);
            session.StartNewSession(new System.Random(42));

            ui.ExitButton.onClick.Invoke();
            Assert.IsTrue(exitCtrl.IsPopupOpen && session.IsPaused);
            Assert.AreEqual("Pop-up", ui.LastPlayedSfxClip.name);

            exitCtrl.HidePopup();
            Assert.IsFalse(exitCtrl.IsPopupOpen || session.IsPaused);
            Assert.AreEqual("Cancel-button", ui.LastPlayedSfxClip.name);

            FieldInfo evtField = typeof(ExitConfirmation).GetField("OnExitConfirmed", BindingFlags.Instance | BindingFlags.NonPublic);
            var onConfirm = evtField?.GetValue(exitCtrl) as Action;
            Assert.IsNotNull(onConfirm);
            int before = ui.PlayedSfxCount;
            onConfirm.Invoke();
            Assert.AreEqual("Accept-button", ui.LastPlayedSfxClip.name);
            Assert.AreEqual(before + 1, ui.PlayedSfxCount);
        }

        [Test]
        public void BB38_PengikatanTombolQuizDiGameModeDanButtonSfx()
        {
            OpenSceneClean(GameModeScenePath);
            GameModeController gm = UnityEngine.Object.FindAnyObjectByType<GameModeController>(FindObjectsInactive.Include);
            Assert.IsNotNull(gm);
            Assert.GreaterOrEqual(CountPersistentBindings(gm, "OpenQuiz"), 1);

            OpenSceneClean(QuizScenePath);
            ButtonSFX[] sfx = UnityEngine.Object.FindObjectsByType<ButtonSFX>(FindObjectsInactive.Include);
            Assert.GreaterOrEqual(sfx.Length, 4);
            for (int i = 0; i < sfx.Length; i++)
            {
                Assert.IsNotNull(sfx[i].GetComponent<Button>());
            }
        }
    }

    [TestFixture]
    public class Modul5_PersistensiIntegritasBuild : BlackBoxTestBase
    {
        [Test]
        public void BB39_IntegritasScriptSeluruh4SceneBuildAktif()
        {
            string[] expected = { MainMenuScenePath, GameModeScenePath, ARScenePath, QuizScenePath };
            var buildScenes = EditorBuildSettings.scenes;
            for (int i = 0; i < expected.Length; i++)
            {
                bool enabled = false;
                for (int b = 0; b < buildScenes.Length; b++)
                {
                    if (buildScenes[b].path == expected[i] && buildScenes[b].enabled)
                        enabled = true;
                }
                Assert.IsTrue(enabled, $"Scene {expected[i]} tidak aktif di EditorBuildSettings.");

                OpenSceneClean(expected[i]);
                int missing = 0;
                GameObject[] allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
                for (int o = 0; o < allObjects.Length; o++)
                {
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allObjects[o]);
                }
                Assert.AreEqual(0, missing, $"Ditemukan {missing} missing script pada {expected[i]}.");
            }
        }

        [Test]
        public void BB40_PersistensiDanResetProgressSaveManager()
        {
            ProgressSaveManager.ResetAllProgress();
            ProgressSaveManager.MarkElementDiscovered("H");
            ProgressSaveManager.MarkElementDiscovered("O");
            ProgressSaveManager.MarkCompoundDiscovered("H2O");
            ProgressSaveManager.TryUpdateQuizHighScore(80);

            OpenSceneClean(ARScenePath);
            ElementCombinationManager manager = UnityEngine.Object.FindAnyObjectByType<ElementCombinationManager>(FindObjectsInactive.Include);
            Assert.IsNotNull(manager);
            manager.ReloadProgressFromSave();

            Assert.IsTrue(manager.DiscoveredElementOrder.Contains(manager.Database.GetElementBySymbol("H")));
            Assert.IsTrue(manager.DiscoveredCompoundOrder.Contains(manager.Database.GetCompoundByFormula("H2O")));
            Assert.AreEqual(80, ProgressSaveManager.GetQuizHighScore());

            ProgressSaveManager.ResetAllProgress();
            manager.ReloadProgressFromSave();
            Assert.AreEqual(0, manager.DiscoveredElementOrder.Count);
            Assert.AreEqual(0, manager.DiscoveredCompoundOrder.Count);
            Assert.AreEqual(0, ProgressSaveManager.GetQuizHighScore());
        }

        [Test]
        public void BB41_KonsistensiPlayerPrefsAudioSaatResetProgress()
        {
            PlayerPrefs.SetFloat(MusicPrefsKey, 42f);
            PlayerPrefs.SetFloat(SoundPrefsKey, 73f);
            PlayerPrefs.Save();

            ProgressSaveManager.MarkElementDiscovered("Fe");
            ProgressSaveManager.TryUpdateQuizHighScore(93);
            ProgressSaveManager.ResetAllProgress();

            Assert.AreEqual(0, ProgressSaveManager.GetDiscoveredElements().Count);
            Assert.AreEqual(0, ProgressSaveManager.GetQuizHighScore());
            Assert.AreEqual(42f, PlayerPrefs.GetFloat(MusicPrefsKey, -1f), 0.01f);
            Assert.AreEqual(73f, PlayerPrefs.GetFloat(SoundPrefsKey, -1f), 0.01f);
        }

        [Test]
        public void BB42_KonfigurasiBuildAndroidDanOutputApkValid()
        {
            Assert.AreEqual(BuildTarget.Android, EditorUserBuildSettings.activeBuildTarget);
            Assert.AreEqual("Atomika", PlayerSettings.productName);
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
            Assert.IsTrue((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0);
            Assert.AreEqual(AndroidSdkVersions.AndroidApiLevel29, PlayerSettings.Android.minSdkVersion);

            string apkPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../Builds/Atomika.apk"));
            Assert.IsTrue(File.Exists(apkPath), $"File APK tidak ditemukan di {apkPath}");

            var info = new FileInfo(apkPath);
            Assert.Greater(info.Length, 50L * 1024L * 1024L, "Ukuran APK terlalu kecil.");

            byte[] header = new byte[2];
            using (FileStream fs = File.OpenRead(apkPath))
            {
                int read = fs.Read(header, 0, 2);
                Assert.AreEqual(2, read);
            }
            Assert.AreEqual((byte)'P', header[0]);
            Assert.AreEqual((byte)'K', header[1]);
        }
    }
}
