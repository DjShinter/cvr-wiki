---
title: Ytelse
description: "Hold WASM-skriptene i CVR raske. Gjør færre kall over VM-grensa, ta vare på verdier du har lest, og unngå å tildele minne for hvert bilde."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Det som koster mest i et WASM-skript i CVR, er kall over grensa mellom gjest og vert. Alle Unity- og CVR-kall må gå gjennom bindingskoden, som pakker om argumentene. Beregninger inne i gjesten (`Mathf`, `Vector3`, LINQ over samlinger i gjesten) koster lite i forhold. Ta vare på verdier du har hentet, bruk API-er som samler flere operasjoner i ett kall, og unngå minnetildeling i kode som kjører for hvert bilde.

## Hva vertskall koster

Et kall fra skriptet ditt til et Unity- eller CVR-API går omtrent slik.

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

Hver tur til verten og tilbake trekker fra VM-ens beregningsbudsjett. Rekvisitter og avatarer får opptil 50 ms per kall og 50 ms per sekund. Verdener får opptil 200 ms per kall og 200 ms per sekund. Hvis skriptet bruker tid raskere enn beregningspotten fylles opp, tømmes potten, og hvert kall får bare minstebudsjettet på 2 ms eller 10 ms. Se [Grenser](limits.md#compute-budget) for detaljene.

## Ta vare på verdier du har hentet

Hvis du leser en egenskap fra verten hver gang du bruker den, betaler du for hele vertskallet hver gang. Les egenskapen én gang, og bruk den lokale variabelen om igjen.

### Unødvendige kall

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Færre kall

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Behold verdiene så lenge det gir mening.

| Når | Hva du bør ta vare på |
|-------|---------------|
| Én gang i Start | Referanser til komponenter skriptet eier (`Rigidbody`, `Animator`, `TextMeshProUGUI`), `transform` på eget rotobjekt og startposisjonen. |
| Én gang per hendelse | Midlertidige referanser som bare trengs i den ene hendelsesbehandleren (kollidererens `gameObject` eller håndtaket til en spillers avatar). |
| Unngå i Update | Oppslag som `GameObject.Find` for hvert bilde. |

## Samle flere operasjoner i ett kall

Ett kall med alle verdiene koster mindre enn flere kall som hver må krysse grensa for å hente eller skrive én verdi.

| I stedet for | Bruk |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Gjentatte kall til `Material.SetFloat` / `SetColor` / `SetVector` | Bygg en `MaterialPropertyBlock` én gang, og bruk den i ett kall til `Renderer.SetPropertyBlock` |
| Ett kall per element ved lesing eller skriving av en stor tabell | Ett kall til `ReadBlock` / `WriteBlock` med en `Span<T>` |
| `a.position.x`, `a.position.y`, `a.position.z` | Les `a.position` én gang inn i en lokal `Vector3` |

Slå opp i [API-referansen](/wasm/api/) for å se om du kan hente eller skrive alle verdiene i ett kall.

## Gjør beregningene i gjesten

Ren C#-kode for matematikk, strengbehandling, sortering, parsing og LINQ over samlinger i gjesten kjører helt inne i WASM-modulen, uten vertskall. Den kjører like fort som AOT-kompilert .NET. Les verdiene du trenger én gang, gjør jobben i gjesten, og skriv resultatet tilbake én gang.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

I denne varianten må du innom verten for hver koordinat.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Pass på minnetildeling for hvert bilde

Du tildeler minne hver gang du bruker `new T[]`, interpolerer en `string` eller kaller `.ToArray()` med LINQ. Gjesten har bare én tråd, og minneoppryddingen kjører på den samme tråden. En stor opprydding kan få et kall til å nå epokefristen.

### Minnetildelinger du bør unngå i `Update` / `FixedUpdate`

| Kode | Kostnad |
|------|------|
| `$"{a} / {b}"` | Strenginterpolering tildeler minne. Begrens HUD-oppdateringer til omtrent 10 Hz (se [04: Rundeløp med tidtaking](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Tildeler minne. |
| `new` med en referansetype | Tildeler minne. Bruk helst strukturer som er verdityper. |
| Funksjoner som fanger lokale variabler (`() => localVar`) | Tildeler minne til en lukning. |

Hvis du trenger en arbeidsbuffer for hvert bilde, tildeler du den én gang og beholder den på skriptkomponenten.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Bruk bare hendelsene du trenger

Under bygging settes et bitflagg for hvert hendelsesmetodenavn som blir funnet. For hvert flagg som er satt, sender verten den tilsvarende hendelsen til VM-en din. Definerer du `OnPlayerTriggerEnter(Player)` på en skriptkomponent som ikke trenger triggere, sender verten likevel en hendelse til VM-en hver gang en spiller går inn i en trigger under innholdsrota. Fjern tomme hendelsesmetoder og metoder du ikke lenger bruker. De koster tid hver gang verten sender hendelsen.

## Les verdier i riktig fase

| Fase | Brukes til |
|-------|---------|
| `PostLateUpdate` | Les spillerens endelige positur etter Avatar IK og Network IK. I `Update` og `LateUpdate` er posituren ennå ikke ferdig. |
| `FixedUpdate` | Arbeid som følger fysikken. I CVR følger `Time.fixedDeltaTime` skjermens oppdateringsfrekvens (30 Hz til 144 Hz), så du kan ikke ta 50 Hz for gitt. |
| `Update` | Visuelle oppdateringer, inndata og reaksjoner som ikke styres av fysikken. |

20 enkle skriptkomponenter som kjører `Update` ved 60 Hz med to vertskall hver, gir 2400 vertskall per sekund. Det går fint. Med 200 komponenter og 20 vertskall i hver `Update` får du 240 000 vertskall per sekund. Da kan du måle forskjellen.

## Ytelsesmåling

Foreløpig finnes det ikke noe profileringsverktøy i gjesten, så du må måle kjøretiden indirekte. Les `Time.realtimeSinceStartup` før og etter kodeblokka. Hver avlesning koster ett vertskall, som tar lite tid sammenlignet med det du måler. `System.Diagnostics.Stopwatch` fungerer også i gjesten når du måler tidsforskjeller innenfor ett kall. Den leser WASI-klokka (`clock_time_get`, definert i `WasmStubs`). Bruk `Debug.Log` sparsomt mens du måler, siden logging også er et vertskall.

## Eksempel fra CVR-teamet

CVR-teamet anbefaler dette mønsteret.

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

Her er det fire vertskall. Med separate oppslag og skrivinger ville det blitt minst seks. Koden blir også lettere å lese.

## Se også

[Grenser](limits.md) beskriver beregningsbudsjettet og hva som skjer når du overskrider det. [Livssyklusen til skript](runtime-lifecycle.md) viser hvor hendelsene sendes, og [Hendelser](events.md) dekker hendelser etter en fase og kjørerekkefølgen.
