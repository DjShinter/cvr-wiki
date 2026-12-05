---
title: Serialisering
description: "Hvilke WasmBehaviour-felt som tar med seg verdiene fra Inspector inn i skriptet, og hvordan du tar med eller utelater felt ved hjelp av attributter."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Verdiene du setter på en `WasmBehaviour` i Inspector i Unity, overføres til skriptet ved serialisering. Under byggingen serialiseres tilstanden, slik at startverdiene lagres. Når skriptkomponenten instansieres, deserialiseres tilstanden i WASM-gjesten. Offentlige felt av støttede typer tas med som standard. Legg til `[WasmSerialized]` for å ta med private felt eller egendefinerte klasser, og bruk `[NonWasmSerialized]` for å utelate et offentlig felt.

## Standardregler

Uten attributter må et felt oppfylle to vilkår for å bli serialisert. Det må være et offentlig instansfelt i en underklasse av `WasmBehaviour` eller i en kjede av klasser som selv kan serialiseres, og typen må være blant dem som står i tabellen. Lista kommer fra dokumentasjonskommentaren til `WasmSerializedAttribute`.

| Kategori | Typer |
| --- | --- |
| Primitive C#-typer | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-objekter | Underklasser av `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, ressurser) |
| Samlinger | `T[]`, `IList<T>`, `IDictionary<K,V>` der `T`/`K`/`V` selv kan serialiseres |

Unity-strukturer (`Vector3`, `Quaternion`, `Color`, `Bounds` og lignende) håndteres av serialiseringskoden for Unity-typer så lenge typen har en WASM-binding. Standardstrukturene har slike bindinger.

## Attributtene

Begge ligger i navnerommet `WasmScripting` og heter `WasmScripting.WasmSerializedAttribute` og `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` på et felt

Sett attributtet på et felt som ikke er offentlig, for å ta det med i serialiseringen.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` på en klasse

Sett attributtet på selve klassen hvis du vil serialisere feltene i en egendefinert klasse som ikke er en Unity-type. Uten attributtet ser serialiseringskoden referansen fra det omsluttende objektet og hopper over feltene i objektet den peker til.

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

### `[NonWasmSerialized]` på et offentlig felt

Bruk dette attributtet for å utelate midlertidig tilstand i brukergrensesnittet eller verdier du bare bruker til feilsøking.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Når serialiseringen skjer

1. Under byggingen kaller `WasmBuildProcessor.BuildScripts` metoden `WasmSerializer.SerializeBehaviour(component, eventContext)` for hver `WasmBehaviour` i scenen. Metoden samler tilstanden fra Inspector i et `WasmSerializedObject` (`references[]` og en binær datablokk), som lagres i `WasmRuntimeBehaviour.serializationData` på erstatningskomponenten.
2. Når den virtuelle maskinen settes opp under kjøring, gir `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` hver skriptkomponent et WASM-håndtak. Deretter kopierer `MarshalSerializedObject(vmData)` den serialiserte datablokka til gjesteminnet og returnerer en peker. Kallet `_deserializeInstance(handle, ptr)` ber gjesten om å gjenopprette feltverdiene derfra.

Datablokka har også med seg `references[]`, en tabell med referanser til Unity-objekter. Dermed peker GameObject- og Component-feltene fortsatt til objektene under kjøring.

## Hva som går tapt ved serialisering

| Hva | Hvorfor |
| --- | --- |
| Felt med typer som mangler i lista over støttede typer og som ikke har `[WasmSerialized]` | De får alltid nullverdi etter deserialisering. |
| Lokale variabler i metoder | De finnes bare mens skriptet kjører. |
| Statiske felt | De tilhører gjestens globale tilstand. Verdiene deles mellom skriptkomponentene og går tapt når den virtuelle maskinen starter på nytt. |
| Delegater, funksjonspekere og rå pekere til nativt minne | De overføres ikke. |

## UnityEvents

Vedvarende kall som du legger til i Inspector i Unity (for eksempel på `Button.onClick`), skrives om ved bygging slik at de kaller `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Bare målet for kallet endres. Den opprinnelige serialiserte tilstanden i `m_Arguments`/`m_Mode` beholdes. Se [Omkobling av Unity-hendelser](unity-events-rewiring.md) for detaljer.

## Grensesnitt

Serialiseringskoden finner typene som skal delta, ved hjelp av markørgrensesnittet `IWasmSerialized` (både `WasmScripting.IWasmSerialized` og `IWasmSerialized`), som `WasmBehaviour` implementerer implisitt.

## Praktiske råd

| Data | Hva du gjør |
| --- | --- |
| Verdier du vil vise i Inspector | Bruk et offentlig felt. Da kan du redigere verdien i Inspector, og den bevares ved serialisering. |
| Private hjelpefelt du trenger å bevare mellom spilløkter | `[WasmSerialized]`. |
| Buffere eller tilstand i brukergrensesnittet som du bygger opp igjen i `Start` eller `OnEnable` | Bruk `[NonWasmSerialized]` på offentlige felt, eller behold feltene private uten `[WasmSerialized]`. |
| Egendefinerte datatyper | Merk klassen med `[WasmSerialized]`. For feltene gjelder de vanlige reglene for offentlige felt og attributter. |

## Relatert

[Skriptskriving](authoring.md) viser hvordan du bruker disse attributtene i den vanlige arbeidsflyten, og [Livssyklusen til skript](runtime-lifecycle.md) følger kallet til `_deserializeInstance`. Hvis du trenger å endre tilstanden på vei inn eller ut, finner du tilbakekallene `OnBeforeSerialize` og `OnAfterDeserialize` under [Hendelser](events.md).
