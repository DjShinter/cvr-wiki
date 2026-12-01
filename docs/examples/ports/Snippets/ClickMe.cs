// CVR WASM port of VRChat's "Interact" UdonSharp snippet.
//
// VRChat uses `public override void Interact()`, driven by its built-in
// interactable layer. CVR has no equivalent override — interaction is a
// CCK concern: add a CVRInteractable with an OnInteractDown action whose
// MethodCall operation targets `OnInteracted()`.

using UnityEngine;
using WasmScripting;

public partial class ClickMe : WasmBehaviour
{
    [ExternallyVisible]
    public void OnInteracted()
    {
        gameObject.SetActive(false);
    }
}
