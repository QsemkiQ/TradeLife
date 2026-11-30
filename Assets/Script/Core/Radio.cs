using UnityEngine;

// Радио: хранит 4 аудиотрека и переключает их по нажатию.
public class Radio : MonoBehaviour
{
    [Header("Аудио")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] tracks = new AudioClip[4];
    [SerializeField] private int startTrack = 0;

    private int currentTrack;

    public int TrackCount => tracks != null ? tracks.Length : 0;

    private void Awake()
    {
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        currentTrack = tracks != null && tracks.Length > 0 ? Mathf.Clamp(startTrack, 0, tracks.Length - 1) : 0;
    }

    // По нажатию переключает на следующий трек (циклически).
    public void OnClick()
    {
        if (tracks == null || tracks.Length == 0) return;
        currentTrack = (currentTrack + 1) % tracks.Length;
        Play(currentTrack);
    }

    public void Play(int index)
    {
        if (tracks == null || tracks.Length == 0) return;
        currentTrack = Mathf.Clamp(index, 0, tracks.Length - 1);
        if (audioSource != null) audioSource.PlayOneShot(tracks[currentTrack]);
    }
}
