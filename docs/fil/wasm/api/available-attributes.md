---
title: Mga Attribute na Magagamit sa WASM
description: "Mga C# attribute sa WASM script sa ChilloutVR: mga field na umaabot sa script, mga method na matatawag ng button at mga attribute na sumisira sa build."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

Dalawa ang itinatakda ng mga attribute sa WASM script: kung aling mga value ng field mula sa Inspector ang umaabot sa script sa laro at kung aling mga method ang maaaring tawagin ng button o iba pang UnityEvent. Idinagdag ng CVR ang `[WasmSerialized]`, `[NonWasmSerialized]` at `[ExternallyVisible]` sa namespace na `WasmScripting`. Gumagana rin ang ilang attribute ng Unity, habang may ilang karaniwang attribute na nagdudulot ng error sa build.

## Mga field na umaabot sa script [#which-fields-reach-your-script]

Sine-save sa pag-build ang mga value na itinakda sa Inspector, at nasa mga field na ang mga ito bago tumakbo ang `Awake`. Sine-save ang sumusunod na mga field:

| Field | Sine-save |
| --- | --- |
| `public` | Oo, maliban kung may `[NonWasmSerialized]` o `[NonSerialized]` |
| `private` na may `[WasmSerialized]` o `[SerializeField]` | Oo |
| Iba pang `private` na field | Hindi, nagsisimula sa default na value |

| Uri ng field | Sine-save |
| --- | --- |
| Mga numero, `bool`, enum at struct ng Unity gaya ng `Vector3`, `Color` o `LayerMask` | Oo |
| `string` | Oo |
| Mga reference sa mga object ng Unity, gaya ng component, GameObject, material, audio clip at iba pang asset | Oo |
| `UnityEvent` | Oo |
| Mga sariling class na may `[WasmSerialized]` o `[Serializable]`, idineklarang `partial` at hindi generic | Oo, isa-isang sine-save ang mga field, basta sine-save ang bawat instance field ng class ayon sa mga patakarang ito. Kung may kahit isang hindi maisa-save (private na field na walang `[SerializeField]` o `[WasmSerialized]`, field na may `[NonSerialized]` o `[NonWasmSerialized]`, dictionary o auto-property), nilalaktawan ang lahat ng field na may ganoong type nang walang warning |
| Mga array at `List<T>` ng mga type sa itaas | Oo |
| Mga dictionary, field na interface ang type gaya ng `IList<T>`, at class na walang alinman sa dalawang attribute | Hindi |

Nakalista sa comment ng `[WasmSerialized]` ang `IList` at `IDictionary` bilang mga sine-save bilang default. Sa kasalukuyang CCK, sine-save ang field na `List<T>`, ngunit nilalaktawan ang mga field na interface ang type gaya ng `IList<T>` at lahat ng dictionary. Nasa [Serialization](../serialization.md) ang mga detalye.

## Mga attribute ng CVR [#cvr-attributes]

| Attribute | Maaaring lagyan | Gamit |
| --- | --- | --- |
| `[WasmSerialized]` | Field o class | Sine-save ang value ng private na field. Kapag nasa class ang attribute, puwedeng i-save ang mga field na gumagamit sa class na iyon bilang type |
| `[NonWasmSerialized]` | Field | Hindi isinasama ang public na field |
| `[ExternallyVisible]` | Method | Nagbibigay-daan sa UnityEvent, gaya ng `onClick` ng button, na tawagin ang method gamit ang pangalan nito |

### `[WasmSerialized]` sa class [#wasmserialized-on-a-class]

Kailangang may `[WasmSerialized]` o `[Serializable]` at idineklarang `partial` ang class na ginagamit bilang type ng field, dahil sa mismong class idinaragdag ng CCK ang code para sa pag-save. Kung walang `partial`, maglalabas ang CCK ng `InvalidCastException` sa pag-build tuwing may value ang field, at nilalagyan ng Unity ng value ang bawat `[Serializable]` na field na ipinapakita nito sa Inspector. Idagdag ang `[Serializable]` para ma-edit ang mga value sa Inspector, dahil mga class lamang na may `[Serializable]` ang ipinapakita roon ng Unity.

