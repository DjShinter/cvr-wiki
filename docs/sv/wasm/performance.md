---
title: Prestanda
description: "Snabba WASM-skript i ChilloutVR: kostnaden för anrop till spelet, cachning och samlade anrop, undvikande av allokeringar per bildruta och prestandamätning."
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

Vanlig C#-kod i skriptet körs snabbt. Det som tar tid är anrop från skriptet till Unity eller CVR. Därför finns tre viktiga vanor: cacha hämtade värden, använd anrop som utför flera operationer samtidigt och undvik minnesallokeringar i kod som körs varje bildruta. All körtid räknas av från beräkningsbudgeten som beskrivs i [Begränsningar](limits.md#compute-budget).

## Kostnaden för anrop till spelet [#what-a-call-into-the-game-costs]

Skriptet körs i en egen sandlåda. Varje åtkomst till en medlem i Unity eller CVR, även läsning av en egenskap som `transform.position`, går utanför sandlådan. Argumenten kopieras ut, spelet kontrollerar att skriptet får komma åt objektet, utför Unity-anropet och kopierar tillbaka resultatet. Beräkningar med `Vector3`, `Quaternion` och `Mathf`, stränghantering, samlingar och LINQ över skriptets egna data körs helt inuti skriptet.

Ett prop- eller avatarskript får som mest 50 ms per anrop och ungefär 50 ms per sekund. Ett världsskript får 200 ms per anrop och ungefär 200 ms per sekund. Ett skript som förbrukar tid snabbare tömmer sin tidspott och begränsas till 2 ms per anrop (10 ms i en värld) tills potten fylls på.

## Cachning av hämtade värden [#cache-what-you-fetched]

Om en egenskap hämtas från spelet varje gång värdet behövs uppstår kostnaden vid varje läsning. Spara värdet en gång i en lokal variabel och återanvänd det.

### Upprepade läsningar [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Cachade referenser [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Cacha värdena i ett så långlivat omfång som är lämpligt.

| Omfång | Värden att cacha |
|-------|---------------|
| En gång i `Start` | Komponenter som skriptet använder (`Rigidbody`, `Animator`, `TextMeshProUGUI`), det egna objektets `transform` och värden som aldrig ändras. |
| En gång per händelse | Det som händelsehanteraren behöver flera gånger, till exempel en colliders `gameObject` eller en spelares avatar. |
| Aldrig varje bildruta | Sökningar med `GameObject.Find` och `GetComponent`. Gör sökningen en gång och spara resultatet. |

Cachade Unity-objekt kan förstöras under körningen. Kontrollera dem med `== null` (eller `IsDestroyed()`) före användning och uppdatera referenser som kan ändras, exempelvis `Camera.main` när spelaren växlar mellan skrivbordsläge och VR.

## Anrop som utför flera operationer samtidigt [#use-calls-that-do-more-at-once]

Ett anrop med alla data kostar mindre än flera separata anrop.

| I stället för | Använd |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | Läs `a.position` en gång till en lokal `Vector3`. |
| Ändring av `mesh.vertices[i]` i en loop (varje läsning av `mesh.vertices` kopierar hela arrayen) | Behåll en egen `Vector3[]` eller `List<Vector3>`, ändra innehållet i skriptet och skicka det en gång till `mesh.SetVertices(...)`. |
| `renderer.material.SetFloat(...)` på många renderare (varje `.material` skapar en kopia av materialet) | Behåll ett `MaterialPropertyBlock`, ange värdena och tillämpa dem med `renderer.SetPropertyBlock(block)`. |

## Bearbetning i skriptet [#push-the-work-into-your-script]

Beräkningar, stränghantering, sortering, parsning och LINQ över egna samlingar sker helt inuti skriptet. Läs de värden som behövs en gång, bearbeta dem och skriv tillbaka resultatet en gång.

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

