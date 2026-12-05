---
title: Prestaties
description: "Houd CVR WASM-scripts snel door minder vaak de VM-grens over te gaan, opgehaalde waarden opnieuw te gebruiken en geheugentoewijzingen per frame te vermijden."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

De meeste vertraging in een CVR WASM-script ontstaat tussen de gast en de host. Bij elke aanroep naar Unity of CVR zet de bindingslaag de gegevens om. Rekenen in de gastmodule (`Mathf`, `Vector3`, LINQ op collecties in de gast) kost in vergelijking weinig. Bewaar daarom wat je al hebt opgehaald, gebruik waar mogelijk API's die meerdere bewerkingen in één aanroep combineren en vermijd geheugentoewijzingen per frame.

## Wat kost een hostaanroep?

Elke aanroep van een Unity- of CVR-API doorloopt ongeveer deze stappen:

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

Elke keer dat je naar de host gaat en terugkomt, telt de hele bewerking mee voor het rekenbudget van de VM. Voor props en avatars is dat maximaal 50 ms per aanroep en 50 ms per seconde. Voor werelden is dat 200 ms per aanroep en 200 ms per seconde. Gebruikt een script meer tijd dan er bijkomt, dan raakt de tijdreserve op en geldt alleen nog het minimumbudget per aanroep (2 ms of 10 ms). De details staan in [Limieten](limits.md#compute-budget).

## Bewaar wat je hebt opgehaald

Als je een eigenschap bij elk gebruik opnieuw uitleest, gaat elke leesbewerking via de host. Lees de waarde één keer uit en hergebruik die lokale variabele.

### Onnodig veel hostaanroepen

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Met minder hostaanroepen

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Bewaar een opgehaalde waarde zolang die bruikbaar blijft:

| Wanneer | Wat je bewaart |
|-------|---------------|
| Eenmaal per Start | Referenties naar componenten waar het script zelf over gaat (`Rigidbody`, `Animator`, `TextMeshProUGUI`), de `transform` van het eigen hoofdobject en de beginpositie. |
| Eenmaal per gebeurtenis | Tijdelijke referenties voor die ene afhandeling, zoals het `gameObject` van de collider of de handle van de avatar van een speler. |
| Nooit in Update | Zoekopdrachten zoals `GameObject.Find` die anders elk frame opnieuw zouden draaien. |

## Combineer bewerkingen in één aanroep

Eén aanroep met alle gegevens kost minder dan meerdere losse aanroepen die elk de VM-grens oversteken.

| Losse aanroepen | Gecombineerde aanroep |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Herhaaldelijk `Material.SetFloat` / `SetColor` / `SetVector` | Maak één `MaterialPropertyBlock` en pas het eenmaal toe met `Renderer.SetPropertyBlock`. |
| Elk element van een grote array afzonderlijk lezen of schrijven | Eén aanroep van `ReadBlock` / `WriteBlock` met een `Span<T>`. |
| `a.position.x`, `a.position.y`, `a.position.z` | Lees `a.position` eenmaal uit in een lokale `Vector3`. |

Kijk in de [API-naslag](/wasm/api/) of je meerdere eigenschappen tegelijk kunt lezen of schrijven.

## Reken in de gastmodule

Gewone C#-bewerkingen zoals rekenen, tekenreeksen bewerken, sorteren, parsen en LINQ op collecties in de gast draaien volledig in de WASM-module, zonder hostaanroep. Ze zijn even snel als in AOT-gecompileerde .NET-code. Lees de benodigde waarden eenmaal uit, voer de bewerking in de gastmodule uit en schrijf het resultaat eenmaal terug:

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

In deze versie roept elk onderdeel de host opnieuw aan:

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Let op geheugentoewijzingen per frame

Elke `new T[]`, interpolatie van een `string` of LINQ-aanroep van `.ToArray()` wijst geheugen toe. De garbage collector draait op de enige thread van de gastmodule. Een grote opruimronde kan ervoor zorgen dat een aanroep de epochdeadline bereikt.

### Geheugentoewijzingen om te vermijden in `Update` / `FixedUpdate`

| Code | Kosten |
|------|------|
| `$"{a} / {b}"` | Tekenreeksinterpolatie wijst geheugen toe. Beperk HUD-updates tot zo'n 10 Hz (zie [04: Racesysteem](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Wijst geheugen toe. |
| `new` bij een referentietype | Wijst geheugen toe. Gebruik bij voorkeur structs die waardetypen zijn. |
| Closures die lokale variabelen vastleggen (`() => localVar`) | Maakt een closure-instantie aan. |

Als je elk frame tijdelijke werkruimte nodig hebt, wijs dan één keer een buffer toe en bewaar die op de behaviour:

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Luister alleen naar gebeurtenissen die je gebruikt

Tijdens de build wordt voor elke herkende gebeurtenismethode een bitvlag gezet. Voor elke ingeschakelde bit stuurt de host de bijbehorende gebeurtenis door naar je VM. Definieer je `OnPlayerTriggerEnter(Player)` op een behaviour die niets met triggers doet, dan kost dat toch een aanroep telkens wanneer een speler een trigger in je content betreedt. Ook lege of achtergebleven gebeurtenismethoden kosten tijd tijdens het uitvoeren. Verwijder daarom de methoden die je niet gebruikt.

## Lees waarden uit in de juiste fase

| Fase | Gebruik |
|-------|---------|
| `PostLateUpdate` | De uiteindelijke houding van een speler uitlezen (na Avatar IK en Network IK). Doe dit buiten `Update` en `LateUpdate`. |
| `FixedUpdate` | Bewerkingen die van de fysicasimulatie afhangen. In CVR schaalt `Time.fixedDeltaTime` mee met de verversingsfrequentie (30 Hz tot 144 Hz). Ga dus niet uit van 50 Hz. |
| `Update` | Beeld bijwerken, invoer verwerken en reageren op zaken buiten de fysicasimulatie. |

Twintig eenvoudige `Update`-behaviours op 60 Hz met twee hostaanroepen per stuk komen samen op 2400 hostaanroepen per seconde. Dat kan prima. Tweehonderd `Update`-behaviours met twintig hostaanroepen per stuk komen op 240 000 hostaanroepen per seconde. Dat verschil kun je meten.

## Profilen

Er is nog geen profiler voor de gastmodule, dus meet je de looptijd indirect. Lees `Time.realtimeSinceStartup` vóór en na een blok code. Elke leesbewerking kost één hostaanroep, wat meestal verwaarloosbaar is ten opzichte van wat je meet. Ook `System.Diagnostics.Stopwatch` werkt in de gastmodule om binnen één aanroep verstreken tijd te meten. Die gebruikt de WASI-klok (`clock_time_get`, gedefinieerd in `WasmStubs`). Gebruik `Debug.Log` tijdens het meten met mate, want ook loggen kost een hostaanroep.

## Uitgewerkt voorbeeld van het CVR-team

Dit voorbeeld komt uit de richtlijnen van het CVR-team:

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

Zo kom je op vier hostaanroepen waar een rechtstreekse uitwerking er zes of meer zou doen. De code leest ook makkelijker.

## Zie ook

In [Limieten](limits.md) lees je hoe het rekenbudget werkt en wanneer je het overschrijdt. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) laat zien waar gebeurtenissen worden doorgegeven. [Gebeurtenissen](events.md) behandelt gebeurtenissen na een updatefase en de uitvoeringsvolgorde.
