---
title: "03: Tidsstyret animation"
description: Et script, der bevæger en transform frem og tilbage langs en indstillelig akse og kan styres med offentlige metoder under kørsel.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Scriptet bevæger en `Transform` frem og tilbage efter en sinuskurve omkring dens udgangsposition. Det egner sig til svævende gribbare objekter, platforme, der hæver og sænker sig, og lignende bevægelser, der kører af sig selv. Amplitude, frekvens og akse indstilles i Inspector, og `Play`, `Stop`, `SetAmplitude` og `SetFrequency` er metoder med `[ExternallyVisible]`, som du kan kalde fra knapper i brugerfladen, en `CVR Interactable` eller andre scripts. Scriptet fungerer i en verden eller på en prop.

## Sceneopsætning [#scene-setup]

1. Tilføj komponenten `TimedAnimator` til et GameObject i din verden eller prop.
2. Lad `Target` stå tomt for at bevæge det pågældende GameObject, eller træk en anden transform fra samme verden eller prop ind i feltet.
3. Indstil `Axis`, `Amplitude` (meter) og `Frequency Hz`, og fjern markeringen i `Auto Start`, hvis en knap skal starte bevægelsen.
4. Knyt eventuelt knapper til `Play` og `Stop` i deres On Click ()-lister som i [02: Kliktæller](02-click-counter.md).

## Kode [#code]

Scriptet kører i en verden eller på en prop.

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

Du kan også hente scriptet som [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

Med feltet `cachedAxis` undgår scriptet at normalisere aksen for hvert billede. `axis` forbliver et offentligt felt, så du kan justere det i Inspector, men en ændring træder først i kraft ved næste kald til `Play()`.

## Udgangspositionen i `originLocalPosition` [#why-store-originlocalposition]

Uden feltet ville animationen bevæge sig omkring `(0,0,0)` i lokale koordinater i stedet for omkring den position, hvor du placerede objektet i editoren. Ved at gemme udgangspositionen i `Start` bevarer scriptet din placering. Attributten `[WasmSerialized]` betyder kun, at feltets værdi fra buildet gemmes. Scriptet starter forfra ved hver indlæsning (se reglerne under [Serialisering](../serialization.md)).

## Understøttede indholdstyper [#where-it-works]

Scriptet kan læse en transform på et hvilket som helst objekt, men kan kun skrive til `localPosition` på objekter i dit eget indhold. For et verdensscript gælder det objekter i verdenens scene, og for et propscript gælder det objekter under proppen. Hvis du trækker en transform fra andet indhold, f.eks. en anden spillers prop eller en avatar, til `Target`, udløser den første skrivning en undtagelse med en besked om, at målet ikke er dit eget indhold. Fejlen vises i spillets log. `Mathf.Sin` og vektorberegningerne kører i selve scriptet og fungerer overalt, mens `Time.time` fungerer i verdener og på props. På en avatar udløser `Time.time` og kald til transformen undtagelser i det aktuelle spilbuild ([Eksempler på avatarscripts](avatar/index.md)).

Hver klient kører sin egen kopi af scriptet, så bevægelsen er ikke synkroniseret mellem spillerne. Sinusbevægelsen starter, når indholdet indlæses på den enkelte klient, så to spillere kan se objektet på forskellige punkter i bevægelsen. I en verden er det normalt i orden. Hvis det har betydning, kan du styre fasen ud fra en fælles værdi sendt via [Netværk](../networking.md).

## Afprøvning [#test-it]

Brug Build & Test i CCK's buildpanel, og se objektet bevæge sig. Hvis du har tilknyttet knapper, kan du trykke på Stop for at sende objektet tilbage til udgangspositionen og på Play for at starte bevægelsen igen.

## Forslag til afprøvning [#things-to-try]

Sæt `axis` til `new Vector3(1f, 0f, 1f)` for at bevæge objektet diagonalt, eller erstat tildelingen til `target.localPosition` med en rotation ved hjælp af `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Med `[Range(0.1f, 5f)]` på `frequencyHz` får du en skyder i Inspector (attributten påvirker kun editoren, og `[Header]` og `[Tooltip]` fungerer også, mens `[Min]` og `[TextArea]` får buildet til at mislykkes i det aktuelle CCK-modul). Knyt `SetAmplitude(float)` til en skyder i brugerfladen for at justere bevægelsen under kørsel.
