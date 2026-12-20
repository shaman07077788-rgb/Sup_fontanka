using UnityEngine;
using UnityEngine.Events;

public class Health : MonoBehaviour
{
    [SerializeField] private float _maxHP = 100f;
    [SerializeField] private UnityEvent Die;
    [SerializeField] private UnityEvent<float> HpChanged;
    [SerializeField] private UnityEvent<float> HpChangedPercent;

    private float _currentHP;
    private bool dead;

    public float MaxHP
    {
        get { return _maxHP; }
    }

    public float HP
    {
        get { return _currentHP; }
        set
        {
            _currentHP = Mathf.Clamp(value, 0f, _maxHP);
            HpChanged?.Invoke(_currentHP);
            HpChangedPercent?.Invoke(_maxHP > 0f ? _currentHP / _maxHP : 0f);

            if (_currentHP <= 0f && !dead)
            {
                dead = true;
                EndGame.Success = false;
                Die?.Invoke();
            }
        }
    }

    private void Start()
    {
        Init();
    }

    public void Init()
    {
        dead = false;
        HP = _maxHP;
    }

    public void GetDamage(float damage)
    {
        if (dead || damage <= 0f) return;
        HP -= damage;
    }

    public void AddHealth(float hp)
    {
        if (dead || hp <= 0f) return;
        HP += hp;
    }
}
