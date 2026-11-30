using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneFader : MonoBehaviour
{
    public static SceneFader Instance { get; private set; }

    [Header("Затемнение")]
    [SerializeField] private Image fadeImage;
    [SerializeField] private float fadeDuration = 0.7f;
    [SerializeField] private bool fadeInOnStart = true;

    private bool isFading;

    public bool IsFading => isFading;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (fadeImage != null)
        {
            if (fadeInOnStart)
            {
                SetAlpha(1f);
                fadeImage.enabled = true;
                fadeImage.raycastTarget = true;
            }
            else
            {
                SetAlpha(0f);
                fadeImage.raycastTarget = false;
                fadeImage.enabled = false;
            }
        }
    }

    void Start()
    {
        if (fadeInOnStart && fadeImage != null)
        {
            StartCoroutine(FadeFromBlackRoutine());
        }
    }

    public void FadeToScene(string sceneName)
    {
        if (isFading) return;
        StartCoroutine(FadeToSceneRoutine(sceneName));
    }

    private IEnumerator FadeToSceneRoutine(string sceneName)
    {
        isFading = true;
        yield return Fade(0f, 1f);

        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[SceneFader] Имя сцены пустое!");
            isFading = false;
            yield break;
        }

        SceneManager.LoadScene(sceneName);
        yield return null;
        yield return Fade(1f, 0f);

        isFading = false;
    }

    private IEnumerator FadeFromBlackRoutine()
    {
        isFading = true;
        SetAlpha(1f);
        yield return Fade(1f, 0f);
        isFading = false;
    }

    private IEnumerator Fade(float from, float to)
    {
        if (fadeImage == null) yield break;

        fadeImage.enabled = true;
        fadeImage.raycastTarget = true;

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(from, to, t / fadeDuration);
            SetAlpha(a);
            yield return null;
        }

        SetAlpha(to);

        if (Mathf.Approximately(to, 0f))
        {
            fadeImage.raycastTarget = false;
            fadeImage.enabled = false;
        }
    }

    private void SetAlpha(float a)
    {
        if (fadeImage == null) return;
        Color c = fadeImage.color;
        c.a = a;
        fadeImage.color = c;
    }
}
