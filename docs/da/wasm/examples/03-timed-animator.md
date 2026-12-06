---
title: "03: Tidsstyret animation"
description: Et script, der bevæger en transform frem og tilbage langs en indstillelig akse og kan styres med offentlige metoder under kørsel.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Scriptet flytter en `Transform` frem og tilbage omkring udgangspositionen efter en sinuskurve. Bevægelsen egner sig til svævende gribbare objekter, platforme, der hæver og sænker sig, og lignende animationer, der kører af sig selv. Amplitude, frekvens og akse er offentlige felter, og metoderne `Play`, `Stop`, `SetAmplitude` og `SetFrequency` har attributten `[ExternallyVisible]`, så du kan knytte dem til knapper i brugerfladen eller triggere eller kalde dem fra andre scripts. Scriptet kan kun ændre positionen, hvis målet ligger i dit eget indhold (adgangsområdet `Self`).

## Sceneopsætning [#scene-setup]

Tilføj `TimedAnimator` til et GameObject, og placér en `CCKWasmProjectDescriptor` på indholdets rodobjekt. Lad `Target` stå tomt, hvis scriptet skal bruge transformen på sit eget GameObject, eller vælg en Transform på et underobjekt til indholdets rodobjekt.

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

Med feltet `cachedAxis` undgår scriptet at kalde `sqrt` i `axis.normalized` for hvert billede. Da `axis` stadig er et offentligt felt, kan du ændre det i Inspector, men den nye akse bruges først ved næste kald til `Play()`.

Kildekoden ligger i `examples/03_TimedAnimator.cs`.

## Tilladelsesmodel [#permission-model]

| Kald | Ejer | Adgangsområde |
| --- | --- | --- |
| `Transform.localPosition` (læs) | Alle | `Self` eller eksternt indhold |
| `Transform.localPosition` (skriv) | Alle | Kun `Self` |
| `Time.time` | Alle | Alle |

`Mathf.Sin` og `Vector3.normalized` kører som almindelig C#-kode i gæsten og kræver ingen værtskald. Hvis du trækker en transform fra andet indhold, f.eks. en anden prop eller en spiller, ind i `Target`, udløser den første tildeling `WasmAccessDeniedException`. Kravet om adgangsområdet `Self` ved skrivning er forklaret under [Tilladelser](../permissions.md).

## Udgangspositionen i `originLocalPosition` [#why-store-originlocalposition]

Uden feltet ville objektet bevæge sig omkring `(0,0,0)` i lokale koordinater. Første gang `Start` kører, gemmer scriptet derfor den position, du gav objektet i editoren, så bevægelsen får centrum dér. Attributten `[WasmSerialized]` sørger for, at det private felt indgår i den serialiserede tilstand. Se [Serialisering](../serialization.md) for, hvorfor private felter kræver attributten.

## Forslag til afprøvning [#things-to-try]

Sæt `axis` til `new Vector3(1f, 0f, 1f)` for at bevæge objektet diagonalt, eller lad objektet rotere ved at erstatte tildelingen til `target.localPosition` med `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Med `[Range(0.1f, 5f)]` på `frequencyHz` får du en skyder i Inspector, da attributten kun har virkning i editoren. Hvis du knytter `SetAmplitude(float)` til en skyder i brugerfladen, kan du justere bevægelsen under kørsel.
