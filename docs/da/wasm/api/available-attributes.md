---
title: Attributter til WASM-scripts
description: C#-attributter til serialisering og UnityEvent-kald i WASM-scripts til CVR samt Unity-attributter uden virkning under kørsel.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR har fire egne attributter i navnerummet `WasmScripting`, nemlig `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` og pladsholderen `[WasmRuntimeInitializeOnLoadMethod]`. Brug de første tre til at styre, hvilke feltværdier der kommer med i modulet, og hvilke metoder værten kan kalde ved navn. Unitys Inspector-attributter virker fortsat i editoren, men CVR's kørselsmiljø læser dem ikke. CCK 4.0.3-Preview.2-WASM ændrer ikke på den adfærd.

## CVR-attributter [#cvr-attributes]

CCK definerer attributterne i navnerummet `WasmScripting` (Assembly-CSharp.dll), og spillet har de tilsvarende definitioner i sit eget navnerum `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribut | Anvendelsessted | Virkning |
| --- | --- | --- |
| `[WasmSerialized]` | felt, klasse | På et privat felt medtager attributten feltet i serialiseringen. På en klasse gør den det muligt at serialisere felter, der har klassen som type. |
| `[NonWasmSerialized]` | felt | Holder et offentligt felt uden for serialiseringen. |
| `[ExternallyVisible]` | metode | Giver værten adgang til at kalde metoden ved navn fra UnityEvents og scripthændelser. |
| `[WasmRuntimeInitializeOnLoadMethod]` | uden begrænsning | Pladsholder med en TODO i kildekoden. Ingen kode læser attributten. |

### `[WasmSerialized]` [#wasmserialized]

Attributten er defineret i `WasmScripting.allow`, hvor dokumentationskommentaren angiver, at C#'s basistyper (`int`, `bool`, `string`, ...), Unity-objekter, arrays, `IList` og `IDictionary` serialiseres som standard. Har et felt en selvdefineret klasse som type, skal klassen have `[WasmSerialized]`, ellers springes hele feltet over, og værdien fra Inspector kommer aldrig med i modulet.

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

Under build overfører serialiseringskoden (`WasmScripting.Serialization.WasmSerializer`) værdierne fra hver scriptkomponent til den tilsvarende `WasmRuntimeBehaviour`. Se [Serialisering](../serialization.md).

### `[NonWasmSerialized]` [#nonwasmserialized]

Brug attributten på offentlige felter, hvis værdier skal udelades fra modulet, f.eks. felter til fejlfinding eller felter, der kun bruges i editoren. Attributten er også defineret i `WasmScripting.allow`.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

I definitionen af `WasmScripting.ExternallyVisibleAttribute` angiver `[AttributeUsage(AttributeTargets.Method)]`, at attributten kun kan bruges på metoder.

Alle metoder, som værten kalder ved navn, skal have attributten. Det gælder både metoder, som faste hændelseslyttere kalder (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, animationshændelser), og metoder, som værten kalder ved navn for at udløse scripthændelser. Buildprocessoren omlægger lytteren, selv om attributten mangler. I så fald har gæstens hændelsesfordeler ingen post for metodenavnet, så kaldet har ingen virkning. Knappen kan derfor se ud til at være knyttet korrekt til metoden i Inspector, selv om et tryk ikke udløser noget.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Attributten er overflødig ved Unitys livscyklus- og fysikmetoder (`Start`, `Update`, `OnTriggerEnter`, ...), ved CVR's spilhændelser (`OnPlayerJoined`, `OnPlayerLeft`, ...) og ved abonnement via en delegat som `Networking.OnReceiveMessage`. Det samme gælder ved direkte kald mellem dine egne scriptkomponenter. Se [Omlægning af Unity-hændelser](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` består af selve klassedeklarationen og en TODO om at implementere funktionen. Attributten udløser aldrig et kald, fordi hverken CCK under build eller spillet læser den.

## Unity-attributter [#unity-attributes]

| Attribut | Virkning i WASM-scripts |
| --- | --- |
| `[SerializeField]` | Gør et privat felt synligt i Inspector. Værdien kommer først med i modulet, når feltet også har `[WasmSerialized]`, fordi serialiseringen som standard kun omfatter offentlige felter. |
| `[Serializable]` | Gør det muligt at redigere værdier for en selvdefineret klasse i Inspector. Tilføj `[WasmSerialized]`, så serialiseringen også omfatter værdierne. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Styrer kun, hvordan `WasmBehaviour` vises i Inspector under arbejdet i editoren. |
| `[ContextMenu]` | Kald via attributten sker udelukkende i editoren. |
| `[DefaultExecutionOrder]` | Den virtuelle maskine kører på samme tidspunkt i forhold til Unitys og CVR's systemer, uanset attributten. For hver af hændelserne `Update`, `LateUpdate` og `FixedUpdate` sender værten ét kald pr. virtuel maskine med referencer til alle aktive scriptkomponenter. Det er derfor gæstens kørselsmiljø, der afgør rækkefølgen mellem komponenterne, og den del fremgår ikke af referencekoden. Lad ikke scriptet afhænge af den rækkefølge. |
| `[RuntimeInitializeOnLoadMethod]` | WASM-kørselsmiljøet bruger aldrig Unitys attribut til at kalde en metode. |
| `[DllImport]` | Har ingen virkning, da et modul kun kan bruge de importer, som CVR's linker definerer. |
| `[Preserve]` | NativeAOT fjerner ubrugt kode uafhængigt af attributten. |

## Relaterede sider [#related]

[Scriptudvikling](../authoring.md) viser, hvornår attributterne bruges i arbejdsforløbet, og [Serialisering](../serialization.md) beskriver, hvilke data der serialiseres, og hvordan det sker. [Omlægning af Unity-hændelser](../unity-events-rewiring.md) forklarer, hvorfor `[ExternallyVisible]` er påkrævet.
