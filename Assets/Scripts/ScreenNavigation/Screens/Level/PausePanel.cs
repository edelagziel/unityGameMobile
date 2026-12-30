using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game.ScreenNavigation
{
    /// <summary>
    /// "Paused", shown over the battle when the player comes back from a call or another app.
    /// It covers the whole battle, so nothing can be tapped by mistake before Resume.
    /// </summary>
    public sealed class PausePanel : MonoBehaviour
    {
        [SerializeField] private Button resumeButton;

        public event Action ResumePressed;

        public bool IsShown => gameObject.activeSelf;

        // The panel starts hidden, so this runs the first time it is shown, before any tap on it.
        private void Awake()
        {
            if (resumeButton == null)
            {
                Debug.LogError("PausePanel needs the Resume button.", this);
                return;
            }
            resumeButton.onClick.AddListener(OnResumeClicked);
        }

        private void OnDestroy()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResumeClicked);
        }

        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);

        private void OnResumeClicked() => ResumePressed?.Invoke();
    }
}
