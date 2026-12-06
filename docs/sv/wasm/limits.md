---
title: Begränsningar
description: Gränser för körtid, minne, lagringsutrymme och bandbredd i CVR:s WASM-skript, med begränsningar för Unity-anrop och uppgifter om vilka WASM-funktioner som är avstängda.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Varje anrop till ett skript får en beräkningsbudget i millisekunder från den virtuella maskinens tidspott. För världar är budgeten 10 till 200 ms per anrop ur en pott på 10 s, medan props och avatarer får 2 till 50 ms per anrop ur en pott på 0,5 s. Ett anrop som överskrider budgeten avbryts med en WASM-trap. Skyddsklasser sätter även gränser för vissa Unity-anrop som medför större risker. Fillagringens standardkvot är 4 MB per värld, och nätverkstrafiken får uppgå till högst 8 KB/s per virtuell maskin.

## Beräkningsbudget [#compute-budget]

`WasmScripting.WasmVM` hanterar beräkningsbudgeten med `StartEpochTimer` och `StopEpochTimer`. Namnen i tabellen är lokala variabler i CCK:s kopia av klassen.

Varje `WasmVM` håller reda på sin tidspott i millisekunder. Inför ett anrop fylls potten på utifrån den faktiska tid som gått sedan förra anropet, som mest upp till pottens kapacitet. Anropets budget utgår från tiden som finns i potten och justeras vid behov till den nedre eller övre gränsen. När anropet returnerar dras den tid som det faktiskt tog från potten.

| Inställning | Virtuell maskin för en värld | Virtuell maskin för en prop eller avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms per sekund | 50 ms per sekund |
| `minEpochTime` (nedre gräns per anrop) | 10 ms | 2 ms |
| `maxEpochTime` (övre gräns per anrop) | 200 ms | 50 ms |

I praktiken kan ett världsskript i genomsnitt använda 200 ms beräkningstid per sekund (20 %), medan ett propskript eller avatarskript kan använda 50 ms per sekund (5 %). Om skriptet använder mer tid töms potten, så att senare anrop bara får minimibudgeten. När den första bildrutan är klar tillämpas alltid den övre och nedre gränsen för varje anrop, även när potten är tom.

Under den första bildrutan gäller särskilda villkor. Fram till dess att den första hanteringen av `PostFixedUpdate` är klar får anropen använda hela potten utan de vanliga gränserna. Eftersom en ny virtuell maskin börjar med full pott kan initieringen (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) och den första bildrutans händelser tillsammans använda upp till 10 s i en värld eller 0,5 s för en prop eller avatar. Budgeten räknas mot hela den tid som går från inträdet i modulen tills anropet returnerar, inklusive tiden i värdbindningarna.

Tråden `WasmEpochTimer` i `WasmManager` väntar tills budgeten löper ut och anropar då `Engine.IncrementEpoch()`. Tidsgränsen för Store-instansen är 1 epok, så modulen avbryts med en WASM-trap vid nästa epokkontroll.

### Hantering av WASM-traps [#what-a-trap-does]

Hur en WASM-trap hanteras beror på när avbrottet inträffar. Om det sker under initieringen (`CreateInstance` eller `DeserializeInstance`) fångar och loggar den virtuella maskinen `TrapException` och sätter `IsCrashed = true`. Därefter får maskinen inga fler händelser.

Om avbrottet inträffar när en händelse skickas till skriptet (`Update`, fysikhändelser, spelhändelser eller skripthändelser) fångar `WasmVM` inte undantaget i den aktuella spelbuilden. Unity loggar undantaget och den virtuella maskinen fortsätter att ta emot händelser, vilket innebär att ett skript som överskrider budgeten i varje bildruta också utlöser en WASM-trap i varje bildruta.

Ett skript kan stoppa den virtuella maskinen avsiktligt med `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`), som markerar maskinen som kraschad.

