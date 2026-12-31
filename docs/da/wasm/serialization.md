---
title: Serialisering
description: Hvilke værdier fra Inspector der når felterne i et ChilloutVR WASM-script, understøttede typer og attributter, referencer til objekter og assets, UnityEvent-felter og data, der ikke gemmes.
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "962b1ae39cb3"
---

De værdier, du angiver på et script i Unitys Inspector, gemmes under build. Spillet gendanner dem i felterne, når indholdet indlæses, før `Awake`. Serialisering overfører udelukkende værdierne fra editoren til spillet. Ændringer, som scriptet foretager under kørsel, gemmes ikke, og ved hver indlæsning starter scriptet igen med værdierne fra Inspector. Hvis data skal bevares mellem besøg, skal et verdensscript skrive dem til [fillageret](file-storage.md).

## Felter, der medtages [#which-fields-are-included]

| Felt | Medtages |
| --- | --- |
| `public`-instansfelt af en understøttet type | Ja, medmindre det har `[NonWasmSerialized]` eller `[System.NonSerialized]`. |
| `private`-, `protected`- eller `internal`-felt med `[SerializeField]` | Ja, og Unity viser feltet i Inspector. |
| `private`-felt med `[WasmSerialized]` | Ja, men Unity hverken viser eller gemmer feltet. Derfor overføres kun den værdi, feltet har i editoren under build. |
| `static`- og `const`-felter | Nej. |
| Egenskaber, herunder automatisk implementerede egenskaber | Nej. |
| `public readonly`-felt | Buildet mislykkes med `CS0192`. Tilføj `[NonWasmSerialized]`, eller fjern `readonly`. |

Brug `[SerializeField]` til et privat felt, der skal kunne redigeres i Inspector, ligesom i Unity. `[WasmSerialized]` er kun relevant for en værdi, du beregner i editoren, f.eks. i `OnBeforeSerialize`.

Et felt, der ikke medtages, har stadig en værdi i spillet. Det beholder den værdi, det får fra feltinitialiseringen eller konstruktøren, fordi spillet opretter dit script med `new`, før det indlæser de gemte værdier.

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

## Understøttede typer [#supported-types]

