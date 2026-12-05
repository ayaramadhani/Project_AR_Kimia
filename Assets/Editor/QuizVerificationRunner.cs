using System;
using System.Collections.Generic;
using System.Reflection;
using ARKimia.Quiz;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ARKimia.EditorTools
{
    public static class QuizVerificationRunner
    {
        private const string QuizScenePath = "Assets/Scenes/QuizScene.unity";
        private const string ProgressPrefsKey = "AR_KIMIA_PROGRESS_V1";
        private const string MusicPrefsKey = "MusicVolume";
        private const string SoundPrefsKey = "SoundVolume";

        public static void VerifyQuizBatch()
        {
            VerifyQuizInMemory();
            EditorSceneManager.OpenScene(QuizScenePath, OpenSceneMode.Single);
            Debug.Log("[QuizVerificationRunner] ALL MODE QUIZ CHECKS PASSED (Q1-Q8).");
        }

        [MenuItem("AR Kimia/Verify Mode Quiz Mechanics")]
        public static void VerifyQuizInMemory()
        {
            bool hadProgress = PlayerPrefs.HasKey(ProgressPrefsKey);
            string prevProgress = hadProgress ? PlayerPrefs.GetString(ProgressPrefsKey, string.Empty) : string.Empty;
            bool hadMusic = PlayerPrefs.HasKey(MusicPrefsKey);
            float prevMusic = PlayerPrefs.GetFloat(MusicPrefsKey, 100f);
            bool hadSound = PlayerPrefs.HasKey(SoundPrefsKey);
            float prevSound = PlayerPrefs.GetFloat(SoundPrefsKey, 100f);

            ProgressSaveManager.ResetAllProgress();

            try
            {
                VerifyCore();
            }
            finally
            {
                ProgressSaveManager.ResetAllProgress();
                if (hadProgress)
                {
                    PlayerPrefs.SetString(ProgressPrefsKey, prevProgress);
                }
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
        }

        private static void VerifyCore()
        {
            // Q8a. BuildSettings + Scene sanity
            var buildScenes = EditorBuildSettings.scenes;
            bool hasQuiz = false;
            for (int i = 0; i < buildScenes.Length; i++)
            {
                if (buildScenes[i].path == QuizScenePath && buildScenes[i].enabled)
                    hasQuiz = true;
            }
            Assert(hasQuiz, "Q8a failed: QuizScene.unity missing or disabled in EditorBuildSettings.");

            EditorSceneManager.OpenScene(QuizScenePath, OpenSceneMode.Single);

            int missingScripts = 0;
            foreach (GameObject go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
            {
                missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            }
            Assert(missingScripts == 0, $"Q8a failed: QuizScene has {missingScripts} missing script(s).");

            QuizSessionController session = UnityEngine.Object.FindAnyObjectByType<QuizSessionController>(FindObjectsInactive.Include);
            QuizUIController ui = UnityEngine.Object.FindAnyObjectByType<QuizUIController>(FindObjectsInactive.Include);
            ExitConfirmation exitCtrl = UnityEngine.Object.FindAnyObjectByType<ExitConfirmation>(FindObjectsInactive.Include);
            Assert(session != null && ui != null && exitCtrl != null, "Q8a failed: Core Quiz controllers missing in QuizScene.");

            // Invoke Unity EditMode lifecycle hooks cleanly
            var uiAwake = typeof(QuizUIController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            var uiOnEnable = typeof(QuizUIController).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
            uiAwake?.Invoke(ui, null);
            uiOnEnable?.Invoke(ui, null);

            // Q9a. SFX asset wiring sanity
            Assert(ui.SfxAudioSource != null, "Q9a failed: SfxAudioSource missing on QuizUIController.");
            Assert(ui.SfxAcceptClip != null && ui.SfxAcceptClip.name == "Accept-button", "Q9a failed: SfxAcceptClip must be Accept-button.");
            Assert(ui.SfxCancelClip != null && ui.SfxCancelClip.name == "Cancel-button", "Q9a failed: SfxCancelClip must be Cancel-button.");
            Assert(ui.SfxPopupClip != null && ui.SfxPopupClip.name == "Pop-up", "Q9a failed: SfxPopupClip must be Pop-up.");

            // Q1. Bank integrity (25 distinct valid questions)
            QuizQuestionBankSO bank = session.QuestionBank;
            Assert(bank != null, "Q1 failed: QuestionBank missing on QuizSessionController.");
            List<QuizQuestionData> validBank = bank.GetValidQuestions();
            Assert(validBank.Count == 25, $"Q1 failed: Expected 25 valid questions, got {validBank.Count}.");

            var distinctTexts = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < validBank.Count; i++)
            {
                Assert(distinctTexts.Add(validBank[i].questionText.Trim()), $"Q1 failed: Duplicate question text at index {i}.");
            }

            // Q2. Randomizer & Anti-Duplicate across 10 sessions
            string firstOrder = null;
            bool sawDifferentOrder = false;
            for (int seed = 100; seed < 110; seed++)
            {
                session.StartNewSession(new System.Random(seed));
                Assert(session.TotalQuestionsInSession == 15, $"Q2 failed: Expected 15 questions in session, got {session.TotalQuestionsInSession}.");

                var seenInSession = new HashSet<string>(StringComparer.Ordinal);
                var orderSig = new System.Text.StringBuilder();
                for (int q = 0; q < session.SessionQuestions.Count; q++)
                {
                    string qt = session.SessionQuestions[q].questionText;
                    Assert(seenInSession.Add(qt), $"Q2 failed: Duplicate question appeared inside session seed={seed}.");
                    orderSig.Append(qt.GetHashCode()).Append(',');
                }

                string sig = orderSig.ToString();
                if (firstOrder == null)
                    firstOrder = sig;
                else if (sig != firstOrder)
                    sawDifferentOrder = true;
            }
            Assert(sawDifferentOrder, "Q2 failed: Randomizer produced identical question order across 10 seeds.");

            // Q3. Question State (Screen 1)
            session.StartNewSession(new System.Random(42));
            Assert(session.CurrentState == QuizState.Question, "Q3 failed: Session must start in Question state.");
            Assert(ui.QuestionHudRoot.activeSelf && !ui.ResultViewRoot.activeSelf && !exitCtrl.IsPopupOpen,
                "Q3 failed: Question HUD must be visible while Result & Exit Popup are hidden.");
            Assert(ui.ProgressText.text == "1/15", $"Q3 failed: Expected '1/15', got '{ui.ProgressText.text}'.");
            Assert(!string.IsNullOrWhiteSpace(ui.QuestionText.text), "Q3 failed: QuestionText is empty.");

            string[] prefixes = { "A.", "B.", "C.", "D." };
            for (int i = 0; i < 4; i++)
            {
                QuizOptionButtonUI opt = ui.OptionButtons[i];
                Assert(opt != null && opt.Button.interactable, $"Q3 failed: Option {i} must be active and interactable.");
                Assert(opt.PrefixText.text == prefixes[i] && !string.IsNullOrWhiteSpace(opt.AnswerText.text),
                    $"Q3 failed: Option {i} prefix/text invalid.");
                Assert(!opt.CheckIcon.activeSelf && !opt.WrongIcon.activeSelf,
                    $"Q3 failed: Feedback icons must start hidden on option {i}.");
                Assert(opt.Button.colors.disabledColor == Color.white,
                    $"Q3 failed: Disabled color on option {i} must be white to preserve sprite colors.");
            }

            // Q4. Feedback State, Input Lock, Visuals & Double-Tap Immunity (Screen 2)
            QuizQuestionData q1 = session.CurrentQuestion;
            int wrongIdx = (q1.correctOptionIndex + 1) % 4;
            ui.OptionButtons[wrongIdx].Button.onClick.Invoke();
            Assert(ui.LastPlayedSfxClip == ui.SfxCancelClip, "Q9b failed: Wrong answer must trigger Cancel SFX.");

            Assert(session.CurrentState == QuizState.Feedback && session.WrongCount == 1 && session.CorrectCount == 0,
                "Q4 failed: Pressing wrong option must enter Feedback state with WrongCount=1.");

            for (int i = 0; i < 4; i++)
            {
                QuizOptionButtonUI opt = ui.OptionButtons[i];
                bool expectCorrect = i == q1.correctOptionIndex;
                Assert(!opt.Button.interactable, $"Q4 failed: Option {i} must lock during Feedback.");
                Assert(opt.CheckIcon.activeSelf == expectCorrect && opt.WrongIcon.activeSelf == !expectCorrect,
                    $"Q4 failed: Option {i} feedback icon mismatch (expectCorrect={expectCorrect}).");
                Assert(opt.BackgroundImage.sprite.name == (expectCorrect ? "option_correct" : "option_wrong"),
                    $"Q4 failed: Option {i} feedback sprite mismatch ({opt.BackgroundImage.sprite.name}).");
            }

            // Double-tap attempt during Feedback must be ignored
            Assert(!session.SubmitAnswer(q1.correctOptionIndex) && session.CorrectCount == 0 && session.WrongCount == 1,
                "Q4 failed: Double-tap during Feedback must not alter score.");

            // Tick 1.0s (< 1.75s) -> still on question 1/15 in Feedback
            session.TickFeedbackTimer(1.0f);
            Assert(session.CurrentState == QuizState.Feedback && session.CurrentQuestionNumber == 1,
                "Q4 failed: Auto-advance must wait until full feedback delay completes.");

            // Q5. Global Exit Confirmation Pause & Resume (Screen 4)
            ui.ExitButton.onClick.Invoke();
            Assert(exitCtrl.IsPopupOpen && session.IsPaused,
                "Q5 failed: Opening ExitConfirmation must pause QuizSession.");
            Assert(ui.LastPlayedSfxClip == ui.SfxPopupClip, "Q9c failed: Opening Exit popup must trigger Pop-up SFX.");

            float remainingBeforePause = session.FeedbackTimerRemaining;
            session.TickFeedbackTimer(5.0f);
            Assert(session.CurrentState == QuizState.Feedback && Mathf.Approximately(session.FeedbackTimerRemaining, remainingBeforePause),
                "Q5 failed: Auto-advance timer must freeze while ExitConfirmation popup is open.");

            Button cancelBtn = exitCtrl.PopupPanel.transform.Find("PopupPanel/ButtonBack").GetComponent<Button>();
            Button confirmExitBtn = exitCtrl.PopupPanel.transform.Find("PopupPanel/ButtonExit").GetComponent<Button>();
            Assert(cancelBtn.onClick.GetPersistentEventCount() >= 1 && cancelBtn.onClick.GetPersistentMethodName(0) == "HidePopup",
                "Q5 failed: ButtonBack must persistently wire ExitConfirmation.HidePopup.");
            Assert(confirmExitBtn.onClick.GetPersistentEventCount() >= 1 && confirmExitBtn.onClick.GetPersistentMethodName(0) == "ConfirmExit",
                "Q5 failed: ButtonExit must persistently wire ExitConfirmation.ConfirmExit.");

            exitCtrl.HidePopup();
            Assert(!exitCtrl.IsPopupOpen && !session.IsPaused,
                "Q5 failed: HidePopup must close ExitConfirmation and unpause session.");
            Assert(ui.LastPlayedSfxClip == ui.SfxCancelClip, "Q9d failed: Canceling Exit popup must trigger Cancel SFX.");

            // Complete remaining feedback delay -> moves to Question 2/15
            session.TickFeedbackTimer(1.0f);
            Assert(session.CurrentState == QuizState.Question && session.CurrentQuestionNumber == 2 && ui.ProgressText.text == "2/15",
                $"Q5/Q4 failed: Expected transition to Question 2/15, got state={session.CurrentState} q={ui.ProgressText.text}.");
            Assert(ui.OptionButtons[0].Button.interactable && ui.OptionButtons[0].BackgroundImage.sprite.name == "option_default",
                "Q4 failed: Options must reset to default interactable visuals on next question.");

            // Also verify pausing during Question State blocks SubmitAnswer and resumes cleanly
            ui.ExitButton.onClick.Invoke();
            Assert(!session.SubmitAnswer(session.CurrentQuestion.correctOptionIndex),
                "Q5 failed: Submitting answer while ExitConfirmation open must be blocked.");
            exitCtrl.HidePopup();
            Assert(session.SubmitAnswer(session.CurrentQuestion.correctOptionIndex) && session.CorrectCount == 1,
                "Q5 failed: Answering after closing ExitConfirmation must succeed.");
            Assert(ui.LastPlayedSfxClip == ui.SfxAcceptClip, "Q9e failed: Correct answer must trigger Accept SFX.");

            // Q9f. ConfirmExit delegate triggers Accept SFX (without calling SceneManager.LoadScene in EditMode)
            var onExitConfirmedField = typeof(ExitConfirmation).GetField("OnExitConfirmed", BindingFlags.Instance | BindingFlags.NonPublic);
            var onExitConfirmedDel = onExitConfirmedField?.GetValue(exitCtrl) as System.Action;
            Assert(onExitConfirmedDel != null, "Q9f failed: ExitConfirmation.OnExitConfirmed must be subscribed by QuizUIController.");
            int prevSfxCount = ui.PlayedSfxCount;
            onExitConfirmedDel.Invoke();
            Assert(ui.LastPlayedSfxClip == ui.SfxAcceptClip && ui.PlayedSfxCount == prevSfxCount + 1,
                "Q9f failed: ConfirmExit event must trigger Accept SFX.");

            // Q6. Score Formula checks
            Assert(QuizSessionController.CalculateScore(0, 15) == 0, "Q6 failed: 0/15 -> 0");
            Assert(QuizSessionController.CalculateScore(8, 15) == 53, "Q6 failed: 8/15 -> 53");
            Assert(QuizSessionController.CalculateScore(14, 15) == 93, "Q6 failed: 14/15 -> 93");
            Assert(QuizSessionController.CalculateScore(15, 15) == 100, "Q6 failed: 15/15 -> 100");

            // Q7. Full 15-Question Session & High Score Persistence + Reset
            PlayerPrefs.SetFloat(MusicPrefsKey, 77f);
            PlayerPrefs.SetFloat(SoundPrefsKey, 66f);
            ProgressSaveManager.ResetAllProgress();
            Assert(ProgressSaveManager.GetQuizHighScore() == 0, "Q7 failed: Initial HighScore must be 0.");

            // Session A: 8 correct, 7 wrong -> 53/100 (New High Score)
            session.StartNewSession(new System.Random(1));
            PlayCompleteSession(session, ui, 8);
            Assert(session.CurrentState == QuizState.Result && !ui.QuestionHudRoot.activeSelf && ui.ResultViewRoot.activeSelf,
                "Q7 failed: Must display ResultViewRoot after question 15.");
            Assert(ui.CorrectValueText.text == "8" && ui.WrongValueText.text == "7" &&
                   ui.ScoreValueText.text == "53/100" && ui.HighScoreValueText.text == "53/100",
                $"Q7 failed: Result texts mismatch (C={ui.CorrectValueText.text}, W={ui.WrongValueText.text}, S={ui.ScoreValueText.text}, H={ui.HighScoreValueText.text}).");
            Assert(ProgressSaveManager.GetQuizHighScore() == 53, "Q7 failed: HighScore 53 must persist.");

            // Click "Main Lagi" -> Session B: 5 correct, 10 wrong -> 33/100 (High Score remains 53/100)
            ui.PlayAgainButton.onClick.Invoke();
            Assert(session.CurrentState == QuizState.Question && session.CurrentQuestionNumber == 1 && ui.ProgressText.text == "1/15",
                "Q7 failed: Main Lagi must reset to question 1/15.");
            PlayCompleteSession(session, ui, 5);
            Assert(ui.ScoreValueText.text == "33/100" && ui.HighScoreValueText.text == "53/100" && ProgressSaveManager.GetQuizHighScore() == 53,
                "Q7 failed: Lower score 33 must NOT overwrite HighScore 53.");

            // Click "Main Lagi" -> Session C: 14 correct, 1 wrong -> 93/100 (New High Score)
            ui.PlayAgainButton.onClick.Invoke();
            PlayCompleteSession(session, ui, 14);
            Assert(ui.ScoreValueText.text == "93/100" && ui.HighScoreValueText.text == "93/100" && ProgressSaveManager.GetQuizHighScore() == 93,
                "Q7 failed: Higher score 93 must overwrite HighScore to 93.");

            // Reset progress clears quizHighScore but keeps audio settings
            ProgressSaveManager.ResetAllProgress();
            Assert(ProgressSaveManager.GetQuizHighScore() == 0 &&
                   Mathf.Approximately(PlayerPrefs.GetFloat(MusicPrefsKey), 77f) &&
                   Mathf.Approximately(PlayerPrefs.GetFloat(SoundPrefsKey), 66f),
                "Q7 failed: ResetAllProgress must reset quizHighScore to 0 without touching audio settings.");

            // Early Exit simulation (progress discarded, high score unchanged)
            ProgressSaveManager.TryUpdateQuizHighScore(53);
            ui.PlayAgainButton.onClick.Invoke();
            ui.OptionButtons[session.CurrentQuestion.correctOptionIndex].Button.onClick.Invoke();
            Assert(ProgressSaveManager.GetQuizHighScore() == 53,
                "Q7 failed: Incomplete session must not affect saved HighScore.");

            // Q8b. Verify GameMode.unity links OpenQuiz cleanly
            EditorSceneManager.OpenScene("Assets/Scenes/GameMode.unity", OpenSceneMode.Single);
            var gmCtrl = UnityEngine.Object.FindAnyObjectByType<GameModeController>(FindObjectsInactive.Include);
            Assert(gmCtrl != null, "Q8b failed: GameModeController missing in GameMode.unity.");
            bool foundQuizBinding = false;
            foreach (Button btn in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
            {
                for (int p = 0; p < btn.onClick.GetPersistentEventCount(); p++)
                {
                    if (btn.onClick.GetPersistentTarget(p) == gmCtrl && btn.onClick.GetPersistentMethodName(p) == "OpenQuiz")
                        foundQuizBinding = true;
                }
            }
            Assert(foundQuizBinding, "Q8b failed: Mode Quiz button in GameMode.unity is not persistently bound to GameModeController.OpenQuiz.");
        }

        private static void PlayCompleteSession(QuizSessionController session, QuizUIController ui, int targetCorrectCount)
        {
            for (int q = 0; q < 15; q++)
            {
                QuizQuestionData data = session.CurrentQuestion;
                Assert(data != null && session.CurrentState == QuizState.Question,
                    $"Session ended prematurely at step {q}.");

                int pick = q < targetCorrectCount ? data.correctOptionIndex : (data.correctOptionIndex + 1) % 4;
                ui.OptionButtons[pick].Button.onClick.Invoke();
                Assert(session.CurrentState == QuizState.Feedback, $"Feedback state expected at question {q + 1}.");
                session.TickFeedbackTimer(session.AutoAdvanceDelaySeconds + 0.05f);
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception($"[QuizVerification] {message}");
            }
        }
    }
}
