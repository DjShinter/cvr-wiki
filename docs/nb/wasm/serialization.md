---
title: Serialisering
description: "Inspector-verdier som når feltene i WASM-skript i ChilloutVR: støttede typer, objekt- og ressursreferanser, UnityEvent-felt og hva som ikke lagres."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

Verdiene du angir på et skript i Inspector i Unity, lagres under bygging. Når spillet laster inn innholdet, setter det verdiene tilbake i feltene før `Awake`. Serialiseringens eneste oppgave er å overføre verdier fra editoren til spillet. Endringer skriptet gjør under kjøring, lagres ikke, og ved hver innlasting brukes verdiene fra Inspector på nytt. Hvis data skal bevares mellom besøk, må et verdensskript skrive dem med [Fillagring](file-storage.md).

## Felt som tas med [#which-fields-are-included]

| Felt | Tas med |
| --- | --- |
| `public` instansfelt av en støttet type | Ja, med mindre det har `[NonWasmSerialized]` eller `[System.NonSerialized]`. |
| Felt med `private`, `protected` eller `internal` og `[SerializeField]` | Ja, og Unity viser det i Inspector. |
| `private` felt med `[WasmSerialized]` | Ja, men Unity verken viser eller lagrer feltet. Bare verdien feltet har i editoren når du bygger, overføres. |
| `static`- og `const`-felt | Nei. |
| Egenskaper, inkludert automatisk implementerte egenskaper | Nei. |
| `public readonly`-felt | Byggingen mislykkes med `CS0192`. Legg til `[NonWasmSerialized]` eller fjern `readonly`. |

Hvis du vil redigere et privat felt i Inspector, bruk `[SerializeField]`, akkurat som i Unity ellers. `[WasmSerialized]` er bare nyttig for en verdi du beregner i editoren, for eksempel i `OnBeforeSerialize`.

Felt som utelates, beholder verdien som feltinitialisatoren eller konstruktøren gir dem i spillet, fordi spillet oppretter skriptet med `new` før det setter de lagrede verdiene.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## Støttede typer [#supported-types]