### Varierande intervall för FixedUpdate [#variable-fixedupdate-rate]

I CVR följer `Time.fixedDeltaTime` uppdateringsfrekvensen på spelarens bildskärm, så värdet kan skilja sig mellan klienter. Skriptet behöver därför läsa `Time.fixedDeltaTime` för att få klientens aktuella värde även när det avviker från Unitys standardvärde `0.02`.

## Funktionsflaggor för WASM [#wasm-feature-flags]

Vilka funktioner som är aktiva avgörs i `WasmManager.Awake()`.

| Funktion | Inställning |
| --- | --- |
| Epokavbrott | På |
| Referenstyper | På |
| Flera returvärden | På |
| Bulkminnesoperationer | På |
| Felsökningsinformation | På |
| SIMD | På |
| WASM-undantag | På (`WithWasmExceptions(true)` i konfigurationen för `CVR.Wasmtime`) |
| Trådar | Av |

## Minne [#memory]

Eftersom konfigurationen varken anger en minnesgräns eller en resursbegränsare för Store-instansen gäller Wasmtimes standardvärden. Om anrop till `memory.grow` får minnet att växa okontrollerat sätter bara Wasmtime och värdprocessen gränser för tillväxten.

## Skyddskontroller [#guards]

De genererade bindningarna skickar anrop till flera Unity-medlemmar via skyddsklasser i namnrymden `WasmScripting`. Kopior av klasserna följer med CCK. Om en kontroll stoppar ett anrop kastas `InvalidOperationException`, som skriptet tar emot som ett vanligt undantag.

| Skyddsklass | Regler |
| --- | --- |
| `WasmTextureGuards` | En textur eller renderingstextur får vara högst 16 384 per axel och uppta högst 1 GiB. Anrop som försöker skapa texturer utan att initiera dem (`createUninitialized: true`) avvisas. Texturer som returneras av `RenderTexture.GetTemporary` registreras och frigörs när världen tas ur minnet. |
| `WasmShaderGuards` | `Shader.SetGlobal*` tar bara emot egenskaps-ID:n från `Shader.PropertyToID` för namn som börjar med `_CCK`, `_AudioTexture` eller `_Udon`. De globala värden som har ändrats återställs när världen tas ur minnet. |
| `WasmGlobalStateGuards` | Gravitationens belopp får vara högst 1 000 för `Physics.gravity` och `Physics2D.gravity`. Skuggavståndet begränsas till intervallet 0 till 10 000 och delningsvärdena för skuggkaskaderna till intervallet 0 till 1. Värdena måste vara ändliga, och NavMesh-data, länkar och agentinställningar som skript skapar registreras. |
| `WasmEngineGuards` | `Light.cullingMask` nollställer alltid maskens bitar för lager 13 till 15 (mask `57344`). `AudioClip.Create` kräver 1 till 8 kanaler och en samplingsfrekvens på 1 000 till 192 000 Hz. Antalet sampel multiplicerat med antalet kanaler får vara högst 48 000 000. `AddComponent<AudioSource>` leder ljudet från ljudkällan till världens SFX-mixergrupp. `Destroy` stryker objektet från innehållets lista över objekt som ska tas bort vid städning. |
| `WasmInputGate` | Anrop till `Input.GetKey`, `GetAxis`, `GetMouseButton` och liknande funktioner ger standardvärden så länge `WasmInputGate.BlockInput` är satt. |

När en värld tas ur minnet anropar `WorldManager` metoden `WasmGlobalStateGuards.RestoreAll()`, som återställer `Time.timeScale` till 1 och gravitationen till `(0, -9.81, 0)`. Metoden återställer också kollisionsmaskerna för 2D-lagren och skugginställningarna samt tar bort de NavMesh-data, länkar och agentinställningar som skriptet skapade.

