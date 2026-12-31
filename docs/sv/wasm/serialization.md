---
title: Serialisering
description: "Inspector-värden som når fält i WASM-skript i ChilloutVR: typer som stöds, objekt- och resursreferenser, UnityEvent-fält och vad som inte sparas."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

Värdena som anges för ett skript i Unitys Inspector sparas vid bygget och spelet återställer dem i fälten när innehållet läses in, före `Awake`. Serialiseringens enda uppgift är att föra över värden från redigeraren till spelet. Inga ändringar som skriptet gör vid körning sparas och varje inläsning utgår på nytt från värdena i Inspector. För att bevara data mellan besöken måste ett världsskript skriva dem med [Fillagring](file-storage.md).

## Fält som ingår [#which-fields-are-included]

| Fält | Ingår |
| --- | --- |
| `public` instansfält av en typ som stöds | Ja, såvida det inte har `[NonWasmSerialized]` eller `[System.NonSerialized]`. |
| Fält med `private`, `protected` eller `internal` och attributet `[SerializeField]` | Ja, och Unity visar det i Inspector. |
| `private`-fält med `[WasmSerialized]` | Ja, men Unity varken visar eller sparar det. Därför överförs bara det värde som fältet har i redigeraren vid bygget. |
| `static`- och `const`-fält | Nej. |
| Egenskaper, inklusive automatiskt implementerade egenskaper | Nej. |
| `public readonly`-fält | Bygget misslyckas med `CS0192`. Lägg till `[NonWasmSerialized]` eller ta bort `readonly`. |

Använd `[SerializeField]` för ett privat fält som ska kunna redigeras i Inspector, precis som i Unity. `[WasmSerialized]` är bara användbart för värden som beräknas i redigeraren, exempelvis i `OnBeforeSerialize`.

Ett fält som inte ingår kan ändå ha ett värde i spelet. Det får värdet från fältinitieraren eller konstruktorn, eftersom spelet skapar skriptet med `new` innan de sparade värdena tilldelas.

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

## Typer som stöds [#supported-types]

