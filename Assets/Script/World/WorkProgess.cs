using UnityEngine;
using System;

public class WorkProgess : MonoBehaviour
{
    public static WorkProgess Instance { get; private set; }

    public int CurrentDay { get; private set; }
    public int WrongFoodDeliveries { get; private set; }
    public int LongWaitLeaves { get; private set; }
    public int ServedCustomers { get; private set; }
    public bool IsCurrentDayFailed { get; private set; }

    public event Action OnProgressChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void ResetForDay(int day)
    {
        CurrentDay = Mathf.Max(1, day);
        WrongFoodDeliveries = 0;
        LongWaitLeaves = 0;
        ServedCustomers = 0;
        IsCurrentDayFailed = false;
        OnProgressChanged?.Invoke();
    }

    public void RecordWrongFoodDelivery()
    {
        WrongFoodDeliveries++;
        OnProgressChanged?.Invoke();
    }

    public void RecordLongWaitLeave()
    {
        LongWaitLeaves++;
        OnProgressChanged?.Invoke();
    }

    public void RecordServedCustomer()
    {
        ServedCustomers++;
        OnProgressChanged?.Invoke();
    }

    public void MarkCurrentDayFailed()
    {
        if (IsCurrentDayFailed)
        {
            return;
        }

        IsCurrentDayFailed = true;
        OnProgressChanged?.Invoke();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
