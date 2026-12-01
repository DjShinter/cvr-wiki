// CVR WASM port of VRChat's "Spinning Cube" UdonSharp snippet.
// Only change: base class UdonSharpBehaviour → WasmBehaviour and the
// `partial` keyword the WASM binder requires.

using UnityEngine;
using WasmScripting;

public partial class SpinningCube : WasmBehaviour
{
    void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
