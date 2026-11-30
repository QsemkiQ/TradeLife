using System.Collections;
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

        LoadScene();
    }

    private void LoadScene()
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[scene_transition] Не задано имя сцены!");
            clicked = false;
            button.interactable = true;
            return;
        }

        if (SceneFader.Instance == null)
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        StartCoroutine(LoadWithFade());
    }

    private IEnumerator LoadWithFade()
    {
        // SceneFader игнорирует новые переходы, пока идёт текущая анимация.
        // Ждём её окончания, затем запускаем затемнение и смену сцены.
        while (SceneFader.Instance != null && SceneFader.Instance.IsFading)
            yield return null;

        if (SceneFader.Instance != null)
            SceneFader.Instance.FadeToScene(sceneName);
        else
            SceneManager.LoadScene(sceneName);
    }
}