| Kategori | Typer |
| --- | --- |
| C#-værdier | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` og alle typer af `enum` |
| Unity-værdier | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Unity-objekter | `GameObject`, alle komponenter, herunder dine andre scripts, samt assets som `Material`, `Mesh`, `Texture2D` og `AudioClip` |
| Kurver | `AnimationCurve`, `Gradient` |
| Hændelser | `UnityEvent` kompilerer og beholder sine hændelseslyttere i Inspector, men de kører aldrig i den nuværende CCK (se [UnityEvent-felter](#unityevent-fields)) |
| Egne typer | Klasser og structs markeret med `[Serializable]` og `partial` (se nedenfor) |
| Samlinger | `T[]` og `List<T>` af en hvilken som helst af ovenstående typer |

Følgende typer understøttes ikke, og felter af disse typer springes over uden en advarsel: `decimal`, `Dictionary` og de øvrige samlingstyper, arrays eller lister med arrays eller lister som elementer (`int[][]`, `List<int[]>`), egne generiske klasser og felter med en grænseflade som type. `UnityEvent<T>` kan slet ikke kompileres.

## Egne klasser og structs [#your-own-classes-and-structs]

Markér en klasse eller struct med `[System.Serializable]` og `partial`. Unity kræver `[Serializable]` for at vise typen i Inspector. Under build genereres koden til at gemme typen i klassens anden `partial`-del. `[WasmSerialized]` på en klasse virker også under build, men Unity hverken viser eller gemmer feltet, og attributten kan slet ikke bruges på en struct.

Hvert instansfelt i typen skal selv opfylde reglerne for medtagelse ovenfor. Feltet skal være offentligt og af en understøttet type eller markeret med `[SerializeField]`. Et enkelt privat hjælpefelt, et felt markeret med `[NonSerialized]` eller `[NonWasmSerialized]` eller en enkelt automatisk implementeret egenskab medfører, at hele typen ikke understøttes. Alle felter af typen springes over uden advarsel. Opbevar hjælpetilstanden i selve scriptet eller i en anden type, som du ikke serialiserer. Metoder samt `static`- og `const`-felter er tilladt.

## Referencer til objekter og assets [#references-to-objects-and-assets]

Et referencefelt indeholder en reference til objektet i spillet (se [Sådan kører scripts](architecture.md#object-references-are-handles)). Hvilke handlinger du kan udføre med referencen, afhænger af, hvad den peger på.

| Feltet peger på | I spillet |
| --- | --- |
| Et objekt eller en komponent i dit indhold | En gyldig reference, som du kan bruge til at læse og ændre objektet. |
| Et af dine andre scripts | Selve scriptobjektet med dets felter og metoder. |
| Et asset som et materiale, mesh, en tekstur eller et lydklip | En reference, som du kan bruge til at læse og ændre assetet. |
| Et prefabasset fra projektet | Kan ikke bruges. Alle kald med adgangskontrol på referencen mislykkes, herunder `Instantiate`. Brug en reference til en kopi i scenen eller proppen i stedet. |
| Et selvdefineret ScriptableObject | Understøttes ikke. Modulet indeholder hverken en kopi af assetets klasse eller dets data, så gem fælles data på et script i stedet. |

Felter af typen `AnimationCurve` og `Gradient` indlæses som gyldige referencer til spillets kopi. Derfor er `speedCurve.Evaluate(t)` et kald til spillet. Gem resultaterne i en cache, hvis du ofte evaluerer kurverne.

## UnityEvent-felter [#unityevent-fields]

Et `public UnityEvent`-felt kompilerer og viser den sædvanlige hændelsesliste i Inspector. I den nuværende CCK forbindes de hændelseslyttere, du tilføjer der, dog ikke under build. Et kald til `Invoke()` på feltet gør ingenting, uanset hvilke lyttere der er tilføjet, og hverken buildforløbet eller spillet advarer om det. Kald de nødvendige metoder fra dit script i stedet, f.eks. via et felt med en reference til det andet script.

Kald i den modsatte retning, hvor en knap i brugerfladen eller CVR Interactable kalder dit script, fungerer med argumenter og beskrives på siden [Kald af scripts fra Unity-hændelser](unity-events-rewiring.md).

## Hændelser ved serialisering [#running-code-around-serialization]

To hændelser gør det muligt at køre kode i forbindelse med serialisering. `OnBeforeSerialize` kører i Unity-editoren under build, lige før værdierne læses, så du kan beregne data, der kommer med i buildet. `OnAfterDeserialize` kører i spillet, lige efter at værdierne er indlæst, og før `Awake`. En undtagelse i `OnAfterDeserialize` stopper hele modulet, så hold koden enkel.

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

## Attributter til Inspector [#inspector-attributes]

Modulet understøtter følgende Unity-attributter på felter: `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]` samt på klasser `[RequireComponent]` og `[DefaultExecutionOrder]` (som kompilerer, men ingen virkning har, se [Kørselsrækkefølge](events.md#execution-order)). Andre Unity-attributter som `[TextArea]`, `[Min]`, `[ContextMenu]` og `[FormerlySerializedAs]` kompilerer i Unity, men får WASM-buildet til at mislykkes med `CS0246`. Placér dem i en betinget blok med `#if !CVR_SCRIPTING_ENVIRONMENT`, hvis du har brug for dem i editoren (se [Udvikling af et WASM-script](authoring.md#compile-defines)).

## Data, der ikke gemmes [#what-is-not-saved]

| Data | Hvad der sker |
| --- | --- |
| Ændringer, som scriptet foretager under kørsel | Går tabt, når indholdet fjernes fra hukommelsen. Gem verdensdata i [fillageret](file-storage.md). |
| Tilstand på andre klienter | Alle klienter, også dem hos spillere, der kommer senere, starter med værdierne fra Inspector. Send tilstanden via [Netværk](networking.md). |
| Originalens feltværdier, når du kopierer den med `Instantiate` | Kopiens scripts får de værdier fra Inspector, der blev gemt under build. Angiv de nødvendige værdier på kopien efter `Instantiate`. |
| `static`-felter | Deles af alle scripts i samme indhold og nulstilles, hver gang indholdet indlæses. |
| Felter af ikke-understøttede typer | Værdien fra feltinitialiseringen. |

## Relaterede sider [#related]

[Udvikling af et WASM-script](authoring.md) viser, hvordan disse attributter bruges, når du skriver et script, [Kørselsforløb](runtime-lifecycle.md) beskriver, hvornår værdierne indlæses, og [Hændelser](events.md) viser alle hændelser.
