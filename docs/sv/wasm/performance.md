---
title: Prestanda
description: "Gör CVR:s WASM-skript snabbare genom att minska antalet anrop över VM-gränsen, cacha värden du läser och undvika minnesallokeringar i varje bildruta."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Det som oftast gör ett WASM-skript långsamt i CVR är anrop mellan modulen och värden. Vid varje anrop till Unity eller CVR överför bindningskoden data mellan dem. Beräkningar i modulen (`Mathf`, `Vector3`, LINQ över modulens egna samlingar) är betydligt billigare. Cacha värden du hämtar, använd API-anrop som hanterar flera värden på en gång och undvik att allokera minne i kod som körs varje bildruta.

## Vad kostar ett värdanrop?

När skriptet anropar ett API i Unity eller CVR går anropet ungefär så här.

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

Varje anrop fram och tillbaka har den här kostnaden och hela tiden räknas av från VM:ens beräkningsbudget. Props och avatarer får högst 50 ms per anrop och 50 ms per sekund. Världar får högst 200 ms per anrop och 200 ms per sekund. Om skriptet förbrukar tid snabbare än potten fylls på töms den. Då får skriptet bara minimitiden per anrop (2 ms eller 10 ms). Se [Begränsningar](limits.md#compute-budget) för detaljerna.

## Cacha det du hämtar

Varje gång du läser en egenskap från värden måste anropet gå fram och tillbaka. Läs egenskapen en gång till en lokal variabel och använd värdet därifrån.

### Upprepade läsningar

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Återanvänd referensen

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Behåll de cachade värdena så länge de fortfarande går att återanvända.

| När | Vad du cachar |
|-------|---------------|
| En gång i Start | Referenser till komponenter som skriptet äger (`Rigidbody`, `Animator`, `TextMeshProUGUI`), det egna rotobjektets `transform` och startpositionen. |
| En gång per händelse | Referenser som bara behövs i den aktuella händelsehanteraren, till exempel colliderns `gameObject` eller handtaget till en spelares avatar. |
| Utanför Update | Resultatet av sökningar med exempelvis `GameObject.Find`, så att du slipper söka varje bildruta. |

## Samla flera värden i ett anrop

Ett anrop som skickar alla data på en gång kostar mindre än flera anrop som skickar ett värde var över gränsen.

| Flera anrop | Samlat anrop |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Upprepade anrop till `Material.SetFloat` / `SetColor` / `SetVector` | Bygg ett `MaterialPropertyBlock` en gång och tillämpa det med ett anrop till `Renderer.SetPropertyBlock`. |
| Läsning eller skrivning av ett element i taget i en stor array | Ett enda anrop till `ReadBlock` / `WriteBlock` med en `Span<T>`. |
| `a.position.x`, `a.position.y`, `a.position.z` | Läs `a.position` en gång till en lokal `Vector3`. |

Se i [API-referensen](/wasm/api/) om du kan hämta eller skriva flera värden med ett enda anrop.

## Gör beräkningarna i modulen

Ren C#-kod som beräkningar, strängbearbetning, sortering, parsning och LINQ över modulens samlingar körs helt i WASM-modulen utan värdanrop. Det går lika snabbt som i AOT-kompilerad .NET. Läs de värden du behöver en gång, bearbeta dem i modulen och skriv tillbaka resultatet en gång.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

I den här varianten går varje läsning av en komponent via värden.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Undvik minnesallokeringar i varje bildruta

Varje `new T[]`, interpolering av en `string` eller LINQ-anrop till `.ToArray()` allokerar minne. Skräpinsamlaren körs på modulens enda tråd. En stor skräpinsamling kan göra att anropet når tidsgränsen för epoken.

### Allokeringar att undvika i `Update` / `FixedUpdate`

| Kod | Kostnad |
|------|------|
| `$"{a} / {b}"` | Stränginterpolering allokerar minne. Begränsa uppdateringar av HUD till ungefär 10 Hz (se [04: Tävlingssystem med varvräkning](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Allokerar minne. |
| `new` med en referenstyp | Allokerar minne. Använd strukturer, som är värdetyper, när det går. |
| Slutningar som fångar lokala variabler (`() => localVar`) | Allokerar en instans av slutningen. |

Om du behöver tillfälligt utrymme varje bildruta, allokera en buffert en gång och spara den i skriptkomponenten.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Hantera bara händelser du behöver

När CCK går igenom skriptet vid bygget sätter det en bitflagga för varje händelsemetod som det hittar. För varje flagga som är satt skickar värden motsvarande händelse till din VM. Om du definierar `OnPlayerTriggerEnter(Player)` på en skriptkomponent som inte arbetar med utlösare betalar du ändå kostnaden för att skicka händelsen varje gång en spelare går in i en utlösare under din innehållsrot. Ta bort tomma eller överblivna händelsemetoder för att slippa kostnaden vid körtid.

## Läs av värden i rätt fas

| Fas | Använd till |
|-------|---------|
| `PostLateUpdate` | Läs av spelarens slutliga pose efter Avatar IK och Network IK. Gör avläsningen här, efter `Update` och `LateUpdate`. |
| `FixedUpdate` | Arbete som drivs av fysiken. I CVR anpassas `Time.fixedDeltaTime` efter skärmens uppdateringsfrekvens (30 Hz till 144 Hz). Räkna därför med att frekvensen kan avvika från 50 Hz. |
| `Update` | Visuella uppdateringar, insignaler och reaktioner som inte styrs av fysiken. |

Om 20 enkla skriptkomponenter var gör två värdanrop i `Update` vid 60 Hz blir det 2400 värdanrop per sekund, vilket går bra med god marginal. Om 200 komponenter gör 20 värdanrop var i `Update` blir det 240 000 värdanrop per sekund, vilket ger en mätbar kostnad.

## Profilering

Modulen har ännu inget eget profileringsverktyg. Du kan mäta tiden genom att läsa `Time.realtimeSinceStartup` före och efter ett kodblock. Varje avläsning kostar ett värdanrop, vilket är försumbart jämfört med arbetet du mäter. `System.Diagnostics.Stopwatch` fungerar också i modulen för att mäta tid inom ett anrop, eftersom den läser WASI-klockan (`clock_time_get`, som definieras i `WasmStubs`). Använd `Debug.Log` sparsamt när du profilerar, eftersom även loggning är ett värdanrop.

## Exempel från CVR-teamet

Det här exemplet kommer från CVR-teamets egna rekommendationer.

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

Här räcker fyra värdanrop. Om du hämtar referenserna på nytt vid varje användning och skriver varje värde för sig behövs sex anrop eller fler. Med de samlade anropen blir koden också lättare att läsa.

## Läs mer

I [Begränsningar](limits.md) ser du hur stor beräkningsbudgeten är och när skriptet når gränsen. [Modulens livscykel](runtime-lifecycle.md) visar när händelser skickas till modulen. [Händelser](events.md) beskriver händelser efter en uppdateringsfas och i vilken ordning de körs.
