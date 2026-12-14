using UnityEngine;

namespace _Scripts.Runtime.Pause
{
    public class PauseMenuOpener : MonoBehaviour
    {
        public void OpenPauseMenu()
        {
            PauseMenuManager.Instance.OpenPauseMenu();
        }
    }
}