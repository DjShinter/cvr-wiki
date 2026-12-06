---
title: Mga Attribute na Magagamit sa WASM
description: Mga C# attribute para sa serialization at mga tawag mula sa UnityEvent sa mga CVR WASM script, kasama ang mga attribute ng Unity na hindi binabasa ng runtime.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

Nagdagdag ang CVR ng apat na sariling attribute sa namespace na `WasmScripting`. Ang mga ito ay `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` at ang placeholder na `[WasmRuntimeInitializeOnLoadMethod]`. Sa unang tatlo itinatakda kung ano ang ise-serialize sa module at kung aling mga method ang maaaring tawagin ng host gamit ang pangalan ng mga ito. Gumagana pa rin sa editor ang mga attribute ng Unity para sa Inspector, bagaman hindi kailanman binabasa ng CVR runtime ang mga ito. Ganiyan pa rin ang pag-andar ng mga attribute sa CCK 4.0.3-Preview.2-WASM.

## Mga attribute ng CVR [#cvr-attributes]

Nasa namespace na `WasmScripting` ng CCK (Assembly-CSharp.dll) ang mga depinisyon ng attribute, at may katumbas na kopya ang laro sa sarili nitong namespace na `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribute | Maaaring lagyan | Gamit |
| --- | --- | --- |
| `[WasmSerialized]` | field, class | Isinasama ang private na field sa serialization. Kapag nasa class ang attribute, maaaring i-serialize ang mga field na gumagamit sa class na iyon bilang type. |
| `[NonWasmSerialized]` | field | Tinitiyak na hindi isasama ang public na field sa serialization. |
| `[ExternallyVisible]` | method | Nagbibigay-daan sa host na gamitin ang pangalan ng method upang tawagin ito mula sa mga UnityEvent at script event. |
| `[WasmRuntimeInitializeOnLoadMethod]` | anumang target | Placeholder na may TODO sa source code at hindi binabasa ng anumang bahagi ng system. |

### `[WasmSerialized]` [#wasmserialized]

Nasa `WasmScripting.allow` ang depinisyon ng attribute. Ayon sa comment sa code, kabilang sa mga sine-serialize bilang default ang mga pangunahing type ng C# (`int`, `bool`, `string`, ...), mga object ng Unity, mga array, `IList` at `IDictionary`. Kapag custom class na walang `[WasmSerialized]` ang type ng field, nilalaktawan ang field nang buo, kaya walang value para rito na makararating sa module mula sa Inspector.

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

Sa pag-build tumatakbo ang serializer (`WasmScripting.Serialization.WasmSerializer`) upang isulat ang mga value ng bawat behaviour sa katumbas nitong `WasmRuntimeBehaviour`. Tingnan ang [Serialization](../serialization.md).

### `[NonWasmSerialized]` [#nonwasmserialized]

Nasa `WasmScripting.allow` din ang depinisyon ng attribute na ito. Gamitin ito sa public na field na kailangang manatili sa labas ng module, gaya ng state para sa pag-debug o para lamang sa editor.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

Sa `WasmScripting.ExternallyVisibleAttribute`, nakasaad ang `[AttributeUsage(AttributeTargets.Method)]`.

Kailangan ang attribute sa bawat method na tinatawag ng host gamit ang pangalan nito, kabilang ang mga method para sa mga persistent listener ng UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, mga animation event) at para sa anumang script event na tina-trigger ng host ayon sa pangalan ng method. Nire-redirect ng build processor ang listener kahit walang attribute, ngunit sa ganitong kaso ay walang entry ang guest dispatcher para sa pangalan ng method, kaya walang epekto ang tawag. Makikitang nakakonekta ang button sa Inspector kahit walang nangyayari kapag pinindot ito.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Hindi kailangan ang attribute sa mga lifecycle at physics method ng Unity (`Start`, `Update`, `OnTriggerEnter`, ...), mga event sa laro ng CVR (`OnPlayerJoined`, `OnPlayerLeft`, ...), mga subscription sa delegate gaya ng `Networking.OnReceiveMessage` at mga direktang tawag sa pagitan ng mga behaviour sa sariling code. Tingnan ang [Pag-redirect ng mga Event ng Unity](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

Deklarasyon ng class at TODO para sa pagpapatupad lamang ang nasa `WasmScripting.WasmRuntimeInitializeOnLoadMethod`. Dahil walang bumabasa sa attribute sa CCK build o sa laro, hindi ito kailanman nati-trigger.

## Mga attribute ng Unity [#unity-attributes]

| Attribute | Epekto sa WASM script |
| --- | --- |
| `[SerializeField]` | Ipinapakita ang private na field sa Inspector, ngunit kailangan pa rin ang `[WasmSerialized]` upang maisama ang value sa module dahil mga public na field lamang ang sine-serialize bilang default. |
| `[Serializable]` | Ginagawang nae-edit sa Inspector ang custom class. Ipares sa `[WasmSerialized]` upang ma-serialize ang mga value. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Sa editor lamang ginagamit ang mga ito upang ayusin ang pagpapakita ng mga field sa Inspector habang binubuo ang `WasmBehaviour`. |
| `[ContextMenu]` | Sa editor lamang tumatakbo ang command, kaya hindi ito magagamit sa CVR. |
| `[DefaultExecutionOrder]` | Walang epekto sa kung kailan tumatakbo ang VM kaugnay ng mga system ng Unity o CVR. Para sa bawat `Update`, `LateUpdate` at `FixedUpdate`, gumagawa ang host ng isang tawag bawat VM at kasama roon ang mga handle ng lahat ng aktibong behaviour. Sa guest runtime nakasalalay ang pagkakasunod-sunod ng mga behaviour. Dahil hindi kasama ang code ng guest runtime sa mga reperensiya, huwag umasa sa pagkakasunod-sunod na iyon. |
| `[RuntimeInitializeOnLoadMethod]` | Hindi kailanman tinatawag ng WASM runtime ang bersiyon ng Unity. |
| `[DllImport]` | Hindi ito gagana dahil limitado ang mga import ng module sa mga tinutukoy ng CVR linker. |
| `[Preserve]` | Hindi nito naaapektuhan ang trimming ng NativeAOT. |

## Mga kaugnay na pahina [#related]

Ipinapakita sa [Pagsulat ng WASM Script](../authoring.md) kung kailan ginagamit ang mga attribute na ito sa paggawa ng script. Saklaw ng [Serialization](../serialization.md) kung ano ang sine-serialize at kung paano ito ginagawa, samantalang ipinaliliwanag sa [Pag-redirect ng mga Event ng Unity](../unity-events-rewiring.md) kung bakit kailangan ang `[ExternallyVisible]`.