| Kategori | Typer |
| --- | --- |
| Värden i C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` och valfri `enum` |
| Värden i Unity | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Unity-objekt | `GameObject`, valfri komponent inklusive andra egna skript samt resurser som `Material`, `Mesh`, `Texture2D` eller `AudioClip` |
| Kurvor | `AnimationCurve`, `Gradient` |
| Händelser | `UnityEvent` kompileras och behåller sina lyssnare i Inspector, men de körs aldrig i nuvarande CCK (se [UnityEvent-fält](#unityevent-fields)) |
| Egna typer | Klasser och strukturer märkta med `[Serializable]` och `partial` (se nedan) |
| Samlingar | `T[]` och `List<T>` av valfri typ ovan |

Följande typer stöds inte och fält av dessa typer hoppas över utan varning: `decimal`, `Dictionary` och övriga samlingstyper, arrayer eller listor av arrayer eller listor (`int[][]`, `List<int[]>`), egna generiska klasser och fält vars typ är ett gränssnitt. `UnityEvent<T>` kan inte kompileras alls.

## Egna klasser och strukturer [#your-own-classes-and-structs]

Märk klassen eller strukturen med `[System.Serializable]` och `partial`. Unity behöver `[Serializable]` för att visa typen i Inspector, och byggprocessen genererar koden som sparar den i den andra `partial`-delen. `[WasmSerialized]` på en klass fungerar också vid bygget, men då varken visar eller sparar Unity fältet, och attributet kan över huvud taget inte användas på en struktur.

Varje instansfält i typen måste omfattas av reglerna ovan, alltså vara publikt och av en typ som stöds, eller märkt med `[SerializeField]`. Ett enda privat hjälpfält, ett fält märkt med `[NonSerialized]` eller `[NonWasmSerialized]` eller en automatiskt implementerad egenskap gör att hela typen saknar stöd och att alla fält av typen hoppas över utan varning. Förvara hjälptillståndet i själva skriptet eller i en separat typ som inte serialiseras. Metoder, `static`-fält och `const`-fält går bra.

## Referenser till objekt och resurser [#references-to-objects-and-assets]

Ett referensfält innehåller ett handtag till objektet i spelet (se [Skriptens körning](architecture.md#object-references-are-handles)). Vilka åtgärder som är möjliga beror på vad fältet refererar till.

| Fältets referens | I spelet |
| --- | --- |
| Ett objekt eller en komponent i skriptets eget innehåll | En referens till det aktuella objektet, som kan läsas och ändras. |
| Ett annat eget skript | Själva skriptobjektet med dess fält och metoder. |
| En resurs, till exempel ett material, en mesh, en textur eller ett ljudklipp | En referens till en resurs som kan läsas och ändras. |
| En prefabresurs från projektet | Går inte att använda. Alla anrop med åtkomstkontroll misslyckas, inklusive `Instantiate`. Referera i stället till en kopia i scenen eller propen. |
| Ett eget ScriptableObject | Stöds inte. Modulen saknar en kopia av resursens klass och data. Förvara därför gemensamma data i ett skript. |

Fält av typen `AnimationCurve` och `Gradient` får referenser till de aktuella objekten i spelets kopia, så `speedCurve.Evaluate(t)` är ett anrop till spelet. Cacha resultaten om kurvorna utvärderas ofta.

## UnityEvent-fält [#unityevent-fields]

Ett `public UnityEvent`-fält kompileras och visar den vanliga händelselistan i Inspector, men i nuvarande CCK kopplar byggprocessen inte in de lyssnare som läggs till där. Ett anrop till `Invoke()` på fältet gör ingenting, oavsett vilka lyssnare som finns i listan, och varken byggprocessen eller spelet varnar för det. Anropa i stället de metoder som behövs direkt från skriptet, till exempel via ett fält som refererar till det andra skriptet.

Anrop åt andra hållet, från en knapp i gränssnittet eller en CVR Interactable till skriptet, fungerar med argument och beskrivs i [Skriptanrop från Unity-händelser](unity-events-rewiring.md).

## Kod före och efter serialisering [#running-code-around-serialization]

Två händelser gör det möjligt att köra egen kod. `OnBeforeSerialize` körs i Unity-redigeraren vid bygget, direkt innan värdena läses av, så att data som ska ingå i builden kan beräknas. `OnAfterDeserialize` körs i spelet direkt efter att värdena tilldelats och före `Awake`. Ett undantag i `OnAfterDeserialize` stoppar hela modulen, så håll koden enkel.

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

## Attribut för Inspector [#inspector-attributes]

Modulen känner till följande Unity-attribut som därför kan användas på fält: `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]` samt, på klasser, `[RequireComponent]` och `[DefaultExecutionOrder]` (som kompileras men saknar effekt, se [Körordning](events.md#execution-order)). Andra Unity-attribut som `[TextArea]`, `[Min]`, `[ContextMenu]` och `[FormerlySerializedAs]` kompileras i Unity men får WASM-bygget att misslyckas med `CS0246`. Dölj dem bakom `#if !CVR_SCRIPTING_ENVIRONMENT` om de behövs i redigeraren (se [Skriptarbete i WASM](authoring.md#compile-defines)).

## Data som inte sparas [#what-is-not-saved]

| Data | Beteende |
| --- | --- |
| Ändringar som skriptet gör vid körning | Försvinner när innehållet tas ur minnet. Spara världsdata med [Fillagring](file-storage.md). |
| Tillstånd på andra klienter | Varje klient utgår från värdena i Inspector, även för en spelare som ansluter senare. Skicka tillståndet med [Nätverk](networking.md). |
| Originalets fältvärden vid kopiering med `Instantiate` | Skripten på kopian får värdena från Inspector som sparades vid bygget. Tilldela nödvändiga värden på kopian efter `Instantiate`. |
| `static`-fält | Delas mellan alla skript som tillhör samma innehåll och återställs varje gång innehållet läses in. |
| Fält av typer som saknar stöd | Får värdet från fältinitieraren. |

## Vidare läsning [#related]

[Skriptarbete i WASM](authoring.md) visar när attributen används vid skriptarbete, [Modulens livscykel](runtime-lifecycle.md) när värdena tilldelas och [Händelser](events.md) listar samtliga händelser.
