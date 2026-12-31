---
title: "03: Tidsstyrt animasjon"
description: En Transform-komponent som pendler langs en justerbar akse, med offentlige metoder for styring under kjøring.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Dette skriptet lar en `Transform` pendle rundt startposisjonen etter en sinuskurve. Bevegelsen egner seg for svevende objekter som kan gripes, plattformer som vugger opp og ned, og lignende bevegelser i hvile. Amplitude, frekvens og akse kan angis i Inspector. Metodene `Play`, `Stop`, `SetAmplitude` og `SetFrequency` er merket med `[ExternallyVisible]`, slik at du kan kalle dem fra knapper i brukergrensesnittet, en `CVR Interactable` eller andre skript. Skriptet fungerer i en verden eller en prop.

## Sceneoppsett [#scene-setup]

1. Legg til komponenten `TimedAnimator` på et GameObject i verdenen eller proppen.
2. La `Target` stå tomt hvis dette GameObject-et skal bevege seg, eller dra inn en annen Transform-komponent som tilhører samme verden eller prop.
3. Angi `Axis`, `Amplitude` (meter) og `Frequency Hz`, og fjern avmerkingen for `Auto Start` hvis bevegelsen skal starte med en knapp.
4. Koble eventuelt knapper til `Play` og `Stop` i On Click ()-listene deres, som i [02: Klikkteller](02-click-counter.md).

## Kode [#code]

Skriptet kjører i en verden eller en prop.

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

Du kan også laste ned skriptet som [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

Feltet `cachedAxis` gjør at skriptet slipper å normalisere aksen for hvert bilde. Feltet `axis` er fortsatt offentlig, slik at du kan justere aksen i Inspector, men en endring får først virkning ved neste kall til `Play()`.

## Lagring av startposisjonen i `originLocalPosition` [#why-store-originlocalposition]

Uten dette feltet ville objektet pendle rundt `(0,0,0)` i lokale koordinater. Ved å lagre startposisjonen i `Start` tar bevegelsen utgangspunkt i posisjonen du ga objektet i Unity-editoren. Attributtet `[WasmSerialized]` betyr bare at feltets verdi under bygging lagres. Skriptet starter likevel på nytt ved hver innlasting ([Serialisering](../serialization.md) beskriver reglene).

## Støttede innholdstyper [#where-it-works]

Skriptet kan lese Transform-komponenten på alle objekter, men kan bare skrive til `localPosition` på objekter i eget innhold. For verdensskript gjelder det objekter i verdensscenen, og for propskript gjelder det objekter under proppen. Hvis du drar en Transform-komponent fra annet innhold til `Target`, for eksempel fra en annen spillers prop eller en avatar, kaster skriptet et unntak ved første forsøk på å skrive posisjonen. Spilloggen viser da en feilmelding om at målet ikke tilhører skriptets eget innhold. `Mathf.Sin` og vektorberegningene kjøres inne i skriptet og fungerer overalt, mens `Time.time` fungerer i verdener og propper. På en avatar kaster `Time.time` og kallene til Transform-komponenten unntak i gjeldende spillbuild ([Eksempler for avatarer](avatar/index.md)).

Hver klient kjører sin egen kopi av skriptet, så bevegelsen synkroniseres ikke mellom spillerne. Sinusbevegelsen starter når innholdet lastes inn hos den enkelte spilleren, slik at to spillere kan se objektet på forskjellige steder i bevegelsen. I en verden går det som regel fint. Hvis bevegelsen må være lik hos alle, kan du styre fasen med en felles verdi som sendes over [nettverket](../networking.md).

## Utprøving [#test-it]

Bruk Build & Test i byggepanelet til CCK og se at objektet beveger seg. Hvis du har koblet til knapper, trykk på Stop for å sende objektet tilbake til startposisjonen og Play for å starte bevegelsen på nytt.

## Forslag til utprøving [#things-to-try]

Sett `axis` til `new Vector3(1f, 0f, 1f)` for å få en diagonal bevegelse, eller erstatt skrivingen til `target.localPosition` med en rotasjon ved hjelp av `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Legg til `[Range(0.1f, 5f)]` på `frequencyHz` for å få en glidebryter i Inspector (attributtet har bare virkning i Unity-editoren). `[Header]` og `[Tooltip]` fungerer også, men `[Min]` og `[TextArea]` fører til byggefeil i gjeldende CCK-modul. Ved å koble `SetAmplitude(float)` til en glidebryter i brukergrensesnittet kan du justere bevegelsen under kjøring.
