using System;
using UnityEngine;

public class TimeOfDayManager : MonoBehaviour
{
    public static TimeOfDayManager Instance { get; private set; }

    [Header("Время")]
    [Range(0, 23)] public int startHour = 8;
    [Range(0, 59)] public int startMinute = 0;
    [Tooltip("Сколько реальных секунд = 1 игровая минута")]
    public float secondsPerGameMinute = 1f;

    [Header("Цикл дня")]
    public int dayStartHour = 6;
    public int nightStartHour = 20;

    public event Action<int, int> OnTimeChanged;   // (hour, minute)
    public event Action<int> OnHourChanged;
    public event Action<bool> OnDayNightChanged;   // true = день

    [Header("Пауза")]
    [Tooltip("Если включено, игровое время стоит на месте")]
    public bool paused = false;

    public int Hour { get; private set; }
    public int Minute { get; private set; }
    public bool IsDay => Hour >= dayStartHour && Hour < nightStartHour;
    public string TimeString => $"{Hour:00}{Minute:00}";

    private float timer;
    private bool wasDay;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        Hour = startHour;
        Minute = startMinute;
        wasDay = IsDay;
        OnTimeChanged?.Invoke(Hour, Minute);
        OnDayNightChanged?.Invoke(wasDay);
    }

    private void Update()
    {
        if (paused) return;

        timer += Time.deltaTime;
        if (timer < secondsPerGameMinute) return;

        int minutesPassed = Mathf.FloorToInt(timer / secondsPerGameMinute);
        timer -= minutesPassed * secondsPerGameMinute;

        int totalBefore = Hour * 60 + Minute;
        int totalAfter = (totalBefore + minutesPassed) % (24 * 60);
        int oldHour = Hour;
        Hour = totalAfter / 60;
        Minute = totalAfter % 60;

        OnTimeChanged?.Invoke(Hour, Minute);

        if (Hour != oldHour) OnHourChanged?.Invoke(Hour);

        bool nowDay = IsDay;
        if (nowDay != wasDay) { wasDay = nowDay; OnDayNightChanged?.Invoke(nowDay); }
    }

    public void SetTime(int h, int m)
    {
        int oldHour = Hour;
        Hour = Mathf.Clamp(h, 0, 23);
        Minute = Mathf.Clamp(m, 0, 59);

        OnTimeChanged?.Invoke(Hour, Minute);
        if (Hour != oldHour) OnHourChanged?.Invoke(Hour);

        bool nowDay = IsDay;
        if (nowDay != wasDay)
        {
            wasDay = nowDay;
            OnDayNightChanged?.Invoke(nowDay);
        }
    }
}