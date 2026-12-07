
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Music Playlist")]
    [SerializeField] private AudioClip[] musicTracks;
    [SerializeField] private bool shuffleMusic = true;
    [SerializeField] private bool playMusicOnStart = true;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)]
    private float musicVolume = 0.25f;

    [SerializeField, Range(0f, 1f)]
    private float sfxVolume = 0.7f;

    [Header("Sound Effects")]
    [SerializeField] private AudioClip cardPickup;
    [SerializeField] private AudioClip cardPlace;
    [SerializeField] private AudioClip cardReveal;
    [SerializeField] private AudioClip cardShuffle;
    [SerializeField] private AudioClip boardSpawn;
    [SerializeField] private AudioClip victory;

    private int currentTrack = -1;
    private bool playlistActive;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (musicSource != null)
            musicSource.volume = musicVolume;

        if (sfxSource != null)
            sfxSource.volume = sfxVolume;

        if (playMusicOnStart)
            StartPlaylist();
    }

    private void Update()
    {
        if (playlistActive &&
            musicSource != null &&
            !musicSource.isPlaying)
        {
            PlayNextTrack();
        }
    }

    public void StartPlaylist()
    {
        if (musicSource == null ||
            musicTracks == null ||
            musicTracks.Length == 0)
        {
            Debug.LogWarning("No music tracks assigned.");
            return;
        }

        playlistActive = true;
        PlayNextTrack();
    }

    public void PlayNextTrack()
    {
        if (musicSource == null ||
            musicTracks == null ||
            musicTracks.Length == 0)
            return;

        if (shuffleMusic && musicTracks.Length > 1)
        {
            int nextTrack;

            do
            {
                nextTrack = Random.Range(
                    0, musicTracks.Length);
            }
            while (nextTrack == currentTrack);

            currentTrack = nextTrack;
        }
        else
        {
            currentTrack =
                (currentTrack + 1) % musicTracks.Length;
        }

        musicSource.clip = musicTracks[currentTrack];
        musicSource.loop = false;
        musicSource.Play();

        Debug.Log("[AudioManager] Now playing: " +
                  musicSource.clip.name);
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null)
            return;

        playlistActive = false;
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void StopMusic()
    {
        playlistActive = false;

        if (musicSource != null)
            musicSource.Stop();
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
            sfxSource.PlayOneShot(clip);
    }

    public void PlayCardPickup() => PlaySFX(cardPickup);
    public void PlayCardPlace() => PlaySFX(cardPlace);
    public void PlayCardReveal() => PlaySFX(cardReveal);
    public void PlayCardShuffle() => PlaySFX(cardShuffle);
    public void PlayBoardSpawn() => PlaySFX(boardSpawn);
    public void PlayVictory() => PlaySFX(victory);

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);

        if (musicSource != null)
            musicSource.volume = musicVolume;
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);

        if (sfxSource != null)
            sfxSource.volume = sfxVolume;
    }
}
