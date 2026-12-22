using UnityEngine;
using UnityEngine.Events;

public class Stamina : MonoBehaviour
{
    [SerializeField] private GameObject _player;
    [SerializeField] private float staminaLostPerSecond = 12f;
    [SerializeField] private float staminaAddPerSecond = 6f;
    [SerializeField] private float speedMultiplier = 15f;
    [SerializeField] private float recoveryDelay = 2f;
    [SerializeField] private float _maxSP = 100f;
    [SerializeField] private UnityEvent<float> SpChanged;
    [SerializeField] private UnityEvent<float> SpChangedPercent;

    private float _currentSP;
    private float recoveryTimer;
    private bool sprintExhausted;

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
        bool runIsResolving = SupRunSession.Instance != null && SupRunSession.Instance.IsResolving;
        bool wantsSprint = SupControlState.SprintHeld && !EndGame.HasEnded && !runIsResolving;

        if (!wantsSprint)
            sprintExhausted = false;
        if (SP <= 0f)
            sprintExhausted = true;

        IsSprinting = wantsSprint && !sprintExhausted && SP > 0f;

        if (IsSprinting)
        {
            recoveryTimer = 0f;
            LoseStamina(staminaLostPerSecond * Time.fixedDeltaTime);
            if (SP <= 0f)
            {
                sprintExhausted = true;
                IsSprinting = false;
            }
            return;
        }

        if (EndGame.HasEnded || runIsResolving) return;

        recoveryTimer += Time.fixedDeltaTime;
        if (recoveryTimer >= recoveryDelay && SP < _maxSP)
            AddStamina(staminaAddPerSecond * Time.fixedDeltaTime);
    }

    public void Init()
    {
        recoveryTimer = 0f;
        sprintExhausted = false;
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
