using UnityEngine;
using UnityEngine.Events;

public class Stamina : MonoBehaviour
{
    [SerializeField] private GameObject _player;
    [SerializeField] private float staminaLost = 0.4f;
    [SerializeField] private float staminaAdd = 0.1f;
    [SerializeField] private float speedMultiplier = 15f;
    [SerializeField] private float delay = 3f;
    [SerializeField] private float _maxSP = 100f;
    [SerializeField] private UnityEvent<float> SpChanged;
    [SerializeField] private UnityEvent<float> SpChangedPercent;

    private float _currentSP;
    private float recoveryTimer;

    public float MaxSP
    {
        get { return _maxSP; }
    }

    public bool IsSprinting { get; private set; }

    public float SP
    {
        get { return _currentSP; }
        set
        {
            _currentSP = Mathf.Clamp(value, 0f, _maxSP);
            SpChanged?.Invoke(_currentSP);
            SpChangedPercent?.Invoke(_maxSP > 0f ? _currentSP / _maxSP : 0f);
        }
    }

    private void Start()
    {
        if (_player == null) _player = gameObject;
        Init();
    }

    private void FixedUpdate()
    {
        IsSprinting = SupControlState.SprintHeld && SP > 0f && !EndGame.HasEnded;

        if (IsSprinting)
        {
            recoveryTimer = 0f;
            LoseStamina(staminaLost);
        }
        else
        {
            recoveryTimer += Time.fixedDeltaTime;
            if (recoveryTimer >= delay && SP < _maxSP)
                AddStamina(staminaAdd);
        }
    }

    public void Init()
    {
        recoveryTimer = 0f;
        IsSprinting = false;
        SP = _maxSP;
    }

    public void LoseStamina(float value)
    {
        SP -= Mathf.Max(0f, value);
    }

    public void AddStamina(float value)
    {
        SP += Mathf.Max(0f, value);
    }
}
