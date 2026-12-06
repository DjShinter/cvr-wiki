---
title: Serialisering
description: "Serialisering af feltværdier fra Inspector til WasmBehaviour under kørsel og brug af attributter til at medtage eller udelade felter."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Serialisering overfører de feltværdier, du angiver på en `WasmBehaviour` i Unitys Inspector, til scriptet. Under build gemmes tilstanden i serialiseret form, så WASM-gæsten kan deserialisere startværdierne, når scriptkomponenten instansieres. Som standard medtages offentlige felter med understøttede typer. Med `[WasmSerialized]` kan du også medtage private felter eller egne klasser, mens `[NonWasmSerialized]` udelader et offentligt felt.

## Regler for felter uden attributter [#default-behavior]

Et felt uden attributter serialiseres kun, hvis det har en understøttet type og er et offentligt instansfelt i en underklasse af `WasmBehaviour` eller i en kæde af klasser, der hver især kan serialiseres. Oversigten over understøttede typer stammer fra dokumentationskommentaren til `WasmSerializedAttribute`.

| Kategori | Typer |
| --- | --- |
| Primitive C#-typer | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-objekter | Underklasser af `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, assets) |
| Samlinger | `T[]`, `IList<T>` og `IDictionary<K,V>`, forudsat at de anvendte typer `T`/`K`/`V` også kan serialiseres |

Serialiseringskoden håndterer Unitys structs (`Vector3`, `Quaternion`, `Color`, `Bounds` osv.) på samme måde som andre Unity-typer, når typen har en binding i WASM-grænsefladen. De almindelige Unity-structs opfylder det krav.

## Attributter til serialisering [#the-attributes]

Navnerummet `WasmScripting` rummer begge attributter, `WasmScripting.WasmSerializedAttribute` og `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` på et felt [#wasmserialized-on-a-field]

Attributten medtager feltet i serialiseringen, selv om det ikke er offentligt.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` på en klasse [#wasmserialized-on-a-class]

Hvis serialiseringskoden skal medtage felterne i en brugerdefineret klasse, der ikke er en Unity-type, skal selve klassen have attributten. Uden attributten finder koden stadig referencen, men springer alle felterne i det refererede objekt over.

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

### `[NonWasmSerialized]` på et offentligt felt [#nonwasmserialized-on-a-public-field]

Brug attributten til at udelade midlertidige feltværdier til brugerfladen eller fejlfinding.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Serialiseringsforløb [#when-serialization-happens]

1. Under build kalder `WasmBuildProcessor.BuildScripts` metoden `WasmSerializer.SerializeBehaviour(component, eventContext)` for hver `WasmBehaviour` i scenen. Kaldet samler tilstanden fra Inspector i et `WasmSerializedObject` med `references[]` og en blok binære data. Objektet gemmes derefter i `WasmRuntimeBehaviour.serializationData` på den komponent, der erstatter scriptkomponenten i scenen.
2. Når VM'en sættes op under kørsel, tildeler `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` en WASM-reference til hver scriptkomponent. Derefter kopierer `MarshalSerializedObject(vmData)` de serialiserede data til gæstens hukommelse og returnerer en pointer. Værten bruger `_deserializeInstance(handle, ptr)` til at bede gæsten gendanne felternes tilstand ud fra de kopierede data.

De serialiserede data indeholder også `references[]`, et array af referencer til Unity-objekter, så felter af typen GameObject eller Component stadig peger på deres objekter under kørsel.

## Data, der udelades ved serialisering [#what-does-not-survive-serialization]

| Data | Beskrivelse |
| --- | --- |
| Felter af en ikke-understøttet type uden `[WasmSerialized]` | Feltets værdi er altid null efter deserialisering. |
| Lokale variabler i metoder | Variablerne eksisterer kun under kørsel. |
| Statiske felter | Felterne hører til gæstens globale tilstand, så værdierne bevares på tværs af scriptkomponenter, indtil VM'en genstartes. |
| Delegater, funktionspointere og rå native pointere | Serialiseringen tager ingen af disse værdier med. |

## UnityEvents [#unityevents]

Under build omlægges de kald til faste hændelseslyttere, som du har tilføjet i Unitys Inspector, f.eks. på `Button.onClick`, så de går til `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Omlægningen ændrer kun kaldets mål og bevarer den oprindelige serialiserede tilstand i `m_Arguments`/`m_Mode`. Se [Omlægning af Unity-hændelser](unity-events-rewiring.md) for en gennemgang af forløbet.

## Markørgrænseflade [#interface]

Serialiseringskoden bruger markørgrænsefladen `IWasmSerialized` til at genkende de typer, der deltager i serialiseringen. Den genkender både `WasmScripting.IWasmSerialized` og `IWasmSerialized`, og `WasmBehaviour` implementerer grænsefladen implicit.

## Feltvalg i praksis [#practical-guidance]

| Data | Anbefalet fremgangsmåde |
| --- | --- |
| Værdier, der skal vises i Inspector | Brug et offentligt felt, så værdien både gemmes og er let at redigere. |
| Private hjælpefelter med værdier, der skal bevares mellem spilsessioner | Markér feltet med `[WasmSerialized]`. |
| Caches eller brugerfladetilstand, som scriptet gendanner i `Start` eller `OnEnable` | Brug `[NonWasmSerialized]` på offentlige felter, eller lad felterne være private uden `[WasmSerialized]`. |
| Egne datatyper | Markér klassen med `[WasmSerialized]`. For klassens felter gælder stadig de almindelige regler for offentlige felter og attributter. |

## Relaterede sider [#related]

Siden om [udvikling af et WASM-script](authoring.md) viser, hvornår attributterne bruges i den almindelige arbejdsgang, mens [Kørselsforløb](runtime-lifecycle.md) gennemgår den række af kald, der fører til `_deserializeInstance`. Hvis scriptet skal ændre tilstanden ved serialisering eller deserialisering, beskriver [Hændelser](events.md) de to callbacks `OnBeforeSerialize` og `OnAfterDeserialize`.
