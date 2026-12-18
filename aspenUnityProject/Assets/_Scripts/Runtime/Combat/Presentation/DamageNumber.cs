using DG.Tweening;
using TMPro;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Presentation
{
    public class DamageNumber : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;
        
        [SerializeField] private float _yTravelDistance = 1f;
        [SerializeField] private float _yTravelDuration = 0.5f;
        [SerializeField] private Ease _yTravelEase = Ease.OutCubic;
        
        [SerializeField] private float _fadeDuration = 0.5f;
        [SerializeField] private Ease _fadeEase = Ease.Linear;
        
        public void Play(int damageNumber, Color color, float textSize = 10)
        {
            _text.text = $"{damageNumber}";
            _text.color = color;
            _text.fontSize = textSize;
            
            Sequence sequence = DOTween.Sequence();
            sequence.Append(_text.transform.DOMoveY(_text.transform.localPosition.y + _yTravelDistance, _yTravelDuration).SetEase(_yTravelEase));
            sequence.Append(_text.DOFade(0f, _fadeDuration).SetEase(_fadeEase));

            sequence.OnComplete(() =>
            {
                Destroy(gameObject);
            });
        }

        public static DamageNumber Spawn(DamageNumber prefab, Vector3 position, int damageNumber, Color color, float textSize = 10)
        {
            DamageNumber instance = GameObject.Instantiate(prefab, position, Quaternion.identity);
            instance.Play(damageNumber, color, textSize);
            return instance;
        }
    }
}