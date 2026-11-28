using System;
using System.Collections.Generic;
using UnityEngine;

public class DialogueRunner : MonoBehaviour
{
    [Serializable] public struct Line { public string speaker; public string text; }

    public event Action OnDialogueStarted;
    public event Action OnDialogueEnded;
    public event Action<Line> OnLineShown;

    private List<Line> lines = new();
    private int index;
    public bool IsRunning { get; private set; }

    public void StartDialogue(TextAsset file)
    {
        if (file == null) { OnDialogueEnded?.Invoke(); return; }

        // Панель диалога может быть выключена в сцене — включаем её заранее,
        // чтобы DialogueUI успел подписаться на события до первого показа.
        EnsureDialogueUI();

        lines = Parse(file.text);

        // Пустой/битый файл: сразу завершаем диалог, чтобы не зависнуть без панели.
        if (lines.Count == 0)
        {
            IsRunning = false;
            OnDialogueEnded?.Invoke();
            return;
        }

        index = 0;
        IsRunning = true;
        OnDialogueStarted?.Invoke();
        Show();
    }

    private static void EnsureDialogueUI()
    {
        var ui = FindAnyObjectByType<DialogueUI>(FindObjectsInactive.Include);
        if (ui != null && !ui.gameObject.activeSelf)
            ui.gameObject.SetActive(true);
    }

    public void Advance()
    {
        if (!IsRunning) return;
        if (++index >= lines.Count)
        {
            IsRunning = false;
            OnDialogueEnded?.Invoke();
        }
        else Show();
    }

    private void Show() => OnLineShown?.Invoke(lines[index]);

    private List<Line> Parse(string text)
    {
        var result = new List<Line>();
        foreach (var raw in text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var t = raw.Trim();
            if (string.IsNullOrEmpty(t) || t == "END") continue;
            int colon = t.IndexOf(':');
            if (colon <= 0) continue;
            result.Add(new Line { speaker = t.Substring(0, colon).Trim(), text = t.Substring(colon + 1).Trim() });
        }
        return result;
    }
}