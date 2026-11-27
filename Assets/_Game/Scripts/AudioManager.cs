using UnityEngine;

namespace SantaEscape
{
    /// <summary>Musica en bucle y efectos de un disparo con pitch variable.</summary>
    public class AudioManager : MonoBehaviour
    {
        public AudioClip music;
        public AudioClip coin, gift, jump, slide, land, lane, hit, caught, whistle, step, escape, click;
        [Range(0f, 1f)] public float musicVolume = 0.5f;
        [Range(0f, 1f)] public float sfxVolume = 1f;

        AudioSource musicSrc;
        AudioSource[] sources;
        int next;
        float coinStreakTime = -10f;
        int coinStreak;
        float musicTarget;
        bool stepFlip;

        void Awake()
        {
            musicSrc = gameObject.AddComponent<AudioSource>();
            musicSrc.clip = music;
            musicSrc.loop = true;
            musicSrc.playOnAwake = false;
            musicSrc.volume = 0f;
            musicSrc.spatialBlend = 0f;

            sources = new AudioSource[10];
            for (int i = 0; i < sources.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                sources[i] = s;
            }
            musicTarget = musicVolume;
        }

        void Start() { if (music != null) musicSrc.Play(); }

        void Update()
        {
            musicSrc.volume = Mathf.MoveTowards(musicSrc.volume, musicTarget, Time.unscaledDeltaTime * 0.8f);
        }

        /// <summary>Baja la musica (pausa, fin de partida) o la devuelve al volumen normal.</summary>
        public void DuckMusic(bool duck) { musicTarget = duck ? musicVolume * 0.3f : musicVolume; }

        public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;
            var s = sources[next];
            next = (next + 1) % sources.Length;
            s.pitch = pitch;
            s.PlayOneShot(clip, volume * sfxVolume);
        }

        public void PlayCoin()
        {
            if (Time.unscaledTime - coinStreakTime > 0.7f) coinStreak = 0;
            coinStreakTime = Time.unscaledTime;
            float pitch = 1f + Mathf.Min(coinStreak, 8) * 0.045f;
            coinStreak++;
            Play(coin, 0.7f, pitch);
        }

        public void PlayStep()
        {
            stepFlip = !stepFlip;
            Play(step, 0.28f, stepFlip ? 0.92f : 1.06f);
        }

        public void PlayJump() { Play(jump, 0.7f, Random.Range(0.97f, 1.04f)); }
        public void PlaySlide() { Play(slide, 0.7f); }
        public void PlayLand() { Play(land, 0.55f); }
        public void PlayLane() { Play(lane, 0.35f, Random.Range(0.95f, 1.08f)); }
        public void PlayHit() { Play(hit, 1f); }
        public void PlayCaught() { Play(caught, 1f); }
        public void PlayWhistle() { Play(whistle, 0.8f); }
        public void PlayGift() { Play(gift, 0.9f); }
        public void PlayEscape() { Play(escape, 0.9f); }
        public void PlayClick() { Play(click, 0.6f); }
    }
}
