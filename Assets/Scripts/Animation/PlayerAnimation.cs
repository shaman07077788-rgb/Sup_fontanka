using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] private GameObject veslo;
    private Animator animator;
    private ChangeParentVeslo animatorVeslo;
    private PersRBController controller;
    private int lastPaddleSide = -1;

    private void Start()
    {
        animator = GetComponent<Animator>();
        controller = GetComponentInParent<PersRBController>();
        if (veslo != null)
            animatorVeslo = veslo.GetComponent<ChangeParentVeslo>();
    }

    private void Update()
    {
        if (animator == null) return;

        float h = controller != null ? controller.Steering : SupControlState.Steering;
        float v = controller != null ? controller.ForwardInput : 1f;

        animator.SetFloat("verticalMove", v);
        animator.SetFloat("horizontalMove", h);
        animator.SetBool("isMove", Mathf.Abs(v) > 0.01f || Mathf.Abs(h) > 0.01f);

        int paddleSide = h < -0.1f ? 1 : 0;
        if (animatorVeslo != null && paddleSide != lastPaddleSide)
        {
            animatorVeslo.ChangeParentObject(paddleSide);
            lastPaddleSide = paddleSide;
        }
    }
}
