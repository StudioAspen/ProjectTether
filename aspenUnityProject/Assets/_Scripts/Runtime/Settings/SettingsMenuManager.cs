using System;
using System.Collections.Generic;
using _Scripts.Consystently.Essentials;
using _Scripts.Runtime.UI;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Settings
{
    public class SettingsMenuManager : Singleton<SettingsMenuManager>
    {
        [SerializeField] public Menu _menu;
        [SerializeField, ReadOnly] private List<Setting> _settings = new();

        private protected override void Awake()
        {
            base.Awake();

            GetComponentsInChildren(true, _settings);
            foreach (Setting setting in _settings)
                setting.Load();
        }

        public void OpenSettingsMenu()
        {
            Menu.Focus(_menu);
        }
    }
}