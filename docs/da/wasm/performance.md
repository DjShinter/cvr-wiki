---
title: Ydeevne
description: "Hold dine CVR WASM-scripts hurtige ved at lave færre kald på tværs af VM-grænsen, genbruge de værdier, du læser, og undgå allokeringer for hvert billede."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Den største omkostning i et CVR WASM-script er som regel kald på tværs af grænsen mellem gæst og vært. Ved hvert Unity- eller CVR-kald konverterer og overfører bindingskoden data mellem de to sider. Beregninger i gæsten (`Mathf`, `Vector3`, LINQ over samlinger i gæsten) koster til sammenligning meget lidt. Gem derfor de værdier, du henter, brug API-kald, der kan håndtere flere værdier på én gang, og hold allokeringer ude af kode, der kører for hvert billede.

## Hvad koster et kald mellem gæst og vært?

Hvert kald til et Unity- eller CVR-API fra dit script følger omtrent dette forløb.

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

Hver rundtur koster tid, og hele turen tæller med i VM'ens beregningsbudget. For props og avatarer er budgettet højst 50 ms pr. kald og 50 ms pr. sekund. For verdener er det 200 ms pr. kald og 200 ms pr. sekund. Hvis scriptet bruger tid hurtigere, end puljen fyldes op, tømmes puljen. Derefter får hvert kald kun minimumsbudgettet (2 ms eller 10 ms). Se [Grænser](limits.md#compute-budget) for detaljerne.

## Gem de værdier, du henter

Hvis du læser en egenskab fra værten, hver gang du bruger den, betaler du for hele rundturen hver gang. Læs værdien én gang, gem den i en lokal variabel, og genbrug den.

### Mindre effektivt

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Mere effektivt

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Genbrug værdierne, så længe de stadig gælder.

| Hvornår | Hvad du kan gemme |
|-------|---------------|
| Én gang i Start | Referencer til komponenter, som scriptet ejer (`Rigidbody`, `Animator`, `TextMeshProUGUI`), dets eget rodobjekts `transform` og startpositionen. |
| Én gang pr. hændelse | Midlertidige referencer, som kun bruges til at håndtere den enkelte hændelse, f.eks. colliderens `gameObject` eller referencen til en spillers avatar. |
| Aldrig i Update | Undgå opslag som `GameObject.Find` for hvert billede. |

## Saml arbejdet i færre API-kald

Ét kald med alle data koster mindre end flere kald med hver sin værdi, fordi hvert kald skal krydse grænsen mellem gæst og vært.

| I stedet for | Brug |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Gentagne kald til `Material.SetFloat` / `SetColor` / `SetVector` | Byg én `MaterialPropertyBlock`, og anvend den én gang med `Renderer.SetPropertyBlock` |
| Læsning eller skrivning af hvert element for sig i et stort array | Ét kald til `ReadBlock` / `WriteBlock` med en `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | Læs `a.position` én gang ind i en lokal `Vector3` |

Se i [API-referencen](/wasm/api/), om du kan hente eller skrive flere værdier på én gang, før du tilgår dem enkeltvis.

## Lav beregningerne i gæsten

Ren C#-kode til beregninger, strengbehandling, sortering, parsing og LINQ over samlinger i gæsten kører helt inde i WASM-modulet. Det kræver ingen værtskald og kører lige så hurtigt som AOT-kompileret .NET. Læs de værdier, du har brug for, én gang, udfør arbejdet i gæsten, og skriv resultatet tilbage én gang.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Sammenlign med denne udgave, som går tilbage til værten for hver komponent.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Hold øje med allokeringer for hvert billede

Hvert `new T[]`, hver interpolering af en `string` og hvert LINQ-kald til `.ToArray()` allokerer hukommelse. Garbage collectoren kører på gæstens eneste tråd. Hvis den bruger lang tid på at rydde op, kan kaldet ramme epokefristen.

### Allokeringer, du bør undgå i `Update` / `FixedUpdate`

| Kode | Omkostning |
|------|------|
| `$"{a} / {b}"` | Strenginterpolering allokerer hukommelse. Begræns opdateringer af HUD'en til ca. 10 Hz (se [04: Løb med omgange](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Allokerer hukommelse. |
| `new` med en referencetype | Allokerer hukommelse. Brug helst structs, som er værdityper. |
| Closures, der indfanger lokale variabler (`() => localVar`) | Allokerer en closure-instans. |

Hvis du skal bruge midlertidig plads for hvert billede, så allokér bufferen én gang, og behold den på scriptkomponenten.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Abonnér kun på hændelser, du bruger

Under build sættes et bitflag for hvert hændelsesmetodenavn, som scanneren finder. Hver sat bit får værten til at sende den tilsvarende hændelse til din VM. Hvis du definerer `OnPlayerTriggerEnter(Player)` på en scriptkomponent, der ikke arbejder med triggere, betaler du stadig for at få hændelsen sendt, hver gang en spiller går ind i en trigger under indholdets rodobjekt. Tomme og ubrugte hændelsesmetoder koster tid under kørsel. Slet dem, du ikke bruger.

## Læs værdier i den rigtige fase

| Fase | Brug den til |
|-------|---------|
| `PostLateUpdate` | Aflæsning af spillerens endelige positur (efter Avatar IK og Network IK). Undgå at læse posituren i `Update` eller `LateUpdate`. |
| `FixedUpdate` | Arbejde styret af fysikken. I CVR følger `Time.fixedDeltaTime` skærmens opdateringsfrekvens (30 Hz til 144 Hz), så regn ikke med 50 Hz. |
| `Update` | Visuelle opdateringer, input og reaktioner, der er uafhængige af fysikken. |

Hvis 20 simple scriptkomponenter hver foretager to værtskald i `Update` ved 60 Hz, bliver det til 2400 værtskald pr. sekund, hvilket normalt er uproblematisk. Med 200 scriptkomponenter og 20 værtskald hver i `Update` bliver det til 240 000 værtskald pr. sekund, og det kan måles.

## Profilering

Gæsten har endnu intet profileringsværktøj, så du måler køretiden indirekte. Det koster ét værtskald at læse `Time.realtimeSinceStartup` før kodeblokken og ét efter. Det er i praksis meget lidt sammenlignet med det, du måler. `System.Diagnostics.Stopwatch` virker også i gæsten til at måle tid inden for ét kald, fordi den læser WASI-uret (`clock_time_get`, defineret i `WasmStubs`). Brug `Debug.Log` sparsomt under profilering, da logning også er et værtskald.

## Eksempel fra CVR-teamet

CVR-teamet anbefaler denne fremgangsmåde.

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

Det giver fire værtskald, hvor en direkte løsning ville kræve seks eller flere. Koden er også lettere at læse.

## Se også

[Grænser](limits.md) beskriver beregningsbudgettet, og hvornår det overskrides. [Kørselsforløb](runtime-lifecycle.md) viser, hvor hændelserne sendes til gæsten. [Hændelser](events.md) gennemgår hændelser efter en opdateringsfase og kørselsrækkefølgen.
