using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Панель диалога: показывает имя говорящего, реплику и кнопку «Далее».
public class DialogueUI : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text speakerText;
    public TMP_Text lineText;
    public Button nextButton;

    private DialogueRunner runner;

    private void Awake()
    {
        runner = FindAnyObjectByType<DialogueRunner>();

        if (runner != null)
        {
            // Подписываемся на события DialogueRunner
            runner.OnDialogueStarted += ShowPanel;
            runner.OnDialogueEnded += HidePanel;
            runner.OnLineShown += UpdateUI;
        }
        else
        {
            Debug.LogError("DialogueUI: на сцене не найден DialogueRunner.");
        }

        if (nextButton != null)
            nextButton.onClick.AddListener(OnNextClicked);
        else
            Debug.LogError("DialogueUI: не назначена кнопка NextButton.");

        if (panel == null) panel = gameObject;

        // Панель должна быть скрыта в начале игры. Делаем это последним,
        // потому что если компонент висит на самой панели, она выключится прямо здесь.
        panel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (runner != null)
        {
            runner.OnDialogueStarted -= ShowPanel;
            runner.OnDialogueEnded -= HidePanel;
            runner.OnLineShown -= UpdateUI;
        }

        if (nextButton != null)
            nextButton.onClick.RemoveListener(OnNextClicked);
    }

    private void OnNextClicked()
    {
        if (runner != null) runner.Advance();
    }

    private void ShowPanel()
    {
        if (panel != null) panel.SetActive(true);
    }

    private void HidePanel() => HideNow();

    // Публичный метод: DialogueTradeBridge прячет диалог перед открытием торговли.
    public void HideNow()
    {
        if (panel != null) panel.SetActive(false);
    }

    private void UpdateUI(DialogueRunner.Line line)
    {
        if (speakerText != null) speakerText.text = line.speaker;
        if (lineText != null) lineText.text = line.text;
    }
}
