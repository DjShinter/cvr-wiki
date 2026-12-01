// CVR WASM port of VRChat's Teleport Player UdonSharp snippet.
//
// VRChat: Networking.LocalPlayer.TeleportTo(pos, rot, orientation, bool)
// CVR:    LocalPlayer.CharacterController.TeleportTo(pos, rot, interpolate,
//                                                 updateGround, preserveVelocity)
//
// CVR has no "spawn orientation" concept — it's a straight teleport.
// Wire OnInteracted from a CVRInteractable MethodCall operation.

using UnityEngine;
using WasmScripting;
using CVR;

public partial class TeleportPlayer : WasmBehaviour
{
    public Transform targetPosition;

    [ExternallyVisible]
    public void OnInteracted()
    {
        if (targetPosition == null) return;
        LocalPlayer.CharacterController.TeleportTo(
            targetPosition.position,
            targetPosition.rotation,
            interpolate: false,
            updateGround: true,
            preserveVelocity: false);
    }
}
