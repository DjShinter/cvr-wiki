---
title: Tilgængelige attributter
description: "C#-attributter i ChilloutVRs WASM-scripts: hvilke felter der når scriptet, hvilke metoder knapper kan kalde, og hvilke attributter der giver buildfejl."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

Attributter afgør, hvilke feltværdier fra Inspector et WASM-script modtager i spillet, og hvilke metoder en knap eller en anden UnityEvent kan kalde. CVR tilføjer attributterne `[WasmSerialized]`, `[NonWasmSerialized]` og `[ExternallyVisible]` i navnerummet `WasmScripting`. Flere af Unitys attributter virker også, mens nogle almindelige attributter giver fejl under build.

## Felter, der overføres til scriptet [#which-fields-reach-your-script]

CCK gemmer de værdier, du angiver i Inspector, under build. Felterne indeholder værdierne, inden `Awake` kører. Følgende felter gemmes:

| Felt | Gemmes |
| --- | --- |
| `public` | Ja, medmindre feltet har `[NonWasmSerialized]` eller `[NonSerialized]` |
| `private` med `[WasmSerialized]` eller `[SerializeField]` | Ja |
| Alle andre `private` felter | Nej, feltet starter med sin standardværdi |

| Felttype | Gemmes |
| --- | --- |
| Tal, `bool`, enumtyper og Unity-structs som `Vector3`, `Color` eller `LayerMask` | Ja |
| `string` | Ja |
| Referencer til Unity-objekter som komponenter, GameObjects, materialer, lydklip og andre assets | Ja |
| `UnityEvent` | Ja |
| Egne klasser med `[WasmSerialized]` eller `[Serializable]`, som er erklæret `partial` og ikke er generiske | Ja, felt for felt, men kun hvis alle klassens instansfelter gemmes efter disse regler. Blot ét felt, der ikke kan gemmes (et privat felt uden `[SerializeField]` eller `[WasmSerialized]`, et felt med `[NonSerialized]` eller `[NonWasmSerialized]`, en opslagstabel eller en automatisk implementeret egenskab), får CCK til at springe alle felter af den pågældende klassetype over uden en advarsel |
| Arrays og `List<T>` med ovenstående typer | Ja |
| Opslagstabeller, felter med en interfacetype som `IList<T>` og klasser uden nogen af attributterne | Nej |

Kommentaren til `[WasmSerialized]` angiver, at `IList` og `IDictionary` gemmes som standard. Den aktuelle CCK-version gemmer felter af typen `List<T>`, men springer felter med en interfacetype som `IList<T>` og alle opslagstabeller over. Se [Serialisering](../serialization.md) for nærmere oplysninger.

## CVR-attributter [#cvr-attributes]

| Attribut | Anvendelsessted | Virkning |
| --- | --- | --- |
| `[WasmSerialized]` | Felt eller klasse | På et privat felt gemmer attributten feltets værdi. På en klasse gør den det muligt at gemme felter af den pågældende klassetype |
| `[NonWasmSerialized]` | Felt | Udelader et offentligt felt |
| `[ExternallyVisible]` | Metode | Gør det muligt for en UnityEvent, f.eks. en knaps `onClick`, at kalde metoden ved navn |

### `[WasmSerialized]` på en klasse [#wasmserialized-on-a-class]

En klasse, du bruger som felttype, skal have `[WasmSerialized]` eller `[Serializable]` og erklæres som `partial`, fordi CCK tilføjer koden til serialisering i selve klassen. Uden `partial` kaster CCK en `InvalidCastException` under build, når feltet indeholder en værdi. Unity udfylder alle felter med `[Serializable]`, som det viser i Inspector. Tilføj `[Serializable]`, hvis værdierne skal kunne redigeres i Inspector, hvor Unity kun viser klasser med `[Serializable]`.

Alle klassens instansfelter skal kunne gemmes efter ovenstående regler. Blot ét privat hjælpefelt, ét felt med `[NonSerialized]` eller `[NonWasmSerialized]` eller én automatisk implementeret egenskab får CCK til at springe alle felter af den pågældende klassetype over uden en advarsel, selv om Unity stadig viser en klasse med `[Serializable]` i Inspector. Behold hjælpetilstanden i scriptkomponenten. Metoder, `static` felter og `const` felter giver ingen problemer (se [Serialisering](../serialization.md#your-own-classes-and-structs)).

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

Alle metoder, som en UnityEvent kalder, skal have attributten. Det gælder faste hændelseslyttere på `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` og andre UnityEvents i indholdet. Under build omlægger CCK lytteren, så den kalder metoden ved navn, uanset om attributten er tilføjet. Spillet kan dog kun finde metoder med attributten ved navn. Uden attributten ser knappen ud til at være tilknyttet korrekt i Inspector, men et tryk har ingen virkning, og der kommer ingen fejlmeddelelse. [Omlægning af Unity-hændelser](../unity-events-rewiring.md) viser, hvilke argumenttyper metoden kan modtage.

Attributten er ikke nødvendig ved Unitys beskeder (`Start`, `Update`, `OnTriggerEnter` og de øvrige), CVR-hændelser (`OnPlayerJoined`, `OnInputReady` og de øvrige), delegater, du abonnerer på, såsom `Networking.OnReceiveMessage`, eller kald mellem dine egne scriptkomponenter.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

Den udgave af CCK's API, som Unity bruger, erklærer attributten som en pladsholder. Ingen kode læser den, og attributten findes ikke i det API, WASM-scriptet bygges mod. Et script, der bruger den, giver derfor kompileringsfejlen CS0246 under build.

## Unity-attributter [#unity-attributes]

| Attribut | Virkning i WASM-scripts |
| --- | --- |
| `[SerializeField]` | Viser et privat felt i Inspector og gemmer feltets værdi, ligesom `[WasmSerialized]` |
| `[Serializable]` | Viser klassen i Inspector og gør det muligt at gemme den med `partial` (se ovenfor) |
| `[NonSerialized]` | Udelader et offentligt felt, ligesom `[NonWasmSerialized]` |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Kan bygges og har kun betydning i Unity-editoren. Et offentligt felt med `[HideInInspector]` gemmes stadig med den værdi, Unity har bevaret |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Findes kun i Unity og giver derfor fejl under build. Placér dem inden for `#if !CVR_SCRIPTING_ENVIRONMENT` som vist i eksemplet |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Findes ikke i WASM-buildet og giver derfor fejl under build. Ingen kode ville alligevel kalde dem |
| `[DefaultExecutionOrder]` | Kan bygges, men har ingen effekt i spillet. Alle scriptkomponenter får samme placering i kørselsrækkefølgen, og komponenter i samme indhold kører uden en fast indbyrdes rækkefølge |
| `[DllImport]` | Kan bygges, men der er ingen platformsspecifik kode at indlæse i spillet. Et kald til metoden kaster `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Hvis en scriptkomponent skal køre før en anden, så kald den anden fra den første i stedet for at afhænge af kørselsrækkefølgen. Lad den ene scriptkomponents `Update` kalde en metode på den anden.

## Relaterede sider [#related]

[Serialisering](../serialization.md) beskriver, hvad der gemmes og hvornår. [Omlægning af Unity-hændelser](../unity-events-rewiring.md) forklarer, hvorfor `[ExternallyVisible]` er påkrævet, og [Scriptudvikling](../authoring.md) viser, hvor i arbejdsforløbet attributterne bruges.
