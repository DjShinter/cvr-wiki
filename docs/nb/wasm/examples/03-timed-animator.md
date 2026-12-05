---
title: "03: Tidsstyrt animasjon"
description: Et objekt som pendler langs en justerbar akse, med offentlige metoder for å styre bevegelsen mens skriptet kjører.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Dette skriptet flytter en `Transform` fram og tilbake rundt startposisjonen langs en akse etter en sinuskurve. Du kan bruke det til svevende objekter som kan gripes, gyngende plattformer og lignende bevegelse i hvile. Feltene for amplitude, frekvens og akse er offentlige. `Play`, `Stop`, `SetAmplitude` og `SetFrequency` er metoder merket med `[ExternallyVisible]`. Du kan koble dem til knapper eller utløsere, eller kalle dem fra andre skript. For å skrive til posisjonen må målet ligge i ditt eget innhold (tilgangsområdet `Self`).

## Sceneoppsett

Legg `TimedAnimator`-skriptet på et GameObject og en `CCKWasmProjectDescriptor` på innholdsroten. La `Target`-feltet stå tomt for å bruke skriptobjektets egen Transform, eller koble det til en Transform på et underobjekt av innholdsroten.

## Kode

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

Feltet `cachedAxis` sparer deg for en `sqrt`-beregning i `axis.normalized` for hvert bilde. `axis` er fortsatt et offentlig felt som du kan justere i Inspector. Endringen trer i kraft neste gang du kaller `Play()`.

Kildefilen er `examples/03_TimedAnimator.cs`.

## Tillatelsesmodell

| Kall | Eier | Tilgangsområde |
| --- | --- | --- |
| `Transform.localPosition` (lesing) | Alle | `Self` eller eksternt innhold |
| `Transform.localPosition` (skriving) | Alle | Bare `Self` |
| `Time.time` | Alle | Alle |

`Mathf.Sin` og `Vector3.normalized` kjører som vanlig C#-kode i gjesten uten vertskall. Hvis du drar en Transform fra annet innhold (en annen rekvisitt eller en spiller) inn i `Target`, utløser den første tilordningen `WasmAccessDeniedException`. [Tillatelser](../permissions.md) forklarer hvorfor skriving krever tilgangsområdet `Self`.

## Hvorfor lagre `originLocalPosition`?

Uten feltet ville objektet bevege seg rundt `(0,0,0)` i lokale koordinater. Ved å lese startposisjonen ved første kall til `Start` beholder du plasseringen du valgte i Unity. `[WasmSerialized]` sørger for at det private feltet blir med i den serialiserte tilstanden (se hvorfor private felt trenger attributtet under [Serialisering](../serialization.md)).

## Dette kan du prøve

Sett `axis` til `new Vector3(1f, 0f, 1f)` for å flytte objektet diagonalt, eller bytt ut skrivingen til `target.localPosition` med rotasjonen `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Legg til `[Range(0.1f, 5f)]` på `frequencyHz` for å få en glidebryter i Inspector. Attributtet virker bare i Unity-editoren. Koble `SetAmplitude(float)` til en glidebryter i brukergrensesnittet for å justere bevegelsen mens skriptet kjører.
