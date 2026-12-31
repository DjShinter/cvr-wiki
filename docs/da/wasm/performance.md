---
title: Ydeevne
description: "Tidsforbrug ved kald fra WASM-scripts til CVR, genbrug af aflæste værdier, samlede kald, allokeringer, hændelser med tidsforbrug pr. billede og måling af ydeevnen."
tags: [wasm, performance]
sourceHash: "2e989ce0f2f9"
---

Ren C#-kode i scriptet kører hurtigt. Det tager tid, hver gang scriptet kalder Unity eller CVR. Gem derfor de hentede værdier, brug kald, der håndterer flere værdier på én gang, og undgå allokeringer i kode, der kører for hvert billede. Alt tidsforbruget tæller med i det beregningsbudget, der er beskrevet under [Grænser](limits.md#compute-budget).

## Tidsforbrug ved kald til spillet [#what-a-call-into-the-game-costs]

Scriptet kører i sin egen sandbox. Ved hvert kald til et medlem i Unity eller CVR, også ved læsning af en egenskab som `transform.position`, kopierer spillet argumenterne ud af sandboxen, kontrollerer scriptets adgang til objektet, udfører det egentlige Unity-kald og kopierer resultatet tilbage. Beregninger med `Vector3`, `Quaternion` og `Mathf`, strengbehandling, samlinger og LINQ over scriptets egne data foregår i selve scriptet og kræver ingen kald til spillet.

Et prop- eller avatarscript har højst 50 ms pr. kald og ca. 50 ms pr. sekund til rådighed. Et verdensscript har 200 ms pr. kald og ca. 200 ms pr. sekund. Hvis et script bruger mere tid, end det får tilført, tømmes tidspuljen, og scriptet begrænses til 2 ms (10 ms i en verden) pr. kald, indtil puljen er fyldt op igen.

## Genbrug af aflæste værdier [#cache-what-you-fetched]

Hver læsning af en egenskab i spillet kræver et nyt kald. Læs egenskaben én gang, og genbrug værdien fra en lokal variabel.

### Gentagne opslag [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Genbrug af reference [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Behold de hentede værdier så længe som muligt inden for deres gyldighedsområde.

| Tidspunkt | Værdier, der kan gemmes |
|-------|---------------|
| Én gang i `Start` | Komponenter, som scriptet bruger (`Rigidbody`, `Animator`, `TextMeshProUGUI`), værdien af `transform` for scriptets eget objekt og værdier, der ikke ændres. |
| Én gang pr. hændelse | Værdier, som hændelsesmetoden bruger flere gange, f.eks. en colliders `gameObject` eller en spillers avatar. |
| Aldrig pr. billede | Opslag med `GameObject.Find` og `GetComponent`. Udfør dem én gang, og gem resultatet. |

Unity-objekter, som scriptet har gemt referencer til, kan blive destrueret. Kontrollér dem med `== null` (eller `IsDestroyed()`) før brug, og opdatér referencer, der kan ændre sig, f.eks. `Camera.main`, når en spiller skifter mellem skrivebordstilstand og VR.

## Samlede API-kald [#use-calls-that-do-more-at-once]

Et kald, der overfører alle data på én gang, tager kortere tid end flere separate kald til spillet.

| Separate kald | Samlet kald |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | Læs `a.position` én gang, og gem værdien i en lokal variabel af typen `Vector3`. |
| Ændring af `mesh.vertices[i]` i en løkke (hver læsning af `mesh.vertices` kopierer hele arrayet) | Behold dit eget `Vector3[]` eller `List<Vector3>`, redigér det i scriptet, og overfør det til `mesh.SetVertices(...)` én gang. |
| `renderer.material.SetFloat(...)` på mange renderere (hver læsning af `.material` opretter en kopi af materialet) | Behold en `MaterialPropertyBlock`, angiv værdierne, og anvend den med `renderer.SetPropertyBlock(block)`. |

## Beregninger i scriptet [#push-the-work-into-your-script]

Beregninger, strengbehandling, sortering, parsing og LINQ over scriptets egne samlinger foregår i selve scriptet. Læs de nødvendige værdier én gang, behandl dem, og skriv resultatet tilbage med ét kald.

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

