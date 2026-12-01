// Stand-in for OpenFlight's WingFlightPlusGlide. That script uses hand
// position deltas to detect "flapping" and drive lift; CVR WASM has no
// hand transform surface, so we provide a simpler input-driven hover
// instead. Activate by enabling this component (OpenFlight does that via
// wingedFlight.SetActive(true)).

using UnityEngine;
using WasmScripting;
using CVR;

public partial class SimpleHoverFlight : WasmBehaviour
{
    public float hoverSpeed = 3f;
    public float ascendSpeed = 4f;
    public float descendSpeed = 4f;

    void Update()
    {
        Vector3 vel = Vector3.zero;

        Vector3 move = CVRInput.Movement;
        vel.x += move.x * hoverSpeed;
        vel.z += move.z * hoverSpeed;

        if (CVRInput.GetButtonDown(CVRButton.Jump))
            vel.y += ascendSpeed;
        else if (CVRInput.GetButtonDown(CVRButton.Sprint))
            vel.y -= descendSpeed;

        // Convert the input-space velocity to world space via the player
        // rotation, then hand it to the local character controller.
        Quaternion rot = LocalPlayer.CharacterController.GetRotation();
        LocalPlayer.CharacterController.SetVelocity(rot * vel);
    }
}
