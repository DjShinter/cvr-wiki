---
title: Ydeevne
description: "Hurtigere WASM-scripts i CVR med færre værtskald, genbrug af aflæste værdier og kode uden allokeringer pr. billede."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Et WASM-script i CVR bruger som regel mest tid på kald mellem gæst og vært, fordi bindingskoden skal konvertere og overføre data ved hvert Unity- eller CVR-kald. Arbejdet i selve gæsten, f.eks. beregninger med `Mathf` og `Vector3` eller LINQ-opslag i gæstens egne samlinger, tager til sammenligning kort tid. Gem derfor de værdier, scriptet har hentet, brug API-kald, der tager flere værdier på én gang, hvor de findes, og undgå allokeringer i den kode, der kører for hvert billede.

## Omkostninger ved værtskald [#the-interop-cost-model]

Når scriptet kalder et Unity- eller CVR-API, ser forløbet omtrent sådan ud.

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

Hele forløbet fra gæst til vært og tilbage tæller med i VM'ens beregningsbudget. For props og avatarer er grænsen 50 ms pr. kald og 50 ms pr. sekund, mens den for verdener er 200 ms pr. kald og 200 ms pr. sekund. Hvis scriptet bruger mere tid, end det får tilført, tømmes tidspuljen, så hvert kald kun får minimumsbudgettet (2 ms eller 10 ms). De nærmere regler står under [Grænser](limits.md#compute-budget).

## Genbrug af aflæste værdier [#cache-what-you-fetched]

Hver ny læsning af en egenskab på værten udløser hele kaldet frem og tilbage. Læs værdien én gang, og gem den i en lokal variabel, så den kan genbruges.

### Separate opslag og skrivninger [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Genbrug af reference og samlet skrivning [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Behold værdierne i cachen, så længe de stadig er gyldige.

| Tidspunkt | Værdier, der kan gemmes |
|-------|---------------|
| Én gang i Start | Referencer til scriptets egne komponenter (`Rigidbody`, `Animator`, `TextMeshProUGUI`), værdien af `transform` for scriptets eget rodobjekt og startpositionen. |
| Én gang pr. hændelse | Referencer, som hændelsesmetoden kun skal bruge til den aktuelle hændelse, f.eks. colliderens `gameObject` eller en reference til en spillers avatar. |
| Aldrig i Update | Undgå at gentage opslag som `GameObject.Find` for hvert billede. |

## Samlede API-kald [#use-batched-apis]

Når et API-kald kan overføre alle værdier på én gang, krydser scriptet kun grænsen mellem gæst og vært én gang. Det tager mindre tid end et særskilt kald for hver værdi.

| Enkeltvise læsninger og skrivninger | Samlet læsning eller skrivning |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Kald til `Material.SetFloat` / `SetColor` / `SetVector` for hver værdi | Saml værdierne i én `MaterialPropertyBlock`, og anvend den med ét kald til `Renderer.SetPropertyBlock` |
| Læsning eller skrivning element for element i et stort array | Læs eller skriv hele blokken med ét kald til `ReadBlock` / `WriteBlock` og et `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | Gem værdien af `a.position` i en lokal variabel af typen `Vector3` efter første læsning |

Inden du læser eller skriver egenskaberne enkeltvis, så se i [API-referencen](/wasm/api/), om der findes et kald, der kan håndtere flere på én gang.

## Beregninger i gæsten [#push-computation-into-the-guest]

Ren C#-kode til beregninger, strengbehandling, sortering, parsing og LINQ over gæstens egne samlinger kører lige så hurtigt som AOT-kompileret .NET, fordi hele arbejdet foregår i WASM-modulet uden værtskald. Læs de nødvendige værdier én gang, behandl dem i gæsten, og skriv resultatet tilbage med ét kald.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

I den næste udgave skal scriptet tilbage til værten for hver komponent i vektoren.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Allokeringer pr. billede [#watch-per-frame-allocations]

Udtryk med `new T[]`, interpolering af en `string` og LINQ-kald til `.ToArray()` allokerer hukommelse hver gang. Da garbage collectoren kører på gæstens eneste tråd, kan en omfattende oprydning få et kald til at ramme epokefristen.

### Allokeringer, der bør undgås i `Update` / `FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| Kode | Omkostning |
|------|------|
| `$"{a} / {b}"` | Interpolering af strenge allokerer hukommelse, så begræns opdateringer af HUD'en til ca. 10 Hz (se [04: Løb med omgange](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Begge kald allokerer hukommelse. |
| `new` med en referencetype | Udtrykket allokerer hukommelse, så brug helst værdityper som structs. |
| Closures, der bruger lokale variabler udefra (`() => localVar`) | Der allokeres en instans til closuren. |

