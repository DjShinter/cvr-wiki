---
title: "03: Tidsstyret animation"
description: En transform, der svinger langs en akse, du kan indstille, med offentlige metoder til at styre bevægelsen under kørsel.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Scriptet flytter en `Transform` frem og tilbage omkring sin startposition efter en sinuskurve. Du kan bruge det til svævende gribbare objekter, vuggende platforme og lignende bevægelser i tomgang. Amplitude, frekvens og akse er offentlige felter. Metoderne `Play`, `Stop`, `SetAmplitude` og `SetFrequency` har attributten `[ExternallyVisible]`, så du kan tilknytte dem til knapper i brugerfladen eller triggere eller kalde dem fra andre scripts. Du kan skrive positionen, når målet er i dit eget indhold (adgangsområdet `Self`).

## Opsætning af scenen

Tilføj scriptet `TimedAnimator` på et GameObject og en `CCKWasmProjectDescriptor` på indholdets rodobjekt. Lad feltet `Target` stå tomt for at bruge scriptobjektets egen transform, eller vælg en Transform på et underobjekt til indholdets rodobjekt.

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

Feltet `cachedAxis` sparer et kald til `sqrt` i `axis.normalized` for hvert billede. `axis` er stadig et offentligt felt, så du kan justere det i Inspector. Ændringen træder i kraft, næste gang du kalder `Play()`.

Kildefilen er `examples/03_TimedAnimator.cs`.

## Tilladelsesmodel

| Kald | Ejer | Adgangsområde |
| --- | --- | --- |
| `Transform.localPosition` (læs) | Alle | `Self` eller eksternt indhold |
| `Transform.localPosition` (skriv) | Alle | Kun `Self` |
| `Time.time` | Alle | Alle |

`Mathf.Sin` og `Vector3.normalized` kører som almindelig C#-kode i gæsten uden værtskald. Trækker du en transform fra andet indhold, f.eks. en anden prop eller en spiller, over i `Target`, kaster den første tildeling `WasmAccessDeniedException`. Under [Tilladelser](../permissions.md) kan du læse, hvorfor skrivning kræver adgangsområdet `Self`.

## Hvorfor gemme `originLocalPosition`

Uden feltet ville animationen svinge omkring `(0,0,0)` i lokale koordinater. Ved at gemme startpositionen første gang `Start` kører, bevarer du den placering, du valgte i editoren. `[WasmSerialized]` sikrer, at det private felt indgår i den serialiserede tilstand (se [Serialisering](../serialization.md) for, hvorfor private felter kræver attributten).

## Prøv selv

Sæt `axis` til `new Vector3(1f, 0f, 1f)` for at bevæge objektet diagonalt, eller skift fra at skrive til `target.localPosition` til at rotere med `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Føj `[Range(0.1f, 5f)]` til `frequencyHz` for at få en skyder i Inspector. Attributten gælder kun i editoren. Tilknyt `SetAmplitude(float)` til en skyder i brugerfladen for at justere bevægelsen under kørsel.
