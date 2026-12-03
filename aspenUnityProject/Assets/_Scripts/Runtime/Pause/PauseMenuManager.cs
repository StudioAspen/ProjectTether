using _Scripts.Consystently.Essentials;
using _Scripts.Runtime.UI;
using UnityEngine;

namespace _Scripts.Runtime.Pause
{
    public class PauseMenuManager : Singleton<PauseMenuManager>
    {
        [SerializeField] private Menu _menu;

        public void OpenPauseMenu()
        {
            Menu.Focus(_menu);
        }
    }
}