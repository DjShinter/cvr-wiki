---
title: Ytelse
description: "Hold WASM-skript i ChilloutVR raske: kostnad ved kall til spillet, mellomlagring, samling av kall, unngå minnetildeling per bilde og mål ytelsen."
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

Vanlig C#-kode i skriptet kjører raskt. Det som tar tid, er kall fra skriptet til Unity eller CVR. Mye av ytelsesarbeidet består derfor i å ta vare på verdier du har hentet, bruke kall som utfører flere operasjoner samtidig, og unngå minnetildeling i kode som kjører for hvert bilde. Alt dette belaster tidsbudsjettet som er beskrevet under [Grenser](limits.md#compute-budget).

## Kostnaden ved kall til spillet [#what-a-call-into-the-game-costs]

Skriptet kjører i sin egen sandkasse. Hver gang skriptet bruker et medlem i Unity eller CVR, også ved lesing av en egenskap som `transform.position`, kopieres argumentene ut av sandkassen. Spillet kontrollerer tilgangen til objektet, utfører Unity-kallet og kopierer resultatet tilbake. Beregninger med `Vector3`, `Quaternion` og `Mathf`, arbeid med strenger og samlinger og LINQ over skriptets egne data foregår i skriptet uten denne overføringen.

Et prop- eller avatarskript får høyst 50 ms per kall og omtrent 50 ms per sekund, mens et verdensskript får 200 ms per kall og omtrent 200 ms per sekund. Hvis skriptet bruker mer tid enn dette, tømmes tidsbudsjettet, og hvert kall får bare 2 ms (10 ms i en verden) til budsjettet fylles opp igjen.

## Mellomlagring av verdier [#cache-what-you-fetched]

Hver gang skriptet leser en egenskap fra spillet, påløper kostnaden for et nytt kall. Les verdien én gang inn i en lokal variabel og gjenbruk den.

### Lite effektivt [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Effektivt [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Ta vare på verdiene så lenge det er hensiktsmessig.

| Tidspunkt | Verdier å ta vare på |
|-------|---------------|
| Én gang i `Start` | Komponenter skriptet bruker (`Rigidbody`, `Animator`, `TextMeshProUGUI`), `transform` på skriptets eget objekt og verdier som ikke endres. |
| Én gang per hendelse | Verdier hendelsesbehandleren trenger flere ganger, for eksempel en colliders `gameObject` eller en spillers avatar. |
| Aldri for hvert bilde | Oppslag med `GameObject.Find` og `GetComponent`. Gjør oppslagene én gang og ta vare på resultatet. |

Mellomlagrede Unity-objekter kan bli ødelagt mens skriptet kjører. Kontroller dem med `== null` (eller `IsDestroyed()`) før bruk, og oppdater referanser som kan endre seg, for eksempel `Camera.main` når en spiller bytter mellom skrivebordsmodus og VR.

## Flere operasjoner i ett kall [#use-calls-that-do-more-at-once]

Ett kall med alle dataene koster mindre enn flere separate kall til spillet.

| I stedet for | Bruk |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | Les `a.position` én gang inn i en lokal `Vector3`. |
| Endring av `mesh.vertices[i]` i en løkke (hver lesing av `mesh.vertices` kopierer hele tabellen) | Behold en egen `Vector3[]` eller `List<Vector3>`, endre den i skriptet og send den til `mesh.SetVertices(...)` én gang. |
| `renderer.material.SetFloat(...)` på mange gjengivelseskomponenter (hver bruk av `.material` lager en kopi av materialet) | Ta vare på en `MaterialPropertyBlock`, sett verdiene i den og bruk den med `renderer.SetPropertyBlock(block)`. |

## Beregninger i skriptet [#push-the-work-into-your-script]

Beregninger, strengbehandling, sortering, tolking av data og LINQ over egne samlinger foregår i skriptet. Les verdiene du trenger én gang, utfør arbeidet og skriv resultatet tilbake én gang.

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

