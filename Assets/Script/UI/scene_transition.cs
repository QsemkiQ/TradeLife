using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Button))]
public class scene_transition : MonoBehaviour
{
    [Header("Звук клика")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip pressSound;

    [Header("Что загружать")]
    [Tooltip("Имя сцены. Должно быть добавлено в File → Build Settings → Scenes In Build")]
    [SerializeField] private string sceneName = "Game";

    [Tooltip("Пауза перед загрузкой, чтобы звук успел проиграть")]
    [SerializeField] private float loadDelay = 0.3f;

    public string SceneName
    {
        get => sceneName;
        set => sceneName = value;
    }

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

        Invoke(nameof(LoadScene), loadDelay);
    }

    private void LoadScene()
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[PlayButton] Не задано имя сцены!");
            return;
        }

#if UNITY_EDITOR
        UnityEditor.Selection.activeObject = null;
#endif

        if (SceneFader.Instance != null)
            SceneFader.Instance.FadeToScene(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }
}