Kailangang maisa-save ang bawat instance field ng class ayon sa mga patakaran sa itaas. Kapag may kahit isang private na helper field, field na may `[NonSerialized]` o `[NonWasmSerialized]` o auto-property, lalaktawan ng CCK ang lahat ng field na may ganoong type nang walang warning, kahit ipinapakita pa rin ng Unity ang class na may `[Serializable]` sa Inspector. Ilagay ang state na ginagamit ng helper sa behaviour. Puwedeng gumamit ng mga method, `static` na field at `const` na field (tingnan ang [Serialization](../serialization.md#your-own-classes-and-structs)).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

Kailangan ang attribute sa bawat method na tinatawag ng UnityEvent, kabilang ang mga persistent listener ng `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` at iba pang UnityEvent sa content. Sa pag-build, nire-redirect ng CCK ang listener upang tawagin ang method gamit ang pangalan nito, may attribute man o wala. Sa laro, mga method lamang na may attribute ang mahahanap gamit ang pangalan. Kung wala ito, mukhang nakakonekta ang button sa Inspector ngunit walang nangyayari kapag pinindot, at walang error. Nakalista sa [Pag-redirect ng mga UnityEvent](../unity-events-rewiring.md) ang mga type ng argument na maaaring tanggapin ng method.

Hindi kailangan ang attribute para sa mga mensahe ng Unity (`Start`, `Update`, `OnTriggerEnter` at iba pa), mga event ng CVR (`OnPlayerJoined`, `OnInputReady` at iba pa), mga delegate na sinasubscribe gaya ng `Networking.OnReceiveMessage`, o mga tawag sa pagitan ng sariling mga behaviour.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

Placeholder lamang ang deklarasyon ng attribute na ito sa kopya ng CCK para sa Unity. Walang bumabasa rito at wala ito sa API na ginagamit sa pag-build, kaya hindi mai-build ang script na gumagamit nito at lalabas ang CS0246.

## Mga attribute ng Unity [#unity-attributes]

| Attribute | Sa WASM script |
| --- | --- |
| `[SerializeField]` | Ipinapakita ang private na field sa Inspector at sine-save ang value nito, gaya ng `[WasmSerialized]` |
| `[Serializable]` | Ipinapakita ang class sa Inspector at sine-save ito kapag may `partial` (tingnan sa itaas) |
| `[NonSerialized]` | Hindi isinasama ang public na field, gaya ng `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Matagumpay na nai-build at sa Unity Editor lamang may epekto. Sine-save pa rin ang public na field na may `[HideInInspector]`, anuman ang value na pinanatili ng Unity para rito |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Sa Unity lamang umiiral ang mga ito, kaya pumapalya ang build. Ilagay ang mga ito sa loob ng `#if !CVR_SCRIPTING_ENVIRONMENT`, gaya sa halimbawa |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Wala ang mga ito sa build, kaya pumapalya ang build. Wala ring tatawag sa mga ito |
| `[DefaultExecutionOrder]` | Matagumpay na nai-build, ngunit walang epekto sa laro. Pareho ang execution order na nakatalaga sa bawat behaviour, at walang tiyak na pagkakasunod-sunod ang mga behaviour ng iisang content |
| `[DllImport]` | Matagumpay na nai-build, ngunit walang native code na maaaring i-load sa laro. Naglalabas ng `PlatformNotSupportedException` ang pagtawag sa method (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Kung kailangang tumakbo ang isang behaviour bago ang isa pa, tawagin ang pangalawa mula sa una upang matiyak ang pagkakasunod-sunod. Ipatawag sa `Update` ng unang behaviour ang method ng isa pa.

## Mga kaugnay na pahina [#related]

Saklaw ng [Serialization](../serialization.md) kung ano ang sine-save at kung kailan. Ipinaliliwanag sa [Pag-redirect ng mga UnityEvent](../unity-events-rewiring.md) kung bakit kailangan ang `[ExternallyVisible]`, at ipinapakita sa [Paggawa ng WASM script](../authoring.md) kung saan ginagamit ang mga attribute na ito sa paggawa ng script.
