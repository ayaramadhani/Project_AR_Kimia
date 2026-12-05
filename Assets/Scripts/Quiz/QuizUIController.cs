using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ARKimia.Quiz
{
    /// <summary>
    /// Event-driven UI controller binding QuizSessionController states to Figma-matched Question, Feedback, Result, and Exit UI.
    /// </summary>
    public class QuizUIController : MonoBehaviour
    {
        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;

        private static readonly string[] OptionPrefixes = { "A.", "B.", "C.", "D." };

        [Header("Core Controllers")]
        [SerializeField] private QuizSessionController sessionController;
        [SerializeField] private ExitConfirmation exitConfirmation;

        [Header("Responsive Layout")]
        [SerializeField] private RectTransform safeAreaRect;
        [SerializeField] private RectTransform quizStage;

        [Header("Question & Feedback View")]
        [SerializeField] private GameObject questionHudRoot;
        [SerializeField] private Button exitButton;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text questionText;
        [SerializeField] private QuizOptionButtonUI[] optionButtons = new QuizOptionButtonUI[4];

        [Header("Result View")]
        [SerializeField] private GameObject resultViewRoot;
        [SerializeField] private TMP_Text correctValueText;
        [SerializeField] private TMP_Text wrongValueText;
        [SerializeField] private TMP_Text scoreValueText;
        [SerializeField] private TMP_Text highScoreValueText;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button playAgainButton;

        [Header("Option Visual Tokens")]
        [SerializeField] private Sprite optionDefaultSprite;
        [SerializeField] private Sprite optionCorrectSprite;
        [SerializeField] private Sprite optionWrongSprite;
        [SerializeField] private Color defaultTextColor = new Color32(0x2D, 0x2C, 0x5B, 0xFF);
        [SerializeField] private Color correctTextColor = new Color32(0x28, 0x84, 0x28, 0xFF);
        [SerializeField] private Color wrongTextColor = new Color32(0xFF, 0xEF, 0xDD, 0xFF);

        [Header("Audio / SFX")]
        [SerializeField] private AudioSource sfxAudioSource;
        [SerializeField] private AudioClip sfxAcceptClip;
        [SerializeField] private AudioClip sfxCancelClip;
        [SerializeField] private AudioClip sfxPopupClip;

        private bool isSubscribed;
        private bool buttonsWired;
        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;
        private Rect lastSafeArea = Rect.zero;

        public QuizSessionController Session => sessionController;
        public ExitConfirmation ExitConfirmation => exitConfirmation;
        public RectTransform SafeAreaRect => safeAreaRect;
        public RectTransform QuizStage => quizStage;
        public GameObject QuestionHudRoot => questionHudRoot;
        public GameObject ResultViewRoot => resultViewRoot;
        public Button ExitButton => exitButton;
        public TMP_Text ProgressText => progressText;
        public TMP_Text QuestionText => questionText;
        public IReadOnlyList<QuizOptionButtonUI> OptionButtons => optionButtons;
        public TMP_Text CorrectValueText => correctValueText;
        public TMP_Text WrongValueText => wrongValueText;
        public TMP_Text ScoreValueText => scoreValueText;
        public TMP_Text HighScoreValueText => highScoreValueText;
        public Button MainMenuButton => mainMenuButton;
        public Button PlayAgainButton => playAgainButton;
        public AudioSource SfxAudioSource => sfxAudioSource;
        public AudioClip SfxAcceptClip => sfxAcceptClip;
        public AudioClip SfxCancelClip => sfxCancelClip;
        public AudioClip SfxPopupClip => sfxPopupClip;
        public AudioClip LastPlayedSfxClip { get; private set; }
        public int PlayedSfxCount { get; private set; }

        public void ConfigureReferences(
            QuizSessionController session,
            ExitConfirmation exitPopup,
            RectTransform safeArea,
            RectTransform stage,
            GameObject hudRoot,
            Button topLeftExitButton,
            TMP_Text progressTxt,
            TMP_Text questionTxt,
            QuizOptionButtonUI[] options,
            GameObject resultRoot,
            TMP_Text correctTxt,
            TMP_Text wrongTxt,
            TMP_Text scoreTxt,
            TMP_Text highScoreTxt,
            Button mainMenuBtn,
            Button playAgainBtn,
            Sprite defaultSprite,
            Sprite correctSprite,
            Sprite wrongSprite)
        {
            sessionController = session;
            exitConfirmation = exitPopup;
            safeAreaRect = safeArea;
            quizStage = stage;
            questionHudRoot = hudRoot;
            exitButton = topLeftExitButton;
            progressText = progressTxt;
            questionText = questionTxt;
            optionButtons = options;
            resultViewRoot = resultRoot;
            correctValueText = correctTxt;
            wrongValueText = wrongTxt;
            scoreValueText = scoreTxt;
            highScoreValueText = highScoreTxt;
            mainMenuButton = mainMenuBtn;
            playAgainButton = playAgainBtn;
            optionDefaultSprite = defaultSprite;
            optionCorrectSprite = correctSprite;
            optionWrongSprite = wrongSprite;
        }

        public void ConfigureAudio(AudioSource source, AudioClip acceptClip, AudioClip cancelClip, AudioClip popupClip)
        {
            sfxAudioSource = source;
            sfxAcceptClip = acceptClip;
            sfxCancelClip = cancelClip;
            sfxPopupClip = popupClip;
        }

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            ApplySafeAreaAndScale();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                HandleBackInput();
            }
        }

        private void LateUpdate()
        {
            if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight || Screen.safeArea != lastSafeArea)
            {
                ApplySafeAreaAndScale();
            }
        }

        public void EnsureInitialized()
        {
            WireStaticButtons();
            SubscribeEvents();
        }

        public void FitStageToViewport()
        {
            ApplySafeAreaAndScale();
        }

        private void ApplySafeAreaAndScale()
        {
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            lastSafeArea = Screen.safeArea;

            if (safeAreaRect != null && Screen.width > 0 && Screen.height > 0)
            {
                Rect safe = Screen.safeArea;
                Vector2 anchorMin = new Vector2(safe.x / Screen.width, safe.y / Screen.height);
                Vector2 anchorMax = new Vector2((safe.x + safe.width) / Screen.width, (safe.y + safe.height) / Screen.height);
                safeAreaRect.anchorMin = anchorMin;
                safeAreaRect.anchorMax = anchorMax;
                safeAreaRect.offsetMin = Vector2.zero;
                safeAreaRect.offsetMax = Vector2.zero;
            }

            if (quizStage == null)
                return;

            RectTransform parentRt = quizStage.parent as RectTransform;
            if (parentRt == null || parentRt.rect.width <= 0f || parentRt.rect.height <= 0f)
                return;

            float scale = Mathf.Min(
                parentRt.rect.width / ReferenceWidth,
                parentRt.rect.height / ReferenceHeight);

            if (scale > 0f)
            {
                quizStage.localScale = new Vector3(scale, scale, 1f);
            }
        }

        private void WireStaticButtons()
        {
            if (buttonsWired)
                return;

            if (exitButton != null)
                exitButton.onClick.AddListener(HandleExitButtonClicked);

            if (mainMenuButton != null)
                mainMenuButton.onClick.AddListener(HandleMainMenuClicked);

            if (playAgainButton != null)
                playAgainButton.onClick.AddListener(HandlePlayAgainClicked);

            buttonsWired = true;
        }

        private void SubscribeEvents()
        {
            if (isSubscribed)
                return;

            if (sessionController != null)
            {
                sessionController.OnQuestionPresented += HandleQuestionPresented;
                sessionController.OnAnswerEvaluated += HandleAnswerEvaluated;
                sessionController.OnSessionCompleted += HandleSessionCompleted;
                sessionController.OnPauseChanged += HandlePauseChanged;
            }

            if (exitConfirmation != null)
            {
                exitConfirmation.OnPopupOpened += HandleExitPopupOpened;
                exitConfirmation.OnPopupClosed += HandleExitPopupClosed;
                exitConfirmation.OnExitConfirmed += HandleExitConfirmed;
            }

            isSubscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!isSubscribed)
                return;

            if (sessionController != null)
            {
                sessionController.OnQuestionPresented -= HandleQuestionPresented;
                sessionController.OnAnswerEvaluated -= HandleAnswerEvaluated;
                sessionController.OnSessionCompleted -= HandleSessionCompleted;
                sessionController.OnPauseChanged -= HandlePauseChanged;
            }

            if (exitConfirmation != null)
            {
                exitConfirmation.OnPopupOpened -= HandleExitPopupOpened;
                exitConfirmation.OnPopupClosed -= HandleExitPopupClosed;
                exitConfirmation.OnExitConfirmed -= HandleExitConfirmed;
            }

            isSubscribed = false;
        }

        private void HandleQuestionPresented(QuizQuestionData question, int questionNumber, int totalQuestions)
        {
            if (resultViewRoot != null)
                resultViewRoot.SetActive(false);

            if (questionHudRoot != null)
                questionHudRoot.SetActive(true);

            ApplySafeAreaAndScale();

            if (progressText != null)
                progressText.text = $"{questionNumber}/{totalQuestions}";

            if (questionText != null)
                questionText.text = question != null ? question.questionText : string.Empty;

            if (optionButtons != null)
            {
                for (int i = 0; i < optionButtons.Length; i++)
                {
                    QuizOptionButtonUI optBtn = optionButtons[i];
                    if (optBtn == null)
                        continue;

                    string prefix = i < OptionPrefixes.Length ? OptionPrefixes[i] : $"{(char)('A' + i)}.";
                    string answer = question != null ? question.GetOption(i) : string.Empty;
                    optBtn.BindOption(i, prefix, answer, HandleOptionSelected);
                    optBtn.SetDefaultVisual(optionDefaultSprite, defaultTextColor);
                }

                if (EventSystem.current != null && optionButtons.Length > 0 && optionButtons[0] != null && optionButtons[0].Button != null)
                    EventSystem.current.SetSelectedGameObject(optionButtons[0].Button.gameObject);
            }
        }

        private void HandleOptionSelected(int optionIndex)
        {
            if (sessionController != null)
                sessionController.SubmitAnswer(optionIndex);
        }

        private void HandleAnswerEvaluated(int selectedOptionIndex, int correctOptionIndex, bool isCorrect)
        {
            PlaySfx(isCorrect ? sfxAcceptClip : sfxCancelClip);

            if (optionButtons == null)
                return;

            for (int i = 0; i < optionButtons.Length; i++)
            {
                QuizOptionButtonUI optBtn = optionButtons[i];
                if (optBtn == null)
                    continue;

                bool optionIsCorrect = i == correctOptionIndex;
                optBtn.SetFeedbackVisual(
                    optionIsCorrect,
                    optionCorrectSprite,
                    optionWrongSprite,
                    correctTextColor,
                    wrongTextColor);
            }
        }

        private void HandleSessionCompleted(QuizResultData result)
        {
            if (questionHudRoot != null)
                questionHudRoot.SetActive(false);

            if (resultViewRoot != null)
                resultViewRoot.SetActive(true);

            ApplySafeAreaAndScale();

            if (correctValueText != null)
                correctValueText.text = result.CorrectCount.ToString();

            if (wrongValueText != null)
                wrongValueText.text = result.WrongCount.ToString();

            if (scoreValueText != null)
                scoreValueText.text = $"{result.Score}/100";

            if (highScoreValueText != null)
                highScoreValueText.text = $"{result.HighScore}/100";

            if (EventSystem.current != null && playAgainButton != null)
                EventSystem.current.SetSelectedGameObject(playAgainButton.gameObject);
        }

        private void HandlePauseChanged(bool paused)
        {
            if (optionButtons == null || sessionController == null)
                return;

            bool allowInput = !paused && sessionController.CurrentState == QuizState.Question;
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] != null)
                    optionButtons[i].SetInteractable(allowInput);
            }
        }

        private void HandleExitButtonClicked()
        {
            if (exitConfirmation != null)
                exitConfirmation.ShowPopup();
        }

        private void HandleExitPopupOpened()
        {
            if (sessionController != null)
                sessionController.SetPaused(true);

            PlaySfx(sfxPopupClip, suppressWhenAudioManagerActive: true);
        }

        private void HandleExitPopupClosed()
        {
            if (sessionController != null)
                sessionController.SetPaused(false);

            PlaySfx(sfxCancelClip, suppressWhenAudioManagerActive: true);
        }

        private void HandleExitConfirmed()
        {
            PlaySfx(sfxAcceptClip, surviveSceneLoad: true, suppressWhenAudioManagerActive: true);
        }

        private static float GetSoundVolume01()
        {
            return Mathf.Clamp01(PlayerPrefs.GetFloat("SoundVolume", 100f) / 100f);
        }

        private void PlaySfx(AudioClip clip, bool surviveSceneLoad = false, bool suppressWhenAudioManagerActive = false)
        {
            if (clip == null)
                return;

            LastPlayedSfxClip = clip;
            PlayedSfxCount++;

            if (suppressWhenAudioManagerActive && AudioManager.Instance != null)
                return;

            float volume = GetSoundVolume01();
            if (volume <= 0f || !Application.isPlaying)
                return;

            if (surviveSceneLoad)
            {
                var transientGo = new GameObject("QuizTransientSfx");
                DontDestroyOnLoad(transientGo);
                var transientSource = transientGo.AddComponent<AudioSource>();
                transientSource.playOnAwake = false;
                transientSource.loop = false;
                transientSource.spatialBlend = 0f;
                transientSource.PlayOneShot(clip, volume);
                Destroy(transientGo, clip.length + 0.1f);
                return;
            }

            if (sfxAudioSource == null)
            {
                sfxAudioSource = GetComponent<AudioSource>();
                if (sfxAudioSource == null)
                    sfxAudioSource = gameObject.AddComponent<AudioSource>();
                sfxAudioSource.playOnAwake = false;
                sfxAudioSource.loop = false;
                sfxAudioSource.spatialBlend = 0f;
            }

            sfxAudioSource.PlayOneShot(clip, volume);
        }

        private void HandleMainMenuClicked()
        {
            SceneManager.LoadScene("MainMenu");
        }

        private void HandlePlayAgainClicked()
        {
            if (sessionController != null)
                sessionController.StartNewSession();
        }

        private void HandleBackInput()
        {
            if (exitConfirmation != null && exitConfirmation.IsPopupOpen)
            {
                exitConfirmation.HidePopup();
                return;
            }

            if (sessionController != null && sessionController.CurrentState == QuizState.Result)
            {
                HandleMainMenuClicked();
                return;
            }

            HandleExitButtonClicked();
        }
    }
}