Sammenlign med varianten som henter hver delverdi fra spillet.

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Minnetildeling i kode som kjører for hvert bilde [#keep-allocations-out-of-per-frame-code]

Hver `new T[]`, sammenslåing av strenger eller strenginterpolering og hvert LINQ-kall til `.ToArray()` tildeler minne. Minneoppryddingen kjører i skriptet på samme tråd, og omfattende minneopprydding kan føre til at et kall overskrider tidsgrensen. Minne som skriptet har lagt beslag på, frigis først når innholdet lastes ut.

| Kode i `Update` eller `FixedUpdate` | Kostnad |
|------|------|
| `$"{a} / {b}"` | Tildeler minne til en streng. Oppdater teksten noen ganger i sekundet i stedet for hvert bilde (se [04: Racingsystem](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Tildeler minne til en ny samling. |
| `new` av en klasse | Tildeler minne. Bruk helst strukturer for kortlivede verdier. |
| Lambdaer som fanger opp lokale variabler (`() => localVar`) | Tildeler minne til en lukning hver gang. |

Hvis skriptet trenger arbeidsminne for hvert bilde, tildeler du minne til bufferen én gang og beholder den i skriptkomponenten. Bufferen er en del av tilstanden under kjøring og trenger derfor ingen `[WasmSerialized]`.

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Kall som skjer for hvert bilde [#what-runs-every-frame-anyway]

Så lenge innholdet har minst én aktivert skriptkomponent, kaller spillet `Update`, `PostUpdate`, `LateUpdate` og `PostLateUpdate` for hvert bilde, og `FixedUpdate` og `PostFixedUpdate` for hvert fysikksteg. Ved hvert kall går spillet gjennom alle aktiverte skriptkomponenter i innholdet, uansett om de definerer metoden. Kostnaden per komponent er liten, men merkbar med flere hundre komponenter. Deaktiver derfor skriptkomponenter (eller objektene deres) som ikke har arbeid å utføre, og samle koden som kjører for hvert bilde, i noen få komponenter.

Andre hendelser kjøres bare for skriptkomponenter som definerer dem. Det gjelder kollisjons- og triggerhendelser (Stay-variantene for hvert fysikksteg så lenge noe er i kontakt), `OnWillRenderObject` og `OnRenderObject` for hvert kamera som gjengir objektet, samt spiller- og prophendelser. Selv en tom `OnTriggerStay` eller `OnCollisionStay` kalles for hvert fysikksteg. Slett hendelsesmetoder du ikke bruker.

## Riktig fase for avlesing [#sample-at-the-right-phase]

| Fase | Bruksområde |
|-------|---------|
| `PostLateUpdate` | Avlesing av spillerens endelige positur, etter avatar-IK og nettverks-IK. `Update` og `LateUpdate` leser posituren før disse kjører. |
| `FixedUpdate` | Fysikkarbeid. Fysikkfrekvensen følger hver spillers oppdateringsfrekvens (30 til 144 steg per sekund), så bruk `Time.fixedDeltaTime` fremfor å anta 50 Hz. |
| `Update` | Visuelle oppdateringer, inndata og annet arbeid utenom fysikken. |

Som en pekepinn gir 20 enkle skriptkomponenter med `Update` ved 60 Hz og to kall til spillet hver, 2400 kall per sekund. Det går fint. Med 200 skriptkomponenter med `Update` og 20 kall hver blir det 240 000 kall per sekund, noe som gir et målbart utslag.

## Ytelsesmåling [#measuring]

Det finnes ikke noe verktøy for ytelsesmåling av skript, så bruk tidsmåling i koden. Lesing av `Time.realtimeSinceStartup` før og etter en kodeblokk koster ett kall per avlesing, noe som er ubetydelig sammenlignet med arbeidet som måles. `System.Diagnostics.Stopwatch` fungerer også i skriptet og krever ingen kall til Unity. Begrens bruken av `Debug.Log` under målingen, siden hver logglinje også innebærer et kall, og spillet må skrive den til `Player.log`.

Mål i spillet med Build & Test og Enable Debugging slått av på `CCKWasmProjectDescriptor`. CCKs testmodus i Unity bygger alltid en Debug-modul, og det samme skjer med Enable Debugging. En Debug-modul er ikke optimalisert og registrerer ekstra informasjon rundt hver instruksjon for å kunne rapportere feil. Den kjører derfor tregere enn modulen du laster opp.

## Eksempel [#worked-example]

Dette mønsteret kommer fra CVR-teamets egne råd.

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

Her blir det seks kall, mens den enklere varianten med `transform.position = Camera.current.transform.position;` etterfulgt av samme linje for `rotation` gir ti. Koden blir også lettere å lese.

## Relatert [#related]

[Grenser](limits.md) beskriver beregningsbudsjettet og hva som skjer når et kall overskrider grensen. [Livssyklusen til skript](runtime-lifecycle.md) viser når de enkelte hendelsene kjøres, og [Hendelser](events.md) dekker hendelser etter en fase og kjørerekkefølgen.
