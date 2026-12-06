---
title: Prestanda
description: "Snabbare WASM-skript i CVR genom färre värdanrop, cachning av hämtade värden och kod utan minnesallokeringar i varje bildruta."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

I ett WASM-skript för CVR går ofta mest tid åt till anrop mellan modulen och värden, eftersom bindningskoden behöver överföra data vid varje anrop till Unity eller CVR. Beräkningar i modulen (`Mathf`, `Vector3` och LINQ över modulens egna samlingar) tar betydligt mindre tid. Skriptet kan därför vinna tid på att cacha hämtade värden, använda API-anrop som hanterar flera värden när sådana finns och hålla minnesallokeringar utanför koden som körs varje bildruta.

## Kostnaden för värdanrop [#the-interop-cost-model]

Ett anrop från skriptet till Unity eller CVR går i regel genom följande steg.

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

Hela tiden för ett anrop tur och retur räknas av från VM:ens beräkningsbudget. För props och avatarer är gränsen 50 ms per anrop och 50 ms per sekund, medan världar får upp till 200 ms per anrop och 200 ms per sekund. Om skriptet förbrukar tid snabbare än tidspotten fylls på töms potten, och därefter får skriptet bara minimitiden per anrop (2 ms eller 10 ms). Beräkningsbudgeten beskrivs närmare i [Begränsningar](limits.md#compute-budget).

## Cachning av hämtade värden [#cache-what-you-fetched]

Varje läsning av en egenskap hos värden innebär ett anrop tur och retur. Genom att spara värdet i en lokal variabel kan skriptet använda det flera gånger efter en enda avläsning.

### Upprepade läsningar [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Återanvändning av referensen [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Det lönar sig att cacha ett värde så länge skriptet kan återanvända det.

| Tidpunkt | Värden att cacha |
|-------|---------------|
| En gång i Start | Referenser till komponenter som skriptet äger (`Rigidbody`, `Animator`, `TextMeshProUGUI`), `transform` på skriptets rotobjekt och startpositionen. |
| En gång per händelse | Referenser som behövs tillfälligt i den aktuella händelsehanteraren, som colliderns `gameObject` eller ett handtag till en spelares avatar. |
| Utanför Update | Sökresultat från exempelvis `GameObject.Find`, så att skriptet inte behöver upprepa sökningen varje bildruta. |

## Samlade anrop för flera värden [#use-batched-apis]

Det går snabbare att överföra alla värden i ett anrop än att passera gränsen mellan modulen och värden en gång per värde.

| Flera anrop | Samlat anrop |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Upprepade anrop till `Material.SetFloat` / `SetColor` / `SetVector` | Ett `MaterialPropertyBlock` som byggs en gång och tillämpas med ett enda anrop till `Renderer.SetPropertyBlock`. |
| Läsning eller skrivning av enskilda element i en stor array | En enda läsning eller skrivning med `ReadBlock` / `WriteBlock` och en `Span<T>`. |
| `a.position.x`, `a.position.y`, `a.position.z` | En enda avläsning av `a.position`, med resultatet sparat i en lokal `Vector3`. |

[API-referensen](/wasm/api/) visar om det finns ett samlat anrop för de egenskaper som ska läsas eller skrivas.

## Beräkningar i modulen [#push-computation-into-the-guest]

Beräkningar, strängbearbetning, sortering, parsning och LINQ över modulens egna samlingar är exempel på ren C#-kod som körs helt i WASM-modulen, utan värdanrop och med samma prestanda som AOT-kompilerad .NET. Skriptet kan därför läsa de värden som behövs en gång, bearbeta dem i modulen och skriva tillbaka resultatet en gång.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

I följande variant gör skriptet ett separat värdanrop för varje komponent i vektorn som läses av.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Minnesallokeringar per bildruta [#watch-per-frame-allocations]

Minnesallokering sker varje gång skriptet skapar en array med `new T[]`, interpolerar en `string` eller anropar LINQ-metoden `.ToArray()`. Eftersom skräpinsamlingen körs på modulens enda tråd kan en omfattande insamling göra att anropet når epokens tidsgräns.

### Minnesallokeringar att undvika i `Update` / `FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| Kod | Kostnad |
|------|------|
| `$"{a} / {b}"` | Stränginterpolering allokerar minne, så HUD-uppdateringar bör begränsas till ungefär 10 Hz (se [04: Tävlingssystem med varvräkning](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Varje anrop allokerar minne. |
| `new` med en referenstyp | Allokerar minne. Om en struktur kan användas är den att föredra eftersom den är en värdetyp. |
| Slutningar som fångar lokala variabler (`() => localVar`) | Minne allokeras för en instans av slutningen. |

Om skriptet behöver tillfälligt minne varje bildruta räcker det att allokera bufferten en gång och behålla den i skriptkomponenten.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Händelsemetoder och kostnad vid körning [#dont-subscribe-what-you-dont-need]

När CCK går igenom skriptets metodnamn under byggprocessen sätter det en bitflagga för varje händelsemetod det hittar, och för varje satt flagga skickar värden motsvarande händelser till VM:en. Om en skriptkomponent innehåller `OnPlayerTriggerEnter(Player)` skickar värden händelsen varje gång en spelare går in i någon av utlösarna under innehållets rotobjekt, även om komponenten inte har med utlösare att göra. Tomma eller överblivna händelsemetoder är enkla att lämna kvar, men bör tas bort eftersom utskicken tar tid vid körning.

## Avläsning i uppdateringsloopens faser [#sample-at-the-right-phase]

| Fas | Användning |
|-------|---------|
| `PostLateUpdate` | Avläsning av spelarens slutliga pose efter Avatar IK och Network IK. I `Update` och `LateUpdate` är det för tidigt att läsa av den. |
| `FixedUpdate` | Uppgifter som styrs av fysiksimuleringen. I CVR anpassas `Time.fixedDeltaTime` efter skärmens uppdateringsfrekvens (30 till 144 Hz), så skriptet kan inte utgå från 50 Hz. |
| `Update` | Visuella uppdateringar, hantering av insignaler och reaktioner som är oberoende av fysiksimuleringen. |

Vid 60 Hz ger 20 enkla skriptkomponenter med två värdanrop var i `Update` sammanlagt 2400 värdanrop per sekund, vilket går bra med god marginal. Med 200 skriptkomponenter som gör 20 värdanrop var i `Update` blir det däremot 240 000 anrop per sekund, och då blir prestandakostnaden mätbar.

## Profilering [#profiling]

Eftersom modulen ännu saknar ett eget profileringsverktyg får körtiden mätas indirekt, exempelvis genom att läsa av `Time.realtimeSinceStartup` före och efter ett kodblock. Varje avläsning kräver ett värdanrop, men den kostnaden är försumbar jämfört med den kod som mäts. Det går också att mäta tid inom ett enskilt anrop med `System.Diagnostics.Stopwatch` i modulen, eftersom den läser WASI-klockan (`clock_time_get`, som definieras i `WasmStubs`). Vid profilering bör `Debug.Log` användas sparsamt eftersom även loggning kräver ett värdanrop.

## Exempel från CVR-teamet [#worked-example-official-pattern]

CVR-teamet visar hur referensen kan hämtas en gång och båda värdena skrivas i ett anrop.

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

Exemplet kommer ned till fyra värdanrop, jämfört med sex eller fler om referensen hämtas på nytt för varje värde och värdena skrivs var för sig. Koden blir också lättare att läsa.

## Vidare läsning [#related]

[Begränsningar](limits.md) beskriver hur stor beräkningsbudgeten är och när den överskrids. [Modulens livscykel](runtime-lifecycle.md) visar var i livscykeln värden skickar händelser till modulen, och [Händelser](events.md) går igenom vilka händelser som utlöses efter en uppdateringsfas och i vilken ordning de körs.
