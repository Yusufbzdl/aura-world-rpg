using UnityEngine;
using UnityEngine.Audio;

namespace AuraWorld.Audio
{
    /// <summary>
    /// Merkezi AudioMixer / kanal bazlı (Master, Music, SFX, Ambient, UI) ses yöneticisi.
    /// Gerçek müzik ve SFX klipleri Aşama 6'da AudioMixer gruplarına bağlanacaktır.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public const string ParamMaster = "MasterVol";
        public const string ParamMusic = "MusicVol";
        public const string ParamSfx = "SFXVol";
        public const string ParamAmbient = "AmbientVol";
        public const string ParamUi = "UIVol";

        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource uiSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            ApplySavedVolumes();
        }

        public void ApplySavedVolumes()
        {
            SetChannelVolume(ParamMaster, PlayerPrefs.GetFloat(ParamMaster, 0.85f));
            SetChannelVolume(ParamMusic, PlayerPrefs.GetFloat(ParamMusic, 0.65f));
            SetChannelVolume(ParamSfx, PlayerPrefs.GetFloat(ParamSfx, 0.85f));
            SetChannelVolume(ParamAmbient, PlayerPrefs.GetFloat(ParamAmbient, 0.70f));
            SetChannelVolume(ParamUi, PlayerPrefs.GetFloat(ParamUi, 0.75f));
        }

        public void SetChannelVolume(string exposedParam, float normalized01)
        {
            float clamped = Mathf.Clamp01(normalized01);
            PlayerPrefs.SetFloat(exposedParam, clamped);
            if (audioMixer != null)
            {
                float dB = clamped <= 0.0001f ? -80f : Mathf.Log10(clamped) * 20f;
                audioMixer.SetFloat(exposedParam, dB);
            }
        }

        public void PlaySfx(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        public void PlayUi(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || uiSource == null) return;
            uiSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (musicSource == null) return;
            if (musicSource.clip == clip && musicSource.isPlaying) return;
            musicSource.clip = clip;
            musicSource.loop = loop;
            if (clip != null) musicSource.Play();
        }

        public void PlayAmbient(AudioClip clip, bool loop = true)
        {
            if (ambientSource == null) return;
            if (ambientSource.clip == clip && ambientSource.isPlaying) return;
            ambientSource.clip = clip;
            ambientSource.loop = loop;
            if (clip != null) ambientSource.Play();
        }
    }
}
