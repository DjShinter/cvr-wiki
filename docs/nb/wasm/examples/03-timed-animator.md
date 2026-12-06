---
title: "03: Tidsstyrt animasjon"
description: En Transform-komponent som beveger seg fram og tilbake langs en justerbar akse, med offentlige metoder for å styre bevegelsen under kjøring.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Skriptet lar en `Transform` pendle langs en akse rundt startposisjonen etter en sinuskurve. Bevegelsen egner seg til svevende objekter som kan gripes, plattformer som vugger opp og ned, og lignende bevegelser i hvile. Amplitude, frekvens og akse er offentlige felt. Metodene `Play`, `Stop`, `SetAmplitude` og `SetFrequency` er merket med `[ExternallyVisible]`, slik at du kan koble dem til knapper i brukergrensesnittet eller utløsere, eller kalle dem fra andre skript. Skriptet kan bare endre posisjonen hvis målet ligger i samme innhold som skriptet (tilgangsområdet `Self`).

## Sceneoppsett [#scene-setup]

Legg skriptet `TimedAnimator` på et GameObject og en `CCKWasmProjectDescriptor` på innholdets rotobjekt. La feltet `Target` stå tomt hvis skriptet skal bruke Transform-komponenten på sitt eget GameObject, eller velg en Transform-komponent på et underordnet objekt i hierarkiet til rotobjektet.

## Kode [#code]

```csharp
using UnityEngine;
using WasmScripting;

public partial class TimedAnimator : WasmBehaviour
{
    public Transform target;
    public Vector3 axis = Vector3.up;
    public float amplitude = 1.0f;
    public float frequencyHz = 0.5f;
    public bool autoStart = true;

    [WasmSerialized] private Vector3 originLocalPosition;
    [WasmSerialized] private Vector3 cachedAxis;
    [WasmSerialized] private bool running;
    [WasmSerialized] private float startTime;

    void Start()
    {
        if (target == null) target = transform;
        originLocalPosition = target.localPosition;
        cachedAxis = axis.normalized;
        if (autoStart) Play();
    }

    void Update()
    {
        if (!running || target == null) return;
        float t = Time.time - startTime;
        float offset = Mathf.Sin(t * frequencyHz * 2f * Mathf.PI) * amplitude;
        target.localPosition = originLocalPosition + cachedAxis * offset;
    }

    [ExternallyVisible]
    public void Play()
    {
        if (running) return;
        cachedAxis = axis.normalized;
        running = true;
        startTime = Time.time;
    }

    [ExternallyVisible]
    public void Stop()
    {
        running = false;
        if (target != null) target.localPosition = originLocalPosition;
    }

    [ExternallyVisible]
    public void SetAmplitude(float a) => amplitude = Mathf.Max(0f, a);

    [ExternallyVisible]
    public void SetFrequency(float hz) => frequencyHz = Mathf.Max(0.01f, hz);
}
```

Ved å lagre den normaliserte aksen i `cachedAxis` slipper skriptet å gjøre `sqrt`-beregningen i `axis.normalized` for hvert bilde. Feltet `axis` er fortsatt offentlig, slik at du kan justere aksen i Inspector, men endringen får først virkning ved neste kall til `Play()`.

Eksemplet ligger i `examples/03_TimedAnimator.cs`.

## Tillatelsesmodell [#permission-model]

| Kall | Eier | Tilgangsområde |
| --- | --- | --- |
| `Transform.localPosition` (lesing) | Alle | `Self` eller annet innhold |
| `Transform.localPosition` (skriving) | Alle | Bare `Self` |
| `Time.time` | Alle | Alle |

`Mathf.Sin` og `Vector3.normalized` kjører som vanlig C#-kode i gjesten og trenger ingen vertskall. Hvis du drar en Transform-komponent fra annet innhold, for eksempel fra en annen prop eller en spiller, til feltet `Target`, kaster skriptet `WasmAccessDeniedException` første gang det prøver å sette posisjonen. [Tillatelser](../permissions.md) forklarer hvorfor skrivetilgang krever tilgangsområdet `Self`.

## Startposisjonen i `originLocalPosition` [#why-store-originlocalposition]

Uten feltet ville objektet pendle rundt `(0,0,0)` i lokale koordinater. Ved første kall til `Start` lagrer skriptet derfor posisjonen objektet fikk i Unity, slik at bevegelsen tar utgangspunkt i den. `[WasmSerialized]` sørger for at det private feltet blir med når tilstanden serialiseres. Grunnen til at private felt trenger attributtet, er beskrevet under [Serialisering](../serialization.md).

## Varianter av bevegelsen [#things-to-try]

Hvis du vil at objektet skal bevege seg diagonalt, setter du `axis` til `new Vector3(1f, 0f, 1f)`. Skal objektet rotere, erstatter du tilordningen til `target.localPosition` med `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Du får en glidebryter i Inspector ved å legge `[Range(0.1f, 5f)]` til `frequencyHz`. Attributtet virker bare i Unity-editoren, men du kan justere bevegelsen under kjøring ved å koble `SetAmplitude(float)` til en glidebryter i brukergrensesnittet.
