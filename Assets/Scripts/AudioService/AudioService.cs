using System.Collections;
using Enfity.UsefulUnitySystems;
using UnityEngine;
using UnityEngine.Audio;

namespace Gal.Systems.Audio
{
    public sealed class AudioService : MonoBehaviour
    {
        public static AudioService Instance { get; private set; }

        [Header("General")]
        [SerializeField] private AudioMixer masterAudioMixer;

        [Header("Audio References")]
        [SerializeField] private AudioClip[] backgroundAudioClips;
        [SerializeField] private AudioSource backgroundAudioSource;
        [SerializeField] private AudioSource independentSoundSource;

        [Header("Game Sound Effects (SFX)")]
        public AudioClip PlayerAttackClip;
        public AudioClip PlayerHurtClip;
        public AudioClip GameOverClip;

        [Header("Transform References")]
        [SerializeField] private Transform soundsPoolParent;
        [SerializeField] private Transform requestedSoundsPoolParent;

        private ObjectPool<AudioSource> independentSoundsPool;
        private ObjectPool<AudioSource> requestedSoundsPool;
        private BackgroundAudio backgroundAudio;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                Initialize();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void PlayAudioClipAtPoint(AudioPlaybackData audioPlaybackData)
        {
            PlayAudio(independentSoundsPool, audioPlaybackData);
        }

        public void SendAudioPlaybackRequest(AudioPlaybackData audioPlaybackData)
        {
            if (requestedSoundsPool.AvailableCount > 0)
                PlayAudio(requestedSoundsPool, audioPlaybackData);
        }

        public void StopBackgroundMusic()
        {
            backgroundAudio?.Stop();
        }

        public void PlayBackgroundMusic()
        {
            if (backgroundAudioSource != null && !backgroundAudioSource.isPlaying)
                backgroundAudio?.PlayRandom();
        }

        public AudioClip GetRandomAudioClipFrom(AudioClip[] audioClips)
        {
            if (audioClips == null || audioClips.Length == 0)
                return null;

            return audioClips[Random.Range(0, audioClips.Length)];
        }

        public void SetVolume(GameAudioType audioType, float volume)
        {
            if (masterAudioMixer == null) return;
            float value = Mathf.Log10(Mathf.Clamp(volume, 0.0001f, 1f)) * 20f;
            masterAudioMixer.SetFloat($"{audioType}Volume", value);
        }

        public float GetVolume(GameAudioType audioType)
        {
            if (masterAudioMixer != null && masterAudioMixer.GetFloat($"{audioType}Volume", out float value))
            {
                return Mathf.Pow(10f, value / 20f);
            }
            return 0.0f;
        }

        private void Initialize()
        {
            independentSoundsPool = new ObjectPool<AudioSource>(independentSoundSource, 16, soundsPoolParent);
            requestedSoundsPool = new ObjectPool<AudioSource>(independentSoundSource, 8, requestedSoundsPoolParent);

            backgroundAudio = new BackgroundAudio(backgroundAudioClips, backgroundAudioSource);
            backgroundAudio.PlayRandom();

            DontDestroyOnLoad(gameObject);
        }

        private void PlayAudio(ObjectPool<AudioSource> pool, AudioPlaybackData audioPlaybackData)
        {
            if (audioPlaybackData.Clip == null)
                return;

            AudioSource sound = pool.Get(audioPlaybackData.Position, Quaternion.identity);

            if (masterAudioMixer != null && audioPlaybackData.AudioType != GameAudioType.Sounds)
            {
                var groups = masterAudioMixer.FindMatchingGroups(audioPlaybackData.AudioType.ToString());
                if (groups != null && groups.Length > 0)
                    sound.outputAudioMixerGroup = groups[0];
            }

            if (audioPlaybackData.PitchDelta != 0)
                sound.pitch = Random.Range(1.0f - audioPlaybackData.PitchDelta, 1.0f + audioPlaybackData.PitchDelta);
            else
                sound.pitch = 1.0f;

            sound.spatialBlend = audioPlaybackData.SpatialBlend;
            sound.minDistance = audioPlaybackData.MinDistance;
            sound.maxDistance = audioPlaybackData.MaxDistance;
            sound.volume = audioPlaybackData.Volume;

            sound.clip = audioPlaybackData.Clip;
            sound.Play();

            StartCoroutine(ReturnAfterDelay(pool, sound, audioPlaybackData.Clip.length));
        }

        private IEnumerator ReturnAfterDelay(ObjectPool<AudioSource> pool, AudioSource sound, float delay)
        {
            // Realtime нужен, чтобы звук Game Over вернулся в пул даже при Time.timeScale = 0
            yield return new WaitForSecondsRealtime(delay);
            pool.Return(sound);
        }
    }

    public class BackgroundAudio
    {
        private readonly AudioClip[] clips;
        private readonly AudioSource source;

        public BackgroundAudio(AudioClip[] clips, AudioSource source)
        {
            this.clips = clips;
            this.source = source;
        }

        public void PlayRandom()
        {
            if (source == null || clips == null || clips.Length == 0)
                return;

            source.clip = clips[Random.Range(0, clips.Length)];
            source.loop = true;
            source.Play();
        }
        public void Stop()
        {
            if (source != null && source.isPlaying)
                source.Stop();
        }
    }

    public struct AudioPlaybackData
    {
        public AudioClip Clip;
        public Vector3 Position;
        public GameAudioType AudioType;
        public float SpatialBlend;
        public float MinDistance;
        public float MaxDistance;
        public float Volume;
        public float PitchDelta;

        public AudioPlaybackData(AudioClip clip, Vector3 position, GameAudioType audioType, float spatialBlend = 1.0f, float minDistance = 7.5f, float maxDistance = 25.0f, float volume = 1.0f, float pitchDelta = 0.08f)
        {
            Clip = clip;
            Position = position;
            AudioType = audioType;
            SpatialBlend = spatialBlend;
            MinDistance = minDistance;
            MaxDistance = maxDistance;
            Volume = volume;
            PitchDelta = pitchDelta;
        }
    }

    public enum GameAudioType
    {
        Background,
        Sounds,
        Player,
        Enemies
    }
}