Hvis scriptet skal bruge midlertidig plads for hvert billede, så allokér bufferen én gang på scriptkomponenten, hvor den kan genbruges.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Hændelsesmetoder og deres omkostninger [#dont-subscribe-what-you-dont-need]

Når projektet bygges, sætter scanneren et bitflag for hvert navn på en hændelsesmetode, den finder, og hvert flag får værten til at sende den pågældende hændelse til VM'en. Hvis en scriptkomponent definerer `OnPlayerTriggerEnter(Player)`, bruger værten derfor tid på at sende hændelsen, hver gang en spiller går ind i en trigger under indholdets rodobjekt, også selv om scriptkomponenten ikke bruger triggere. Det er hurtigt at tilføje en tom hændelsesmetode og nemt at lade en gammel blive stående, men begge dele koster tid under kørsel. Fjern derfor de hændelsesmetoder, scriptet ikke bruger.

## Valg af opdateringsfase [#sample-at-the-right-phase]

| Fase | Anvendelse |
|-------|---------|
| `PostLateUpdate` | Aflæs spillerens endelige positur, når Avatar IK og Network IK har kørt. Undgå at aflæse den i `Update` eller `LateUpdate`. |
| `FixedUpdate` | Arbejde, der følger fysikken. I CVR tilpasses `Time.fixedDeltaTime` efter skærmens opdateringsfrekvens (30 Hz til 144 Hz), så scriptet kan ikke regne med 50 Hz. |
| `Update` | Visuelle opdateringer, håndtering af input og reaktioner, der ikke afhænger af fysikken. |

Ved 60 Hz foretager 20 enkle scriptkomponenter med to værtskald hver i `Update` tilsammen 2400 værtskald pr. sekund, hvilket normalt er uproblematisk. Med 200 scriptkomponenter og 20 værtskald hver i `Update` stiger tallet til 240 000 værtskald pr. sekund, og det giver en målbar forskel.

## Profilering [#profiling]

Gæsten har endnu intet profileringsværktøj, så køretiden må måles indirekte. En måling af `Time.realtimeSinceStartup` før og efter en kodeblok koster ét værtskald pr. aflæsning, hvilket er ubetydeligt i forhold til den kode, der måles på. `System.Diagnostics.Stopwatch` virker også i gæsten, når du måler den forløbne tid inden for ét kald, fordi den læser WASI-uret (`clock_time_get`, som er defineret i `WasmStubs`). Brug `Debug.Log` sparsomt under profilering, fordi hver logbesked også kræver et værtskald.

## Eksempel fra CVR-teamet [#worked-example-official-pattern]

Eksemplet følger CVR-teamets egen vejledning.

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

Fremgangsmåden gør koden lettere at læse og klarer arbejdet med fire værtskald, hvor en direkte gennemgang af egenskaberne ville kræve mindst seks.

## Relaterede sider [#related]

[Grænser](limits.md) forklarer beregningsbudgettet, og hvad der får et script til at overskride det. [Kørselsforløb](runtime-lifecycle.md) viser, hvor i forløbet værten sender hændelser til gæsten, mens [Hændelser](events.md) gennemgår hændelser efter en opdateringsfase og deres kørselsrækkefølge.
