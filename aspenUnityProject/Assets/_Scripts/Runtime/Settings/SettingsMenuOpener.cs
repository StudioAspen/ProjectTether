using UnityEngine;

namespace _Scripts.Runtime.Settings
{
    public class SettingsMenuOpener : MonoBehaviour
    {
        public void OpenSettingsMenu()
        {
            SettingsMenuManager.Instance.OpenSettingsMenu();
        }
    }
}