using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARKimia.Quiz
{
    public enum QuizState
    {
        Question,
        Feedback,
        Result
    }

    public struct QuizResultData
    {
        public int CorrectCount;
        public int WrongCount;
        public int TotalQuestions;
        public int Score;
        public int HighScore;
        public bool IsNewHighScore;
    }

    /// <summary>
    /// Manages question randomization, answer evaluation, pause state, score calculation, and persistent high score.
    /// </summary>
    public class QuizSessionController : MonoBehaviour
    {
        private const string FallbackBankResourcePath = "QuizData/QuizQuestionBank";

        [Header("Question Bank")]
        [SerializeField] private QuizQuestionBankSO questionBank;
        [SerializeField] [Min(1)] private int questionsPerSession = 15;

        [Header("Timing")]
        [SerializeField] [Range(1.5f, 2.0f)] private float autoAdvanceDelaySeconds = 1.75f;
        [SerializeField] private bool autoStartOnStart = true;

        private readonly List<QuizQuestionData> sessionQuestions = new List<QuizQuestionData>();
        private System.Random fallbackRng;
        private float feedbackTimerRemaining;

        public QuizState CurrentState { get; private set; } = QuizState.Question;
        public bool IsPaused { get; private set; }
        public int CurrentQuestionIndex { get; private set; }
        public int CurrentQuestionNumber => sessionQuestions.Count > 0 ? CurrentQuestionIndex + 1 : 0;
        public int TotalQuestionsInSession => sessionQuestions.Count;
        public int CorrectCount { get; private set; }
        public int WrongCount { get; private set; }
        public float AutoAdvanceDelaySeconds => autoAdvanceDelaySeconds;
        public float FeedbackTimerRemaining => feedbackTimerRemaining;
        public QuizQuestionBankSO QuestionBank => questionBank;
        public IReadOnlyList<QuizQuestionData> SessionQuestions => sessionQuestions;

        public QuizQuestionData CurrentQuestion =>
            (CurrentQuestionIndex >= 0 && CurrentQuestionIndex < sessionQuestions.Count)
                ? sessionQuestions[CurrentQuestionIndex]
                : null;

        public event Action<QuizQuestionData, int, int> OnQuestionPresented;
        public event Action<int, int, bool> OnAnswerEvaluated;
        public event Action<QuizResultData> OnSessionCompleted;
        public event Action<bool> OnPauseChanged;

        public void ConfigureBank(QuizQuestionBankSO bank, int sessionCount = 15, float feedbackDelay = 1.75f)
        {
            questionBank = bank;
            questionsPerSession = Mathf.Max(1, sessionCount);
            autoAdvanceDelaySeconds = Mathf.Clamp(feedbackDelay, 1.5f, 2.0f);
        }

        private void Start()
        {
            if (autoStartOnStart)
            {
                StartNewSession();
            }
        }

        private void Update()
        {
            TickFeedbackTimer(Time.unscaledDeltaTime);
        }

        public void StartNewSession(System.Random rngOverride = null)
        {
            if (questionBank == null)
                questionBank = Resources.Load<QuizQuestionBankSO>(FallbackBankResourcePath);

            sessionQuestions.Clear();
            CorrectCount = 0;
            WrongCount = 0;
            CurrentQuestionIndex = 0;
            feedbackTimerRemaining = 0f;
            IsPaused = false;

            if (questionBank == null)
            {
                Debug.LogError("[QuizSessionController] QuizQuestionBankSO missing.");
                return;
            }

            List<QuizQuestionData> pool = questionBank.GetValidQuestions();
            if (pool.Count == 0)
            {
                Debug.LogError("[QuizSessionController] Question bank has no valid questions.");
                return;
            }

            System.Random rng = rngOverride ?? (fallbackRng ??= new System.Random());
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                QuizQuestionData tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }

            int takeCount = Mathf.Min(questionsPerSession, pool.Count);
            for (int i = 0; i < takeCount; i++)
            {
                sessionQuestions.Add(pool[i]);
            }

            CurrentState = QuizState.Question;
            OnPauseChanged?.Invoke(false);
            OnQuestionPresented?.Invoke(CurrentQuestion, 1, sessionQuestions.Count);
        }

        public bool SubmitAnswer(int optionIndex)
        {
            if (CurrentState != QuizState.Question || IsPaused)
                return false;

            QuizQuestionData q = CurrentQuestion;
            if (q == null || optionIndex < 0 || optionIndex > 3)
                return false;

            bool isCorrect = optionIndex == q.correctOptionIndex;
            if (isCorrect)
                CorrectCount++;
            else
                WrongCount++;

            CurrentState = QuizState.Feedback;
            feedbackTimerRemaining = Mathf.Clamp(autoAdvanceDelaySeconds, 1.5f, 2.0f);
            OnAnswerEvaluated?.Invoke(optionIndex, q.correctOptionIndex, isCorrect);
            return true;
        }

        public void SetPaused(bool paused)
        {
            if (IsPaused == paused)
                return;

            IsPaused = paused;
            OnPauseChanged?.Invoke(paused);
        }

        public void TickFeedbackTimer(float deltaSeconds)
        {
            if (CurrentState != QuizState.Feedback || IsPaused || deltaSeconds <= 0f)
                return;

            feedbackTimerRemaining -= deltaSeconds;
            if (feedbackTimerRemaining <= 0f)
            {
                feedbackTimerRemaining = 0f;
                AdvanceToNextOrFinish();
            }
        }

        public static int CalculateScore(int correctCount, int totalQuestions)
        {
            if (totalQuestions <= 0)
                return 0;

            return Mathf.Clamp(Mathf.RoundToInt((correctCount / (float)totalQuestions) * 100f), 0, 100);
        }

        private void AdvanceToNextOrFinish()
        {
            if (CurrentQuestionIndex + 1 < sessionQuestions.Count)
            {
                CurrentQuestionIndex++;
                CurrentState = QuizState.Question;
                OnQuestionPresented?.Invoke(CurrentQuestion, CurrentQuestionIndex + 1, sessionQuestions.Count);
                return;
            }

            int total = sessionQuestions.Count;
            int score = CalculateScore(CorrectCount, total);
            bool isNewRecord = ProgressSaveManager.TryUpdateQuizHighScore(score);
            int highScore = ProgressSaveManager.GetQuizHighScore();

            CurrentState = QuizState.Result;
            OnSessionCompleted?.Invoke(new QuizResultData
            {
                CorrectCount = CorrectCount,
                WrongCount = WrongCount,
                TotalQuestions = total,
                Score = score,
                HighScore = highScore,
                IsNewHighScore = isNewRecord
            });
        }
    }
}
