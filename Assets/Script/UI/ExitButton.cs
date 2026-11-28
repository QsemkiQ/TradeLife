using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ExitButton : MonoBehaviour
{
    [Header("Звук (опционально)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip pressSound;

    [Header("Настройки")]
    [Tooltip("Пауза перед выходом, чтобы звук успел проиграть")]
    [SerializeField] private float exitDelay = 0.3f;

    private Button button;
    private bool clicked;

    void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnButtonClick);

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
    }

    public void OnButtonClick()
    {
        if (clicked) return;
        clicked = true;
        button.interactable = false;

        if (audioSource != null && pressSound != null)
            audioSource.PlayOneShot(pressSound);

        Invoke(nameof(DoExit), exitDelay);
    }

    private void DoExit()
    {
        Debug.Log("[ExitButton] Выход из игры");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
