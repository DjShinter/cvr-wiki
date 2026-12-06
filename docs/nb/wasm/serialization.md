---
title: Serialisering
description: "Hvilke WasmBehaviour-felt som beholder verdiene fra Inspector ved kjøring, og hvilke attributter som styrer om et felt tas med."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Serialisering sørger for at skriptet får verdiene du angir på en `WasmBehaviour` i Inspector i Unity. Byggeprosessen serialiserer tilstanden for å lagre startverdiene, og WASM-gjesten deserialiserer den når skriptkomponenten instansieres. Som standard inngår offentlige felt av støttede typer. Med `[WasmSerialized]` kan du ta med private felt eller egendefinerte klasser, mens `[NonWasmSerialized]` utelater et offentlig felt.

## Standardregler for serialisering [#default-behavior]

Uten attributter serialiseres bare offentlige instansfelt i en underklasse av `WasmBehaviour` eller i en kjede av klasser som selv kan serialiseres. Feltet må dessuten ha en av typene i tabellen, som er hentet fra dokumentasjonskommentaren til `WasmSerializedAttribute`.

| Kategori | Typer |
| --- | --- |
| Primitive C#-typer | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-objekter | Underklasser av `UnityEngine.Object` (`GameObject`, `Component`, `ScriptableObject`, ressurser) |
| Samlinger | `T[]`, `IList<T>` og `IDictionary<K,V>`, forutsatt at `T`/`K`/`V` også kan serialiseres |

Serialiseringskoden for Unity-typer håndterer Unity-strukturer som `Vector3`, `Quaternion`, `Color` og `Bounds` forutsatt at typen har en WASM-binding, slik standardstrukturene har.

## Serialiseringsattributter [#the-attributes]

Navnerommet `WasmScripting` inneholder de to attributtene `WasmScripting.WasmSerializedAttribute` og `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` på et felt [#wasmserialized-on-a-field]

Sett attributtet på feltet for å ta det med i serialiseringen selv om det ikke er offentlig.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` på en klasse [#wasmserialized-on-a-class]

Hvis en egendefinert klasse som ikke er en Unity-type, skal få feltene sine serialisert, må attributtet stå på selve klassen. Ellers kommer serialiseringskoden frem til referansen, men hopper over feltene i objektet den peker på.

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

### `[NonWasmSerialized]` på et offentlig felt [#nonwasmserialized-on-a-public-field]

Bruk attributtet for å utelate midlertidig tilstand som brukes i brukergrensesnittet eller ved feilsøking.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Serialisering under bygging og deserialisering under kjøring [#when-serialization-happens]

1. Bygg innholdet. Under byggingen kaller `WasmBuildProcessor.BuildScripts` metoden `WasmSerializer.SerializeBehaviour(component, eventContext)` for hver `WasmBehaviour` i scenen. Metoden leser tilstanden fra Inspector og samler den i et `WasmSerializedObject` med `references[]` og en binær datablokk. Resultatet lagres i `WasmRuntimeBehaviour.serializationData` på komponenten som erstatter den opprinnelige.
2. Last inn innholdet. Når den virtuelle maskinen settes opp under kjøring, tildeler `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` hver skriptkomponent et WASM-håndtak før `MarshalSerializedObject(vmData)` kopierer den serialiserte datablokken til gjesteminnet og returnerer en peker til den. Med `_deserializeInstance(handle, ptr)` ber verten gjesten gjenopprette feltverdiene fra datablokken.

Siden datablokken også har med `references[]`, en tabell med referanser til Unity-objekter, beholder GameObject- og Component-feltene referansene til objektene fra bygging til kjøring.

## Data som utelates fra serialiseringen [#what-does-not-survive-serialization]

| Data | Virkemåte |
| --- | --- |
| Felt som har en type utenfor oversikten og mangler `[WasmSerialized]` | Feltene har alltid nullverdi etter deserialisering. |
| Lokale variabler i metoder | Variablene finnes bare under kjøring. |
| Statiske felt | Feltene tilhører gjestens globale tilstand. Skriptkomponentene deler verdiene, og de går tapt når den virtuelle maskinen starter på nytt. |
| Delegater, funksjonspekere og rå pekere til nativt minne | Serialiseringen overfører ingen av disse. |

## UnityEvents [#unityevents]

Under bygging kobler CCK om vedvarende kall som er lagt til i Inspector i Unity, for eksempel på `Button.onClick`, slik at de går til `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. CCK endrer bare målet for kallet og beholder den opprinnelige serialiserte tilstanden i `m_Arguments`/`m_Mode`. Se [Omkobling av Unity-hendelser](unity-events-rewiring.md) for en nærmere beskrivelse.

## Grensesnitt [#interface]

Serialiseringskoden kjenner igjen typene den skal behandle, på markørgrensesnittet `IWasmSerialized`, både i formen `WasmScripting.IWasmSerialized` og som `IWasmSerialized`. Klassen `WasmBehaviour` implementerer grensesnittet implisitt.

## Praktiske råd [#practical-guidance]

| Data | Anbefalt oppsett |
| --- | --- |
| Verdier som skal vises i Inspector | Bruk et offentlig felt, slik at verdien kan redigeres i Inspector og bevares ved serialisering. |
| Private hjelpefelt som må bevares mellom spilløkter | Bruk `[WasmSerialized]` på feltet. |
| Mellomlagre eller tilstand i brukergrensesnittet som bygges opp på nytt i `Start` eller `OnEnable` | Sett `[NonWasmSerialized]` på offentlige felt, eller la feltene være private uten `[WasmSerialized]`. |
| Egendefinerte datatyper | Sett `[WasmSerialized]` på klassen. For feltene gjelder de vanlige reglene for hva som må være offentlig eller ha et attributt. |

## Relatert [#related]

[Skriptskriving](authoring.md) viser hvor i arbeidsflyten attributtene kommer inn, mens [Livssyklusen til skript](runtime-lifecycle.md) beskriver hva som leder frem til kallet til `_deserializeInstance`. Hvis du trenger å bearbeide tilstanden før serialisering eller etter deserialisering, finner du callbackene `OnBeforeSerialize` og `OnAfterDeserialize` under [Hendelser](events.md).
