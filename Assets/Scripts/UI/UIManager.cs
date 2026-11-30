using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARAdventure
{
    public class UIManager : MonoBehaviour
    {
        [Header("HUD Texts")]
        public TMP_Text worldNameText;
        public TMP_Text characterNameText;
        public TMP_Text modeBadgeText;
        public TMP_Text objectiveText;
        public TMP_Text scoreText;
        public TMP_Text controlsGuideText;

        [Header("Racing HUD")]
        public GameObject racingPanel;
        public TMP_Text speedText;
        public TMP_Text lapText;
        public TMP_Text checkpointText;
        public TMP_Text timerText;

        [Header("AR Tracking Banner")]
        public GameObject arTrackingBanner;
        public TMP_Text arTrackingText;

        [Header("Modals")]
        public GameObject pausePanel;
        public GameObject victoryPanel;
        public TMP_Text victorySummaryText;
        public TMP_Text muteButtonText;

        private ARGameManager _arManager;
        private GameplayManager _gameplay;
        private bool _victoryShown;

        public void Initialize(ARGameManager arManager, GameplayManager gameplay)
        {
            _arManager = arManager;
            _gameplay = gameplay;
            _victoryShown = false;

            if (pausePanel != null) pausePanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);

            var world = arManager.ActiveWorld;
            var ch = arManager.ActiveCharacter;

            if (worldNameText != null && world != null) worldNameText.text = world.worldName.ToUpperInvariant();
            if (characterNameText != null && ch != null) characterNameText.text = ch.displayName;
            if (modeBadgeText != null)
            {
                modeBadgeText.text = GameManager.Instance.CurrentPlayMode == GamePlayMode.ARMode
                    ? "AR MODE (VUFORIA WEBCAM)"
                    : "DESKTOP SIMULATION MODE";
            }

            bool isRacing = world != null && world.worldType == WorldType.Racing;
            if (racingPanel != null) racingPanel.SetActive(isRacing);

            if (controlsGuideText != null)
            {
                controlsGuideText.text = isRacing || (arManager.VehicleController != null)
                    ? "W/S or Up/Down: Drive  |  A/D or Left/Right: Steer  |  Shift: Boost  |  Space: Brake  |  Esc: Pause"
                    : "WASD / Arrows: Move  |  Shift: Run  |  Space: Jump  |  Right-Drag: Orbit Cam  |  Esc: Pause";
            }

            UpdateMuteLabel();
        }

        private void Update()
        {
            if (_arManager == null || _gameplay == null) return;

            if (pausePanel != null)
            {
                pausePanel.SetActive(GameManager.Instance.IsPaused);
            }

            // AR Tracking Banner
            if (arTrackingBanner != null)
            {
                bool isAR = GameManager.Instance.CurrentPlayMode == GamePlayMode.ARMode;
                arTrackingBanner.SetActive(isAR && !_arManager.IsTargetTracked);
                if (arTrackingText != null && isAR && !_arManager.IsTargetTracked)
                {
                    arTrackingText.text = $"POINT WEBCAM AT IMAGE TARGET\n<size=18><color=#68E8FF>{_arManager.ActiveTargetLabel}</color> (or any printed target)</size>";
                }
            }

            // Objective / Score
            if (_arManager.ActiveWorld != null && _arManager.ActiveWorld.worldType == WorldType.Racing)
            {
                if (objectiveText != null)
                    objectiveText.text = $"Complete {_gameplay.TotalLaps} Laps through the Checkpoints!";
                if (speedText != null)
                {
                    float kmh = _arManager.VehicleController != null ? _arManager.VehicleController.CurrentSpeedKmh : 0f;
                    speedText.text = $"{Mathf.RoundToInt(kmh)} km/h";
                }
                if (lapText != null) lapText.text = $"LAP {_gameplay.CurrentLap}/{_gameplay.TotalLaps}";
                if (checkpointText != null) checkpointText.text = $"CP {_gameplay.CurrentCheckpoint}/{_gameplay.TotalCheckpoints}";
                if (timerText != null) timerText.text = FormatTime(_gameplay.ElapsedTime);
            }
            else
            {
                if (objectiveText != null && _arManager.ActiveWorld != null)
                    objectiveText.text = $"{_arManager.ActiveWorld.objectiveTitle}: {_gameplay.CollectedCount}/{_gameplay.TargetCount}";
            }

            if (scoreText != null)
            {
                scoreText.text = $"SCORE: {_gameplay.Score}   |   HP: {_gameplay.Health}/3   |   {FormatTime(_gameplay.ElapsedTime)}";
            }

            if (_gameplay.IsCompleted && !_victoryShown)
            {
                _victoryShown = true;
                if (victoryPanel != null) victoryPanel.SetActive(true);
                if (victorySummaryText != null)
                {
                    victorySummaryText.text = $"World: {_arManager.ActiveWorld?.worldName}\nCharacter: {_arManager.ActiveCharacter?.displayName}\nScore: {_gameplay.Score}  |  Time: {FormatTime(_gameplay.ElapsedTime)}";
                }
            }
        }

        private static string FormatTime(float sec)
        {
            int mins = Mathf.FloorToInt(sec / 60f);
            float rem = sec % 60f;
            return $"{mins:00}:{rem:00.0}";
        }

        public void OnPauseClicked() => GameManager.Instance.SetPaused(true);
        public void OnResumeClicked() => GameManager.Instance.SetPaused(false);
        public void OnRestartClicked() => GameManager.Instance.RestartGameplay();
        public void OnMainMenuClicked() => GameManager.Instance.ReturnToMainMenu();
        public void OnAnchorClicked() => _arManager?.ToggleAnchor();

        public void OnMuteClicked()
        {
            GameManager.Instance.SetMuted(!GameManager.Instance.IsMuted);
            UpdateMuteLabel();
        }

        private void UpdateMuteLabel()
        {
            if (muteButtonText != null)
            {
                muteButtonText.text = GameManager.Instance.IsMuted ? "SOUND: OFF" : "SOUND: ON";
            }
        }
    }
}
