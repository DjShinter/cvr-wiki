---
title: Attributter i WASM-skript
description: C#-attributter for serialisering og kall fra UnityEvent i CVR, med oversikt over hvilke Unity-attributter kjøremiljøet ignorerer.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

I navnerommet `WasmScripting` har CVR fire egne attributter. De tre første, `[WasmSerialized]`, `[NonWasmSerialized]` og `[ExternallyVisible]`, styrer hva CCK serialiserer inn i modulen, og hvilke metoder verten kan kalle ved navn. Det fjerde, `[WasmRuntimeInitializeOnLoadMethod]`, er foreløpig en plassholder. Unitys attributter for Inspector virker fortsatt i editoren, mens kjøremiljøet i CVR aldri leser dem. Denne virkemåten er uendret i CCK 4.0.3-Preview.2-WASM.

## CVR-attributter [#cvr-attributes]

I CCK ligger definisjonene i navnerommet `WasmScripting` i Assembly-CSharp.dll, og i spillets eget `WasmScripting`-navnerom ligger de tilsvarende typene (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attributt | Gyldig på | Virkning |
| --- | --- | --- |
| `[WasmSerialized]` | felt, klasse | På et privat felt sørger attributtet for at feltet blir serialisert. På en klasse åpner attributtet for å serialisere felt som har klassen som type. |
| `[NonWasmSerialized]` | felt | Hindrer serialisering av et offentlig felt. |
| `[ExternallyVisible]` | metode | Gjør metoden tilgjengelig for vertskall ved navn, blant annet fra UnityEvent og skripthendelser. |
| `[WasmRuntimeInitializeOnLoadMethod]` | ingen begrensning | Plassholder med en TODO i kildekoden. Ingen kode leser attributtet. |

### `[WasmSerialized]` [#wasmserialized]

Attributtet er definert i `WasmScripting.allow`, der dokumentasjonskommentaren oppgir at CCK som standard serialiserer grunnleggende C#-typer (`int`, `bool`, `string`, ...), Unity-objekter, tabeller, `IList` og `IDictionary`. Hvis et felt har en egendefinert klasse uten `[WasmSerialized]` som type, hopper CCK over hele feltet ved serialisering, slik at verdien fra Inspector aldri når modulen.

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

Under bygging serialiserer `WasmScripting.Serialization.WasmSerializer` verdiene fra hver skriptkomponent og skriver dem til komponentens `WasmRuntimeBehaviour`. Fremgangsmåten er beskrevet i [Serialisering](../serialization.md).

### `[NonWasmSerialized]` [#nonwasmserialized]

Også dette attributtet er definert i `WasmScripting.allow`. Bruk det på offentlige felt som modulen ikke skal få med seg, for eksempel felt for tilstand som bare brukes til feilsøking eller i editoren.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

Definisjonen i `WasmScripting.ExternallyVisibleAttribute` angir `[AttributeUsage(AttributeTargets.Method)]`.

Alle metoder som verten kaller ved navn, må ha attributtet. Det gjelder både metoder som er koblet til lagrede UnityEvent-lyttere (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` og animasjonshendelser), og metoder som verten kaller ved navn for å utløse skripthendelser. Byggeprosessoren kobler om lytteren uavhengig av om metoden har attributtet. Uten attributtet mangler metodenavnet i modulens oppslag, så kallet får ingen virkning. Knappen kan dermed se riktig koblet ut i Inspector uten at det skjer noe når du trykker på den.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Kravet gjelder ikke Unitys livssyklus- og fysikkmetoder (`Start`, `Update`, `OnTriggerEnter`, ...), spillhendelser i CVR (`OnPlayerJoined`, `OnPlayerLeft`, ...), hendelser som skriptet abonnerer på via delegater som `Networking.OnReceiveMessage`, eller direkte kall mellom egne skriptkomponenter. Du finner detaljene i [Omkobling av Unity-hendelser](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` består foreløpig av en klassedeklarasjon med en TODO om implementering. Attributtet utløser ingen kall, fordi verken CCKs byggeprosess eller spillet leser det.

## Unity-attributter [#unity-attributes]

| Attributt | Virkning i WASM-skript |
| --- | --- |
| `[SerializeField]` | Viser et privat felt i Inspector. Siden CCK bare serialiserer offentlige felt som standard, må du også bruke `[WasmSerialized]` for å få verdien med i modulen. |
| `[Serializable]` | Lar deg redigere en egendefinert klasse i Inspector. Legg til `[WasmSerialized]` for at CCK også skal serialisere verdiene. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Styrer visningen i Inspector når du redigerer en `WasmBehaviour`, og virker bare i Unity-editoren. |
| `[ContextMenu]` | Utløser bare kall i Unity-editoren, aldri i CVR. |
| `[DefaultExecutionOrder]` | Påvirker aldri når den virtuelle maskinen kjører i forhold til systemene i Unity eller CVR. For hver `Update`, `LateUpdate` og `FixedUpdate` gjør verten ett kall per virtuell maskin og sender med håndtakene til alle aktive skriptkomponenter. En eventuell kjørerekkefølge mellom komponentene styres internt av kjøremiljøet i modulen, som ikke inngår i referansekoden. Unngå derfor å basere skriptet på en bestemt rekkefølge. |
| `[RuntimeInitializeOnLoadMethod]` | Unitys variant utløser aldri et kall i WASM-kjøremiljøet. |
| `[DllImport]` | Virker ikke, fordi modulen bare kan importere funksjoner som CVR-lenkeren definerer. |
| `[Preserve]` | Endrer ikke hva NativeAOT fjerner av ubrukt kode. |

## Relaterte sider [#related]

[Skriptskriving](../authoring.md) setter attributtene inn i arbeidsflyten, mens [Serialisering](../serialization.md) går gjennom hvilke verdier som blir med i modulen, og hvordan de serialiseres. I [Omkobling av Unity-hendelser](../unity-events-rewiring.md) står det hvorfor verten trenger `[ExternallyVisible]` for å kalle en metode ved navn.
