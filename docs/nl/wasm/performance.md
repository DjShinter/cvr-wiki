---
title: Prestaties
description: "Houd CVR WASM-scripts snel met inzicht in de kosten van aanroepen naar het spel, hergebruik van waarden, gebundelde aanroepen, geheugentoewijzingen buiten code die elk frame draait, de kosten van gebeurtenissen per frame en prestatiemeting."
tags: [wasm, performance]
sourceHash: "2e989ce0f2f9"
---

Gewone C#-code binnen een script is snel. Elke aanroep vanuit het script naar Unity of CVR kost tijd. De meeste aanbevelingen op deze pagina komen daarom neer op drie gewoonten: hergebruik opgehaalde waarden, bundel bewerkingen in één aanroep en vermijd geheugentoewijzingen in code die elk frame draait. Alle uitvoeringstijd telt mee voor de tijdreserve die staat beschreven onder [Limieten](limits.md#compute-budget).

## Kosten van aanroepen naar het spel [#what-a-call-into-the-game-costs]

Het script draait in een eigen sandbox. Elke aanroep van een API-element van Unity of CVR verlaat die sandbox, ook het uitlezen van een eigenschap als `transform.position`. Het spel kopieert de argumenten, controleert of het script toegang heeft tot het object, voert de Unity-aanroep uit en kopieert het resultaat terug. Rekenen met `Vector3`, `Quaternion` en `Mathf`, bewerkingen op tekenreeksen en collecties en het gebruik van LINQ op eigen gegevens gebeuren volledig binnen het script.

Een prop- of avatarscript krijgt maximaal 50 ms per aanroep en ongeveer 50 ms per seconde. Voor een wereldscript is dat 200 ms per aanroep en ongeveer 200 ms per seconde. Als een script sneller tijd verbruikt, raakt de tijdreserve uitgeput en blijft er tot de aanvulling slechts 2 ms per aanroep over (10 ms in een wereld).

## Hergebruik van opgehaalde waarden [#cache-what-you-fetched]

Elke keer dat het script een eigenschap uit het spel uitleest, kost dat opnieuw een aanroep. Lees de waarde één keer uit, bewaar die in een lokale variabele en gebruik die opnieuw.

### Inefficiënt [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Efficiënt [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Bewaar waarden zo lang als zinvol is.

| Moment | Te bewaren waarden |
|-------|---------------|
| Eenmaal in `Start` | Componenten die het script gebruikt (`Rigidbody`, `Animator`, `TextMeshProUGUI`), de `transform` van het eigen object en waarden die niet veranderen. |
| Eenmaal per gebeurtenis | Waarden die de afhandelingsfunctie meerdere keren nodig heeft, zoals het `gameObject` van een collider of de avatar van een speler. |
| Nooit per frame | Zoekopdrachten met `GameObject.Find` en `GetComponent`. Voer deze één keer uit en bewaar het resultaat. |

Unity-objecten waarvan een referentie bewaard blijft, kunnen intussen worden vernietigd. Controleer ze vóór gebruik met `== null` (of `IsDestroyed()`) en haal veranderlijke referenties opnieuw op, zoals `Camera.main` wanneer een speler tussen desktopmodus en VR wisselt.

## Gebundelde aanroepen [#use-calls-that-do-more-at-once]

Een enkele aanroep die alle gegevens overdraagt, kost minder tijd dan meerdere afzonderlijke aanroepen naar het spel.

| In plaats van | Gebruik |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | Lees `a.position` één keer uit in een lokale `Vector3`. |
| `mesh.vertices[i]` wijzigen in een lus (elke leesbewerking van `mesh.vertices` kopieert de hele array) | Bewaar een eigen `Vector3[]` of `List<Vector3>`, wijzig die in het script en geef die één keer mee aan `mesh.SetVertices(...)`. |
| `renderer.material.SetFloat(...)` bij veel renderers (elke aanroep van `.material` maakt een kopie van het materiaal) | Bewaar een `MaterialPropertyBlock`, stel de waarden ervan in en pas het toe met `renderer.SetPropertyBlock(block)`. |

## Bewerking van gegevens binnen het script [#push-the-work-into-your-script]

Berekeningen, bewerkingen op tekenreeksen, sorteren, parsen en LINQ op eigen collecties gebeuren volledig binnen het script. Lees de benodigde waarden één keer uit, voer de bewerkingen uit en schrijf het resultaat één keer terug.

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