| Kategori | Typer |
| --- | --- |
| C#-verdier | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` og alle `enum`-typer |
| Unity-verdier | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Unity-objekter | `GameObject`, alle komponenter, inkludert de andre skriptene dine, og ressurser som `Material`, `Mesh`, `Texture2D` eller `AudioClip` |
| Kurver | `AnimationCurve`, `Gradient` |
| Hendelser | `UnityEvent` kompilerer og beholder lytterne i Inspector, men de kjøres aldri i gjeldende CCK (se [UnityEvent-felt](#unityevent-fields)) |
| Egendefinerte typer | Klasser og strukturer merket med `[Serializable]` og `partial` (se nedenfor) |
| Samlinger | `T[]` og `List<T>` av alle typene ovenfor |

Følgende typer støttes ikke, og felt av disse typene hoppes over uten advarsel: `decimal`, `Dictionary` og de andre samlingstypene, tabeller eller lister av tabeller eller lister (`int[][]`, `List<int[]>`), egne generiske klasser og felt med et grensesnitt som type. `UnityEvent<T>` kompilerer ikke i det hele tatt.

## Egendefinerte klasser og strukturer [#your-own-classes-and-structs]

Merk klassen eller strukturen med `[System.Serializable]` og `partial`. Unity trenger `[Serializable]` for å vise typen i Inspector, og byggeprosessen genererer koden som lagrer den, i den andre `partial`-delen. `[WasmSerialized]` på en klasse fungerer også under bygging, men da verken viser eller lagrer Unity feltet. Attributtet kan ikke brukes på en struktur.

Alle instansfeltene i typen må selv oppfylle reglene ovenfor for å tas med. De må være offentlige og av en støttet type, eller være merket med `[SerializeField]`. Ett privat hjelpefelt, ett felt merket med `[NonSerialized]` eller `[NonWasmSerialized]`, eller én automatisk implementert egenskap er nok til at typen som helhet ikke støttes. Da hoppes alle felt av typen over uten advarsel. Oppbevar heller hjelpetilstand i skriptet eller i en annen type som du ikke serialiserer. Metoder, `static`-felt og `const`-felt går fint.

## Referanser til objekter og ressurser [#references-to-objects-and-assets]

Et referansefelt inneholder et håndtak til objektet i spillet (se [Kjøring av skript](architecture.md#object-references-are-handles)). Hva du kan gjøre med referansen, avhenger av hva den peker på.

| Feltet peker på | I spillet |
| --- | --- |
| Et objekt eller en komponent i innholdet ditt | En direkte referanse som gir tilgang til å lese og endre objektet. |
| Et annet av skriptene dine | Selve skriptobjektet, med feltene og metodene det har. |
| En ressurs som et materiale, en mesh, en tekstur eller et lydklipp | En referanse som gir tilgang til å lese og endre ressursen. |
| En prefab-ressurs fra prosjektet ditt | Ubrukelig. Alle kall som kontrollerer tilgangen, mislykkes, inkludert `Instantiate`. Bruk heller en referanse til en kopi i scenen eller proppen. |
| Et egendefinert ScriptableObject | Støttes ikke. Modulen har ingen kopi av ressursens klasse eller data, så oppbevar felles data i et skript i stedet. |

Felt av typene `AnimationCurve` og `Gradient` får direkte referanser til spillets kopier, slik at `speedCurve.Evaluate(t)` er et kall til spillet. Mellomlagre resultatene hvis du evaluerer dem ofte.

## UnityEvent-felt [#unityevent-fields]

Et `public UnityEvent`-felt kompilerer og viser den vanlige hendelseslisten i Inspector, men i gjeldende CCK kobler ikke byggeprosessen til lytterne du legger til der. Et kall til `Invoke()` på feltet gjør ingenting, uansett hvilke lyttere som er lagt til, og verken byggeprosessen eller spillet gir noen advarsel. Kall heller metodene du trenger fra skriptet, for eksempel gjennom et felt som refererer til det andre skriptet.

Den motsatte retningen, der en knapp i brukergrensesnittet eller en CVR Interactable-komponent kaller skriptet ditt, fungerer med argumenter og er beskrevet under [Skriptkall fra Unity-hendelser](unity-events-rewiring.md).

## Kode før og etter serialisering [#running-code-around-serialization]

To hendelser lar deg kjøre egen kode i forbindelse med serialisering. `OnBeforeSerialize` kjører i Unity-editoren under bygging, rett før verdiene leses, slik at du kan beregne data som blir med i builden. `OnAfterDeserialize` kjører i spillet rett etter at verdiene er satt, og før `Awake`. Et unntak i `OnAfterDeserialize` stopper hele modulen, så hold koden enkel.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Inspector-attributter [#inspector-attributes]

Modulen kjenner igjen følgende Unity-attributter, som du dermed kan bruke på felt: `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]` og `[ColorUsage]`, og på klasser `[RequireComponent]` og `[DefaultExecutionOrder]` (som kompilerer, men ikke har noen virkning, se [Kjørerekkefølge](events.md#execution-order)). Andre Unity-attributter som `[TextArea]`, `[Min]`, `[ContextMenu]` eller `[FormerlySerializedAs]` kompilerer i Unity, men får WASM-builden til å mislykkes med `CS0246`. Hvis du trenger dem i editoren, skjul dem bak `#if !CVR_SCRIPTING_ENVIRONMENT` (se [Skriptskriving](authoring.md#compile-defines)).

## Data som ikke lagres [#what-is-not-saved]

| Data | Hva som skjer i stedet |
| --- | --- |
| Endringer skriptet gjør under kjøring | Går tapt når innholdet lastes ut. Lagre verdensdata med [Fillagring](file-storage.md). |
| Tilstand på andre klienter | Alle klienter, også spillere som blir med senere, starter med verdiene fra Inspector. Send tilstanden med [Nettverk](networking.md). |
| Feltverdiene til originalen når du bruker `Instantiate` på den | Skriptene på kopien får verdiene som ble lagret fra Inspector under bygging. Sett verdiene du trenger, på kopien etter `Instantiate`. |
| `static`-felt | Deles av alle skript i samme innhold og tilbakestilles hver gang innholdet lastes inn. |
| Felt av typer som ikke støttes | Verdiene fra feltinitialisatorene. |

## Relatert [#related]

[Skriptskriving](authoring.md) viser hvor attributtene brukes når du skriver et skript, [Livssyklusen til skript](runtime-lifecycle.md) forklarer når verdiene settes, og [Hendelser](events.md) inneholder hele hendelseslisten.
