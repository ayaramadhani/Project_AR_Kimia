using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARKimia.Quiz
{
    /// <summary>
    /// Controls a single A/B/C/D answer button's visuals, feedback icons, and interactable lock.
    /// </summary>
    public class QuizOptionButtonUI : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private TMP_Text prefixText;
        [SerializeField] private TMP_Text answerText;
        [SerializeField] private GameObject checkIcon;
        [SerializeField] private GameObject wrongIcon;

        private int optionIndex;
        private Action<int> clickCallback;
        private bool listenerWired;

        public Button Button => button;
        public Image BackgroundImage => backgroundImage;
        public TMP_Text PrefixText => prefixText;
        public TMP_Text AnswerText => answerText;
        public GameObject CheckIcon => checkIcon;
        public GameObject WrongIcon => wrongIcon;

        public void ConfigureReferences(
            Button btn,
            Image bgImg,
            TMP_Text prefix,
            TMP_Text answer,
            GameObject checkObj,
            GameObject wrongObj)
        {
            button = btn;
            backgroundImage = bgImg;
            prefixText = prefix;
            answerText = answer;
            checkIcon = checkObj;
            wrongIcon = wrongObj;
        }

        private void Awake()
        {
            WireButton();
        }

        public void BindOption(int index, string prefix, string text, Action<int> onClick)
        {
            optionIndex = index;
            clickCallback = onClick;
            WireButton();

            if (prefixText != null)
                prefixText.text = prefix;

            if (answerText != null)
                answerText.text = text;
        }

        public void SetDefaultVisual(Sprite defaultSprite, Color textColor)
        {
            if (backgroundImage != null && defaultSprite != null)
            {
                backgroundImage.sprite = defaultSprite;
                backgroundImage.color = Color.white;
            }

            ApplyTextColor(textColor);

            if (checkIcon != null)
                checkIcon.SetActive(false);

            if (wrongIcon != null)
                wrongIcon.SetActive(false);

            SetInteractable(true);
        }

        public void SetFeedbackVisual(
            bool isCorrect,
            Sprite correctSprite,
            Sprite wrongSprite,
            Color correctTextColor,
            Color wrongTextColor)
        {
            SetInteractable(false);

            if (backgroundImage != null)
            {
                Sprite targetSprite = isCorrect ? correctSprite : wrongSprite;
                if (targetSprite != null)
                    backgroundImage.sprite = targetSprite;
                backgroundImage.color = Color.white;
            }

            ApplyTextColor(isCorrect ? correctTextColor : wrongTextColor);

            if (checkIcon != null)
                checkIcon.SetActive(isCorrect);

            if (wrongIcon != null)
                wrongIcon.SetActive(!isCorrect);
        }

        public void SetInteractable(bool interactable)
        {
            if (button == null)
                return;

            // Keep disabled sprite colors crisp instead of fading to Unity's default gray tint.
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.interactable = interactable;
        }

        private void ApplyTextColor(Color color)
        {
            if (prefixText != null)
                prefixText.color = color;

            if (answerText != null)
                answerText.color = color;
        }

        private void WireButton()
        {
            if (listenerWired || button == null)
                return;

            button.onClick.AddListener(HandleClick);
            listenerWired = true;
        }

        private void HandleClick()
        {
            clickCallback?.Invoke(optionIndex);
        }
    }
}