De flesta medlemmar som omfattas av skyddskontroller är bara tillgängliga i världar enligt listan i [Arkitektur](architecture.md#what-only-the-world-linker-has).

## Fillagring [#file-storage]

Den fullständiga API-beskrivningen finns i [Fillagring](file-storage.md). Tabellen anger vilka gränser som gäller.

| Gräns | Värde |
| --- | --- |
| Standardkvot | `4194304` byte (4 MB) per värld (`WorldPermissions.FileStorageStorageLimit`). Kvoten kan ändras av användaren på sidan för världsbehörigheter. |
| Behörighet | Fillagring kräver världsbehörigheten `FileStorageApiAllowed`, och API:et finns bara i världslänkaren. För att skapa en fil i den aktuella spelbuilden krävs också `FileStorageReadRawFiles`. |
| Filnamn och antal filer | `MaxFileNameCharacterLimit` sätter gränsen för filnamn till 100 tecken och `MaxFileLimit` sätter gränsen till 1 000 filer (`FileStorageManager`). Innan filnamnets längd kontrolleras tas de tecken bort som `Path.GetInvalidFileNameChars()` returnerar. |

## Nätverk [#networking]

Konstanterna finns i `WasmNetworkManager`, och [Nätverk](networking.md) beskriver hur de används vid köhantering och paketering.

| Konstant | Värde | Betydelse |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Sändningstakten per virtuell maskin över tid, som också anger hur snabbt räknaren för skickade byte minskar. |
| `MaxBytesSendSpike` | 32768 | Ett meddelandepaket hålls tillbaka så länge sändningen skulle höja räknaren över gränsen. |
| `MaxBytesQueued` | 262144 | Meddelanden kasseras om de skulle få den virtuella maskinens kö att överskrida gränsen. |
| `MaxBatchBytes` | 8128 | Högsta tillåtna storlek för ett meddelandepaket. Eftersom ett enskilt meddelande och 15 byte för meddelandehuvuden måste få plats kasseras meddelanden med mer än 8 113 byte meddelandedata. |

## Första builden och modulinläsningen [#startup-cost]

När CCK bygger på datorn första gången hämtas .NET SDK, WASI SDK och CCK:s WASM-modul till mappen för CVR:s byggverktyg, så att de kan återanvändas vid senare builds. Klienten kompilerar modulen första gången den läses in och sparar en serialiserad kopia i cachen. Vid senare inläsningar deserialiserar klienten kopian, vilket går mycket snabbare.

## Prestandarisker [#things-to-avoid]

| Prestandarisk | Konsekvens och möjliga åtgärder |
| --- | --- |
| Långa loopar i samma händelse | Ett anrop i en prop eller avatar får som mest 50 ms och bara 2 ms när tidspotten är tom. |
| Allokering av stora arrayer i varje bildruta | Modulen får mer minne vid behov, men minnet kan inte krympa igen. |
| Många värdanrop per skriptkomponent och bildruta | Varje anrop går från modulen över till värden. Skriptet kan minska antalet övergångar genom att cacha värden och samla arbetet i omgångar. |
| Avläsning av alla spelare i varje bildruta | Skriptet kan hålla en egen spelarlista uppdaterad med `OnPlayerJoined` och `OnPlayerLeft`. |

## Källor [#source]

| Typ | Ansvar |
| --- | --- |
| `WasmVM` | Tidspott och hantering av WASM-traps. |
| `WasmManager` | Funktionsflaggor och epoktimerns tråd. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Skyddskontroller. |
| `WasmNetworkManager` | Nätverkskonstanter. |
| `FileStorageManager` | Gränser för antal filer och filnamn. |

## Vidare läsning [#related]

[Arkitektur](architecture.md) visar var epoktimern, världslänkaren och proplänkaren finns. [Modulens livscykel](runtime-lifecycle.md) anger vilka anrop som belastar tidspotten, och [Prestanda](performance.md) beskriver hur skript kan hålla sig inom beräkningsbudgeten.
