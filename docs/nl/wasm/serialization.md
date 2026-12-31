---
title: Serialisatie
description: Welke Inspector-waarden in de velden van een ChilloutVR WASM-script terechtkomen, de ondersteunde typen en attributen, verwijzingen naar objecten en assets, UnityEvent-velden en gegevens die niet worden opgeslagen.
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "962b1ae39cb3"
---

De waarden die in de Unity Inspector op een script zijn ingesteld, worden tijdens de build opgeslagen. Het spel zet ze bij het laden van de content terug in de velden, vóór `Awake`. Serialisatie dient uitsluitend om de waarden uit de editor over te brengen naar het spel. Wijzigingen die een script tijdens het uitvoeren aanbrengt, worden niet opgeslagen. Bij elke laadbeurt begint het script opnieuw met de Inspector-waarden. Om gegevens tussen bezoeken te behouden, moet een wereldscript ze wegschrijven via [Bestandsopslag](file-storage.md).

## Velden die meegaan in de serialisatie [#which-fields-are-included]

| Veld | Opgenomen |
| --- | --- |
| `public` instantieveld van een ondersteund type | Ja, tenzij het veld `[NonWasmSerialized]` of `[System.NonSerialized]` heeft. |
| `private`, `protected` of `internal` veld met `[SerializeField]` | Ja, en Unity toont het veld in de Inspector. |
| `private` veld met `[WasmSerialized]` | Ja, maar Unity toont het veld niet en slaat het ook niet op. Alleen de waarde die het veld tijdens de build in de editor heeft, gaat mee. |
| `static`- en `const`-velden | Nee. |
| Eigenschappen, waaronder automatische eigenschappen | Nee. |
| `public readonly`-veld | De build mislukt met `CS0192`. Voeg `[NonWasmSerialized]` toe of verwijder `readonly`. |

Gebruik net als in Unity `[SerializeField]` voor een privéveld dat in de Inspector bewerkbaar moet zijn. `[WasmSerialized]` is alleen zinvol voor een waarde die in de editor wordt berekend, bijvoorbeeld in `OnBeforeSerialize`.

Een veld dat buiten de serialisatie valt, is in het spel niet zomaar leeg. Het behoudt de waarde die het bij de veldinitialisatie of in de constructor krijgt, omdat het spel het script met `new` aanmaakt voordat het de opgeslagen waarden toepast.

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

## Ondersteunde typen [#supported-types]

