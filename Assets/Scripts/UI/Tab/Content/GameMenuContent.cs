
using UnityEngine;

namespace UI.Tab.Content
{
    public class GameMenuContent : TabContent
    {

        public void MainMenu()
        {
            //GameMenu.Instance.DisableShortcuts();
            //GameMenu.Instance.ToggleGameMenu(false); // Makesure game menu are close
            //GameStateManager.Instance.StopRecordTime();
            //SceneTransitionManager.Instance.DontEnablePlayer = true;
            //SceneTransitionManager.Instance.SwitchScene(SceneLocation.MainMenu);
            GameManager.Instance.MainMenu();
        }

        public void QuitGame()
        {
            Application.Quit();
        }
    }
}