Ter vergelijking volgt de versie die voor elke component opnieuw een aanroep naar het spel doet.

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Geheugentoewijzingen buiten de framecode [#keep-allocations-out-of-per-frame-code]

Elke `new T[]`, samenvoeging of interpolatie van tekenreeksen en LINQ-aanroep van `.ToArray()` wijst geheugen toe. De garbage collector draait binnen het script op dezelfde thread, omdat het script maar één thread gebruikt. Bij het vrijmaken van veel geheugen kan een aanroep de tijdslimiet overschrijden. Het extra geheugen dat het script in gebruik heeft genomen, wordt pas teruggegeven als de content niet meer geladen is.

| Code in `Update` of `FixedUpdate` | Kosten |
|------|------|
| `$"{a} / {b}"` | Wijst geheugen toe voor een tekenreeks. Werk tekst enkele keren per seconde bij in plaats van elk frame (zie [04: Racesysteem voor meerdere rondes](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Wijst geheugen toe voor een nieuwe collectie. |
| `new` bij een klasse | Wijst geheugen toe. Gebruik bij voorkeur structs voor kortstondig gebruikte waarden. |
| Lambda's die lokale variabelen vastleggen (`() => localVar`) | Wijzen telkens geheugen toe voor een closure. |

Wijs voor tijdelijke gegevens die elk frame nodig zijn eenmaal geheugen toe voor een buffer en bewaar die in de scriptinstantie. De buffer behoort tot de toestand tijdens het uitvoeren en vereist dus geen `[WasmSerialized]`.

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Gebeurtenissen met vaste uitvoeringskosten per frame [#what-runs-every-frame-anyway]

Zolang er in de content minstens één actieve scriptinstantie is, roept het spel elk frame `Update`, `PostUpdate`, `LateUpdate` en `PostLateUpdate` aan, en bij elke simulatiestap `FixedUpdate` en `PostFixedUpdate`. Bij elk van die aanroepen doorloopt het spel alle actieve scriptinstanties in de content, ook als de betreffende methode ontbreekt. De kosten per scriptinstantie zijn gering, maar lopen op bij honderden instanties. Schakel daarom scriptinstanties (of hun objecten) uit wanneer ze niets te doen hebben en bundel logica die elk frame draait in een beperkt aantal scriptinstanties.

Andere gebeurtenissen worden alleen afgehandeld door scriptinstanties die de bijbehorende methode definiëren. Dat geldt voor botsingen en triggers (de Stay-varianten bij elke simulatiestap zolang er contact is), `OnWillRenderObject` en `OnRenderObject` voor elke camera die het object rendert, en gebeurtenissen voor spelers en props. Ook een achtergebleven lege `OnTriggerStay` of `OnCollisionStay` wordt bij elke simulatiestap aangeroepen. Verwijder daarom ongebruikte gebeurtenismethoden.

## Bewerkingen per updatefase [#sample-at-the-right-phase]

| Fase | Toepassing |
|-------|---------|
| `PostLateUpdate` | De definitieve pose van een speler uitlezen na avatar-IK en netwerk-IK. Bij `Update` en `LateUpdate` zijn die nog niet uitgevoerd. |
| `FixedUpdate` | Fysicabewerkingen. De frequentie van de fysicasimulatie volgt de verversingsfrequentie van elke speler (30 tot 144 stappen per seconde). Gebruik daarom `Time.fixedDeltaTime` in plaats van uit te gaan van 50 Hz. |
| `Update` | Weergave, invoer en andere bewerkingen buiten de fysicasimulatie. |

Ter illustratie doen 20 eenvoudige scriptinstanties met `Update` bij 60 Hz en twee aanroepen naar het spel per instantie 2400 aanroepen per seconde. Dat is goed haalbaar. Tweehonderd scriptinstanties met `Update` en elk 20 aanroepen komen uit op 240 000 aanroepen per seconde, wat meetbare gevolgen heeft voor de prestaties.

## Prestatiemeting [#measuring]

Er is geen profiler voor scripts, dus gebruik timers om de uitvoeringstijd te meten. Het uitlezen van `Time.realtimeSinceStartup` aan het begin en einde van een codeblok kost één aanroep per leesbewerking, verwaarloosbaar ten opzichte van de gemeten uitvoeringstijd. Ook `System.Diagnostics.Stopwatch` werkt binnen het script en vereist geen aanroep naar Unity. Gebruik tijdens de meting zo min mogelijk `Debug.Log`, omdat elke logregel ook een aanroep kost en het spel die naar `Player.log` moet schrijven.

Meet in het spel via Build & Test, met Enable Debugging uitgeschakeld op de `CCKWasmProjectDescriptor`. De testmodus van de CCK in Unity bouwt altijd een Debug-module, net als Enable Debugging. Een Debug-module is niet geoptimaliseerd en houdt bij elke instructie extra gegevens bij voor foutmeldingen. Die module loopt daardoor trager dan de geüploade versie.

## Uitgewerkt voorbeeld [#worked-example]

Dit voorbeeld komt uit de aanbevelingen van het CVR-team zelf.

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

Dit kost zes aanroepen. De eenvoudige aanpak met `transform.position = Camera.current.transform.position;` gevolgd door dezelfde regel voor `rotation` kost er tien. Bovendien is de gebundelde versie beter leesbaar.

## Verwante onderwerpen [#related]

[Limieten](limits.md) beschrijft het rekenbudget en wat er gebeurt bij een overschrijding. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) laat zien wanneer elke gebeurtenis plaatsvindt, en [Gebeurtenissen](events.md) behandelt gebeurtenissen na een updatefase en de uitvoeringsvolgorde.
