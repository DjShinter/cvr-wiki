---
title: Tilgængelige attributter
description: C#-attributter til serialisering og UnityEvent-kald i CVR WASM-scripts, og hvilke Unity-attributter kørselsmiljøet ignorerer.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR tilføjer fire attributter i navnerummet `WasmScripting`. Det er `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` og pladsholderen `[WasmRuntimeInitializeOnLoadMethod]`. Med de første tre styrer du, hvilke værdier der serialiseres ind i modulet, og hvilke metoder værten kan kalde ved navn. Unitys Inspector-attributter virker stadig i editoren, men CVR's kørselsmiljø læser dem aldrig. Det gælder også i CCK 4.0.3-Preview.2-WASM.

## CVR-attributter

CCK-koden ligger i navnerummet `WasmScripting` (Assembly-CSharp.dll). Spillet har tilsvarende kopier i sit eget navnerum `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribut | Kan bruges på | Formål |
| --- | --- | --- |
| `[WasmSerialized]` | felt, klasse | Medtager et privat felt i serialiseringen. På en klasse gør attributten det muligt at serialisere felter af den klassetype. |
| `[NonWasmSerialized]` | felt | Udelader et offentligt felt fra serialiseringen. |
| `[ExternallyVisible]` | metode | Gør det muligt for værten at kalde metoden ved navn (UnityEvents og scripthændelser). |
| `[WasmRuntimeInitializeOnLoadMethod]` | uden begrænsning | Pladsholder. Der står en TODO i kildekoden, og ingen kode læser attributten. |

### `[WasmSerialized]`

Attributten er defineret i `WasmScripting.allow`. Ifølge dokumentationskommentaren serialiseres C#'s basistyper (`int`, `bool`, `string`, ...), Unity-objekter, arrays, `IList` og `IDictionary` som standard. Hvis et felt har en selvdefineret klasse som type, og klassen mangler `[WasmSerialized]`, springes hele feltet over. Den værdi, du angiver i Inspector, når derfor aldrig frem til modulet.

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

Under build skriver serialiseringskoden (`WasmScripting.Serialization.WasmSerializer`) værdierne fra hver komponent til dens `WasmRuntimeBehaviour`. Se [Serialisering](../serialization.md).

### `[NonWasmSerialized]`

Denne attribut ligger også i `WasmScripting.allow`. Sæt den på et offentligt felt, hvis værdien skal holdes ude af modulet, f.eks. når feltet kun bruges til fejlfinding eller i editoren.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

Attributten er defineret i `WasmScripting.ExternallyVisibleAttribute` som `[AttributeUsage(AttributeTargets.Method)]`.

Alle metoder, som værten kalder ved navn, skal have attributten. Det gælder faste UnityEvent-lyttere (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, animationshændelser) og alle scripthændelser, som værten udløser med et metodenavn. Buildprocessen kobler lytteren om, selv hvis attributten mangler. I så fald kan gæstens kørselsmiljø ikke slå navnet op, og kaldet gør ingenting. I Inspector ser knappen ud til at være koblet korrekt op, men der sker ingenting, når du trykker på den.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Du kan udelade attributten på Unitys livscyklus- og fysikmetoder (`Start`, `Update`, `OnTriggerEnter`, ...), CVR's spilhændelser (`OnPlayerJoined`, `OnPlayerLeft`, ...), delegatabonnementer som `Networking.OnReceiveMessage` og direkte kald mellem dine egne komponenter. Se [Omkobling af Unity-hændelser](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` indeholder kun klassedeklarationen og en TODO om at implementere den. Hverken CCK's buildproces eller spillet læser attributten, så den udløser aldrig et kald.

## Unity-attributter

| Attribut | Virkning i et WASM-script |
| --- | --- |
| `[SerializeField]` | Viser et privat felt i Inspector. Du skal stadig bruge `[WasmSerialized]` for at få værdien ind i modulet, fordi det som standard kun er offentlige felter, der serialiseres. |
| `[Serializable]` | Gør en selvdefineret klasse redigerbar i Inspector. Brug også `[WasmSerialized]`, så værdierne bliver serialiseret. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Virker kun i editoren. De styrer visningen i Inspector, når du arbejder med din `WasmBehaviour`. |
| `[ContextMenu]` | Kører kun i editoren. |
| `[DefaultExecutionOrder]` | Ændrer aldrig, hvornår den virtuelle maskine kører i forhold til Unitys eller CVR's systemer. For hver af hændelserne `Update`, `LateUpdate` og `FixedUpdate` sender værten ét kald pr. virtuel maskine med referencer til alle aktive komponenter. Kørselsrækkefølgen mellem komponenterne afgøres derfor i gæstens kørselsmiljø, som ikke er med i referencekoden. Undgå at basere dit script på den rækkefølge. |
| `[RuntimeInitializeOnLoadMethod]` | WASM-kørselsmiljøet kalder aldrig metoder via Unitys udgave af attributten. |
| `[DllImport]` | Virker ikke. Et modul kan kun importere det, CVR's linker definerer. |
| `[Preserve]` | Påvirker ikke NativeAOT's fjernelse af ubrugt kode. |

## Relaterede sider

[Sådan skriver du scripts](../authoring.md) viser, hvor attributterne passer ind i dit arbejde. [Serialisering](../serialization.md) gennemgår, hvad der serialiseres og hvordan. [Omkobling af Unity-hændelser](../unity-events-rewiring.md) forklarer, hvorfor du skal bruge `[ExternallyVisible]`.
