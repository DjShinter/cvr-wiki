// CVR WASM port of HnF_StaminaBar. The original pinned the HUD to a
// specific VRChat hand tracking transform (LeftHand / RightHand). CVR WASM
// has no hand transform exposed; we fall back to the head viewpoint as an
// anchor.

using UnityEngine;
using UnityEngine.UI;
using WasmScripting;
using CVR;

public partial class HnFStaminaBar : WasmBehaviour
{
    [Header("Refs")]
    public Animator staminaGraphicAnimator;
    public string animationParameter = "StaminaPct";
    public Text currentStaminaOutput;
    public Text maxStaminaOutput;

    [Header("HUD placement")]
    [Tooltip("Offset from the head in head-local space.")]
    public Vector3 headOffset = new Vector3(0.1f, -0.1f, 0.3f);

    private float maxStamina = 1f;
    private float curStamina = 1f;
    private Vector3 defaultScale;

    void Start()
    {
        defaultScale = transform.localScale;
    }

    void LateUpdate()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return;
        AvatarPoint view = me.GetViewPoint();
        if (view == null) return;

        Vector3 headPos = view.GetPointPosition();
        Quaternion headRot = view.GetPointRotation();
        Vector3 newPos = headPos + headRot * headOffset;
        Quaternion facing = Quaternion.LookRotation(newPos - headPos, Vector3.up);
        transform.SetPositionAndRotation(newPos, facing);
    }

    [ExternallyVisible]
    public void SetMaxStamina(float value)
    {
        if (maxStaminaOutput != null) maxStaminaOutput.text = ((int)value).ToString();
        maxStamina = Mathf.Max(value, 0.0001f);
    }

    [ExternallyVisible]
    public void SetStamina(float value)
    {
        if (currentStaminaOutput != null) currentStaminaOutput.text = ((int)value).ToString();
        curStamina = value;
        if (staminaGraphicAnimator != null)
            staminaGraphicAnimator.SetFloat(animationParameter, curStamina / maxStamina);
    }

    [ExternallyVisible]
    public void SetPlayerScale(float newScale)
    {
        if (newScale == 0f) newScale = 1f;
        transform.localScale = defaultScale * newScale;
    }
}
