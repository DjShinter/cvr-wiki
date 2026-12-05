---
title: Beschikbare attributen
description: De C#-attributen voor serialisatie en UnityEvent-aanroepen in CVR WASM-scripts, en de Unity-attributen die de runtime negeert.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR voegt vier eigen attributen toe aan de naamruimte `WasmScripting`: `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` en de tijdelijke aanduiding `[WasmRuntimeInitializeOnLoadMethod]`. Met de eerste drie bepaal je wat in je module wordt geserialiseerd en welke methoden de host op naam kan aanroepen. De Inspector-attributen van Unity werken in de editor zoals je gewend bent. De CVR-runtime leest ze nooit. Dit gedrag is hetzelfde in CCK 4.0.3-Preview.2-WASM.

## CVR-attributen

In de CCK staan de attributen in de naamruimte `WasmScripting` (Assembly-CSharp.dll). Het spel heeft dezelfde attributen in zijn eigen naamruimte `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribuut | Toepasbaar op | Functie |
| --- | --- | --- |
| `[WasmSerialized]` | veld, klasse | Neemt een privéveld op in de serialisatie. Op een klasse maakt het serialisatie van velden van dat type mogelijk. |
| `[NonWasmSerialized]` | veld | Sluit een openbaar veld uit van serialisatie. |
| `[ExternallyVisible]` | methode | Zorgt dat de host een methode op naam kan aanroepen (UnityEvents, scriptgebeurtenissen). |
| `[WasmRuntimeInitializeOnLoadMethod]` | zonder beperking | Tijdelijke aanduiding. Er staat een TODO in de broncode en geen enkele code leest het attribuut. |

### `[WasmSerialized]`

Dit attribuut staat in `WasmScripting.allow`. Volgens het documentatiecommentaar worden basistypen van C# (`int`, `bool`, `string`, ...), Unity-objecten, arrays, `IList` en `IDictionary` standaard geserialiseerd. Een veld met een eigen klasse als type wordt helemaal overgeslagen als die klasse geen `[WasmSerialized]` heeft. De waarde die je in de Inspector instelt, komt dan nooit in de module terecht.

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

De serializer (`WasmScripting.Serialization.WasmSerializer`) draait tijdens het bouwen en schrijft de waarden van elk script naar de bijbehorende `WasmRuntimeBehaviour`. Zie [Serialisatie](../serialization.md).

### `[NonWasmSerialized]`

Ook dit attribuut staat in `WasmScripting.allow`. Zet het op een openbaar veld dat buiten de module moet blijven, bijvoorbeeld een veld dat je alleen gebruikt bij het debuggen of in de editor.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

In `WasmScripting.ExternallyVisibleAttribute` is dit attribuut gedeclareerd als `[AttributeUsage(AttributeTargets.Method)]`.

Elke methode die de host op naam aanroept, heeft dit attribuut nodig. Dat geldt voor persistente UnityEvent-listeners (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, animatiegebeurtenissen) en voor elke scriptgebeurtenis die de host via de methodenaam activeert. Tijdens het bouwen wordt de listener altijd omgeleid. Zonder het attribuut kent de dispatcher in de WASM-module die naam niet en doet de aanroep niets. In de Inspector lijkt de knop goed gekoppeld, maar als je erop drukt, gebeurt er niets.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Je hebt het attribuut niet nodig voor methoden voor de levenscyclus of fysica van Unity (`Start`, `Update`, `OnTriggerEnter`, ...), CVR-spelgebeurtenissen (`OnPlayerJoined`, `OnPlayerLeft`, ...), abonnementen via delegates zoals `Networking.OnReceiveMessage` of rechtstreekse aanroepen tussen je eigen scripts. Zie [Unity-gebeurtenissen omleiden](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` bevat alleen de klassedeclaratie met een TODO voor de implementatie. De CCK en het spel lezen dit attribuut nergens uit. Het activeert dus geen methode.

## Unity-attributen

| Attribuut | Effect in een WASM-script |
| --- | --- |
| `[SerializeField]` | Toont een privéveld in de Inspector. Om de waarde in de module op te nemen heb je ook `[WasmSerialized]` nodig, want standaard worden alleen openbare velden geserialiseerd. |
| `[Serializable]` | Maakt een eigen klasse bewerkbaar in de Inspector. Combineer het met `[WasmSerialized]` om de waarden te serialiseren. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Alleen voor de editor. Ze bepalen hoe de Inspector eruitziet terwijl je de `WasmBehaviour` instelt. |
| `[ContextMenu]` | Wordt alleen in de editor uitgevoerd. |
| `[DefaultExecutionOrder]` | Heeft geen invloed op wanneer de VM draait ten opzichte van Unity- of CVR-systemen. De host stuurt elke `Update`, `LateUpdate` en `FixedUpdate` als één aanroep per VM, met de handles van alle actieve gedragingen. Een eventuele volgorde tussen die gedragingen wordt dus bepaald binnen de runtime van de WASM-module. Die runtime staat niet in de referentiebroncode. Vertrouw daarom niet op dit attribuut voor de volgorde. |
| `[RuntimeInitializeOnLoadMethod]` | De WASM-runtime roept de Unity-variant nooit aan. |
| `[DllImport]` | Werkt niet. Een module kan alleen importeren wat de CVR-linker definieert. |
| `[Preserve]` | Heeft geen invloed op welke code NativeAOT bij het trimmen verwijdert. |

## Zie ook

[Scripts schrijven](../authoring.md) laat zien wanneer je deze attributen gebruikt. In [Serialisatie](../serialization.md) lees je welke waarden worden geserialiseerd en hoe dat gebeurt. [Unity-gebeurtenissen omleiden](../unity-events-rewiring.md) legt uit waarom je `[ExternallyVisible]` nodig hebt.