I följande variant hämtar skriptet varje delvärde separat från spelet.

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Minnesallokeringar utanför kod som körs varje bildruta [#keep-allocations-out-of-per-frame-code]

Varje `new T[]`, konkatenering eller interpolering av strängar och LINQ-anrop till `.ToArray()` allokerar minne. Skräpinsamlaren körs inuti skriptet på samma enda tråd. En omfattande skräpinsamling kan göra att ett anrop överskrider tidsgränsen. Minnet som skriptet har vuxit till lämnas inte tillbaka så länge innehållet är inläst.

| Kod i `Update` eller `FixedUpdate` | Kostnad |
|------|------|
| `$"{a} / {b}"` | Allokerar en sträng. Uppdatera text några gånger per sekund i stället för varje bildruta (se [04: Tävlingssystem med varvräkning](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Allokerar en ny samling. |
| `new` för en klass | Allokerar minne. Använd helst strukturer för kortlivade värden. |
| Lambdauttryck som fångar lokala variabler (`() => localVar`) | Allokerar en closure varje gång. |

För tillfälliga data som behövs varje bildruta räcker det att allokera en buffert en gång och behålla den i skriptkomponenten. Den hör till skriptets tillstånd vid körning och behöver därför inget `[WasmSerialized]`.

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Händelser som körs varje bildruta [#what-runs-every-frame-anyway]

Så länge innehållet har minst en aktiverad skriptkomponent anropar spelet innehållet varje bildruta för `Update`, `PostUpdate`, `LateUpdate` och `PostLateUpdate` samt vid varje fysiksteg för `FixedUpdate` och `PostFixedUpdate`. Varje sådant anrop går igenom alla aktiverade skriptkomponenter i innehållet, oavsett om de definierar metoden. Kostnaden per komponent är liten men blir märkbar med hundratals komponenter. Inaktivera därför skriptkomponenter (eller deras objekt) som inte har något att göra och samla kod som körs varje bildruta i ett fåtal komponenter.

Övriga händelser körs bara för skriptkomponenter som definierar dem. Det gäller kollisioner och utlösare (Stay-varianterna vid varje fysiksteg så länge kontakten består), `OnWillRenderObject` och `OnRenderObject` för varje kamera som renderar objektet samt spelar- och prophändelser. Även en kvarlämnad tom `OnTriggerStay` eller `OnCollisionStay` anropas vid varje fysiksteg. Ta därför bort händelsemetoder som inte används.

## Val av uppdateringsfas [#sample-at-the-right-phase]

| Fas | Användningsområde |
|-------|---------|
| `PostLateUpdate` | Avläsning av spelarens slutliga pose, efter avatarens IK och nätverks-IK. `Update` och `LateUpdate` ser posen innan de har körts. |
| `FixedUpdate` | Fysikberäkningar. Fysikfrekvensen följer varje spelares uppdateringsfrekvens (30 till 144 steg per sekund), så använd `Time.fixedDeltaTime` i stället för att utgå från 50 Hz. |
| `Update` | Grafik, insignaler och annat arbete som inte rör fysiken. |

Som jämförelse gör 20 enkla skriptkomponenter med `Update` vid 60 Hz och två anrop till spelet vardera totalt 2 400 anrop per sekund, vilket fungerar utan problem. Tvåhundra skriptkomponenter med `Update` och 20 anrop vardera gör 240 000 anrop per sekund, vilket ger mätbar påverkan på prestandan.

## Prestandamätning [#measuring]

Det finns ingen profilerare för skript, så mät med tidtagare. Att läsa `Time.realtimeSinceStartup` före och efter ett kodblock kostar ett anrop per läsning, vilket är försumbart jämfört med det som mäts. `System.Diagnostics.Stopwatch` fungerar också inuti skriptet och kräver inget anrop till Unity. Begränsa användningen av `Debug.Log` under mätningen, eftersom varje loggrad också innebär ett anrop och spelet måste skriva den till `Player.log`.

Mät i spelet med Build & Test och Enable Debugging avstängt på `CCKWasmProjectDescriptor`. Både CCK:s testläge i Unity och Enable Debugging bygger alltid en Debug-modul. En Debug-modul är ooptimerad och utför extra arbete kring varje sats för att kunna rapportera fel, så den körs långsammare än den uppladdade modulen.

## Praktiskt exempel [#worked-example]

Det här mönstret kommer från CVR-teamets egna rekommendationer.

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

Det ger sex anrop. Den enklare varianten med `transform.position = Camera.current.transform.position;` följt av motsvarande rad för `rotation` ger tio anrop. Dessutom blir logiken lättare att läsa.

## Vidare läsning [#related]

[Begränsningar](limits.md) beskriver beräkningsbudgeten och vad som händer när ett anrop överskrider den. [Modulens livscykel](runtime-lifecycle.md) visar när varje händelse körs, medan [Händelser](events.md) behandlar efterföljande uppdateringsfaser och körordning.
