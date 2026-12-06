---
title: Serialisering
description: "Värden som följer med från Inspector till skriptet när det körs och attributen som styr vilka fält som serialiseras."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Serialiseringen för över värdena från en `WasmBehaviour` i Unitys Inspector till skriptet. Startvärdena sparas vid bygget och deserialiseras i WASM-modulen när skriptkomponenten instansieras. Publika fält av typer som stöds ingår som standard. Attributet `[WasmSerialized]` gör att även privata fält och egna klasser kan ingå, medan `[NonWasmSerialized]` undantar ett publikt fält.

## Fält som serialiseras som standard [#default-behavior]

Ett fält utan attribut serialiseras bara om det är ett publikt instansfält i en underklass till `WasmBehaviour` eller nås genom en kedja av klasser som själva omfattas av serialiseringen. Dessutom måste fältets typ finnas bland dem som anges i dokumentationskommentaren till `WasmSerializedAttribute` och återges i tabellen.

| Kategori | Typer |
| --- | --- |
| Primitiva typer i C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-objekt | Underklasser till `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, resurser) |
| Samlingar | `T[]`, `IList<T>` och `IDictionary<K,V>`, förutsatt att `T`, `K` och `V` också kan serialiseras |

Strukturer från Unity, som `Vector3`, `Quaternion` och `Color` samt `Bounds`, serialiseras på samma sätt som andra Unity-typer förutsatt att de har en WASM-bindning. Unitys standardstrukturer har sådana bindningar.

## Attribut för serialisering [#the-attributes]

I namnrymden `WasmScripting` finns attributen `WasmScripting.WasmSerializedAttribute` och `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` på ett fält [#wasmserialized-on-a-field]

Med attributet kan även ett fält som saknar publik åtkomst serialiseras.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` på en klass [#wasmserialized-on-a-class]

För att fälten i en egen klass som inte är en Unity-typ ska serialiseras måste själva klassen ha attributet. Utan det kommer serialiseraren fram till objektreferensen men hoppar över objektets innehåll.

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

### `[NonWasmSerialized]` på ett publikt fält [#nonwasmserialized-on-a-public-field]

Attributet undantar tillfälligt tillstånd för gränssnittet eller felsökningen från serialisering.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Serialisering från bygge till körning [#when-serialization-happens]

1. Börja vid bygget, där `WasmBuildProcessor.BuildScripts` anropar `WasmSerializer.SerializeBehaviour(component, eventContext)` för varje `WasmBehaviour` i scenen. Anropet sparar värdena från Inspector i ett `WasmSerializedObject` som innehåller `references[]` och ett serialiserat datablock. Den ersättande komponenten lagrar objektet i `WasmRuntimeBehaviour.serializationData`.
2. Följ sedan initieringen av den virtuella maskinen när spelet körs. `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` tilldelar varje skriptkomponent ett WASM-handtag. Därefter kopierar `MarshalSerializedObject(vmData)` datablocket till modulens minne och returnerar en pekare som `_deserializeInstance(handle, ptr)` använder för att be modulen återställa fältvärdena.

Bland de serialiserade uppgifterna finns även `references[]`, en array med referenser till Unity-objekt. Därför fortsätter fält av typen GameObject eller Component att referera till samma objekt från bygget till körningen.

## Data som inte bevaras vid serialisering [#what-does-not-survive-serialization]

| Data | Beteende |
| --- | --- |
| Fält utan `[WasmSerialized]` vars typ saknas i listan över typer som stöds | Får alltid värdet null vid deserialisering. |
| Lokala variabler i metoder | Finns bara vid körning. |
| Statiska fält | Tillhör modulens globala tillstånd och delas därför mellan skriptkomponenterna i stället för att lagras per instans. Värdena försvinner när den virtuella maskinen startas om. |
| Delegater, funktionspekare och råa pekare till nativt minne | Överförs inte vid serialisering. |

## Unity-händelser [#unityevents]

Vid bygget kopplas beständiga anrop från Unitys Inspector, exempelvis från `Button.onClick`, om så att de går till `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Bara anropets mål ändras, medan det serialiserade tillståndet i `m_Arguments` och `m_Mode` bevaras. Förloppet beskrivs närmare i [Omkoppling av Unity-händelser](unity-events-rewiring.md).

## Markörgränssnitt för serialisering [#interface]

Serialiseraren avgör vilka instanser som omfattas med hjälp av markörgränssnittet `IWasmSerialized`, som finns både som `WasmScripting.IWasmSerialized` och som `IWasmSerialized`. Klassen `WasmBehaviour` implementerar gränssnittet implicit.

## Fältval i praktiken [#practical-guidance]

| Data | Fält eller attribut |
| --- | --- |
| Värden som ska visas i Inspector | Publika fält bevarar värdena och gör dem enkla att redigera. |
| Privata hjälpvärden som ska bevaras mellan spelsessioner | `[WasmSerialized]`. |
| Cachevärden eller gränssnittstillstånd som återskapas i `Start` eller `OnEnable` | Publika fält med `[NonWasmSerialized]` eller privata fält utan `[WasmSerialized]`. |
| Egna datatyper | Klassen behöver `[WasmSerialized]`. För fälten gäller de vanliga reglerna för publika fält och attribut. |

## Vidare läsning [#related]

[Skriptarbete i WASM](authoring.md) visar var attributen används i arbetsflödet, medan [Modulens livscykel](runtime-lifecycle.md) följer anropet till `_deserializeInstance`. Under [Händelser](events.md) beskrivs `OnBeforeSerialize` och `OnAfterDeserialize`, som gör det möjligt att ändra tillståndet före serialisering eller efter deserialisering.
