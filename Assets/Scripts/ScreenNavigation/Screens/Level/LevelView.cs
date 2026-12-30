using System;
using Game.Services.Config;
using UnityEngine;
using UnityEngine.UI;

namespace Game.ScreenNavigation
{
    public sealed class LevelView : ScreenView
    {
        [SerializeField] private Button backButton;

        [Header("Stand-ins until the real battle can end itself")]
        [SerializeField] private Button winButton;
        [SerializeField] private Button loseButton;

        [Header("End of the battle")]
        [SerializeField] private BattleResultPanel resultPanel;
        [Tooltip("\"Want a reminder?\", inside the Result panel. Hidden until a won battle.")]
        [SerializeField] private ReminderQuestion reminderQuestion;
        [Tooltip("\"Watch ad: +N\", inside the Result panel. Hidden until a won battle.")]
        [SerializeField] private RewardedAdButton winAdButton;

        [Header("Back from another app")]
        [SerializeField] private PausePanel pausePanel;

        public event Action Shown;
        public event Action BackPressed;

        /// <summary>The battle ended. Raised by the stand-in Win and Lose buttons for now.</summary>
        public event Action<BattleOutcome> Finished;

        public event Action BackToMenuPressed
        {
            add { if (resultPanel != null) resultPanel.BackToMenuPressed += value; }
            remove { if (resultPanel != null) resultPanel.BackToMenuPressed -= value; }
        }

        /// <summary>The answer to "Want a reminder?": true for Yes, false for Not now.</summary>
        public event Action<bool> ReminderAnswered
        {
            add { if (reminderQuestion != null) reminderQuestion.Answered += value; }
            remove { if (reminderQuestion != null) reminderQuestion.Answered -= value; }
        }

        public event Action ResumePressed
        {
            add { if (pausePanel != null) pausePanel.ResumePressed += value; }
            remove { if (pausePanel != null) pausePanel.ResumePressed -= value; }
        }

        public RewardedAdButton WinAdButton => winAdButton;
        public bool IsResultShown => resultPanel != null && resultPanel.IsShown;
        public bool IsReminderQuestionShown => reminderQuestion != null && reminderQuestion.IsShown;
        public bool IsPauseShown => pausePanel != null && pausePanel.IsShown;

        private void Awake()
        {
            if (reminderQuestion == null || pausePanel == null || winAdButton == null)
                Debug.LogError("LevelView needs the Reminder question, the Pause panel and the Win ad button.", this);
            if (backButton == null || winButton == null || loseButton == null || resultPanel == null)
            {
                Debug.LogError("LevelView needs the Back, Win and Lose buttons and the Result panel.", this);
                return;
            }
            backButton.onClick.AddListener(OnBackClicked);
            winButton.onClick.AddListener(OnWinClicked);
            loseButton.onClick.AddListener(OnLoseClicked);
        }

        private void OnDestroy()
        {
            if (backButton != null) backButton.onClick.RemoveListener(OnBackClicked);
            if (winButton != null) winButton.onClick.RemoveListener(OnWinClicked);
            if (loseButton != null) loseButton.onClick.RemoveListener(OnLoseClicked);
        }

        /// <summary>Every new battle starts without the last battle's result on top.</summary>
        public override void Show()
        {
            if (resultPanel != null) resultPanel.Hide();
            HideReminderQuestion();
            HidePause();
            base.Show();
            Shown?.Invoke();
        }

        public void ShowResult(BattleOutcome outcome, int reward) => resultPanel.Show(outcome, reward);

        public void ShowReminderQuestion() { if (reminderQuestion != null) reminderQuestion.Show(); }
        public void HideReminderQuestion() { if (reminderQuestion != null) reminderQuestion.Hide(); }
        public void ShowPause() { if (pausePanel != null) pausePanel.Show(); }
        public void HidePause() { if (pausePanel != null) pausePanel.Hide(); }

        private void OnBackClicked() => BackPressed?.Invoke();
        private void OnWinClicked() => Finished?.Invoke(BattleOutcome.Win);
        private void OnLoseClicked() => Finished?.Invoke(BattleOutcome.Lose);
    }
}
