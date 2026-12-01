// CVR WASM port of Zeshin/HeroesNFools' HnFClimbing (VRChat Udon).
//
// The original hooks VR controller grip via UdonSharp's CustomEvent pipeline
// and relies on VRCPlayerApi hand tracking + bone positions to anchor grabs
// and support player-grabs. CVR WASM has no hand transform or bone API
// exposed to scripts. This port keeps the core concept:
//
//   * world collider with this behaviour = climbable surface
//   * press and hold grip (CVRInput.GripLeft / GripRight) while overlapping
//     the collider = wall grab
//   * while grabbed, move the local player opposite to the grip hand's
//     position delta (we approximate "hand" with the head view point, since
//     hand transforms aren't exposed). The delta is measured relative to the
//     player position, so moving the player does not feed back into it.
//   * stamina ticks down while grabbing and recovers while not
//   * jump height adjustment + bone-based player-grab are intentionally
//     dropped. LocalPlayer.CharacterController.SetJumpImpulse exists now if
//     you want to bring the jump tweak back.

using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class HnFClimbing : WasmBehaviour
{
    [Header("Settings")]
    public bool IsEnabledByDefault = true;

    [Tooltip("Maximum stamina, in seconds of continuous grabbing.")]
    public float MaxStamina = 3f;

    [Tooltip("Stamina recovery per second while not gripping.")]
    public float StaminaRecoveryRate = 1f;

    [Tooltip("Approximate grip radius — how close the head viewpoint must be to a climbable trigger.")]
    public float GripRadius = 0.5f;

    [Tooltip("Input threshold to count as a pressed grip.")]
    public float GripThreshold = 0.75f;

    [Header("Refs")]
    public HnFStaminaBar staminaBar;

    private bool isEnabled;
    private bool isGrabbingLeft;
    private bool isGrabbingRight;
    private bool insideTrigger;
    private float currentStamina;
    private Vector3 lastHeadOffset;

    void Start()
    {
        isEnabled = IsEnabledByDefault;
        currentStamina = MaxStamina;
        if (staminaBar != null)
        {
            staminaBar.SetMaxStamina(MaxStamina);
            staminaBar.SetStamina(currentStamina);
        }
    }

    void Update()
    {
        if (!isEnabled) return;

        Player me = LocalPlayer.PlayerObject;
        if (me == null) return;

        // Use the head viewpoint as our "hand" proxy since hand transforms
        // aren't exposed. Not a perfect match but keeps the math working.
        AvatarPoint viewPoint = me.GetViewPoint();
        if (viewPoint == null) return;
        Vector3 playerPos = LocalPlayer.CharacterController.GetPosition();
        // Head position relative to the player: this only changes when the
        // user physically moves, not when the script moves the player.
        Vector3 headOffset = viewPoint.GetPointPosition() - playerPos;

        float gripL = CVRInput.GripLeft;
        float gripR = CVRInput.GripRight;

        bool wantLeft = insideTrigger && gripL >= GripThreshold && currentStamina > 0f;
        bool wantRight = insideTrigger && gripR >= GripThreshold && currentStamina > 0f;

        if ((wantLeft || wantRight) && !(isGrabbingLeft || isGrabbingRight))
        {
            // First frame of the grab: capture the baseline.
            lastHeadOffset = headOffset;
        }

        if ((wantLeft || wantRight) && (isGrabbingLeft || isGrabbingRight))
        {
            // Move the player opposite to the hand (viewpoint) delta and
            // cancel gravity while holding on.
            Vector3 delta = headOffset - lastHeadOffset;
            LocalPlayer.CharacterController.SetVelocity(Vector3.zero);
            LocalPlayer.CharacterController.SetPosition(playerPos - delta, false);
            LocalPlayer.CharacterController.SignalDiscontinuity();
            currentStamina = Mathf.Max(0f, currentStamina - Time.deltaTime);
        }
        else
        {
            currentStamina = Mathf.Min(MaxStamina, currentStamina + StaminaRecoveryRate * Time.deltaTime);
        }

        isGrabbingLeft = wantLeft;
        isGrabbingRight = wantRight;
        lastHeadOffset = headOffset;

        if (staminaBar != null) staminaBar.SetStamina(currentStamina);
    }

    public void OnPlayerTriggerEnter(Player player)
    {
        if (!IsLocal(player)) return;
        insideTrigger = true;
    }

    public void OnPlayerTriggerExit(Player player)
    {
        if (!IsLocal(player)) return;
        insideTrigger = false;
        isGrabbingLeft = false;
        isGrabbingRight = false;
    }

    [ExternallyVisible] public void EnableClimbing() => isEnabled = true;
    [ExternallyVisible] public void DisableClimbing() => isEnabled = false;
    [ExternallyVisible] public void ToggleClimbing() => isEnabled = !isEnabled;

    private static bool IsLocal(Player p)
    {
        Player me = LocalPlayer.PlayerObject;
        return me != null && p != null && me == p;
    }
}
