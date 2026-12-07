using System.Collections;
using _Scripts.Consystently.Essentials;
using _Scripts.Runtime.UI;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace _Scripts.Runtime.Loading
{
    public class LoadingManager : Singleton<LoadingManager>
    {
        [SerializeField, Required] private Image _backgroundImage;

        [Header("Fade Out Config")]
        [SerializeField] private float _fadeOutDuration = 0.5f;
        [SerializeField] private Ease _fadeOutEase = Ease.Linear;
        
        [Header("Fade In Config")]
        [SerializeField] private float _fadeInDuration = 0.5f;
        [SerializeField] private Ease _fadeInEase = Ease.Linear;

        [Header("Custom Animation Events")]
        [Tooltip("When enabled, the loading coroutines wait for the matching completion method instead of running the fades.")]
        [SerializeField] private bool _useCustomAnimationEvents;
        [field: SerializeField] public UnityEvent OnShowLoadingScreen { get; private set; } = new();
        [field: SerializeField] public UnityEvent OnHideLoadingScreen { get; private set; } = new();
        
        public bool IsLoading { get; private set; } = false;

        private bool _showAnimationComplete;
        private bool _hideAnimationComplete;
        
        private protected override void Awake()
        {
            base.Awake();
            
            _backgroundImage.gameObject.SetActive(false);
        }

        /// <summary>
        /// Used for non async fade
        /// </summary>
        public void FadeIn(float? duration = null, Ease? ease = null)
        {
            if (IsLoading)
                return;
            
            _backgroundImage.gameObject.SetActive(true);
            StartCoroutine(FadeInCoroutine(duration, ease));
        }
        
        public IEnumerator FadeOutCoroutine(float? duration = null, Ease? ease = null)
        {
            IsLoading = true;
            _backgroundImage.gameObject.SetActive(true);

            if (_useCustomAnimationEvents)
            {
                _showAnimationComplete = false;
                OnShowLoadingScreen?.Invoke();
                while (!_showAnimationComplete)
                    yield return null;
                yield break;
            }

            OnShowLoadingScreen?.Invoke();
            SetAlpha(0f);
            yield return _backgroundImage.DOFade(1f, duration ?? _fadeOutDuration)
                .SetUpdate(true)
                .SetEase(ease ?? _fadeOutEase)
                .OnComplete(() => SetAlpha(1f))
                .WaitForCompletion();
        }
        
        public IEnumerator FadeInCoroutine(float? duration = null, Ease? ease = null)
        {
            if (_useCustomAnimationEvents)
            {
                _hideAnimationComplete = false;
                OnHideLoadingScreen?.Invoke();
                while (!_hideAnimationComplete)
                    yield return null;
            }
            else
            {
                OnHideLoadingScreen?.Invoke();
                SetAlpha(1f);
                yield return _backgroundImage.DOFade(0f, duration ?? _fadeInDuration)
                    .SetUpdate(true)
                    .SetEase(ease ?? _fadeInEase)
                    .OnComplete(() => SetAlpha(0f))
                    .WaitForCompletion();
            }
            
            _backgroundImage.gameObject.SetActive(false);
            
            IsLoading = false;
        }

        /// <summary>
        /// Completes a custom show animation and lets the scene-loading coroutine continue.
        /// </summary>
        public void CompleteShowAnimation()
        {
            _showAnimationComplete = true;
        }

        /// <summary>
        /// Completes a custom hide animation and lets the scene-loading coroutine continue.
        /// </summary>
        public void CompleteHideAnimation()
        {
            _hideAnimationComplete = true;
        }

        private void SetAlpha(float alpha)
        {
            Color targetColor = _backgroundImage.color;
            targetColor.a = alpha;
            _backgroundImage.color = targetColor;
        }
    }
}