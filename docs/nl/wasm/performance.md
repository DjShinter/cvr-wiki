---
title: Prestaties
description: "Beperk hostaanroepen in CVR WASM-scripts, hergebruik opgehaalde waarden en vermijd geheugentoewijzingen per frame."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

De meeste vertraging in een CVR WASM-script ontstaat bij de overgang tussen gastmodule en host, omdat elke aanroep van Unity of CVR via de bindingslaag loopt, die de gegevens omzet. Rekenen in de gastmodule (`Mathf`, `Vector3`, LINQ-bewerkingen op lokale collecties) kost in vergelijking weinig. Bewaar daarom opgehaalde waarden voor hergebruik, kies waar mogelijk een API die meerdere bewerkingen bundelt en vermijd geheugentoewijzingen in code die elk frame draait.

## Kosten van hostaanroepen [#the-interop-cost-model]

Een aanroep van een Unity- of CVR-API verloopt in grote lijnen als volgt.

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

De volledige tijd die een aanroep naar de host en terug kost, telt mee voor het rekenbudget van de VM. Bij props en avatars geldt een maximum van 50 ms per aanroep en 50 ms per seconde, tegenover 200 ms per aanroep en 200 ms per seconde bij werelden. Verbruikt een script sneller tijd dan de VM het budget aanvult, dan raakt de tijdreserve uitgeput en blijft alleen het minimumbudget per aanroep over (2 ms of 10 ms). De precieze regels staan onder [Limieten](limits.md#compute-budget).

## Hergebruik van opgehaalde waarden [#cache-what-you-fetched]

Een eigenschap bij elk gebruik opnieuw uitlezen kost telkens een aanroep naar de host en terug. Sla de waarde na de eerste leesbewerking op in een lokale variabele en gebruik die opnieuw.

### Herhaalde hostaanroepen [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Hergebruik van de Transform [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Bewaar een opgehaalde waarde zolang die geldig en bruikbaar is.

| Moment | Te bewaren waarden |
|-------|---------------|
| Eenmaal per Start | Referenties naar de eigen componenten van het script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), de `transform` van het eigen hoofdobject en de beginpositie. |
| Eenmaal per gebeurtenis | Referenties die alleen voor de afhandeling van die gebeurtenis nodig zijn, zoals het `gameObject` van de collider of de handle van de avatar van een speler. |
| Nooit in Update | Voer zoekopdrachten zoals `GameObject.Find` buiten Update uit, zodat ze niet elk frame opnieuw draaien. |

## Gebundelde API-aanroepen [#use-batched-apis]

Eén aanroep met alle gegevens kost minder dan een reeks aanroepen voor afzonderlijke waarden, omdat de gegevens maar één keer de grens tussen gastmodule en host over hoeven.

| Afzonderlijke bewerkingen | Gebundelde bewerking |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Herhaalde aanroepen van `Material.SetFloat`, `SetColor` of `SetVector` | Maak één `MaterialPropertyBlock` aan en pas dat in één keer toe met `Renderer.SetPropertyBlock`. |
| Afzonderlijke elementen van een grote array lezen of schrijven | Lees of schrijf een heel blok met één aanroep van `ReadBlock` of `WriteBlock` en geef een `Span<T>` mee. |
| `a.position.x`, `a.position.y`, `a.position.z` | Lees `a.position` eenmaal uit en sla de waarde op in een lokale `Vector3`. |

Raadpleeg eerst de [API-naslag](/wasm/api/) om te zien of er een aanroep is die de afzonderlijke bewerkingen combineert.

## Berekeningen in de gastmodule [#push-computation-into-the-guest]

Rekenen, tekenreeksen bewerken, sorteren, parsen en LINQ-bewerkingen op collecties in de gastmodule zijn gewone C#-bewerkingen. Ze draaien volledig binnen de WASM-module, zonder een enkele hostaanroep, en zijn even snel als AOT-gecompileerde .NET-code. Lees de benodigde waarden één keer uit, voer de bewerking uit in de gastmodule en schrijf het resultaat één keer terug.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

