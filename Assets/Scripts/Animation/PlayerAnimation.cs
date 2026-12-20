using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] private GameObject veslo;
    private Animator animator;
    private ChangeParentVeslo animatorVeslo;
    private PersRBController controller;
    private Stamina stamina;
    private Quaternion baseModelRotation;
    private int lastPaddleSide = -1;

    private void Start()
    {
        animator = GetComponent<Animator>();
        controller = GetComponentInParent<PersRBController>();
        if (controller != null)
            stamina = controller.GetComponent<Stamina>();
        baseModelRotation = transform.localRotation;
        if (veslo != null)
            animatorVeslo = veslo.GetComponent<ChangeParentVeslo>();
    }

    private void Update()
    {
        if (animator == null) return;

        float h = controller != null ? controller.Steering : SupControlState.Steering;
        float v = controller != null ? controller.ForwardInput : 1f;
        bool sprinting = stamina != null && stamina.IsSprinting && SupControlState.SprintHeld;

        animator.SetFloat("verticalMove", v);
        animator.SetFloat("horizontalMove", h, 0.12f, Time.deltaTime);
        animator.SetBool("isMove", Mathf.Abs(v) > 0.01f || Mathf.Abs(h) > 0.01f);
        animator.speed = sprinting ? 1.35f : 1f;

        Quaternion lean = baseModelRotation * Quaternion.Euler(0f, 0f, -h * 6f);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, lean, 8f * Time.deltaTime);

        int paddleSide = h < -0.1f ? 1 : 0;
        if (animatorVeslo != null && paddleSide != lastPaddleSide)
        {
            animatorVeslo.ChangeParentObject(paddleSide);
            lastPaddleSide = paddleSide;
        }
    }
}
