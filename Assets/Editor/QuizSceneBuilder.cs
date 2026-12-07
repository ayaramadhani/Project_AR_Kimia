using System.Collections.Generic;
using System.IO;
using ARKimia.Quiz;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ARKimia.EditorTools
{
    public static class QuizSceneBuilder
    {
        private const string QuizSpritesFolder = "Assets/Sprites/UI/Quiz";
        private const string QuizScenePath = "Assets/Scenes/QuizScene.unity";
        private const string QuizBankAssetPath = "Assets/Resources/QuizData/QuizQuestionBank.asset";

        private const string BackgroundSpritePath = "Assets/Sprites/UI/GameMode/Background.png";
        private const string PaperCardSpritePath = "Assets/Sprites/UI/Settings/BG_Pengaturan.png";
        private const string IndigoBarSpritePath = "Assets/Sprites/UI/Settings/Rectangle 10 (1).png";
        private const string RustBarSpritePath = "Assets/Sprites/UI/Settings/Rectangle 10 (2).png";
        private const string CircleSpritePath = "Assets/Sprites/UI/LeftSidebar/circle_white.png";
        private const string LogoutIconSpritePath = "Assets/Sprites/UI/LifeUPSidebar/icon_logout.png";

        private const string PopUpSpritesFolder = "Assets/Sprites/UI/PopUp";
        private const string QuizSfxFolder = "Assets/Audio/SFX";
        private const string JotiFontSdfPath = "Assets/Fonts/Joti_One/JotiOne-Regular SDF.asset";
        private const string JuaFontSdfPath = "Assets/Fonts/Jua/Jua-Regular SDF.asset";

        [MenuItem("AR Kimia/Build Mode Quiz Scene & Data")]
        public static void BuildAll()
        {
            ConfigureQuizSprites();
            QuizQuestionBankSO bank = CreateOrUpdateQuestionBank();
            BuildQuizScene(bank);
            EnsureQuizSceneInBuildSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[QuizSceneBuilder] Built QuizQuestionBank.asset (25 questions) and QuizScene.unity successfully.");
        }

        private static void ConfigureQuizSprites()
        {
            string[] spriteFiles =
            {
                "option_default.png",
                "option_wrong.png",
                "option_correct.png",
                "icon_check.png",
                "icon_wrong.png"
            };

            for (int i = 0; i < spriteFiles.Length; i++)
            {
                string path = $"{QuizSpritesFolder}/{spriteFiles[i]}";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;

                bool dirty = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    dirty = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    dirty = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    dirty = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    dirty = true;
                }

                if (dirty)
                    importer.SaveAndReimport();
            }
        }

        public static QuizQuestionBankSO CreateOrUpdateQuestionBank()
        {
            EnsureFolderHierarchy("Assets/Resources/QuizData");

            QuizQuestionBankSO bank = AssetDatabase.LoadAssetAtPath<QuizQuestionBankSO>(QuizBankAssetPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<QuizQuestionBankSO>();
                AssetDatabase.CreateAsset(bank, QuizBankAssetPath);
            }

            var items = new List<QuizQuestionData>
            {
                new QuizQuestionData("Lambang kimia untuk unsur Hidrogen adalah...", "H", "He", "Hg", "Hi", 0),
                new QuizQuestionData("Nomor atom unsur Oksigen (O) adalah...", "6", "7", "8", "16", 2),
                new QuizQuestionData("Rumus kimia untuk senyawa Air adalah...", "HO2", "H2O", "H2O2", "OH", 1),
                new QuizQuestionData("Garam dapur (NaCl) tersusun dari gabungan unsur...", "Nitrogen dan Klorin", "Natrium dan Karbon", "Kalium dan Klorin", "Natrium dan Klorin", 3),
                new QuizQuestionData("Penggunaan Hidrogen (H) hijau sebagai bahan bakar bersih yang hanya menghasilkan uap air mendukung...", "SDG 7 (Energi Bersih dan Terjangkau)", "SDG 2 (Mengakhiri Kelaparan)", "SDG 5 (Kesetaraan Gender)", "SDG 16 (Perdamaian dan Keadilan)", 0),
                new QuizQuestionData("Sekitar 78% udara yang kita hirup di atmosfer Bumi tersusun oleh gas...", "Oksigen", "Nitrogen", "Hidrogen", "Karbon Dioksida", 1),
                new QuizQuestionData("Rumus kimia untuk senyawa Metana, komponen utama gas alam, adalah...", "CO2", "NH3", "CH4", "H2O", 2),
                new QuizQuestionData("Unsur Belerang memiliki lambang kimia...", "Be", "B", "Bl", "S", 3),
                new QuizQuestionData("Atom pusat penyusun molekul klorofil pada daun tumbuhan hijau adalah unsur...", "Magnesium (Mg)", "Natrium (Na)", "Klorin (Cl)", "Belerang (S)", 0),
                new QuizQuestionData("Mineral yang 99% tersimpan di tulang dan gigi serta penting mendukung SDG 3 (Kesehatan yang Baik) adalah...", "Besi (Fe)", "Kalsium (Ca)", "Natrium (Na)", "Karbon (C)", 1),
                new QuizQuestionData("Di dalam tubuh manusia, unsur Besi (Fe) berperan mengikat oksigen pada...", "Kalsium tulang", "Asam lambung", "Hemoglobin darah", "Cairan saraf", 2),
                new QuizQuestionData("Proses fotosintesis pada tumbuhan memerlukan gas apa dari udara?", "Gas Metana (CH4)", "Gas Amonia (NH3)", "Gas Hidrogen (H2)", "Karbon Dioksida (CO2)", 3),
                new QuizQuestionData("Senyawa Amonia tersusun dari satu atom nitrogen dan tiga atom hidrogen dengan rumus kimia...", "NH3", "N3H", "NO3", "NaH", 0),
                new QuizQuestionData("Mengapa logam Natrium (Na) murni harus disimpan di dalam minyak?", "Agar warnanya tetap kuning", "Karena sangat reaktif terhadap air dan udara", "Karena mudah menguap menjadi gas", "Agar tidak membeku menjadi es", 1),
                new QuizQuestionData("Amonia (NH3) menjadi bahan baku utama pupuk untuk ketahanan pangan, sehingga berkaitan erat dengan...", "SDG 6 (Akses Air Bersih dan Sanitasi)", "SDG 14 (Menjaga Ekosistem Laut)", "SDG 2 (Mengakhiri Kelaparan)", "SDG 5 (Kesetaraan Gender)", 2),
                new QuizQuestionData("Ikatan kimia yang terbentuk karena serah terima elektron antara atom logam dan nonlogam disebut...", "Ikatan Logam", "Ikatan Hidrogen", "Ikatan Kovalen", "Ikatan Ion", 3),
                new QuizQuestionData("Pada molekul air (H2O), atom hidrogen dan oksigen berbagi pasangan elektron melalui...", "Ikatan Kovalen", "Ikatan Ion", "Reaksi Karat", "Gaya Magnet", 0),
                new QuizQuestionData("Partikel subatom bermuatan negatif yang bergerak mengelilingi inti atom disebut...", "Proton", "Elektron", "Neutron", "Molekul", 1),
                new QuizQuestionData("Partikel subatom tidak bermuatan (netral) yang berada di dalam inti atom adalah...", "Proton", "Elektron", "Neutron", "Ion", 2),
                new QuizQuestionData("Jumlah proton di dalam inti suatu atom menentukan nilai...", "Massa Jenis", "Ikatan Kovalen", "Rumus Senyawa", "Nomor Atom", 3),
                new QuizQuestionData("Satu molekul Karbon Dioksida (CO2) tersusun atas...", "1 atom Karbon dan 2 atom Oksigen", "2 atom Karbon dan 1 atom Oksigen", "1 atom Kalsium dan 2 atom Oksigen", "2 atom Karbon dan 2 atom Oksigen", 0),
                new QuizQuestionData("Penggunaan Klorin (Cl) dalam kadar aman untuk membunuh kuman pada air minum mendukung pencapaian...", "SDG 9 (Infrastruktur, Industri dan Inovasi)", "SDG 6 (Akses Air Bersih dan Sanitasi)", "SDG 7 (Energi Bersih dan Terjangkau)", "SDG 15 (Menjaga Ekosistem Darat)", 1),
                new QuizQuestionData("Unsur Besi (Fe) merupakan bahan utama baja untuk jembatan dan bangunan modern yang mendukung...", "SDG 6 (Akses Air Bersih dan Sanitasi)", "SDG 14 (Menjaga Ekosistem Laut)", "SDG 9 (Infrastruktur, Industri dan Inovasi)", "SDG 2 (Mengakhiri Kelaparan)", 2),
                new QuizQuestionData("Pengendalian emisi gas rumah kaca seperti Karbon Dioksida (CO2) dan Metana (CH4) menjadi fokus utama...", "SDG 2 (Mengakhiri Kelaparan)", "SDG 3 (Kesehatan yang Baik dan Kesejahteraan)", "SDG 6 (Akses Air Bersih dan Sanitasi)", "SDG 13 (Penanganan Perubahan Iklim)", 3),
                new QuizQuestionData("Gas Metana (CH4) dari limbah organik dapat ditangkap menjadi biogas untuk mendukung...", "SDG 7 (Energi Bersih) dan SDG 13 (Perubahan Iklim)", "SDG 5 (Kesetaraan Gender) dan SDG 10", "SDG 16 (Perdamaian dan Kelembagaan Kuat)", "SDG 14 (Menjaga Ekosistem Laut)", 0)
            };

            bank.SetQuestions(items);
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
            return bank;
        }

        private static void BuildQuizScene(QuizQuestionBankSO bank)
        {
            EnsureFolderHierarchy("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#2D2C5B");
            camGo.AddComponent<AudioListener>();

            // EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Load Fonts & Sprites
            TMP_FontAsset jotiSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JotiFontSdfPath);
            TMP_FontAsset juaSdf = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(JuaFontSdfPath);

            Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundSpritePath);
            Sprite paperCardSprite = AssetDatabase.LoadAssetAtPath<Sprite>(PaperCardSpritePath);
            Sprite indigoBarSprite = AssetDatabase.LoadAssetAtPath<Sprite>(IndigoBarSpritePath);
            Sprite rustBarSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RustBarSpritePath);
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
            Sprite logoutSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoutIconSpritePath);

            Sprite optDefault = AssetDatabase.LoadAssetAtPath<Sprite>($"{QuizSpritesFolder}/option_default.png");
            Sprite optWrong = AssetDatabase.LoadAssetAtPath<Sprite>($"{QuizSpritesFolder}/option_wrong.png");
            Sprite optCorrect = AssetDatabase.LoadAssetAtPath<Sprite>($"{QuizSpritesFolder}/option_correct.png");
            Sprite checkSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{QuizSpritesFolder}/icon_check.png");
            Sprite wrongIconSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{QuizSpritesFolder}/icon_wrong.png");

            // Canvas
            var canvasGo = new GameObject("QuizCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Full-bleed Background (fills ultrawide screens without distortion)
            RectTransform bgRt = CreateRect("Background", canvasGo.transform);
            StretchFull(bgRt, 0f);
            var bgImg = bgRt.gameObject.AddComponent<Image>();
            bgImg.sprite = bgSprite;
            bgImg.color = Color.white;
            bgImg.raycastTarget = false;
            var bgFitter = bgRt.gameObject.AddComponent<AspectRatioFitter>();
            bgFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            bgFitter.aspectRatio = 1920f / 1080f;

            // SafeArea + Responsive Stage
            RectTransform safeAreaRt = CreateRect("SafeArea", canvasGo.transform);
            StretchFull(safeAreaRt, 0f);

            RectTransform quizStage = CreateRect("QuizStage", safeAreaRt);
            quizStage.anchorMin = new Vector2(0.5f, 0.5f);
            quizStage.anchorMax = new Vector2(0.5f, 0.5f);
            quizStage.pivot = new Vector2(0.5f, 0.5f);
            quizStage.anchoredPosition = Vector2.zero;
            quizStage.sizeDelta = new Vector2(1920f, 1080f);

            // Screen 1 & 2: Question + Feedback HUD
            RectTransform hudRoot = CreateRect("QuestionHudRoot", quizStage);
            StretchFull(hudRoot, 0f);

            // Top-left ExitButton (92x92 at (33, -32))
            RectTransform exitBtnRt = CreateRect("ExitButton", hudRoot);
            exitBtnRt.anchorMin = new Vector2(0f, 1f);
            exitBtnRt.anchorMax = new Vector2(0f, 1f);
            exitBtnRt.pivot = new Vector2(0f, 1f);
            exitBtnRt.anchoredPosition = new Vector2(33f, -32f);
            exitBtnRt.sizeDelta = new Vector2(92f, 92f);
            var exitRingImg = exitBtnRt.gameObject.AddComponent<Image>();
            exitRingImg.sprite = circleSprite;
            exitRingImg.color = Hex("#4B498B");
            var exitBtn = exitBtnRt.gameObject.AddComponent<Button>();
            exitBtn.targetGraphic = exitRingImg;

            RectTransform exitFillRt = CreateRect("Fill", exitBtnRt);
            StretchFull(exitFillRt, 4f);
            var exitFillImg = exitFillRt.gameObject.AddComponent<Image>();
            exitFillImg.sprite = circleSprite;
            exitFillImg.color = Hex("#F9AD0A");
            exitFillImg.raycastTarget = false;

            RectTransform exitIconRt = CreateRect("Icon", exitBtnRt);
            exitIconRt.anchorMin = new Vector2(0.5f, 0.5f);
            exitIconRt.anchorMax = new Vector2(0.5f, 0.5f);
            exitIconRt.pivot = new Vector2(0.5f, 0.5f);
            exitIconRt.anchoredPosition = new Vector2(2f, -1f);
            exitIconRt.sizeDelta = new Vector2(56f, 56f);
            var exitIconImg = exitIconRt.gameObject.AddComponent<Image>();
            exitIconImg.sprite = logoutSprite;
            exitIconImg.color = Hex("#111111");
            exitIconImg.preserveAspect = true;
            exitIconImg.raycastTarget = false;

            // Top-right ProgressText (1/15)
            TMP_Text progressTxt = CreateTmpText("ProgressText", hudRoot, jotiSdf, "1/15", 68f, Hex("#F9AD0A"), TextAlignmentOptions.MidlineRight);
            progressTxt.rectTransform.anchorMin = new Vector2(1f, 1f);
            progressTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            progressTxt.rectTransform.pivot = new Vector2(1f, 1f);
            progressTxt.rectTransform.anchoredPosition = new Vector2(-49f, -33f);
            progressTxt.rectTransform.sizeDelta = new Vector2(240f, 98f);
            progressTxt.raycastTarget = false;

            // Question Card (1487x592 centered top at y=-60)
            RectTransform qCardRt = CreateRect("QuestionCard", hudRoot);
            qCardRt.anchorMin = new Vector2(0.5f, 1f);
            qCardRt.anchorMax = new Vector2(0.5f, 1f);
            qCardRt.pivot = new Vector2(0.5f, 1f);
            qCardRt.anchoredPosition = new Vector2(0f, -60f);
            qCardRt.sizeDelta = new Vector2(1487f, 592f);
            var qCardImg = qCardRt.gameObject.AddComponent<Image>();
            qCardImg.sprite = paperCardSprite;
            qCardImg.color = Color.white;
            qCardImg.raycastTarget = false;

            TMP_Text questionTxt = CreateTmpText("QuestionText", qCardRt, juaSdf, "Pertanyaan...", 64f, Hex("#2D2C5B"), TextAlignmentOptions.MidlineLeft);
            questionTxt.rectTransform.anchorMin = Vector2.zero;
            questionTxt.rectTransform.anchorMax = Vector2.one;
            questionTxt.rectTransform.offsetMin = new Vector2(150f, 110f);
            questionTxt.rectTransform.offsetMax = new Vector2(-150f, -95f);
            questionTxt.textWrappingMode = TextWrappingModes.Normal;
            questionTxt.enableAutoSizing = true;
            questionTxt.fontSizeMin = 32f;
            questionTxt.fontSizeMax = 68f;
            questionTxt.raycastTarget = false;

            // 2x2 Option Buttons
            RectTransform optionsRoot = CreateRect("OptionsGrid", hudRoot);
            StretchFull(optionsRoot, 0f);

            Vector2[] optionPositions =
            {
                new Vector2(163f, -715f),
                new Vector2(1045f, -715f),
                new Vector2(163f, -891f),
                new Vector2(1045f, -891f)
            };
            string[] prefixes = { "A.", "B.", "C.", "D." };
            var optionButtons = new QuizOptionButtonUI[4];

            for (int i = 0; i < 4; i++)
            {
                optionButtons[i] = BuildOptionButton(
                    $"OptionButton_{(char)('A' + i)}",
                    optionsRoot,
                    optionPositions[i],
                    prefixes[i],
                    optDefault,
                    checkSprite,
                    wrongIconSprite,
                    jotiSdf,
                    juaSdf);
            }

            // Screen 3: Result View
            RectTransform resultRoot = CreateRect("ResultViewRoot", quizStage);
            StretchFull(resultRoot, 0f);

            RectTransform resultCardRt = CreateRect("ResultCard", resultRoot);
            resultCardRt.anchorMin = new Vector2(0.5f, 1f);
            resultCardRt.anchorMax = new Vector2(0.5f, 1f);
            resultCardRt.pivot = new Vector2(0.5f, 1f);
            resultCardRt.anchoredPosition = new Vector2(0f, -56f);
            resultCardRt.sizeDelta = new Vector2(1558f, 957f);
            var resultCardImg = resultCardRt.gameObject.AddComponent<Image>();
            resultCardImg.sprite = paperCardSprite;
            resultCardImg.color = Color.white;
            resultCardImg.raycastTarget = false;

            // Header Ribbon "Selesai !"
            RectTransform ribbonRt = CreateRect("TitleRibbon", resultCardRt);
            ribbonRt.anchorMin = new Vector2(0.5f, 1f);
            ribbonRt.anchorMax = new Vector2(0.5f, 1f);
            ribbonRt.pivot = new Vector2(0.5f, 1f);
            ribbonRt.anchoredPosition = new Vector2(0f, 0f);
            ribbonRt.sizeDelta = new Vector2(497f, 127f);
            var ribbonImg = ribbonRt.gameObject.AddComponent<Image>();
            ribbonImg.sprite = indigoBarSprite;
            ribbonImg.color = Color.white;
            ribbonImg.raycastTarget = false;

            TMP_Text ribbonTxt = CreateTmpText("TitleText", ribbonRt, jotiSdf, "Selesai !", 84f, Hex("#FFEFDD"), TextAlignmentOptions.Center);
            StretchFull(ribbonTxt.rectTransform, 8f);
            ribbonTxt.raycastTarget = false;

            // 4 Stat Rows
            TMP_Text correctValTxt = CreateResultStatRow(resultCardRt, "RowBenar", "Benar", "0", -172f, jotiSdf);
            TMP_Text wrongValTxt = CreateResultStatRow(resultCardRt, "RowSalah", "Salah", "0", -289f, jotiSdf);
            TMP_Text scoreValTxt = CreateResultStatRow(resultCardRt, "RowNilaimu", "Nilaimu", "0/100", -406f, jotiSdf);
            TMP_Text highScoreValTxt = CreateResultStatRow(resultCardRt, "RowNilaiTertinggi", "Nilai Tertinggi", "0/100", -529f, jotiSdf);

            // Bottom Navigation Buttons
            Button mainMenuBtn = BuildResultActionButton(
                "ButtonMainMenu",
                resultCardRt,
                new Vector2(152f, -702f),
                new Vector2(626f, 118f),
                rustBarSprite,
                "Halaman Utama",
                jotiSdf);

            Button playAgainBtn = BuildResultActionButton(
                "ButtonPlayAgain",
                resultCardRt,
                new Vector2(800f, -702f),
                new Vector2(626f, 118f),
                indigoBarSprite,
                "Main Lagi",
                jotiSdf);

            resultRoot.gameObject.SetActive(false);

            // Screen 4: Global ExitConfirmationPopup (reuses identical design/components as ARScene)
            ExitConfirmation exitPopupCtrl = BuildGlobalExitConfirmationPopup(canvasGo.transform, juaSdf);

            // Controllers Host
            var controllerGo = new GameObject("QuizControllers");
            var sessionCtrl = controllerGo.AddComponent<QuizSessionController>();
            sessionCtrl.ConfigureBank(bank, 15, 1.75f);

            var uiCtrl = controllerGo.AddComponent<QuizUIController>();
            uiCtrl.ConfigureReferences(
                sessionCtrl,
                exitPopupCtrl,
                safeAreaRt,
                quizStage,
                hudRoot.gameObject,
                exitBtn,
                progressTxt,
                questionTxt,
                optionButtons,
                resultRoot.gameObject,
                correctValTxt,
                wrongValTxt,
                scoreValTxt,
                highScoreValTxt,
                mainMenuBtn,
                playAgainBtn,
                optDefault,
                optCorrect,
                optWrong);

            var sfxSource = controllerGo.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;

            AudioClip sfxAccept = AssetDatabase.LoadAssetAtPath<AudioClip>($"{QuizSfxFolder}/Accept-button.wav");
            AudioClip sfxCancel = AssetDatabase.LoadAssetAtPath<AudioClip>($"{QuizSfxFolder}/Cancel-button.wav");
            AudioClip sfxPopup = AssetDatabase.LoadAssetAtPath<AudioClip>($"{QuizSfxFolder}/Pop-up.wav");
            uiCtrl.ConfigureAudio(sfxSource, sfxAccept, sfxCancel, sfxPopup);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, QuizScenePath);
        }

        private static QuizOptionButtonUI BuildOptionButton(
            string name,
            RectTransform parent,
            Vector2 topLeftPos,
            string prefix,
            Sprite defaultSprite,
            Sprite checkSprite,
            Sprite wrongSprite,
            TMP_FontAsset jotiSdf,
            TMP_FontAsset juaSdf)
        {
            RectTransform rt = CreateRect(name, parent);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftPos;
            rt.sizeDelta = new Vector2(754f, 146f);

            var bgImg = rt.gameObject.AddComponent<Image>();
            bgImg.sprite = defaultSprite;
            bgImg.color = Color.white;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            ColorBlock colors = btn.colors;
            colors.disabledColor = Color.white;
            btn.colors = colors;

            TMP_Text prefixTxt = CreateTmpText("PrefixText", rt, jotiSdf, prefix, 68f, Hex("#2D2C5B"), TextAlignmentOptions.MidlineLeft);
            prefixTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            prefixTxt.rectTransform.anchorMax = new Vector2(0f, 1f);
            prefixTxt.rectTransform.offsetMin = new Vector2(34f, 6f);
            prefixTxt.rectTransform.offsetMax = new Vector2(138f, -6f);
            prefixTxt.raycastTarget = false;

            TMP_Text answerTxt = CreateTmpText("AnswerText", rt, juaSdf, "Pilihan", 42f, Hex("#2D2C5B"), TextAlignmentOptions.MidlineLeft);
            answerTxt.rectTransform.anchorMin = Vector2.zero;
            answerTxt.rectTransform.anchorMax = Vector2.one;
            answerTxt.rectTransform.offsetMin = new Vector2(142f, 12f);
            answerTxt.rectTransform.offsetMax = new Vector2(-88f, -12f);
            answerTxt.textWrappingMode = TextWrappingModes.Normal;
            answerTxt.enableAutoSizing = true;
            answerTxt.fontSizeMin = 22f;
            answerTxt.fontSizeMax = 44f;
            answerTxt.raycastTarget = false;

            RectTransform checkRt = CreateRect("CheckIcon", rt);
            checkRt.anchorMin = new Vector2(1f, 1f);
            checkRt.anchorMax = new Vector2(1f, 1f);
            checkRt.pivot = new Vector2(0.5f, 0.5f);
            checkRt.anchoredPosition = new Vector2(-22f, 20f);
            checkRt.sizeDelta = new Vector2(132f, 132f);
            var checkImg = checkRt.gameObject.AddComponent<Image>();
            checkImg.sprite = checkSprite;
            checkImg.preserveAspect = true;
            checkImg.raycastTarget = false;
            checkRt.gameObject.SetActive(false);

            RectTransform wrongRt = CreateRect("WrongIcon", rt);
            wrongRt.anchorMin = new Vector2(1f, 1f);
            wrongRt.anchorMax = new Vector2(1f, 1f);
            wrongRt.pivot = new Vector2(0.5f, 0.5f);
            wrongRt.anchoredPosition = new Vector2(-14f, 16f);
            wrongRt.sizeDelta = new Vector2(124f, 124f);
            var wrongImg = wrongRt.gameObject.AddComponent<Image>();
            wrongImg.sprite = wrongSprite;
            wrongImg.preserveAspect = true;
            wrongImg.raycastTarget = false;
            wrongRt.gameObject.SetActive(false);

            var optUi = rt.gameObject.AddComponent<QuizOptionButtonUI>();
            optUi.ConfigureReferences(btn, bgImg, prefixTxt, answerTxt, checkRt.gameObject, wrongRt.gameObject);
            return optUi;
        }

        private static TMP_Text CreateResultStatRow(
            RectTransform cardParent,
            string rowName,
            string labelText,
            string defaultValue,
            float yOffset,
            TMP_FontAsset jotiSdf)
        {
            RectTransform rowRt = CreateRect(rowName, cardParent);
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(1f, 1f);
            rowRt.pivot = new Vector2(0.5f, 1f);
            rowRt.anchoredPosition = new Vector2(0f, yOffset);
            rowRt.offsetMin = new Vector2(188f, yOffset - 104f);
            rowRt.offsetMax = new Vector2(-188f, yOffset);

            TMP_Text label = CreateTmpText("Label", rowRt, jotiSdf, labelText, 74f, Hex("#4B498B"), TextAlignmentOptions.MidlineLeft);
            label.rectTransform.anchorMin = new Vector2(0f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.65f, 1f);
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            label.raycastTarget = false;

            TMP_Text val = CreateTmpText("Value", rowRt, jotiSdf, defaultValue, 74f, Hex("#4B498B"), TextAlignmentOptions.MidlineRight);
            val.rectTransform.anchorMin = new Vector2(0.60f, 0f);
            val.rectTransform.anchorMax = new Vector2(1f, 1f);
            val.rectTransform.offsetMin = Vector2.zero;
            val.rectTransform.offsetMax = Vector2.zero;
            val.raycastTarget = false;

            return val;
        }

        private static Button BuildResultActionButton(
            string name,
            RectTransform cardParent,
            Vector2 topLeftPos,
            Vector2 size,
            Sprite bgSprite,
            string labelText,
            TMP_FontAsset jotiSdf)
        {
            RectTransform rt = CreateRect(name, cardParent);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = topLeftPos;
            rt.sizeDelta = size;

            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = bgSprite;
            img.color = Color.white;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text label = CreateTmpText("Label", rt, jotiSdf, labelText, 68f, Hex("#FFEFDD"), TextAlignmentOptions.Center);
            StretchFull(label.rectTransform, 14f);
            label.enableAutoSizing = true;
            label.fontSizeMin = 38f;
            label.fontSizeMax = 68f;
            label.raycastTarget = false;

            return btn;
        }

        private static ExitConfirmation BuildGlobalExitConfirmationPopup(Transform canvasRoot, TMP_FontAsset juaSdf)
        {
            Sprite bgPopUp = AssetDatabase.LoadAssetAtPath<Sprite>($"{PopUpSpritesFolder}/Bg_PopUp.png");
            Sprite bgBack = AssetDatabase.LoadAssetAtPath<Sprite>($"{PopUpSpritesFolder}/Bg_back.png");
            Sprite bgOut = AssetDatabase.LoadAssetAtPath<Sprite>($"{PopUpSpritesFolder}/Bg_out.png");

            RectTransform rootRt = CreateRect("ExitConfirmationPopup", canvasRoot);
            StretchFull(rootRt, 0f);

            RectTransform overlayRt = CreateRect("Overlay", rootRt);
            StretchFull(overlayRt, 0f);
            var overlayImg = overlayRt.gameObject.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.85f);
            overlayImg.raycastTarget = true;

            RectTransform boxRt = CreateRect("PopupPanel", rootRt);
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.anchoredPosition = Vector2.zero;
            boxRt.sizeDelta = new Vector2(960f, 480f);
            var boxImg = boxRt.gameObject.AddComponent<Image>();
            boxImg.sprite = bgPopUp;
            boxImg.color = Color.white;

            TMP_Text promptTxt = CreateTmpText(
                "TextConfirmation",
                boxRt,
                juaSdf,
                "Apakah Anda yakin ingin keluar ke Main Menu?",
                48f,
                Color.white,
                TextAlignmentOptions.Center);
            promptTxt.textWrappingMode = TextWrappingModes.Normal;
            promptTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            promptTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            promptTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            promptTxt.rectTransform.offsetMin = new Vector2(72f, -260f);
            promptTxt.rectTransform.offsetMax = new Vector2(-72f, -68f);
            promptTxt.raycastTarget = false;

            RectTransform cancelRt = CreateRect("ButtonBack", boxRt);
            cancelRt.anchorMin = new Vector2(0.5f, 0.5f);
            cancelRt.anchorMax = new Vector2(0.5f, 0.5f);
            cancelRt.pivot = new Vector2(0.5f, 0.5f);
            cancelRt.anchoredPosition = new Vector2(-205f, -118f);
            cancelRt.sizeDelta = new Vector2(290f, 86f);
            var cancelImg = cancelRt.gameObject.AddComponent<Image>();
            cancelImg.sprite = bgBack;
            var cancelBtn = cancelRt.gameObject.AddComponent<Button>();
            cancelBtn.targetGraphic = cancelImg;
            TMP_Text cancelTxt = CreateTmpText("Label", cancelRt, juaSdf, "Batal", 40f, Color.white, TextAlignmentOptions.Center);
            StretchFull(cancelTxt.rectTransform, 8f);
            cancelTxt.raycastTarget = false;

            RectTransform exitRt = CreateRect("ButtonExit", boxRt);
            exitRt.anchorMin = new Vector2(0.5f, 0.5f);
            exitRt.anchorMax = new Vector2(0.5f, 0.5f);
            exitRt.pivot = new Vector2(0.5f, 0.5f);
            exitRt.anchoredPosition = new Vector2(205f, -118f);
            exitRt.sizeDelta = new Vector2(290f, 86f);
            var exitImg = exitRt.gameObject.AddComponent<Image>();
            exitImg.sprite = bgOut;
            var exitBtn = exitRt.gameObject.AddComponent<Button>();
            exitBtn.targetGraphic = exitImg;
            TMP_Text exitTxt = CreateTmpText("Label", exitRt, juaSdf, "Iya", 40f, Hex("#2D2C5B"), TextAlignmentOptions.Center);
            StretchFull(exitTxt.rectTransform, 8f);
            exitTxt.raycastTarget = false;

            var exitCtrl = canvasRoot.gameObject.AddComponent<ExitConfirmation>();
            exitCtrl.ConfigureReferences(rootRt.gameObject);

            UnityEventTools.AddPersistentListener(cancelBtn.onClick, exitCtrl.HidePopup);
            UnityEventTools.AddPersistentListener(exitBtn.onClick, exitCtrl.ConfirmExit);

            rootRt.gameObject.SetActive(false);
            return exitCtrl;
        }

        public static void EnsureQuizSceneInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == QuizScenePath)
                {
                    if (!scenes[i].enabled)
                        scenes[i] = new EditorBuildSettingsScene(QuizScenePath, true);
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                int insertIdx = scenes.Count;
                for (int i = 0; i < scenes.Count; i++)
                {
                    if (!scenes[i].enabled)
                    {
                        insertIdx = i;
                        break;
                    }
                }
                scenes.Insert(insertIdx, new EditorBuildSettingsScene(QuizScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        private static void StretchFull(RectTransform rt, float padding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        private static TMP_Text CreateTmpText(
            string name,
            Transform parent,
            TMP_FontAsset font,
            string text,
            float size,
            Color color,
            TextAlignmentOptions alignment)
        {
            RectTransform rt = CreateRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
                tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            return tmp;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        private static void EnsureFolderHierarchy(string targetFolder)
        {
            if (AssetDatabase.IsValidFolder(targetFolder))
                return;

            string[] parts = targetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
