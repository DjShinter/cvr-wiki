// CVR WASM port of VRChat's Player Settings UdonSharp snippet.
//
// The original sets jumpImpulse, walkSpeed, runSpeed and gravityStrength
// via VRCPlayerApi. CVR exposes the local character controller as
// LocalPlayer.CharacterController, which covers jump impulse, walk speed
// and a gravity override. There is no separate run speed setter.

using UnityEngine;
using WasmScripting;
using CVR;

public partial class PlayerSettings : WasmBehaviour
{
    public float jumpImpulse = 3f;
    public float walkSpeed = 2f;
    [Tooltip("Multiplier on standard gravity (9.81 m/s^2 downwards).")]
    public float gravityStrength = 1f;

    [Tooltip("Freeze input-driven movement (scripts can still move the player).")]
    public bool immobilize;

    void Start()
    {
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

        // alignmentMode 0 = Auto, matching the game's PlayerAlignmentMode.
        LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

        if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
    }

    void OnDestroy()
    {
        // Hand the controller back in its default state.
        LocalPlayer.CharacterController.ResetOverrideGravity();
        LocalPlayer.CharacterController.SetImmobilized(false);
        LocalPlayer.CharacterController.Reset();
    }
}
