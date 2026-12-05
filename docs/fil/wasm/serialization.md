---
title: Serialization
description: "Aling mga field ng WasmBehaviour ang nagdadala ng mga value mula sa Inspector papunta sa tumatakbong script, at paano gumamit ng mga attribute para isama o ibukod ang mga field."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Dumadaan sa serialization ang mga value na sine-set mo sa `WasmBehaviour` sa Inspector ng Unity para makarating sa script mo. Sine-serialize ang state habang nagbi-build para maisama ang mga panimulang value. Kapag ginawa ang instance ng behaviour, dini-deserialize ang state sa WASM guest. Kasama agad ang mga public field kung suportado ang type nila. Idagdag ang `[WasmSerialized]` para isama ang mga private field o custom na class, at ang `[NonWasmSerialized]` para ibukod ang isang public field.

## Default na behaviour

Kapag walang attribute, sine-serialize lang ang field kung pareho nitong natutugunan ang dalawang kondisyon. Dapat public instance field ito sa subclass ng `WasmBehaviour` (o nasa hanay ng mga class na puwede ring i-serialize), at dapat isa sa mga suportadong anyo sa ibaba ang type nito. Mula sa doc comment ng `WasmSerializedAttribute` ang listahang ito.

| Kategorya | Mga type |
| --- | --- |
| Mga primitive na type sa C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Mga object ng Unity | Mga subclass ng `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, mga asset) |
| Mga container | `T[]`, `IList<T>`, `IDictionary<K,V>` kung puwede ring i-serialize ang `T`/`K`/`V` |

Dumadaan sa serialization para sa mga Unity type ang mga Unity struct (`Vector3`, `Quaternion`, `Color`, `Bounds`, at iba pa) basta nakabind ang type sa WASM. Nakabind na ang mga karaniwang struct.

## Mga attribute

Nasa namespace na `WasmScripting` ang dalawang attribute bilang `WasmScripting.WasmSerializedAttribute` at `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` sa field

Ilagay ang attribute na ito sa field na hindi public para maisama ito sa serialization.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` sa class

Kung gusto mong i-serialize ang mga field ng custom na class na hindi galing sa Unity, ilagay ang attribute sa mismong class. Kung wala ito, dadaanan ng serializer sa labas ng class ang reference pero lalaktawan nito ang lahat ng laman.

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

### `[NonWasmSerialized]` sa public field

Gamitin ito para ibukod sa serialization ang pansamantalang state ng UI o pag-debug.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Kailan nangyayari ang serialization

1. Habang nagbi-build, tinatawag ng `WasmBuildProcessor.BuildScripts` ang `WasmSerializer.SerializeBehaviour(component, eventContext)` sa bawat `WasmBehaviour` sa scene. Kinukuha nito ang state mula sa Inspector bilang `WasmSerializedObject` (`references[]` at isang blob) at iniimbak iyon sa `WasmRuntimeBehaviour.serializationData` ng pumalit na component.
2. Sa runtime, habang sine-set up ang VM, binibigyan ng `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` ng WASM handle ang bawat behaviour. Kinokopya naman ng `MarshalSerializedObject(vmData)` ang na-serialize na blob papunta sa guest memory at nagbabalik ng pointer. Ipinabubuo ng `_deserializeInstance(handle, ptr)` sa guest ang state ng mga field mula sa blob.

Dahil dala rin ng blob ang `references[]` (isang array ng mga reference sa mga object ng Unity), tumutukoy pa rin sa mismong mga object ang mga field na GameObject at Component mula build hanggang runtime.

## Ano ang nawawala sa serialization

| Ano | Bakit |
| --- | --- |
| Mga field na wala sa listahan ang type at walang `[WasmSerialized]` | Laging null pagkatapos ng deserialization. |
| Mga lokal na variable sa mga method | Sa runtime lang umiiral ang mga ito. |
| Mga static field | Global na state ito ng guest at walang sariling kopya ang bawat instance. Nananatili ang mga ito sa iba't ibang behaviour pero nawawala kapag nag-restart ang VM. |
| Mga delegate, function pointer at raw native pointer | Walang naililipat sa mga ito. |

## UnityEvents

Nire-redirect habang nagbi-build ang mga persistent call na idinadagdag mo sa Inspector ng Unity (halimbawa, sa `Button.onClick`) para tawagin ang `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Nananatili ang orihinal na na-serialize na state ng `m_Arguments`/`m_Mode` at target lang ang pinapalitan. Nasa [Pag-redirect ng mga event ng Unity](unity-events-rewiring.md) ang mga detalye.

## Interface

Nakikilala ng serializer ang mga kasali sa pamamagitan ng marker interface na `IWasmSerialized` (sa parehong `WasmScripting.IWasmSerialized` at `IWasmSerialized`), na kusang ipinapatupad ng `WasmBehaviour`.

## Paggamit sa script mo

| Data | Gagawin mo |
| --- | --- |
| Anumang gusto mong ipakita sa Inspector | Ilagay sa public field para mapanatili ang value at madali mo itong ma-edit. |
| Mga private helper na kailangan mong panatilihin sa pagitan ng mga session ng paglalaro | `[WasmSerialized]`. |
| Mga cache o state ng UI na binubuo mong muli sa `Start` o `OnEnable` | Ilagay ang `[NonWasmSerialized]` kung public ang field, o panatilihin itong private nang walang `[WasmSerialized]`. |
| Mga custom na data type | Lagyan ng `[WasmSerialized]` ang class. Sakop pa rin ang mga field ng karaniwang tuntunin para sa mga public field at attribute. |

## Kaugnay na mga page

Makikita sa [Pagsulat ng WASM script](authoring.md) kung saan ginagamit ang mga attribute na ito sa karaniwang proseso. Sinusundan naman sa [Lifecycle ng runtime](runtime-lifecycle.md) ang daloy ng tawag sa `_deserializeInstance`. Kung kailangan mong baguhin ang state habang ipinapasok o inilalabas ito, nasa [Mga event](events.md) ang mga hook na `OnBeforeSerialize` / `OnAfterDeserialize`.
