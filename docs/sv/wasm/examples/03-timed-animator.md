---
title: "03: Tidsstyrd rörelse"
description: En Transform-komponent som pendlar längs en valbar axel och vars rörelse kan styras vid körning med publika metoder.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Skriptet förflyttar en `Transform` fram och tillbaka längs en sinuskurva kring startpositionen, vilket räcker för svävande gripbara objekt, gungande plattformar och liknande rörelser i viloläge. Amplitud, frekvens och rörelseaxel anges i fält i Inspector. Metoderna `Play`, `Stop`, `SetAmplitude` och `SetFrequency` har attributet `[ExternallyVisible]` och kan anropas från knappar i gränssnittet, en `CVR Interactable` eller andra skript. Skriptet fungerar i en värld eller prop.

## Scenkonfiguration [#scene-setup]

1. Lägg till komponenten `TimedAnimator` på ett GameObject i världen eller propen.
2. Lämna fältet `Target` tomt för att flytta samma GameObject, eller dra dit en annan Transform-komponent som tillhör samma värld eller prop.
3. Ställ in `Axis`, `Amplitude` (meter) och `Frequency Hz` och avmarkera `Auto Start` om rörelsen ska startas med en knapp.
4. Koppla eventuellt knappar till `Play` och `Stop` i deras listor On Click (), enligt [02: Klickräknare](02-click-counter.md).

## Kod [#code]

Skriptet körs i en värld eller prop.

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

Skriptet kan även laddas ner som [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

Fältet `cachedAxis` gör att axeln inte behöver normaliseras på nytt i varje bildruta. `axis` är fortfarande ett publikt fält så att axeln kan justeras i Inspector, men en ändring börjar gälla först vid nästa anrop till `Play()`.

## Startpositionen i `originLocalPosition` [#why-store-originlocalposition]

Utan den sparade startpositionen skulle objektet pendla kring `(0,0,0)` i lokala koordinater i stället för kring den position som angetts i redigeraren. Genom att läsa av startpositionen i `Start` bevaras placeringen. Attributet `[WasmSerialized]` innebär bara att fältets värde vid bygget sparas. Skriptet börjar fortfarande om från början vid varje inläsning ([Serialisering](../serialization.md) beskriver reglerna).

## Innehållstyper [#where-it-works]

En Transform-komponent kan läsas på vilket objekt som helst, men `localPosition` kan bara ändras på objekt inom skriptets eget innehåll. För ett världsskript gäller det objekt i världens scen, och för ett propskript objekt under propen. Om en Transform-komponent från annat innehåll, exempelvis en annan spelares prop eller en avatar, dras till `Target` kastas ett undantag vid det första skrivförsöket. Undantaget anger att målet inte tillhör skriptets eget innehåll och felet visas i spelloggen. `Mathf.Sin` och vektorberäkningarna körs inuti skriptet och fungerar överallt, medan `Time.time` fungerar i världar och props. På en avatar kastar `Time.time` och anropen till Transform-komponenten undantag i den aktuella spelbuilden ([WASM-exempel för avatarer](avatar/index.md)).

Varje klient kör en egen kopia av skriptet, så rörelsen synkroniseras inte mellan spelarna. Varje klient startar sinuskurvan när innehållet läses in lokalt, så två spelare kan se objektet i olika faser av rörelsen. I en värld spelar det oftast ingen roll. Om det behövs kan fasen styras av ett gemensamt värde som skickas via [nätverket](../networking.md).

## Testning [#test-it]

Använd Build & Test i CCK:s byggverktyg och kontrollera att objektet rör sig. Om knappar har kopplats till skriptet återgår objektet till startpositionen med Stop och börjar röra sig igen med Play.

## Anpassningar av skriptet [#things-to-try]

Sätt `axis` till `new Vector3(1f, 0f, 1f)` för diagonal rörelse, eller byt ut skrivningen till `target.localPosition` mot en rotation med `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Med attributet `[Range(0.1f, 5f)]` på `frequencyHz` visas ett reglage i Inspector (det påverkar bara redigeraren, `[Header]` och `[Tooltip]` fungerar också, men `[Min]` och `[TextArea]` gör att bygget misslyckas i den aktuella CCK-modulen). Genom att koppla `SetAmplitude(float)` till ett reglage i gränssnittet kan rörelsen justeras medan skriptet körs.
