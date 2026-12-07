#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using _Scripts.Consystently.Essentials;
using _Scripts.Runtime.Loading;
using _Scripts.Runtime.Managers.Game_States;
using Eflatun.SceneReference;
using Sirenix.OdinInspector;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace _Scripts.Runtime.Managers
{
    public class GameManager : Manager<GameManager>
    {
        public enum State
        {
            MainMenu,
            Combat,
            Pause,
            Overworld,
            OverworldInteraction,
            Loading
        }
        
        public event Action<State> OnGameStateChanged = delegate { };

        private Dictionary<State, GameState> _gameStates = new();

        [field: SerializeField, ReadOnly] public State CurrentGameState { get; private set; }
        public State? PreviousGameState { get; private set; }
        [ShowInInspector, ReadOnly] private State _previousGameState => PreviousGameState ?? CurrentGameState;
        
        [field: Header("Scenes")]
        [field: SerializeField] public SceneReference MainMenuScene { get; private set; }
        [field: SerializeField] public SceneReference OverworldScene { get; private set; }
        [field: SerializeField] public SceneReference BattleScene { get; private set; }
        
        private protected override void Awake()
        {
            base.Awake();
            
            _gameStates[State.MainMenu] = new MainMenuGameState();
            _gameStates[State.Combat] = new CombatGameState();
            _gameStates[State.Pause] = new PauseGameState();
            _gameStates[State.Overworld] = new OverworldGameState();
            _gameStates[State.OverworldInteraction] = new OverworldInteractionGameState();
            _gameStates[State.Loading] = new LoadingGameState();
        }

        private void Start()
        {
            ChangeGameState(State.MainMenu);
        }

        void OnEnable()
        {
            InputManager.Instance.Actions.Global.Pause.performed += Input_OnPause;
        }


        void OnDisable()
        {
            if (InputManager.Instance != null)
            {
                InputManager.Instance.Actions.Global.Pause.performed -= Input_OnPause;
            }
        }
        
        void Update()
        {
            _gameStates[CurrentGameState]?.Update();
        }

        public void ChangeGameState(State newState)
        {
            if (CurrentGameState == newState)
                return;
            
            _gameStates[CurrentGameState]?.Exit();

            if (_gameStates[CurrentGameState] != null)
                PreviousGameState = CurrentGameState;
            
            CurrentGameState = newState;
            _gameStates[CurrentGameState]?.Enter();
            
            OnGameStateChanged?.Invoke(newState);
        }
        
        /// <summary>
        /// Primarily for pause screens, menu screens, and other states that can transition to any other state
        /// </summary>
        public void ReturnGameState()
        {
            if (PreviousGameState == null)
              return;
            
            _gameStates[CurrentGameState]?.Exit();

            CurrentGameState = PreviousGameState.Value;
            _gameStates[CurrentGameState]?.Enter(); 
            
            OnGameStateChanged?.Invoke(CurrentGameState);
        }

        private void Input_OnPause(InputAction.CallbackContext context)
        {
            if (CurrentGameState == State.Pause)
                return;
            
            PauseGame();
        }

        public void PauseGame()
        {
            // Pausing doesn't work when in main menu
            if (CurrentGameState == State.MainMenu)
                return;
            
            ChangeGameState(State.Pause);
        }

        public void GotoMainMenu()
        {
            if (CurrentGameState == State.MainMenu)
                return;

            LoadScene(MainMenuScene.Name, State.MainMenu);
        }

        public void StartGame()
        {
            if (CurrentGameState != State.MainMenu)
                return;
            
            LoadScene(OverworldScene.Name, State.Overworld);
        }
        
        public void LoadScene(string targetSceneName, State targetState)
        {
            if (CurrentGameState == State.Loading)
                return;

            if (targetState == State.Loading)
                return;
        
            StartCoroutine(LoadSceneCoroutine(targetSceneName, targetState));
        }

        private IEnumerator LoadSceneCoroutine(string targetSceneName, State targetState)
        {
            ChangeGameState(State.Loading);

            yield return LoadingManager.Instance.FadeOutCoroutine();
            yield return null; // Wait 1 frame before loading scene
            yield return SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Single);
            yield return LoadingManager.Instance.FadeInCoroutine();
        
            ChangeGameState(targetState);
        }
        
        public static void QuitApplication()
        {
            #if UNITY_EDITOR
                EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }
    }
}