In de volgende uitwerking gaat het script voor elke component van de vector opnieuw naar de host.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Geheugentoewijzingen per frame [#watch-per-frame-allocations]

Bij `new T[]`, interpolatie van een `string` en een LINQ-aanroep van `.ToArray()` is telkens een geheugentoewijzing nodig. Omdat de garbage collector op de enige thread van de gastmodule draait, kan een lange opruimronde ertoe leiden dat een aanroep de epochdeadline bereikt.

### Te vermijden geheugentoewijzingen in `Update` en `FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| Code | Kosten |
|------|------|
| `$"{a} / {b}"` | Interpolatie van de tekenreeks wijst geheugen toe. Beperk HUD-updates tot ongeveer 10 Hz (zie [04: Racesysteem voor meerdere rondes](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Beide aanroepen wijzen geheugen toe. |
| `new` bij een referentietype | Deze bewerking wijst geheugen toe. Gebruik bij voorkeur structs, die waardetypen zijn. |
| Closures die lokale variabelen vastleggen (`() => localVar`) | De bewerking maakt een instantie van de closure aan. |

Is er elk frame tijdelijke werkruimte nodig, wijs dan één keer een buffer toe en bewaar die in de scriptinstantie.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Selectie van gebeurtenismethoden [#dont-subscribe-what-you-dont-need]

Tijdens de build wordt voor elke gevonden naam van een gebeurtenismethode een bitvlag gezet. Voor elke ingestelde vlag stuurt de host de bijbehorende gebeurtenis door naar de VM. Als een scriptinstantie `OnPlayerTriggerEnter(Player)` definieert, doet de host telkens een aanroep wanneer een speler een trigger onder het hoofdobject van de content betreedt, zelfs als het script niets met triggers doet. Ook lege of achtergebleven gebeurtenismethoden kosten dus tijd tijdens het uitvoeren. Verwijder ongebruikte methoden.

## Bewerkingen per updatefase [#sample-at-the-right-phase]

| Fase | Toepassing |
|-------|---------|
| `PostLateUpdate` | Lees de uiteindelijke pose van een speler uit na Avatar IK en Network IK. Gebruik daarvoor deze fase en vermijd `Update` en `LateUpdate`. |
| `FixedUpdate` | Voer bewerkingen uit die van de fysicasimulatie afhangen. CVR stemt `Time.fixedDeltaTime` af op de verversingsfrequentie van het scherm (30 tot 144 Hz), dus ga niet uit van 50 Hz. |
| `Update` | Werk de weergave bij, verwerk invoer en reageer op wijzigingen buiten de fysicasimulatie. |

Twintig eenvoudige scriptinstanties die `Update` op 60 Hz uitvoeren met telkens twee hostaanroepen, komen samen op 2400 hostaanroepen per seconde. Dat levert doorgaans geen prestatieproblemen op, terwijl tweehonderd scriptinstanties met elk twintig hostaanroepen per `Update` op 240 000 hostaanroepen per seconde uitkomen, met een meetbaar effect.

## Prestatiemeting [#profiling]

De gastmodule heeft nog geen profiler, dus zijn indirecte metingen nodig. Lees `Time.realtimeSinceStartup` vóór en na het te meten codeblok. Dat kost één hostaanroep per leesbewerking, wat verwaarloosbaar is ten opzichte van de gemeten looptijd. Voor tijdsmetingen binnen één aanroep werkt ook `System.Diagnostics.Stopwatch` in de gastmodule, omdat die de WASI-klok uitleest (`clock_time_get`, gedefinieerd in `WasmStubs`). Beperk tijdens het meten het gebruik van `Debug.Log`, want ook loggen kost een hostaanroep.

## Uitgewerkt voorbeeld van het CVR-team [#worked-example-official-pattern]

Het onderstaande voorbeeld komt uit de richtlijnen van het CVR-team.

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

Door de Transform eenmaal op te zoeken en positie en rotatie samen in te stellen, volstaan vier hostaanroepen. Een rechtstreekse uitwerking zou er zes of meer vergen en is bovendien minder leesbaar.

## Verwante onderwerpen [#related]

[Limieten](limits.md) beschrijft het rekenbudget en legt uit wanneer een aanroep het overschrijdt. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) laat zien op welk moment de host gebeurtenissen doorgeeft. [Gebeurtenissen](events.md) behandelt de gebeurtenissen na een updatefase en de uitvoeringsvolgorde.
