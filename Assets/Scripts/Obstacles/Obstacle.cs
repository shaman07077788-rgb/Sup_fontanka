using UnityEngine;

public class Obstacle : MonoBehaviour
{
    [SerializeField] private float _damage;
    [SerializeField] private int _score;
    [SerializeField] private float _staminaDamage;
    [SerializeField, Range(0.05f, 1f)] private float _movementMultiplier = 1f;
    [SerializeField] private float _slowdownDuration;
    [SerializeField] private float _pushSpeed;

    public float Damage => _damage;
    public int Score => _score;
    public float StaminaDamage => Mathf.Max(0f, _staminaDamage);
    public float MovementMultiplier => Mathf.Clamp(_movementMultiplier, 0.05f, 1f);
    public float SlowdownDuration => Mathf.Max(0f, _slowdownDuration);
    public float PushSpeed => Mathf.Max(0f, _pushSpeed);
}
