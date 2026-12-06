---
title: Beschikbare attributen
description: C#-attributen voor serialisatie en UnityEvent-aanroepen in WASM-scripts voor ChilloutVR, met de Unity-attributen die de runtime negeert.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR voegt aan de naamruimte `WasmScripting` vier eigen attributen toe. De eerste drie, `[WasmSerialized]`, `[NonWasmSerialized]` en `[ExternallyVisible]`, bepalen welke gegevens de CCK naar de module serialiseert en welke methoden de host op naam kan aanroepen. Het vierde attribuut, `[WasmRuntimeInitializeOnLoadMethod]`, heeft nog geen functie. De Inspector-attributen van Unity blijven werken in de editor, maar de CVR-runtime leest ze nooit. In CCK 4.0.3-Preview.2-WASM is dit gedrag ongewijzigd.

## CVR-attributen [#cvr-attributes]

De CCK definieert deze attributen in de naamruimte `WasmScripting` (Assembly-CSharp.dll) en het spel heeft overeenkomstige attributen in zijn eigen naamruimte `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribuut | Doel | Functie |
| --- | --- | --- |
| `[WasmSerialized]` | veld, klasse | Geeft aan dat de CCK een privéveld moet serialiseren. Op een klasse maakt dit attribuut velden van dat type geschikt voor serialisatie. |
| `[NonWasmSerialized]` | veld | Geeft aan dat de CCK een openbaar veld moet overslaan bij de serialisatie. |
| `[ExternallyVisible]` | methode | Maakt een methode op naam aanroepbaar vanuit de host, via UnityEvents of scriptgebeurtenissen. |
| `[WasmRuntimeInitializeOnLoadMethod]` | onbeperkt | Heeft nog geen functie. De broncode bevat een TODO en leest het attribuut nergens uit. |

### `[WasmSerialized]` [#wasmserialized]

Volgens het documentatiecommentaar bij dit attribuut in `WasmScripting.allow` serialiseert de CCK standaard de basistypen van C# (`int`, `bool`, `string`, ...), Unity-objecten, arrays, `IList` en `IDictionary`. Heeft een veld een zelfgedefinieerde klasse als type, dan slaat de CCK het veld helemaal over als die klasse geen `[WasmSerialized]` heeft, waardoor de in de Inspector ingestelde waarde de module niet bereikt.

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

Tijdens het bouwen schrijft de serializer (`WasmScripting.Serialization.WasmSerializer`) de waarden van elk script naar de bijbehorende `WasmRuntimeBehaviour`. [Serialisatie](../serialization.md) beschrijft hoe dat werkt.

### `[NonWasmSerialized]` [#nonwasmserialized]

De CCK definieert ook dit attribuut in `WasmScripting.allow`. Plaats het op een openbaar veld waarvan de waarde buiten de module moet blijven, bijvoorbeeld omdat het veld alleen voor foutopsporing of gebruik in de editor dient.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

In `WasmScripting.ExternallyVisibleAttribute` legt `[AttributeUsage(AttributeTargets.Method)]` vast dat dit attribuut alleen voor methoden geldt.

Het attribuut is vereist op alle methoden die de host op naam aanroept. Dat geldt voor methoden die aan een opgeslagen UnityEvent-listener zijn gekoppeld (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, animatiegebeurtenissen) en voor methoden die de host bij een scriptgebeurtenis op naam aanroept. De buildprocessor leidt de listener ook zonder het attribuut om, maar dan kan de dispatcher in de gastmodule de methode niet op naam vinden en doet de aanroep niets. Een knop kan daardoor in de Inspector correct gekoppeld lijken en toch niets doen wanneer erop wordt gedrukt.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Het attribuut is niet nodig voor levenscyclus- en fysicamethoden van Unity (`Start`, `Update`, `OnTriggerEnter`, ...), spelgebeurtenissen van CVR (`OnPlayerJoined`, `OnPlayerLeft`, ...), aanmelding via een delegate zoals `Networking.OnReceiveMessage` of rechtstreekse aanroepen tussen eigen scripts. De pagina [Omleiding van UnityEvent-aanroepen](../unity-events-rewiring.md) licht de omleiding toe.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` bevat alleen de klassedeclaratie en een TODO voor de implementatie. Omdat de CCK dit attribuut tijdens het bouwen nergens uitleest en het spel dat evenmin doet, leidt het nooit tot een methodeaanroep.

## Unity-attributen [#unity-attributes]

| Attribuut | Werking in een WASM-script |
| --- | --- |
| `[SerializeField]` | Maakt een privéveld zichtbaar in de Inspector. Voeg ook `[WasmSerialized]` toe om de waarde in de module op te nemen, want de CCK serialiseert standaard alleen openbare velden. |
| `[Serializable]` | Maakt een zelfgedefinieerde klasse bewerkbaar in de Inspector. Voeg `[WasmSerialized]` toe om ook de waarden te serialiseren. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Gelden alleen in de editor en bepalen hoe de Inspector de `WasmBehaviour` bij het bewerken weergeeft. |
| `[ContextMenu]` | De opdracht wordt uitsluitend in de editor uitgevoerd en is dus niet beschikbaar in CVR. |
| `[DefaultExecutionOrder]` | Heeft geen invloed op de uitvoeringsvolgorde van de VM ten opzichte van de systemen van Unity of CVR. Voor elke `Update`, `LateUpdate` en `FixedUpdate` doet de host per VM één aanroep met de handles van alle actieve scriptinstanties. Een eventuele volgorde tussen scriptinstanties wordt dus bepaald in de runtime van de gastmodule, die buiten de referentiebroncode valt. Ga er daarom niet van uit dat dit attribuut de volgorde bepaalt. |
| `[RuntimeInitializeOnLoadMethod]` | De WASM-runtime voert geen initialisatiemethoden uit via dit Unity-attribuut. |
| `[DllImport]` | Kan niet werken, omdat een module alleen kan importeren wat de CVR-linker definieert. |
| `[Preserve]` | Verandert niets aan de code die NativeAOT bij het trimmen weglaat. |

## Verwante onderwerpen [#related]

[Ontwikkeling van WASM-scripts](../authoring.md) laat zien waar deze attributen in het ontwikkelproces van pas komen. [Serialisatie](../serialization.md) beschrijft welke waarden de CCK serialiseert en hoe dat gebeurt, en [Omleiding van UnityEvent-aanroepen](../unity-events-rewiring.md) legt uit waarom `[ExternallyVisible]` vereist is.
