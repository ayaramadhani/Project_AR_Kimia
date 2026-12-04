using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARKimia.Quiz
{
    [Serializable]
    public class QuizQuestionData
    {
        [TextArea(2, 4)]
        public string questionText;
        public string optionA;
        public string optionB;
        public string optionC;
        public string optionD;
        [Range(0, 3)]
        public int correctOptionIndex;

        public QuizQuestionData() { }

        public QuizQuestionData(
            string questionText,
            string optionA,
            string optionB,
            string optionC,
            string optionD,
            int correctOptionIndex)
        {
            this.questionText = questionText;
            this.optionA = optionA;
            this.optionB = optionB;
            this.optionC = optionC;
            this.optionD = optionD;
            this.correctOptionIndex = Mathf.Clamp(correctOptionIndex, 0, 3);
        }

        public string GetOption(int index)
        {
            switch (index)
            {
                case 0: return optionA;
                case 1: return optionB;
                case 2: return optionC;
                case 3: return optionD;
                default: return string.Empty;
            }
        }

        public bool IsValid()
        {
            return !string.IsNullOrWhiteSpace(questionText)
                && !string.IsNullOrWhiteSpace(optionA)
                && !string.IsNullOrWhiteSpace(optionB)
                && !string.IsNullOrWhiteSpace(optionC)
                && !string.IsNullOrWhiteSpace(optionD)
                && correctOptionIndex >= 0
                && correctOptionIndex < 4;
        }
    }

    [CreateAssetMenu(fileName = "QuizQuestionBank", menuName = "AR Kimia/Quiz Question Bank")]
    public class QuizQuestionBankSO : ScriptableObject
    {
        [SerializeField] private List<QuizQuestionData> questions = new List<QuizQuestionData>();

        public IReadOnlyList<QuizQuestionData> Questions => questions;

        public void SetQuestions(List<QuizQuestionData> items)
        {
            questions = items ?? new List<QuizQuestionData>();
        }

        public List<QuizQuestionData> GetValidQuestions()
        {
            var result = new List<QuizQuestionData>(questions != null ? questions.Count : 0);
            if (questions == null)
                return result;

            for (int i = 0; i < questions.Count; i++)
            {
                if (questions[i] != null && questions[i].IsValid())
                    result.Add(questions[i]);
            }

            return result;
        }
    }
}
