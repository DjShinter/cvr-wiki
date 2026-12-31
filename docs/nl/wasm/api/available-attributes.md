---
title: Beschikbare attributen
description: "C#-attributen voor ChilloutVR WASM-scripts: welke velden het script bereiken, welke methoden knoppen kunnen aanroepen en welke de build laten mislukken."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

Attributen bepalen in een WASM-script welke veldwaarden uit de Inspector in het spel beschikbaar zijn en welke methoden een knop of andere UnityEvent kan aanroepen. CVR voegt daarvoor de attributen `[WasmSerialized]`, `[NonWasmSerialized]` en `[ExternallyVisible]` toe aan de naamruimte `WasmScripting`. Ook diverse Unity-attributen werken, maar enkele veelgebruikte attributen laten de build mislukken.

## Veldwaarden in het script [#which-fields-reach-your-script]

De CCK slaat de waarden uit de Inspector tijdens de build op. De velden bevatten die waarden al voordat `Awake` wordt uitgevoerd. Voor de volgende velden geldt:

| Veld | Opgeslagen |
| --- | --- |
| `public` | Ja, tenzij het veld `[NonWasmSerialized]` of `[NonSerialized]` heeft |
| `private` met `[WasmSerialized]` of `[SerializeField]` | Ja |
| Elk ander `private` veld | Nee, het veld begint met de standaardwaarde |

| Veldtype | Opgeslagen |
| --- | --- |
| Getallen, `bool`, enums en Unity-structs zoals `Vector3`, `Color` of `LayerMask` | Ja |
| `string` | Ja |
| Referenties naar Unity-objecten, zoals componenten, GameObjects, materialen, audioclips en andere assets | Ja |
| `UnityEvent` | Ja |
| Zelfgedefinieerde klassen met `[WasmSerialized]` of `[Serializable]` die als `partial` zijn gedeclareerd en niet generiek zijn | Ja, per veld, mits elk instantieveld van de klasse volgens deze regels wordt opgeslagen. Zodra ook maar één veld niet aan de regels voldoet (een privéveld zonder `[SerializeField]` of `[WasmSerialized]`, een veld met `[NonSerialized]` of `[NonWasmSerialized]`, een dictionary of een automatische eigenschap), slaat de CCK alle velden van dat klassetype zonder waarschuwing over |
| Arrays en `List<T>` met bovenstaande typen | Ja |
| Dictionaries, velden met een interface als type, zoals `IList<T>`, en klassen zonder een van beide attributen | Nee |

Het commentaar bij `[WasmSerialized]` vermeldt dat `IList` en `IDictionary` standaard worden opgeslagen. De huidige CCK slaat een veld van het type `List<T>` wel op, maar slaat velden met een interface als type, zoals `IList<T>`, en alle dictionaries over. Zie [Serialisatie](../serialization.md) voor de details.

## CVR-attributen [#cvr-attributes]

| Attribuut | Toepassing | Functie |
| --- | --- | --- |
| `[WasmSerialized]` | Veld of klasse | Slaat de waarde van een privéveld op. Op een klasse maakt dit attribuut velden van dat klassetype geschikt voor serialisatie |
| `[NonWasmSerialized]` | Veld | Sluit een openbaar veld uit van serialisatie |
| `[ExternallyVisible]` | Methode | Maakt een methode op naam aanroepbaar vanuit een UnityEvent, zoals de `onClick`-gebeurtenis van een knop |

### `[WasmSerialized]` op een klasse [#wasmserialized-on-a-class]

Een klasse die als veldtype dient, moet `[WasmSerialized]` of `[Serializable]` hebben en als `partial` zijn gedeclareerd, omdat de CCK de code voor serialisatie aan de klasse zelf toevoegt. Zonder `partial` leidt de build tot een `InvalidCastException` zodra het veld een waarde bevat. Unity vult elk veld met `[Serializable]` dat in de Inspector verschijnt automatisch in. Voeg `[Serializable]` toe om de waarden in de Inspector te kunnen bewerken, want Unity toont daar alleen klassen met `[Serializable]`.

