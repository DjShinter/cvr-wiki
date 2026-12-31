---
title: Tillgängliga attribut
description: "C#-attribut som spelar roll i WASM-skript i ChilloutVR: vilka fält som når skriptet, vilka metoder knappar kan anropa och vilka attribut som ger byggfel."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

Attribut i WASM-skript styr vilka fältvärden från Inspector som når skriptet i spelet och vilka metoder en knapp eller ett annat UnityEvent kan anropa. CVR har attributen `[WasmSerialized]`, `[NonWasmSerialized]` och `[ExternallyVisible]` i namnrymden `WasmScripting`. Flera av Unitys attribut fungerar också, medan några vanliga attribut orsakar byggfel.

## Fältvärden som når skriptet [#which-fields-reach-your-script]

Värdena som anges i Inspector sparas vid bygget och finns i fälten redan innan `Awake` körs. Följande fält sparas.

| Fält | Sparas |
| --- | --- |
| `public` | Ja, om fältet saknar `[NonWasmSerialized]` och `[NonSerialized]` |
| `private` med `[WasmSerialized]` eller `[SerializeField]` | Ja |
| Övriga `private`-fält | Nej, fältet börjar med sitt standardvärde |

| Fälttyp | Sparas |
| --- | --- |
| Tal, `bool`, uppräkningstyper och Unity-strukturer som `Vector3`, `Color` eller `LayerMask` | Ja |
| `string` | Ja |
| Referenser till Unity-objekt som komponenter, spelobjekt, material, ljudklipp och andra resurser | Ja |
| `UnityEvent` | Ja |
| Egna klasser med `[WasmSerialized]` eller `[Serializable]`, deklarerade som `partial` och utan generiska typparametrar | Ja, fält för fält, men bara om alla klassens instansfält sparas enligt dessa regler. Om så mycket som ett fält skulle utelämnas (ett privat fält utan `[SerializeField]` eller `[WasmSerialized]`, ett fält med `[NonSerialized]` eller `[NonWasmSerialized]`, en uppslagstabell eller en automatiskt implementerad egenskap) hoppas alla fält av klasstypen över utan varning |
| Arrayer och `List<T>` av typerna ovan | Ja |
| Uppslagstabeller, fält med ett gränssnitt som typ, exempelvis `IList<T>`, och klasser som saknar båda attributen | Nej |

Kommentaren till `[WasmSerialized]` anger att `IList` och `IDictionary` sparas som standard. I den aktuella CCK-versionen sparas fält av typen `List<T>`, medan fält med ett gränssnitt som typ, exempelvis `IList<T>`, och alla uppslagstabeller hoppas över. Mer information finns under [Serialisering](../serialization.md).

## CVR-attribut [#cvr-attributes]

| Attribut | Kan sättas på | Funktion |
| --- | --- | --- |
| `[WasmSerialized]` | Fält eller klass | På ett privat fält sparar attributet fältets värde. På en klass gör det att fält av klasstypen kan sparas |
| `[NonWasmSerialized]` | Fält | Gör att ett publikt fält utelämnas |
| `[ExternallyVisible]` | Metod | Gör att ett UnityEvent, exempelvis en knapps `onClick`, kan anropa metoden med namn |

### `[WasmSerialized]` på en klass [#wasmserialized-on-a-class]

En klass som används som fälttyp måste ha attributet `[WasmSerialized]` eller `[Serializable]` och deklareras som `partial`, eftersom CCK lägger till koden för att spara värden i själva klassen. Utan `partial` kastar CCK undantaget `InvalidCastException` vid bygget om fältet innehåller ett värde. Unity fyller i alla fält med `[Serializable]` som visas i Inspector. Lägg till `[Serializable]` för att kunna redigera värdena i Inspector, eftersom Unity bara visar klasser med `[Serializable]` där.

Varje instansfält i klassen måste också sparas enligt reglerna ovan. Det räcker med ett privat hjälpfält, ett fält med `[NonSerialized]` eller `[NonWasmSerialized]` eller en automatiskt implementerad egenskap för att CCK ska hoppa över alla fält av klasstypen utan varning, trots att Unity fortfarande visar en klass med `[Serializable]` i Inspector. Lagra i stället hjälptillstånd i skriptkomponenten. Metoder, `static`-fält och `const`-fält fungerar (se [Serialisering](../serialization.md#your-own-classes-and-structs)).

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

Attributet behövs på alla metoder som anropas av ett UnityEvent, exempelvis genom beständiga lyssnare för `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` och övriga UnityEvent i innehållet. Vid bygget kopplar CCK om lyssnaren så att metoden anropas med namn oavsett om attributet finns, men spelet kan bara hitta metoder med attributet via namnet. Utan attributet ser knappen ut att vara kopplad i Inspector men inget händer när den trycks ned, och inget felmeddelande visas. Under [Omkoppling av Unity-händelser](../unity-events-rewiring.md) finns de argumenttyper metoden kan ta emot.

Attributet behövs inte för Unitys meddelanden (`Start`, `Update`, `OnTriggerEnter` med flera), CVR:s händelser (`OnPlayerJoined`, `OnInputReady` med flera), delegater som skriptet prenumererar på, exempelvis `Networking.OnReceiveMessage`, eller anrop mellan egna skriptkomponenter.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

Attributet finns som platshållare i CCK:s Unity-version av API:t men läses aldrig. Det saknas i API:t som WASM-bygget använder, så ett skript som använder attributet får byggfelet CS0246.

## Unity-attribut [#unity-attributes]

| Attribut | Effekt i ett WASM-skript |
| --- | --- |
| `[SerializeField]` | Visar ett privat fält i Inspector och sparar dess värde, precis som `[WasmSerialized]` sparar värdet |
| `[Serializable]` | Visar den egna klassen i Inspector. Med `partial` sparas värdena (se ovan) |
| `[NonSerialized]` | Gör att ett publikt fält utelämnas, precis som `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Fungerar vid bygget och har bara betydelse i Unity-redigeraren. Ett publikt fält med `[HideInInspector]` sparas fortfarande med det värde som Unity har kvar |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Finns bara i Unity och orsakar därför byggfel. Placera dem innanför `#if !CVR_SCRIPTING_ENVIRONMENT` som i exemplet |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Saknas i bygget och orsakar därför byggfel. De skulle ändå inte utlösa några anrop |
| `[DefaultExecutionOrder]` | Fungerar vid bygget men har ingen effekt i spelet. Alla skriptkomponenter får samma körordning och komponenter i samma innehåll körs utan fast inbördes ordning |
| `[DllImport]` | Fungerar vid bygget, men det finns ingen maskinkod att läsa in i spelet. Anrop till metoden kastar `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Om en skriptkomponent måste köras före en annan, anropa den andra från den första i stället för att förlita sig på körordningen. Låt den ena komponentens `Update` anropa en metod på den andra.

## Vidare läsning [#related]

[Serialisering](../serialization.md) beskriver vilka värden som sparas och när, [Omkoppling av Unity-händelser](../unity-events-rewiring.md) förklarar varför `[ExternallyVisible]` krävs och [Skriptarbete i WASM](../authoring.md) visar var attributen används i arbetsflödet.