| Categorie | Typen |
| --- | --- |
| C#-waarden | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` en elk `enum`-type |
| Unity-waarden | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Unity-objecten | `GameObject`, elke component inclusief andere eigen scripts, en assets zoals `Material`, `Mesh`, `Texture2D` of `AudioClip` |
| Curven | `AnimationCurve`, `Gradient` |
| Gebeurtenissen | `UnityEvent` compileert en behoudt de listeners in de Inspector, maar in de huidige CCK worden deze nooit aangeroepen (zie [UnityEvent-velden](#unityevent-fields)) |
| Eigen typen | Klassen en structs met `[Serializable]` en `partial` (zie hieronder) |
| Verzamelingen | `T[]` en `List<T>` van elk van de bovenstaande typen |

Niet ondersteund zijn `decimal`, `Dictionary` en de overige verzamelingstypen, arrays of lijsten van arrays of lijsten (`int[][]`, `List<int[]>`), zelfgeschreven generieke klassen en velden met een interface als type. Velden van deze typen worden zonder waarschuwing overgeslagen. `UnityEvent<T>` compileert helemaal niet.

## Eigen klassen en structs [#your-own-classes-and-structs]

Voorzie een klasse of struct van `[System.Serializable]` en `partial`. Unity heeft `[Serializable]` nodig om het type in de Inspector te tonen en het buildproces genereert de code voor het opslaan ervan in het andere `partial`-deel. `[WasmSerialized]` op een klasse werkt ook tijdens de build, maar Unity toont het veld dan niet en slaat het ook niet op. Het attribuut kan helemaal niet op een struct worden gebruikt.

Elk instantieveld van het type moet zelf aan de bovenstaande regels voor serialisatie voldoen. Het moet openbaar en van een ondersteund type zijn, of voorzien zijn van `[SerializeField]`. Eén privéveld voor interne gegevens, één veld met `[NonSerialized]` of `[NonWasmSerialized]` of één automatische eigenschap maakt het hele type ongeschikt voor serialisatie. Alle velden van dat type worden dan zonder waarschuwing overgeslagen. Bewaar interne gegevens in het script zelf of in een tweede type dat buiten de serialisatie valt. Methoden, `static`-velden en `const`-velden zijn wel toegestaan.

## Verwijzingen naar objecten en assets [#references-to-objects-and-assets]

Een referentieveld bevat een handle naar het object in het spel (zie [Uitvoering van scripts](architecture.md#object-references-are-handles)). De mogelijkheden hangen af van het object waarnaar het veld verwijst.

| Het veld verwijst naar | In het spel |
| --- | --- |
| Een object of component binnen de eigen content | Een bruikbare referentie waarmee het object uit te lezen en te wijzigen is. |
| Een ander eigen script | De scriptinstantie zelf, met de bijbehorende velden en methoden. |
| Een asset zoals een materiaal, mesh, textuur of audioclip | Een referentie waarmee de asset uit te lezen en te wijzigen is. |
| Een prefabasset uit het project | Onbruikbaar. Elke aanroep met een toegangscontrole mislukt, ook `Instantiate`. Verwijs naar een kopie in de eigen scène of prop. |
| Een eigen ScriptableObject | Niet ondersteund. De module bevat geen kopie van de klasse of gegevens van de asset. Bewaar gedeelde gegevens daarom op een script. |

Velden van het type `AnimationCurve` en `Gradient` bevatten een bruikbare referentie naar de kopie in het spel, zodat `speedCurve.Evaluate(t)` een aanroep naar het spel is. Bewaar de resultaten voor hergebruik bij veelvuldige evaluatie.

## UnityEvent-velden [#unityevent-fields]

Een veld van het type `public UnityEvent` compileert en toont de gebruikelijke lijst met gebeurtenissen in de Inspector, maar in de huidige CCK koppelt het buildproces de daar toegevoegde listeners niet aan het veld. Een aanroep van `Invoke()` op het veld doet niets, ongeacht de listeners. Zowel de build als het spel geeft daarbij geen waarschuwing. Roep de benodigde methoden vanuit het script aan, bijvoorbeeld via een veld dat naar het andere script verwijst.

De omgekeerde richting, waarbij een UI-knop of CVR Interactable een script aanroept, werkt wel met argumenten en wordt behandeld op de pagina [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md).

## Uitvoering van code rond serialisatie [#running-code-around-serialization]

Twee gebeurtenissen bieden de mogelijkheid om op deze momenten code uit te voeren. `OnBeforeSerialize` wordt tijdens de build in de Unity-editor uitgevoerd, vlak voordat de waarden worden uitgelezen, zodat het script gegevens kan berekenen die in de build terechtkomen. `OnAfterDeserialize` wordt in het spel direct na het toepassen van de waarden en vóór `Awake` uitgevoerd. Een uitzondering in `OnAfterDeserialize` stopt de hele module. Houd deze stap daarom eenvoudig.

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

## Inspector-attributen [#inspector-attributes]

De module ondersteunt de volgende Unity-attributen op velden: `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]` en op klassen `[RequireComponent]` en `[DefaultExecutionOrder]` (dat laatste compileert wel, maar heeft geen effect, zie [Uitvoeringsvolgorde](events.md#execution-order)). Andere Unity-attributen zoals `[TextArea]`, `[Min]`, `[ContextMenu]` of `[FormerlySerializedAs]` compileren in Unity, maar zorgen ervoor dat de WASM-build mislukt met `CS0246`. Sluit ze met `#if !CVR_SCRIPTING_ENVIRONMENT` uit van de build als ze in de editor nodig zijn (zie [Ontwikkeling van WASM-scripts](authoring.md#compile-defines)).

## Gegevens die niet worden opgeslagen [#what-is-not-saved]

| Gegevens | Gedrag |
| --- | --- |
| Wijzigingen die het script tijdens het uitvoeren aanbrengt | Gaan verloren bij het ontladen van de content. Sla wereldgegevens op via [Bestandsopslag](file-storage.md). |
| Toestand op andere clients | Elke client, ook die van een speler die later aansluit, begint met de Inspector-waarden. Verstuur de toestand via [Netwerkcommunicatie](networking.md). |
| Veldwaarden van het origineel bij het kopiëren via `Instantiate` | De scripts op de kopie krijgen de Inspector-waarden die tijdens de build zijn opgeslagen. Stel de benodigde waarden op de kopie in na `Instantiate`. |
| `static`-velden | Alle scripts binnen dezelfde content delen deze velden. Ze worden elke keer dat de content laadt opnieuw geïnitialiseerd. |
| Velden van niet-ondersteunde typen | De waarde uit de veldinitialisatie. |

## Verwante onderwerpen [#related]

[Ontwikkeling van WASM-scripts](authoring.md) laat zien waar deze attributen bij het schrijven van een script van pas komen. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) beschrijft wanneer de waarden worden toegepast, en [Gebeurtenissen](events.md) bevat de volledige lijst met gebeurtenissen.
