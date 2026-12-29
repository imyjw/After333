using System;
using Project333.Runtime.Presentation.Settings;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Project333.Runtime.Presentation
{
    [RequireComponent(typeof(UnityEngine.UI.Button))]
    public sealed class GoldSound : MonoBehaviour, IPointerDownHandler
    {
        private static AudioSource _source;
        private static AudioClip _clip;
        private UnityEngine.UI.Button _button;

        public static event Action Played;

        private void Awake()
        {
            _button = GetComponent<UnityEngine.UI.Button>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left ||
                !_button.IsActive() ||
                !_button.IsInteractable())
            {
                return;
            }

            Play();
        }

        public static void Play()
        {
            if (_clip == null)
            {
                _clip = Resources.Load<AudioClip>(
                    "Project333/Audio/UI/GoldSound");
            }

            if (_clip == null) return;

            if (UnityEngine.Application.isPlaying)
            {
                if (_source == null)
                {
                    var soundObject = new GameObject("GoldSoundPlayer");
                    DontDestroyOnLoad(soundObject);

                    _source = soundObject.AddComponent<AudioSource>();
                    _source.playOnAwake = false;
                    _source.spatialBlend = 0f;
                }

                After333SoundEffects.PlayOneShot(_source, _clip, 0.3f);
            }

            Played?.Invoke();
        }
    }
}