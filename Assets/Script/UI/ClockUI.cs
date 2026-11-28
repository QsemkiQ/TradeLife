using TMPro;
using UnityEngine;

public class ClockUI : MonoBehaviour
{
    public TMP_Text clockText;

    private void Start()
    {
        TimeOfDayManager.Instance.OnTimeChanged += Refresh;
        Refresh(TimeOfDayManager.Instance.Hour, TimeOfDayManager.Instance.Minute);
    }

    private void OnDestroy()
    {
        if (TimeOfDayManager.Instance != null)
            TimeOfDayManager.Instance.OnTimeChanged -= Refresh;
    }

    private void Refresh(int h, int m) => clockText.text = $"{h:00}:{m:00}";
}