Elk instantieveld van de klasse moet volgens de bovenstaande regels voor serialisatie in aanmerking komen. Eén privéveld voor intern gebruik, één veld met `[NonSerialized]` of `[NonWasmSerialized]` of één automatische eigenschap is al voldoende om de CCK alle velden van dat klassetype zonder waarschuwing te laten overslaan, ook al toont Unity een klasse met `[Serializable]` nog steeds in de Inspector. Bewaar interne toestand in de scriptinstantie zelf. Methoden, `static` velden en `const` velden zijn wel toegestaan (zie [Serialisatie](../serialization.md#your-own-classes-and-structs)).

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

Elke methode die vanuit een UnityEvent wordt aangeroepen, heeft dit attribuut nodig. Dat geldt voor opgeslagen listeners van `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` en andere UnityEvents in de content. Tijdens de build leidt de CCK zo'n listener om naar een aanroep op methodenaam, ongeacht de aanwezigheid van het attribuut. Het spel kan op naam alleen methoden met dit attribuut vinden. Zonder attribuut lijkt de knop in de Inspector correct gekoppeld, maar gebeurt er bij het indrukken niets en verschijnt er geen foutmelding. [Omleiding van UnityEvent-aanroepen](../unity-events-rewiring.md) beschrijft welke argumenttypen een methode mag hebben.

Voor Unity-berichten (`Start`, `Update`, `OnTriggerEnter` en dergelijke), CVR-gebeurtenissen (`OnPlayerJoined`, `OnInputReady` en dergelijke), aanmelding via delegates zoals `Networking.OnReceiveMessage` en aanroepen tussen eigen scriptinstanties is het attribuut overbodig.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

De Unity-versie van de CCK-API declareert dit attribuut als tijdelijke aanduiding. Niets leest het uit en de API voor de WASM-build bevat het niet. Een script met dit attribuut leidt daarom bij de build tot fout CS0246.

## Unity-attributen [#unity-attributes]

| Attribuut | Werking in een WASM-script |
| --- | --- |
| `[SerializeField]` | Toont een privéveld in de Inspector en slaat de waarde op, net als `[WasmSerialized]` |
| `[Serializable]` | Toont een zelfgedefinieerde klasse in de Inspector en zorgt samen met `partial` voor serialisatie (zie hierboven) |
| `[NonSerialized]` | Sluit een openbaar veld uit van serialisatie, net als `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Compileren en hebben alleen effect in de Unity-editor. Ook een openbaar veld met `[HideInInspector]` wordt opgeslagen, met de waarde die Unity ervoor heeft bewaard |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Bestaan alleen in Unity en laten de build mislukken. Plaats ze binnen `#if !CVR_SCRIPTING_ENVIRONMENT`, zoals in het voorbeeld |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Ontbreken in de build, waardoor de build mislukt. Er zou hoe dan ook geen aanroep plaatsvinden |
| `[DefaultExecutionOrder]` | Compileert, maar heeft in het spel geen effect. Elke scriptinstantie krijgt dezelfde uitvoeringsvolgorde en voor scriptinstanties binnen dezelfde content geldt onderling geen vaste volgorde |
| `[DllImport]` | Compileert, maar in het spel is geen native code beschikbaar om te laden. Een aanroep van de methode leidt tot `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Als de ene scriptinstantie vóór de andere moet worden uitgevoerd, laat de eerste dan de tweede aanroepen. Laat bijvoorbeeld de `Update` van de ene scriptinstantie een methode van de andere aanroepen.

## Verwante onderwerpen [#related]

[Serialisatie](../serialization.md) beschrijft welke waarden wanneer worden opgeslagen. [Omleiding van UnityEvent-aanroepen](../unity-events-rewiring.md) legt uit waarom `[ExternallyVisible]` nodig is en [Ontwikkeling van WASM-scripts](../authoring.md) laat zien waar deze attributen in het ontwikkelproces van pas komen.
