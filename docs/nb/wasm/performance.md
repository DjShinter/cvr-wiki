---
title: Ytelse
description: "Hold WASM-skript i CVR raske med færre kall mellom gjest og vert. Gjenbruk verdier fra verten og unngå minnetildeling for hvert bilde."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Når WASM-skript i CVR går tregt, skyldes det som regel kall mellom gjest og vert, fordi bindingskoden må klargjøre data for overføring ved hvert Unity- eller CVR-kall. Arbeid i gjesten (`Mathf`, `Vector3` og LINQ over samlinger i gjesten) koster lite til sammenligning. Ta derfor vare på verdier du har hentet, bruk API-er som samler flere operasjoner i ett kall der de finnes, og unngå minnetildeling i kode som kjører for hvert bilde.

## Kostnaden ved vertskall [#the-interop-cost-model]

Et kall fra skriptet til et Unity- eller CVR-API følger i grove trekk denne rekkefølgen.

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

Tiden det tar å gjøre et kall til verten og få svaret tilbake, trekkes i sin helhet fra VM-ens beregningsbudsjett. For propper og avatarer er grensen 50 ms per kall og 50 ms per sekund, mens verdener får opptil 200 ms per kall og 200 ms per sekund. Hvis skriptet bruker budsjettet raskere enn det fylles opp, tømmes potten, og hvert kall begrenses til minstebudsjettet på 2 ms eller 10 ms. Se [Grenser](limits.md#compute-budget) for detaljene.

## Gjenbruk av verdier fra verten [#cache-what-you-fetched]

Å lese en egenskap på nytt hver gang verdien trengs, koster et helt vertskall per avlesning. Les heller verdien én gang, og ta vare på den i en lokal variabel som du kan bruke flere ganger.

### Unødvendige kall [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Gjenbruk av referansen [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Behold hver verdi så lenge den kan brukes om igjen.

| Tidspunkt | Verdier som kan gjenbrukes |
|-------|---------------|
| Én gang i Start | Referanser til komponenter som skriptet eier (`Rigidbody`, `Animator`, `TextMeshProUGUI`), `transform` på skriptets eget rotobjekt og startposisjonen. |
| Én gang per hendelse | Midlertidige referanser som bare trengs i den aktuelle hendelsesbehandleren, for eksempel colliderens `gameObject` eller håndtaket til en spillers avatar. |
| Utenfor Update | Unngå å gjenta oppslag som `GameObject.Find` for hvert bilde. |

## Flere operasjoner i ett kall [#use-batched-apis]

Det koster mindre å overføre alle dataene i ett kall enn å gjøre et eget kall mellom gjest og vert for hver enkelt verdi.

| I stedet for | Bruk |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Flere kall til `Material.SetFloat` / `SetColor` / `SetVector` | Opprett én `MaterialPropertyBlock` og ta den i bruk med ett kall til `Renderer.SetPropertyBlock` |
| Lesing eller skriving av ett element om gangen i en stor tabell | Ett samlet kall til `ReadBlock` / `WriteBlock` med en `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | Les `a.position` én gang og lagre verdien i en lokal variabel av typen `Vector3` |

Slå opp i [API-referansen](/wasm/api/) om det finnes et kall som kan lese eller skrive flere verdier samlet, før du bruker egenskaper som bare gir tilgang til én verdi om gangen.

## Beregninger i gjesten [#push-computation-into-the-guest]

Ren C#-kode for beregninger, strengbehandling, sortering, parsing og LINQ over samlinger i gjesten kjører i sin helhet i WASM-modulen. Den gjør ingen vertskall og kjører like raskt som AOT-kompilert .NET-kode. Les inn verdiene du trenger én gang, bearbeid dem i gjesten og skriv resultatet tilbake i ett kall.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Varianten nedenfor gjør derimot et eget vertskall for hver koordinat.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Minnetildeling for hvert bilde [#watch-per-frame-allocations]

Skriptet tildeler minne hver gang det bruker `new T[]`, interpolerer en `string` eller kaller LINQ-metoden `.ToArray()`. Siden minneoppryddingen kjører på gjestens eneste tråd, kan en omfattende opprydding føre til at epokefristen utløper før kallet er ferdig.

### Unødvendige minnetildelinger i `Update` / `FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| Kode | Kostnad |
|------|------|
| `$"{a} / {b}"` | Hver strenginterpolering krever en minnetildeling. Begrens derfor oppdateringen av HUD til rundt 10 Hz. Se [04: Rundeløp med tidtaking](examples/04-racing-system.md). |
| `list.ToArray()` / `list.ToList()` | Hvert kall tildeler minne. |
| `new` på en referansetype | Tildeler minne når objektet opprettes. Bruk helst strukturer, som er verdityper. |
| Funksjoner som fanger opp lokale variabler (`() => localVar`) | Tildeler minne når lukningen opprettes. |

Hvis koden trenger en arbeidsbuffer for hvert bilde, oppretter du bufferen én gang og lar skriptkomponenten beholde den mellom kallene.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Kostnaden ved hendelsesabonnement [#dont-subscribe-what-you-dont-need]

Byggeverktøyet skanner skriptet og setter et bitflagg for hvert navn på en hendelsesmetode som det finner. Verten sender den tilsvarende hendelsen til VM-en for hvert flagg som er satt. Hvis du definerer `OnPlayerTriggerEnter(Player)` på en skriptkomponent som ikke bruker triggere, sender verten likevel en hendelse hver gang en spiller går inn i et triggervolum under innholdets rotobjekt. Selv en tom hendelsesmetode eller en som er blitt til overs, koster tid når verten sender hendelsen. Fjern derfor hendelsesmetoder du ikke bruker.

## Avlesning i riktig oppdateringsfase [#sample-at-the-right-phase]

| Fase | Brukes til |
|-------|---------|
| `PostLateUpdate` | Les spillerens endelige positur etter at Avatar IK og Network IK har kjørt. I `Update` og `LateUpdate` er posituren ennå ikke ferdig beregnet. |
| `FixedUpdate` | Oppgaver som styres av fysikken. I CVR varierer `Time.fixedDeltaTime` med skjermens oppdateringsfrekvens (fra 30 Hz til 144 Hz), så 50 Hz er ingen fast verdi for hvor ofte fasen kjører. |
| `Update` | Visuelle oppdateringer, behandling av inndata og reaksjoner som er uavhengige av fysikken. |

Med 20 enkle skriptkomponenter som gjør to vertskall hver i `Update` ved 60 Hz, blir det 2400 vertskall per sekund, en uproblematisk belastning. Med 200 komponenter og 20 vertskall i hver `Update` ved samme frekvens stiger tallet til 240 000 kall per sekund, noe som gir et målbart utslag.

## Ytelsesmåling [#profiling]

Siden gjesten foreløpig ikke har et eget verktøy for ytelsesmåling, må du måle kjøretiden indirekte. Les `Time.realtimeSinceStartup` før og etter kodeblokken. Hver avlesning krever ett vertskall, som tar ubetydelig tid sammenlignet med det du måler. Du kan også måle tidsforskjeller innenfor ett kall med `System.Diagnostics.Stopwatch`, som fungerer i gjesten fordi den leser WASI-klokken (`clock_time_get`, definert i `WasmStubs`). Bruk `Debug.Log` sparsomt under målingen, siden også logging krever et vertskall.

## Eksempel fra CVR-teamet [#worked-example-official-pattern]

Dette mønsteret er hentet fra CVR-teamets egen veiledning.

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

Når koden slår opp Transform-komponenten én gang og skriver posisjon og rotasjon samlet, trengs det fire vertskall. Med separate oppslag og skrivinger ville koden gjort minst seks kall og vært tyngre å lese.

## Se også [#related]

[Grenser](limits.md) beskriver beregningsbudsjettet og hva som får et skript til å nå grensen. [Livssyklusen til skript](runtime-lifecycle.md) viser hvor i livssyklusen verten sender hendelser. I [Hendelser](events.md) finner du hendelser som utløses etter en fase, og rekkefølgen de kjøres i.
