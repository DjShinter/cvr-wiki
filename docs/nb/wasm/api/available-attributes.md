---
title: Tilgjengelige attributter
description: "C#-attributter i WASM-skript for ChilloutVR: hvilke felt som når skriptet, hvilke metoder knapper kan kalle, og hvilke attributter som gir byggefeil."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

Attributter avgjør hvilke feltverdier fra Inspector skriptet får i spillet, og hvilke metoder en knapp eller en annen UnityEvent kan kalle. CVR har de egne attributtene `[WasmSerialized]`, `[NonWasmSerialized]` og `[ExternallyVisible]` i navnerommet `WasmScripting`. Flere av Unitys attributter fungerer også, men noen vanlige attributter fører til byggefeil.

## Felt som skriptet får verdier fra [#which-fields-reach-your-script]

CCK lagrer verdiene du angir i Inspector under bygging, og feltene har disse verdiene før `Awake` kjører. Disse feltene blir lagret:

| Felt | Lagres |
| --- | --- |
| `public` | Ja, med mindre feltet har `[NonWasmSerialized]` eller `[NonSerialized]` |
| `private` med `[WasmSerialized]` eller `[SerializeField]` | Ja |
| Andre `private`-felt | Nei, feltet starter med standardverdien |

| Felttype | Lagres |
| --- | --- |
| Tall, `bool`, enum-typer og Unity-strukturer som `Vector3`, `Color` eller `LayerMask` | Ja |
| `string` | Ja |
| Referanser til Unity-objekter som komponenter, GameObject-er, materialer, lydklipp og andre ressurser | Ja |
| `UnityEvent` | Ja |
| Egne klasser merket med `[WasmSerialized]` eller `[Serializable]`, deklarert som `partial` og uten generiske typeparametere | Ja, felt for felt, men bare hvis alle instansfeltene i klassen lagres etter disse reglene. Hvis så mye som ett felt utelates (et privat felt uten `[SerializeField]` eller `[WasmSerialized]`, et felt med `[NonSerialized]` eller `[NonWasmSerialized]`, en oppslagstabell eller en automatisk implementert egenskap), hopper CCK over alle felt av den klassetypen uten varsel |
| Tabeller og `List<T>` med typene ovenfor | Ja |
| Oppslagstabeller, felt med en grensesnittype som `IList<T>` og klasser uten noen av de to attributtene | Nei |

Kommentaren til `[WasmSerialized]` oppgir at `IList` og `IDictionary` lagres som standard. Gjeldende CCK lagrer felt av typen `List<T>`, men hopper over felt med en grensesnittype som `IList<T>`, og alle oppslagstabeller. Se [Serialisering](../serialization.md) for detaljer.

## CVR-attributter [#cvr-attributes]

| Attributt | Brukes på | Virkning |
| --- | --- | --- |
| `[WasmSerialized]` | Felt eller klasse | Lagrer verdien til et privat felt. På en klasse gjør attributtet det mulig å lagre felt av den klassetypen |
| `[NonWasmSerialized]` | Felt | Utelater et offentlig felt |
| `[ExternallyVisible]` | Metode | Lar en UnityEvent, for eksempel en knapps `onClick`, kalle metoden ved navn |

### `[WasmSerialized]` på en klasse [#wasmserialized-on-a-class]

En klasse du bruker som felttype, må være merket med `[WasmSerialized]` eller `[Serializable]` og deklarert som `partial`, fordi CCK legger koden for lagring til i selve klassen. Uten `partial` kaster CCK et `InvalidCastException` under bygging hvis feltet har en verdi, og Unity fyller inn hvert `[Serializable]`-felt som vises i Inspector. Legg til `[Serializable]` hvis du vil redigere verdiene i Inspector, siden Unity bare viser `[Serializable]`-klasser der.

Alle instansfeltene i klassen må selv oppfylle reglene for lagring ovenfor. Ett privat hjelpefelt, ett felt med `[NonSerialized]` eller `[NonWasmSerialized]` eller én automatisk implementert egenskap gjør at CCK hopper over alle felt av den klassetypen uten varsel, selv om Unity fortsatt viser en `[Serializable]`-klasse i Inspector. Behold tilstand for hjelpefunksjoner i skriptkomponenten. Metoder, `static`-felt og `const`-felt går fint (se [Serialisering](../serialization.md#your-own-classes-and-structs)).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

Alle metoder som en UnityEvent kaller, trenger attributtet. Det gjelder lagrede UnityEvent-lyttere på `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` og de andre UnityEvent-hendelsene i innholdet. Under bygging kobler CCK om lytteren slik at den kaller metoden ved navn, uansett om metoden har attributtet. Spillet finner imidlertid bare metoder med attributtet ved navneoppslag. Uten attributtet kan knappen se riktig koblet ut i Inspector, men ingenting skjer når du trykker på den, og du får ingen feilmelding. [Omkobling av Unity-hendelser](../unity-events-rewiring.md) viser hvilke argumenttyper metoden kan ta imot.

Du trenger ikke attributtet for Unity-meldinger (`Start`, `Update`, `OnTriggerEnter` og lignende), CVR-hendelser (`OnPlayerJoined`, `OnInputReady` og lignende), delegater du abonnerer på, som `Networking.OnReceiveMessage`, eller kall mellom dine egne skriptkomponenter.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

CCKs API for Unity deklarerer attributtet som en plassholder. Ingen kode leser det, og API-et som brukes under bygging, mangler det. Et skript som bruker attributtet, får derfor byggefeilen CS0246.

## Unity-attributter [#unity-attributes]

| Attributt | I et WASM-skript |
| --- | --- |
| `[SerializeField]` | Viser et privat felt i Inspector og lagrer verdien, i likhet med `[WasmSerialized]` |
| `[Serializable]` | Viser klassen i Inspector og gjør at den lagres hvis den også er deklarert som `partial` (se ovenfor) |
| `[NonSerialized]` | Utelater et offentlig felt, i likhet med `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Byggingen lykkes, og attributtene har bare betydning i Unity-editoren. CCK lagrer fortsatt et offentlig felt med `[HideInInspector]` med den verdien Unity har beholdt |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Finnes bare i Unity og fører derfor til byggefeil. Legg dem innenfor `#if !CVR_SCRIPTING_ENVIRONMENT`, som i eksempelet |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Mangler under bygging, så byggingen mislykkes. Ingen kode ville uansett ha utløst kall via dem |
| `[DefaultExecutionOrder]` | Byggingen lykkes, men attributtet har ingen virkning i spillet. Alle skriptkomponenter får samme verdi for kjørerekkefølge, og skriptkomponentene i samme innhold kjører uten noen fast innbyrdes rekkefølge |
| `[DllImport]` | Byggingen lykkes, men spillet har ingen plattformspesifikk maskinkode som kan lastes inn. Kall til metoden kaster `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Hvis én skriptkomponent må kjøre før en annen, bør den første kalle den andre direkte. La for eksempel `Update` i den ene skriptkomponenten kalle en metode i den andre.

## Relaterte sider [#related]

[Serialisering](../serialization.md) beskriver hva som lagres og når, [Omkobling av Unity-hendelser](../unity-events-rewiring.md) forklarer hvorfor `[ExternallyVisible]` er påkrevd, og [Skriptskriving](../authoring.md) viser hvor attributtene hører hjemme i arbeidsflyten.
