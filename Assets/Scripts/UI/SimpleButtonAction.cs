using UnityEngine;
using UnityEngine.UI;

namespace ARAdventure
{
    public class SimpleButtonAction : MonoBehaviour
    {
        public enum ActionType
        {
            OpenPlayModeModal,
            ClosePlayModeModal,
            OpenWorldSelect,
            OpenCharacterSelect,
            OpenHowToPlay,
            OpenSettings,
            ShowHome,
            ExitGame,
            LaunchARMode,
            LaunchDesktopSimulation,
            SelectCurrentCharacter,
            RotatePreviewLeft,
            RotatePreviewRight,
            PreviewIdle,
            PreviewWalk,
            PreviewRun,
            PreviewJump,
            PauseGame,
            ResumeGame,
            RestartGame,
            ReturnToMainMenu,
            ToggleMute
        }

        public ActionType action;
        public MainMenuController menuCtrl;
        public CharacterSelectionManager charSelectionMgr;
        public UIManager uiMgr;

        private void Awake()
        {
            var btn = GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(Execute);
            }
        }

        public void Execute()
        {
            if (menuCtrl == null) menuCtrl = FindObjectOfType<MainMenuController>();
            if (charSelectionMgr == null) charSelectionMgr = FindObjectOfType<CharacterSelectionManager>();
            if (uiMgr == null) uiMgr = FindObjectOfType<UIManager>();

            switch (action)
            {
                case ActionType.OpenPlayModeModal:
                    menuCtrl?.OpenPlayModeModal();
                    break;
                case ActionType.ClosePlayModeModal:
                    menuCtrl?.ClosePlayModeModal();
                    break;
                case ActionType.OpenWorldSelect:
                    menuCtrl?.OpenWorldSelect();
                    break;
                case ActionType.OpenCharacterSelect:
                    menuCtrl?.OpenCharacterSelect();
                    break;
                case ActionType.OpenHowToPlay:
                    menuCtrl?.OpenHowToPlay();
                    break;
                case ActionType.OpenSettings:
                    menuCtrl?.OpenSettings();
                    break;
                case ActionType.ShowHome:
                    menuCtrl?.ShowHome();
                    break;
                case ActionType.ExitGame:
                    menuCtrl?.ExitGame();
                    break;
                case ActionType.LaunchARMode:
                    menuCtrl?.LaunchARMode();
                    break;
                case ActionType.LaunchDesktopSimulation:
                    menuCtrl?.LaunchDesktopSimulation();
                    break;
                case ActionType.SelectCurrentCharacter:
                    charSelectionMgr?.ConfirmSelectCharacter();
                    break;
                case ActionType.RotatePreviewLeft:
                    charSelectionMgr?.RotatePreviewLeft();
                    break;
                case ActionType.RotatePreviewRight:
                    charSelectionMgr?.RotatePreviewRight();
                    break;
                case ActionType.PreviewIdle:
                    charSelectionMgr?.PreviewIdle();
                    break;
                case ActionType.PreviewWalk:
                    charSelectionMgr?.PreviewWalk();
                    break;
                case ActionType.PreviewRun:
                    charSelectionMgr?.PreviewRun();
                    break;
                case ActionType.PreviewJump:
                    charSelectionMgr?.PreviewJump();
                    break;
                case ActionType.PauseGame:
                    uiMgr?.OnPauseClicked();
                    break;
                case ActionType.ResumeGame:
                    uiMgr?.OnResumeClicked();
                    break;
                case ActionType.RestartGame:
                    uiMgr?.OnRestartClicked();
                    break;
                case ActionType.ReturnToMainMenu:
                    uiMgr?.OnMainMenuClicked();
                    break;
                case ActionType.ToggleMute:
                    uiMgr?.OnMuteClicked();
                    break;
            }
        }
    }
}
