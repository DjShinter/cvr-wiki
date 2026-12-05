---
title: Tilgjengelige attributter
description: C#-attributtene som styrer serialisering og UnityEvent-kall i CVR WASM-skript, og hvilke Unity-attributter kjøremiljøet ignorerer.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR har fire egne attributter i navnerommet `WasmScripting`. De heter `[WasmSerialized]`, `[NonWasmSerialized]`, `[ExternallyVisible]` og `[WasmRuntimeInitializeOnLoadMethod]`, som bare er en plassholder. De tre første bruker du til å styre hva som blir serialisert inn i modulen, og hvilke metoder verten kan kalle ved navn. Unitys Inspector-attributter fungerer fortsatt i editoren, men kjøremiljøet i CVR leser dem aldri. Dette gjelder også i CCK 4.0.3-Preview.2-WASM.

## CVR-attributter

CCK definerer attributtene i navnerommet `WasmScripting` (Assembly-CSharp.dll). Spillet har tilsvarende definisjoner i sitt eget `WasmScripting`-navnerom (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attributt | Kan brukes på | Virkning |
| --- | --- | --- |
| `[WasmSerialized]` | felt, klasse | Tar med et privat felt i serialiseringen. På en klasse gjør attributtet at felt av denne klassetypen kan serialiseres. |
| `[NonWasmSerialized]` | felt | Utelater et offentlig felt fra serialiseringen. |
| `[ExternallyVisible]` | metode | Lar verten kalle en metode ved navn, for eksempel fra UnityEvent eller en skripthendelse. |
| `[WasmRuntimeInitializeOnLoadMethod]` | ingen begrensning | Plassholder. Kildekoden har en TODO, og ingen kode leser attributtet. |

### `[WasmSerialized]`

Attributtet er definert i `WasmScripting.allow`. Ifølge dokumentasjonskommentaren blir grunnleggende C#-typer (`int`, `bool`, `string`, ...), Unity-objekter, tabeller, `IList` og `IDictionary` serialisert som standard. Hvis et felt har en egendefinert klassetype uten `[WasmSerialized]`, hopper serialiseringen over hele feltet. Verdien du setter i Inspector, kommer da aldri inn i modulen.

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

Serialiseringen skjer under bygging. Da skriver `WasmScripting.Serialization.WasmSerializer` verdiene fra hver skriptkomponent til den tilhørende `WasmRuntimeBehaviour`. Se [Serialisering](../serialization.md).

### `[NonWasmSerialized]`

Dette attributtet ligger også i `WasmScripting.allow`. Sett det på et offentlig felt som skal holdes utenfor modulen, for eksempel et felt du bare bruker til feilsøking eller i editoren.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

Attributtet er definert i `WasmScripting.ExternallyVisibleAttribute` som `[AttributeUsage(AttributeTargets.Method)]`.

Alle metoder verten kaller ved navn, trenger attributtet. Det gjelder lyttere som er lagret i UnityEvent (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` og animasjonshendelser), og alle skripthendelser som verten utløser ved metodenavn. Under bygging kobles lytteren om uansett. Uten attributtet mangler kjøremiljøet i modulen en oppføring for metodenavnet, så kallet gjør ingenting. Knappen ser ut til å være koblet riktig i Inspector, men ingenting skjer når du trykker på den.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Du trenger ikke attributtet for livssyklus- og fysikkmetoder i Unity (`Start`, `Update`, `OnTriggerEnter`, ...), spillhendelser i CVR (`OnPlayerJoined`, `OnPlayerLeft`, ...), abonnement via delegater som `Networking.OnReceiveMessage` eller direkte kall mellom dine egne skriptkomponenter. Se [Omkobling av Unity-hendelser](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` inneholder bare klassedeklarasjonen og en TODO om å implementere attributtet. Verken byggeprosessen i CCK eller spillet leser det, så det utløser aldri noe kall.

## Unity-attributter

| Attributt | Virkning i et WASM-skript |
| --- | --- |
| `[SerializeField]` | Viser et privat felt i Inspector. For å få verdien inn i modulen må du også bruke `[WasmSerialized]`, siden bare offentlige felt blir serialisert som standard. |
| `[Serializable]` | Gjør en egendefinert klasse redigerbar i Inspector. Bruk det sammen med `[WasmSerialized]` for å serialisere verdiene. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Virker bare i editoren. De styrer hvordan `WasmBehaviour` vises i Inspector mens du redigerer den. |
| `[ContextMenu]` | Kjøres bare i editoren. |
| `[DefaultExecutionOrder]` | Endrer aldri når den virtuelle maskinen kjører i forhold til systemene i Unity eller CVR. Verten sender hver `Update`, `LateUpdate` og `FixedUpdate` som ett kall per virtuell maskin med håndtakene til alle aktive skriptkomponenter. En eventuell rekkefølge mellom komponentene styres av kjøremiljøet i modulen, som ligger utenfor referansekoden. Du kan derfor ikke basere deg på en bestemt rekkefølge. |
| `[RuntimeInitializeOnLoadMethod]` | WASM-kjøremiljøet kaller aldri Unitys variant. |
| `[DllImport]` | Fungerer ikke. En modul kan bare importere det som lenkeren i CVR definerer. |
| `[Preserve]` | Påvirker ikke hvilken ubrukt kode NativeAOT fjerner. |

## Se også

[Skriptskriving](../authoring.md) viser hvor i arbeidsflyten du bruker attributtene. [Serialisering](../serialization.md) forklarer hva som serialiseres og hvordan. [Omkobling av Unity-hendelser](../unity-events-rewiring.md) forklarer hvorfor du trenger `[ExternallyVisible]`.
