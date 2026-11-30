using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Радио: клик по спрайту/коллайдеру переключает трек.
// AudioSource создаётся автоматически, если его нет на объекте.
[RequireComponent(typeof(Collider2D))]
public class Radio : MonoBehaviour
{
    [Header("Аудио")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] tracks = new AudioClip[4];
    [SerializeField] private int startTrack = 0;
    [SerializeField] private bool autoPlay = false;

    private int currentTrack;
    private bool hasPlayed;
    private Collider2D myCollider;
    private Camera cam;

    public int TrackCount => tracks != null ? tracks.Length : 0;
    public int CurrentTrack => currentTrack;

    private void Awake()
    {
        myCollider = GetComponent<Collider2D>();
        cam = Camera.main;

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.loop = true;

        currentTrack = tracks != null && tracks.Length > 0
            ? Mathf.Clamp(startTrack, 0, tracks.Length - 1)
            : 0;
        hasPlayed = false;

        if (TrackCount == 0)
            Debug.LogWarning("Radio: не назначены аудиотреки (Tracks).", this);
    }

    private void Start()
    {
        if (autoPlay)
            Play(currentTrack);
    }

    private void Update()
    {
        if (Mouse.current == null) return;
        if (cam == null) cam = Camera.main;
        if (cam == null || myCollider == null) return;
        if (!Mouse.current.leftButton.wasPressedThisFrame) return;

        Vector3 mouseScreen = Mouse.current.position.value;
        mouseScreen.z = Mathf.Abs(cam.transform.position.z - transform.position.z);
        Vector3 mouseWorld = cam.ScreenToWorldPoint(mouseScreen);
        mouseWorld.z = transform.position.z;

        if (!myCollider.OverlapPoint(mouseWorld)) return;

        // Клик по UI не должен переключать радио.
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        OnClick();
    }

    // Можно вызвать и из UI Button.onClick, если кнопка всё-таки есть.
    public void OnClick()
    {
        if (TrackCount == 0) return;

        if (hasPlayed)
            currentTrack = (currentTrack + 1) % tracks.Length;
        else
            hasPlayed = true;

        Play(currentTrack);
    }

    public void Play(int index)
    {
        if (TrackCount == 0) return;

        currentTrack = Mathf.Clamp(index, 0, tracks.Length - 1);
        hasPlayed = true;

        if (audioSource == null) return;

        audioSource.Stop();
        audioSource.clip = tracks[currentTrack];
        audioSource.loop = true;
        audioSource.Play();
    }

    public void Stop()
    {
        if (audioSource != null)
            audioSource.Stop();
    }
}
