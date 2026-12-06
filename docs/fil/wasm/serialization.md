---
title: Serialization
description: "Mga field ng WasmBehaviour na nagpapanatili ng value mula sa Inspector hanggang sa runtime, at mga attribute para isama o ibukod ang mga field."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Sa serialization naipapasa sa tumatakbong script ang mga value ng `WasmBehaviour` na itinakda sa Inspector ng Unity. Sine-serialize ang state sa build upang maisama ang mga panimulang value, saka ito dini-deserialize sa WASM guest kapag ginagawa ang instance ng behaviour. Kabilang na bilang default ang mga public field na may suportadong type. Para isama ang mga private field o custom na class, idagdag ang `[WasmSerialized]`, at para ibukod ang isang public field, gamitin ang `[NonWasmSerialized]`.

## Mga default na tuntunin sa serialization [#default-behavior]

Kapag walang attribute, sine-serialize lamang ang field kung public instance field ito sa subclass ng `WasmBehaviour` (o nasa hanay ng mga class na maaari ring i-serialize) at kabilang ang type nito sa mga anyong nakalista sa ibaba. Nakasaad ang mga suportadong anyo sa doc comment ng `WasmSerializedAttribute`.

| Kategorya | Mga type |
| --- | --- |
| Mga primitive na type sa C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Mga object ng Unity | Mga subclass ng `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, mga asset) |
| Mga container | `T[]`, `IList<T>`, `IDictionary<K,V>` kung puwede ring i-serialize ang `T`/`K`/`V` |

Sine-serialize bilang mga Unity type ang mga Unity struct (`Vector3`, `Quaternion`, `Color`, `Bounds` at iba pa) kung may binding ang type sa WASM, gaya ng mga karaniwang struct.

## Mga attribute [#the-attributes]

Parehong nasa namespace na `WasmScripting` ang dalawang attribute, na may buong pangalang `WasmScripting.WasmSerializedAttribute` at `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` sa field [#wasmserialized-on-a-field]

Kapag may ganitong attribute ang isang field na hindi public, isinasama ang field sa serialization.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` sa class [#wasmserialized-on-a-class]

Kailangang nasa mismong custom na class (na hindi mula sa Unity) ang attribute para ma-serialize ang mga field nito. Kung walang attribute ang class, susuriin pa rin ng serializer ang reference sa instance nito ngunit lalaktawan ang buong laman ng instance.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### `[NonWasmSerialized]` sa public field [#nonwasmserialized-on-a-public-field]

Ibinubukod ng attribute sa serialization ang pansamantalang state ng UI o ang state na ginagamit sa pag-debug.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Mga yugto ng serialization [#when-serialization-happens]

1. Sa build, tinatawag ng `WasmBuildProcessor.BuildScripts` ang `WasmSerializer.SerializeBehaviour(component, eventContext)` para sa bawat `WasmBehaviour` sa scene. Kinukuha ng tawag ang state sa Inspector bilang `WasmSerializedObject` (na binubuo ng `references[]` at isang blob) at iniimbak ito sa `WasmRuntimeBehaviour.serializationData` ng component na ipinalit sa behaviour.
2. Sa pag-set up ng VM sa runtime, nagbibigay ang `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` ng WASM handle sa bawat behaviour. Pagkatapos, kinokopya ng `MarshalSerializedObject(vmData)` ang na-serialize na blob sa guest memory at nagbabalik ng pointer. Sa tawag na `_deserializeInstance(handle, ptr)`, binubuo muli ng guest ang state ng mga field mula sa blob na tinutukoy ng pointer.

Dahil kasama rin sa blob ang `references[]` (isang array ng mga reference sa mga object ng Unity), nananatiling nakaturo sa mga object ang mga field na GameObject at Component mula sa build hanggang sa runtime.

## Mga hindi naipapasa sa serialization [#what-does-not-survive-serialization]

| Ano | Bakit |
| --- | --- |
| Mga field na wala sa listahan ang type at walang `[WasmSerialized]` | Laging null pagkatapos ng deserialization. |
| Mga lokal na variable sa mga method | Sa runtime lang umiiral ang mga ito. |
| Mga static field | Global na state ito ng guest at walang sariling kopya ang bawat instance. Nananatili ang mga ito sa iba't ibang behaviour pero nawawala kapag nag-restart ang VM. |
| Mga delegate, function pointer at raw native pointer | Walang naililipat sa mga ito. |

## UnityEvents [#unityevents]

Sa build, binabago ang mga persistent call na idinagdag sa Inspector ng Unity (halimbawa, sa `Button.onClick`) upang tawagin ang `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Target lamang ng tawag ang pinapalitan, kaya nananatili ang orihinal na na-serialize na state ng `m_Arguments`/`m_Mode`. Nasa [Pag-redirect ng mga Event ng Unity](unity-events-rewiring.md) ang mga detalye.

## Interface [#interface]

Ginagamit ng serializer ang marker interface na `IWasmSerialized` upang matukoy kung alin ang isasama sa serialization. Kinikilala nito ang parehong `WasmScripting.IWasmSerialized` at `IWasmSerialized`, at implicit na ini-implement ng `WasmBehaviour` ang marker interface.

## Gabay sa pagpili ng mga field [#practical-guidance]

| Data | Gagawin mo |
| --- | --- |
| Anumang gusto mong ipakita sa Inspector | Ilagay sa public field para mapanatili ang value at madali mo itong ma-edit. |
| Mga private helper na kailangan mong panatilihin sa pagitan ng mga session ng paglalaro | `[WasmSerialized]`. |
| Mga cache o state ng UI na binubuo mong muli sa `Start` o `OnEnable` | Ilagay ang `[NonWasmSerialized]` kung public ang field, o panatilihin itong private nang walang `[WasmSerialized]`. |
| Mga custom na data type | Lagyan ng `[WasmSerialized]` ang class. Sakop pa rin ang mga field ng karaniwang tuntunin para sa mga public field at attribute. |

## Mga kaugnay na pahina [#related]

Tinatalakay sa [Pagsulat ng WASM Script](authoring.md) kung saan ginagamit ang mga attribute sa karaniwang proseso, at sinusundan sa [Lifecycle ng runtime](runtime-lifecycle.md) ang daloy ng tawag sa `_deserializeInstance`. Para baguhin ang state bago ito i-serialize o pagkatapos itong i-deserialize, tingnan ang mga hook sa [Mga Event](events.md) na `OnBeforeSerialize` / `OnAfterDeserialize`.
