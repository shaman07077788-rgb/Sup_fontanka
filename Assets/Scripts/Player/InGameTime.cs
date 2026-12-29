using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class InGameTime : MonoBehaviour
{
    [SerializeField] private UnityEvent<string> timerText;

    private float _timer;
    private bool running;

    public float PlayerTime => _timer;

    void Start()
    {
        Init();
    }

    void Update()
    {
        if (!running) return;
        _timer += Time.deltaTime;
        timerText?.Invoke("Время: " + Mathf.Floor(_timer).ToString());
    }

    public void StopTimer()
    {
        running = false;
    }

    public void RestartTimer()
    {
        Init();
        timerText?.Invoke("Время: 0");
    }

    private void Init()
    {
        _timer = 0f;
        running = true;
    }
}
