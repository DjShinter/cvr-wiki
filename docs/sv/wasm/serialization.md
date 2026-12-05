---
title: Serialisering
description: "Vilka fält i WasmBehaviour som behåller sina värden från Inspector när skriptet körs, och hur du tar med eller utelämnar fält med attribut."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Värdena du ställer in på en `WasmBehaviour` i Unitys Inspector når skriptet genom serialisering. Vid bygget sparas startvärdena i serialiserad form, och när skriptkomponenten instansieras läses de in i WASM-modulen genom deserialisering. Publika fält av typer som stöds tas med som standard. Använd `[WasmSerialized]` för att ta med privata fält eller egna klasser och `[NonWasmSerialized]` för att utelämna ett publikt fält.

## Standardbeteende

Utan attribut serialiseras ett fält om det är ett publikt instansfält i en underklass till `WasmBehaviour` eller nås via en kedja av klasser som själva kan serialiseras. Fältets typ måste också höra till någon av kategorierna i tabellen, som bygger på dokumentationskommentaren till `WasmSerializedAttribute`.

| Kategori | Typer |
| --- | --- |
| Primitiva typer i C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-objekt | Underklasser till `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, resurser) |
| Samlingar | `T[]`, `IList<T>`, `IDictionary<K,V>` där `T`/`K`/`V` själva går att serialisera |

Unity-strukturer som `Vector3`, `Quaternion`, `Color` och `Bounds` hanteras som Unity-typer så länge de har bindningar i WASM. Standardtyperna har sådana bindningar.

## Attributen

Båda attributen finns i namnrymden `WasmScripting` och heter `WasmScripting.WasmSerializedAttribute` respektive `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` på ett fält

Sätt attributet på ett fält som inte är publikt om du vill att det ska serialiseras.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` på en klass

För att serialisera fälten i en egen klass utanför Unity sätter du attributet på själva klassen. Utan attributet behandlar serialiseraren referensen till objektet men hoppar över dess fält.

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

### `[NonWasmSerialized]` på ett publikt fält

Använd attributet för att utelämna tillfälligt tillstånd för gränssnittet eller felsökningen.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## När serialisering sker

1. Vid bygget anropar `WasmBuildProcessor.BuildScripts` metoden `WasmSerializer.SerializeBehaviour(component, eventContext)` för varje `WasmBehaviour` i scenen. Tillståndet från Inspector sparas som ett `WasmSerializedObject` (`references[]` och ett serialiserat datablock). Objektet lagras i `WasmRuntimeBehaviour.serializationData` på den komponent som ersätter originalet.
2. När den virtuella maskinen initieras vid körtid ger `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` varje skriptkomponent ett WASM-handtag. `MarshalSerializedObject(vmData)` kopierar sedan datablocket till modulens minne och returnerar en pekare. `_deserializeInstance(handle, ptr)` ber modulen återställa fältens värden från datablocket.

Eftersom de serialiserade uppgifterna också innehåller `references[]` (en array med objektreferenser till Unity-objekt) fortsätter GameObject- och Component-fälten att peka på objekten även vid körtid.

## Vad som försvinner vid serialisering

| Vad | Varför |
| --- | --- |
| Fält vars typ saknas i listan över typer som stöds och som saknar `[WasmSerialized]` | Har alltid värdet null efter deserialisering. |
| Lokala variabler i metoder | De finns bara vid körtid. |
| Statiska fält | De hör till modulens globala tillstånd. Värdena delas mellan skriptkomponenterna och försvinner när den virtuella maskinen startas om. |
| Delegater, funktionspekare och råa pekare till minne utanför modulen | Förs inte över. |

## UnityEvents

Beständiga anrop som du lägger till i Unitys Inspector, till exempel på `Button.onClick`, skrivs om vid bygget så att de anropar `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. De serialiserade värdena i `m_Arguments`/`m_Mode` bevaras. Bara anropets mål ändras. Se [Omkoppling av Unity-händelser](unity-events-rewiring.md).

## Gränssnitt

Serialiseraren känner igen vad som ska serialiseras via markörgränssnittet `IWasmSerialized` (både `WasmScripting.IWasmSerialized` och `IWasmSerialized`). `WasmBehaviour` implementerar det implicit.

## Praktiska råd

| Data | Gör så här |
| --- | --- |
| Värden du vill visa i Inspector | Använd ett publikt fält så att värdet bevaras och du enkelt kan redigera det. |
| Privata hjälpvärden du behöver behålla mellan spelsessioner | `[WasmSerialized]`. |
| Cachade värden eller gränssnittstillstånd som du återskapar i `Start` eller `OnEnable` | Sätt `[NonWasmSerialized]` på publika fält eller behåll dem privata utan `[WasmSerialized]`. |
| Egna datatyper | Märk klassen med `[WasmSerialized]`. Fälten följer de vanliga reglerna för publika fält och attribut. |

## Relaterat

[Arbeta med skript](authoring.md) visar var attributen kommer in i arbetsflödet, och [Modulens livscykel](runtime-lifecycle.md) visar hur `_deserializeInstance` anropas. Om du behöver ändra tillståndet före serialisering eller efter deserialisering finns `OnBeforeSerialize` och `OnAfterDeserialize` på sidan [Händelser](events.md).
