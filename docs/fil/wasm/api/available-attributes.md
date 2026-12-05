---
title: Mga Available na Attribute
description: Mga C# attribute na ginagamit sa mga CVR WASM script para sa serialization at mga tawag ng UnityEvent, at mga Unity attribute na hindi binabasa ng runtime.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

May apat na sariling attribute ang CVR sa namespace na `WasmScripting`. Ito ang `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` at ang placeholder na `[WasmRuntimeInitializeOnLoadMethod]`. Gamitin mo ang unang tatlo para kontrolin kung ano ang mase-serialize sa module mo at kung aling mga method ang puwedeng tawagin ng host sa pangalan. Gumagana pa rin sa editor ang mga attribute ng Unity para sa Inspector. Hindi binabasa ng CVR runtime ang mga iyon. Ganito pa rin ang behavior sa CCK 4.0.3-Preview.2-WASM.

## Mga attribute ng CVR

Nasa namespace na `WasmScripting` (Assembly-CSharp.dll) ang source code ng CCK. May katumbas na kopya ang laro sa sarili nitong namespace na `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribute | Puwedeng lagyan | Gamit |
| --- | --- | --- |
| `[WasmSerialized]` | field, class | Isinasama ang private na field sa serialization. Kapag inilagay mo ito sa class, puwedeng i-serialize ang mga field na ang type ay ang class na iyon. |
| `[NonWasmSerialized]` | field | Inaalis ang public na field sa serialization. |
| `[ExternallyVisible]` | method | Hinahayaan ang host na tawagin ang method sa pangalan nito (mga UnityEvent at script event). |
| `[WasmRuntimeInitializeOnLoadMethod]` | walang limitasyon | Placeholder. May TODO sa source code at wala pang nagbabasa nito. |

### `[WasmSerialized]`

Naka-define ito sa `WasmScripting.allow`. Ayon sa doc comment nito, sine-serialize bilang default ang mga basic na type ng C# (`int`, `bool`, `string`, ...), mga Unity object, array, `IList` at `IDictionary`. Nilalaktawan ang buong field kung custom class na walang `[WasmSerialized]` ang type nito. Kaya hindi makakarating sa module ang anumang value na itinakda mo sa Inspector para sa field na iyon.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

Tumatakbo ang serializer (`WasmScripting.Serialization.WasmSerializer`) habang nagbi-build at isinusulat nito ang mga value ng bawat behaviour sa sarili nitong `WasmRuntimeBehaviour`. Tingnan ang [Serialization](../serialization.md).

### `[NonWasmSerialized]`

Nasa `WasmScripting.allow` din ito. Ilagay mo ito sa public na field na dapat manatili sa labas ng module, gaya ng state na pang-debug o para lang sa editor.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

Naka-define ito sa `WasmScripting.ExternallyVisibleAttribute` bilang `[AttributeUsage(AttributeTargets.Method)]`.

Kailangan ito ng bawat method na tinatawag ng host sa pangalan. Kasama rito ang mga persistent listener ng UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, mga animation event) at anumang script event na tina-trigger ng host gamit ang pangalan ng method. Nire-rewire ng build processor ang listener kahit wala ang attribute. Kapag wala ito, walang entry ang guest dispatcher para sa pangalan, kaya walang mangyayari sa tawag. Mukhang nakakonekta ang button sa Inspector pero walang mangyayari kapag pinindot mo ito.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Puwede mo itong laktawan sa mga method ng Unity para sa lifecycle at physics (`Start`, `Update`, `OnTriggerEnter`, ...), mga event sa laro ng CVR (`OnPlayerJoined`, `OnPlayerLeft`, ...), mga subscription sa delegate gaya ng `Networking.OnReceiveMessage`, at mga direktang tawag sa pagitan ng sarili mong mga behaviour. Tingnan ang [Pag-rewire ng mga Unity Event](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

Class declaration at TODO para sa pagpapatupad lang ang laman ng `WasmScripting.WasmRuntimeInitializeOnLoadMethod`. Walang nagbabasa nito sa CCK build o sa laro, kaya hindi ito nati-trigger.

## Mga attribute ng Unity

| Attribute | Epekto sa WASM script |
| --- | --- |
| `[SerializeField]` | Ipinapakita ang private na field sa Inspector. Kailangan mo pa rin ng `[WasmSerialized]` para makarating ang value nito sa module dahil mga public na field lang ang sine-serialize bilang default. |
| `[Serializable]` | Hinahayaan kang i-edit ang custom class sa Inspector. Ipares ito sa `[WasmSerialized]` para ma-serialize ang mga value. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Sa editor lang gumagana. Kinokontrol ng mga ito kung paano ipinapakita ang mga field sa Inspector habang ginagawa mo ang `WasmBehaviour`. |
| `[ContextMenu]` | Sa editor lang tumatakbo. |
| `[DefaultExecutionOrder]` | Walang epekto sa timing ng VM kaugnay ng mga system ng Unity o CVR. Ipinapadala ng host ang bawat `Update`, `LateUpdate` at `FixedUpdate` bilang isang tawag bawat VM, kasama ang mga handle ng lahat ng aktibong behaviour. Sa guest runtime inaayos ang pagkakasunod-sunod ng mga behaviour. Walang source code para rito sa mga reperensiya, kaya huwag mo itong asahan. |
| `[RuntimeInitializeOnLoadMethod]` | Hindi tinatawag ng WASM runtime ang bersiyon ng Unity. |
| `[DllImport]` | Mga naka-define lang sa CVR linker ang puwedeng i-import ng module, kaya hindi ito gumagana. |
| `[Preserve]` | Walang epekto sa trimming ng NativeAOT. |

## Mga kaugnay na page

Makikita mo sa [Paggawa ng Script](../authoring.md) kung saan ginagamit ang mga attribute na ito sa workflow. Nasa [Serialization](../serialization.md) kung ano ang sine-serialize at kung paano ito ginagawa. Ipinapaliwanag sa [Pag-rewire ng mga Unity Event](../unity-events-rewiring.md) kung bakit kailangan ang `[ExternallyVisible]`.