Sammenlign med varianten, der læser hver vektorkomponent direkte fra spillet.

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Undgå allokeringer pr. billede [#keep-allocations-out-of-per-frame-code]

Hvert `new T[]`, hver strengsammenkædning eller strenginterpolation og hvert LINQ-kald til `.ToArray()` allokerer hukommelse. Garbage collectoren kører i scriptet på den samme tråd, og en omfattende oprydning i hukommelsen kan få et kald til at overskride sin tidsgrænse. Den hukommelse, scriptet har udvidet sig til at bruge, frigives først, når indholdet ikke længere er indlæst.

| Kode i `Update` eller `FixedUpdate` | Omkostning |
|------|------|
| `$"{a} / {b}"` | Allokerer en streng. Opdatér tekst et par gange i sekundet frem for ved hvert billede (se [04: Løb med omgange](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Allokerer en ny samling. |
| `new` med en klasse | Allokerer hukommelse. Brug helst structs til kortlivede værdier. |
| Lambdaudtryk, der indfanger lokale variabler (`() => localVar`) | Allokerer en closure hver gang. |

Hvis scriptet har brug for en arbejdsbuffer ved hvert billede, så allokér den én gang, og behold den på scriptkomponenten. Den bruges kun til tilstand under kørsel og kræver derfor ingen `[WasmSerialized]`.

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Hændelser, der kører automatisk [#what-runs-every-frame-anyway]

Så længe indholdet har mindst én aktiveret scriptkomponent, kalder spillet `Update`, `PostUpdate`, `LateUpdate` og `PostLateUpdate` ved hvert billede og `FixedUpdate` og `PostFixedUpdate` ved hvert fysiktrin. Ved hvert af disse kald gennemgår spillet alle aktiverede scriptkomponenter i indholdet, uanset om de har den pågældende metode. Omkostningen pr. komponent er lille, men den vokser, når der er flere hundrede. Deaktivér derfor scriptkomponenter (eller deres objekter), når de ikke har noget at udføre, og saml logik, der kører ved hvert billede, i få scriptkomponenter.

Andre hændelser kører kun på scriptkomponenter, der har en metode til dem. Det gælder kollisioner og triggere (Stay-varianterne ved hvert fysiktrin, så længe noget rører objektet), `OnWillRenderObject` og `OnRenderObject` for hvert kamera, der renderer objektet, samt spiller- og prophændelser. En tom `OnTriggerStay` eller `OnCollisionStay` bliver stadig kaldt ved hvert fysiktrin. Slet derfor hændelsesmetoder, du ikke bruger.

## Valg af opdateringsfase [#sample-at-the-right-phase]

| Fase | Anvendelse |
|-------|---------|
| `PostLateUpdate` | Aflæsning af spillerens endelige positur efter avatar-IK og netværks-IK. `Update` og `LateUpdate` aflæser den, før disse er kørt. |
| `FixedUpdate` | Fysik. Fysikkens frekvens følger den enkelte spillers opdateringsfrekvens (30 til 144 trin pr. sekund), så brug `Time.fixedDeltaTime` frem for at antage 50 Hz. |
| `Update` | Visuelle effekter, input og andet arbejde uden for fysikken. |

20 enkle scriptkomponenter med `Update`, der kører ved 60 Hz og hver foretager to kald til spillet, giver 2400 kald pr. sekund. Det er uproblematisk. 200 scriptkomponenter med `Update`, der hver foretager 20 kald, når op på 240 000 kald pr. sekund, hvor tidsforbruget kan måles.

## Måling af tidsforbruget [#measuring]

Der findes intet profileringsværktøj til scripts, så brug tidsmålinger. En læsning af `Time.realtimeSinceStartup` i hver ende af en kodeblok koster ét kald pr. læsning, hvilket er ubetydeligt i forhold til den kode, der måles. `System.Diagnostics.Stopwatch` virker også inde i scriptet og kræver ingen kald til Unity. Begræns brugen af `Debug.Log` under målingen, da hver loglinje også kræver et kald, og spillet skal skrive den til `Player.log`.

Mål i spillet med Build & Test og med Enable Debugging slået fra på `CCKWasmProjectDescriptor`. CCK's testtilstand i Unity bygger altid et Debug-modul, og det gør Enable Debugging også. Et Debug-modul er uoptimeret og udfører ekstra arbejde omkring hver enkelt instruktion for at kunne rapportere fejl. Det kører derfor langsommere end det modul, du uploader.

## Eksempel [#worked-example]

Følgende fremgangsmåde stammer fra CVR-teamets egen vejledning.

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

Det giver seks kald, hvor den simple variant, `transform.position = Camera.current.transform.position;` efterfulgt af den tilsvarende linje for `rotation`, giver ti. Koden er også lettere at læse.

## Relaterede sider [#related]

[Grænser](limits.md) beskriver beregningsbudgettet og følgerne af at overskride det, [Kørselsforløb](runtime-lifecycle.md) viser, hvornår hver hændelse kører, og [Hændelser](events.md) beskriver hændelser efter opdateringsfaserne og kørselsrækkefølgen.
