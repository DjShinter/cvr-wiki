---
title: Serialisering
description: "Hvilke felter i WasmBehaviour der tager deres værdier fra Inspector med ind i scriptet under kørsel, og hvordan du med attributter vælger felter til eller fra."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

De værdier, du angiver på en `WasmBehaviour` i Unitys Inspector, bliver overført til dit script via serialisering. Under build serialiseres startværdierne, og når scriptkomponenten instansieres, deserialiseres de i WASM-gæsten. Offentlige felter med understøttede typer kommer som standard med. Tilføj `[WasmSerialized]` for at medtage private felter eller dine egne klasser, og brug `[NonWasmSerialized]` til at udelade et offentligt felt.

## Standardadfærd

Uden en attribut skal feltet opfylde to krav for at blive serialiseret. Det skal være et offentligt instansfelt i en underklasse af `WasmBehaviour` eller i en kæde af klasser, der selv kan serialiseres. Feltets type skal desuden være understøttet. Listen nedenfor stammer fra dokumentationskommentaren til `WasmSerializedAttribute`.

| Kategori | Typer |
| --- | --- |
| Primitive C#-typer | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-objekter | Underklasser af `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, assets) |
| Samlinger | `T[]`, `IList<T>`, `IDictionary<K,V>`, hvor `T`/`K`/`V` selv kan serialiseres |

Structs fra Unity (`Vector3`, `Quaternion`, `Color`, `Bounds` osv.) håndteres via understøttelsen af Unity-typer, så længe typen har en binding i WASM-grænsefladen. Det har de almindelige Unity-typer.

## Attributter

Begge ligger i navnerummet `WasmScripting` under navnene `WasmScripting.WasmSerializedAttribute` og `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` på et felt

Sæt attributten på et felt, hvis feltet skal serialiseres, selv om det ikke er offentligt.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` på en klasse

Hvis du vil serialisere felter i din egen klasse uden for Unitys typer, skal selve klassen have attributten. Uden den ser serialiseringskoden referencen, men springer indholdet over.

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

### `[NonWasmSerialized]` på et offentligt felt

Brug attributten til at udelade midlertidig tilstand til brugerfladen eller til fejlfinding.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Hvornår serialisering sker

1. Under build kalder `WasmBuildProcessor.BuildScripts` metoden `WasmSerializer.SerializeBehaviour(component, eventContext)` for hver `WasmBehaviour` i scenen. Kaldet gemmer tilstanden fra Inspector som et `WasmSerializedObject` med `references[]` og en blok binære data. Objektet gemmes på den nye komponent i `WasmRuntimeBehaviour.serializationData`.
2. Under opsætningen af VM'en giver `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` hver scriptkomponent en WASM-reference. Derefter kopierer `MarshalSerializedObject(vmData)` de serialiserede data til gæstens hukommelse og returnerer en pointer. Med `_deserializeInstance(handle, ptr)` beder værten gæsten om at gendanne felternes tilstand ud fra dataene.

Fordi de serialiserede data også har `references[]` med (et array af Unity-objektreferencer), peger felter af typen GameObject eller Component stadig på deres objekter under kørsel.

## Felter og værdier, der går tabt ved serialisering

| Hvad | Hvorfor |
| --- | --- |
| Felter med en type uden for listen over understøttede typer og uden `[WasmSerialized]` | Er altid null efter deserialisering. |
| Lokale variabler i metoder | Findes kun under kørsel. |
| Statiske felter | Tilhører gæstens globale tilstand og er fælles for alle scriptkomponenter. Værdierne går tabt, når VM'en genstartes. |
| Delegater, funktionspointere og rå native pointere | Overføres ikke. |

## UnityEvents

Kald til faste hændelseslyttere, som du tilføjer i Unitys Inspector (f.eks. på `Button.onClick`), lægges under build om, så de kalder `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Den oprindelige serialiserede tilstand i `m_Arguments`/`m_Mode` bevares, mens målet for kaldet ændres. Se [Omlægning af Unity-hændelser](unity-events-rewiring.md) for detaljerne.

## Grænseflade

Serialiseringskoden genkender deltagende typer via markørgrænsefladen `IWasmSerialized` (i både `WasmScripting.IWasmSerialized` og `IWasmSerialized`), som `WasmBehaviour` implementerer implicit.

## Praktiske råd

| Data | Gør sådan |
| --- | --- |
| Alt, hvad du vil vise i Inspector | Brug et offentligt felt, så værdien gemmes og er nem at redigere. |
| Private hjælpefelter, hvis værdier du skal bevare fra en spilsession til den næste | Brug `[WasmSerialized]`. |
| Caches eller tilstand for brugerfladen, som du gendanner i `Start` eller `OnEnable` | Sæt `[NonWasmSerialized]` på offentlige felter, eller behold felterne som private uden `[WasmSerialized]`. |
| Egne datatyper | Sæt `[WasmSerialized]` på klassen. De almindelige regler for offentlige felter og attributter gælder stadig for dens felter. |

## Relateret

[Skriv et WASM-script](authoring.md) viser, hvor attributterne passer ind i den almindelige arbejdsgang, og [Kørselsforløb](runtime-lifecycle.md) følger kaldet til `_deserializeInstance`. Hvis du skal ændre tilstanden under serialisering eller deserialisering, beskriver [Hændelser](events.md) tilbagekaldene `OnBeforeSerialize` og `OnAfterDeserialize`.
