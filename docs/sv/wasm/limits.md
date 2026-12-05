---
title: Begränsningar
description: Så mycket tid, minne, lagringsutrymme och bandbredd får ett WASM-skript i CVR. Här ser du också vilka Unity-anrop som begränsas och vilka WASM-funktioner som är avstängda.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Varje anrop till ett skript får en budget i millisekunder ur den virtuella maskinens pott för beräkningstid. Världar får 10 till 200 ms per anrop ur en pott på 10 s. Props och avatarer får 2 till 50 ms ur en pott på 0,5 s. Om ett anrop överskrider budgeten avbryts det med en WASM-trap. Skyddsklasser begränsar dessutom Unity-anrop som kan ställa till problem, fillagringen har en standardkvot på 4 MB per värld och nätverkstrafiken är begränsad till 8 KB/s per virtuell maskin.

## Beräkningsbudget

Beräkningsbudgeten hanteras i `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). CCK:s kopia av klassen använder de lokala variabelnamnen i tabellen.

Varje `WasmVM` har en pott för beräkningstid som mäts i millisekunder. Inför ett anrop fylls potten på i takt med den tid som har gått sedan förra anropet, upp till pottens maxkapacitet. Anropet får en budget som utgår från saldot i potten och hålls mellan en nedre och en övre gräns. När anropet återvänder dras den tid det faktiskt tog från potten.

| Inställning | Virtuell maskin för världar | Virtuell maskin för props eller avatarer |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms per sekund | 50 ms per sekund |
| `minEpochTime` (minsta budget per anrop) | 10 ms | 2 ms |
| `maxEpochTime` (största budget per anrop) | 200 ms | 50 ms |

I praktiken kan ett världsskript använda i genomsnitt 200 ms beräkningstid per sekund (20 %), medan ett prop- eller avatarskript kan använda 50 ms per sekund (5 %). Om du använder mer töms potten och senare anrop får bara minimibudgeten. Efter den första bildrutan får varje anrop minst den nedre gränsen och högst den övre, även när potten är tom.

Den första bildrutan är undantaget. Tills den första körningen av `PostFixedUpdate` är klar får anropen använda hela potten utan de vanliga gränserna. En ny virtuell maskin börjar med full pott, så initieringen (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) och händelserna under första bildrutan kan använda upp till 10 s i en värld eller 0,5 s i en prop eller avatar. Budgeten mäter den faktiska tid som går från det att anropet går in i modulen tills det återvänder. Tiden i värdbindningarna räknas också.

Tråden `WasmEpochTimer` i `WasmManager` håller reda på budgeten. Den väntar tills tiden är ute och anropar sedan `Engine.IncrementEpoch()`. Lagrets tidsgräns är 1 epok, så modulen avbryts med en WASM-trap vid nästa epokkontroll.

### Vad händer vid en WASM-trap?

Det beror på när avbrottet inträffar. Under initieringen (`CreateInstance` eller `DeserializeInstance`) fångar den virtuella maskinen `TrapException`, loggar undantaget och sätter `IsCrashed = true`. En virtuell maskin som har kraschat får inga fler händelser.

När händelser skickas till skriptet (`Update`, fysikhändelser, spelhändelser och skripthändelser) fångar `WasmVM` inte undantaget i det aktuella spelbygget. Undantaget hamnar i Unitys logg och den virtuella maskinen fortsätter ta emot händelser. Ett skript som överskrider budgeten i varje bildruta utlöser därför en WASM-trap i varje bildruta.

Om du vill stoppa en virtuell maskin med avsikt kan du anropa `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`). Det markerar maskinen som kraschad.

### Varierande takt för FixedUpdate

I CVR följer `Time.fixedDeltaTime` uppdateringsfrekvensen för användarens bildskärm och kan därför variera mellan klienter. Läs `Time.fixedDeltaTime` så att koden använder klientens värde även när det avviker från Unitys standardvärde `0.02`.

## Funktionsflaggor för WASM

`WasmManager.Awake()` ställer in de här funktionerna.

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

## Minne

Ingen minnesgräns eller begränsare för lagret har ställts in, så Wasmtimes standardvärden gäller. Om `memory.grow` får minnet att växa okontrollerat begränsas tillväxten bara av Wasmtime och värdprocessen.

## Skyddskontroller

De genererade bindningarna leder flera Unity-medlemmar genom skyddsklasser i namnrymden `WasmScripting` (kopior av klasserna ingår i CCK). Om en kontroll underkänner ett anrop kastas `InvalidOperationException`, som ditt skript får som ett vanligt undantag.

| Skyddsklass | Vad den kontrollerar |
| --- | --- |
| `WasmTextureGuards` | Högst 16 384 per axel och högst 1 GiB per textur eller renderingstextur. Det går inte att skapa en oinitierad textur (`createUninitialized: true`). Texturer från `RenderTexture.GetTemporary` registreras och frigörs när världen tas ur minnet. |
| `WasmShaderGuards` | `Shader.SetGlobal*` godtar bara egenskaps-ID:n från `Shader.PropertyToID` för namn som börjar med `_CCK`, `_AudioTexture` eller `_Udon`. Ändrade globala värden återställs när världen tas ur minnet. |
| `WasmGlobalStateGuards` | Beloppet för `Physics.gravity` och `Physics2D.gravity` begränsas till 1 000. Skuggavståndet hålls mellan 0 och 10 000 och skuggkaskadernas delningsvärden mellan 0 och 1. Värdena måste vara ändliga. NavMesh-data, länkar och agentinställningar som skript skapar registreras. |
| `WasmEngineGuards` | `Light.cullingMask` rensar alltid lager 13 till 15 (mask `57344`). `AudioClip.Create` kräver 1 till 8 kanaler, 1 000 till 192 000 Hz och högst 48 000 000 för antalet sampel multiplicerat med antalet kanaler. `AddComponent<AudioSource>` kopplar ljudkällan till världens SFX-mixergrupp. `Destroy` tar bort objektet från listan över objekt som ska städas bort. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` och liknande anrop returnerar standardvärden så länge `WasmInputGate.BlockInput` är satt. |

När en värld tas ur minnet anropar `WorldManager` metoden `WasmGlobalStateGuards.RestoreAll()`. Den återställer `Time.timeScale` till 1 och gravitationen till `(0, -9.81, 0)`, återställer kollisionsmaskerna för 2D-lagren och skugginställningarna samt tar bort NavMesh-data, länkar och agentinställningar som skriptet har skapat.

De flesta medlemmar med skyddskontroller fungerar bara i världar. Se listan i [Arkitektur](architecture.md#what-only-the-world-linker-has).

## Fillagring

Hela API:et beskrivs i [Fillagring](file-storage.md). De här gränserna gäller.

| Gräns | Värde |
| --- | --- |
| Standardkvot | `4194304` byte (4 MB) per värld (`WorldPermissions.FileStorageStorageLimit`). Användaren kan ändra kvoten på sidan för världsbehörigheter. |
| Behörighet | Kräver världsbehörigheten `FileStorageApiAllowed`. API:et finns bara i världslänkaren. I det aktuella spelbygget krävs även `FileStorageReadRawFiles` för att skapa en fil. |
| Filnamn och antal filer | `MaxFileNameCharacterLimit` är 100 tecken och `MaxFileLimit` är 1 000 filer (`FileStorageManager`). Tecken från `Path.GetInvalidFileNameChars()` tas bort innan längden kontrolleras. |

## Nätverk

Konstanterna kommer från `WasmNetworkManager`. [Nätverk](networking.md) förklarar hur kön och paketeringen använder dem.

| Konstant | Värde | Betydelse |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Sändningstakt som varje virtuell maskin kan hålla över tid. Räknaren för skickade byte minskar i den här takten. |
| `MaxBytesSendSpike` | 32768 | Ett meddelandepaket får vänta så länge det skulle få räknaren att överstiga värdet. |
| `MaxBytesQueued` | 262144 | Meddelanden kasseras om kön för den virtuella maskinen annars skulle överstiga värdet. |
| `MaxBatchBytes` | 8128 | Största storlek för ett meddelandepaket. Ett enskilt meddelande plus 15 byte för meddelandehuvuden måste rymmas, så meddelanden med mer än 8 113 byte data kasseras. |

## Kostnad vid start

Vid det första CCK-bygget på datorn hämtas .NET SDK, WASI SDK och CCK:s WASM-modul till mappen för CVR:s byggverktyg. Senare byggen återanvänder verktygen. Klienten gör också ett engångsarbete. Första gången modulen läses in kompilerar klienten den och skriver en serialiserad kopia till cachen. Sedan går inläsningen mycket snabbare eftersom klienten kan deserialisera kopian.

## Saker att undvika

| Undvik | Varför och vad du kan göra i stället |
| --- | --- |
| Långa loopar inom en enda händelse | Props och avatarer får högst 50 ms per anrop. När potten är tom får du 2 ms. |
| Att allokera stora arrayer i varje bildruta | Modulens minne växer och krymper aldrig. |
| Många värdanrop per bildruta och skriptkomponent | Varje anrop går över gränsen mellan modulen och värden. Cacha värdena och samla arbetet i omgångar. |
| Att läsa av alla spelare i varje bildruta | Håll en egen lista uppdaterad med `OnPlayerJoined` och `OnPlayerLeft`. |

## Källa

| Typ | Vad den hanterar |
| --- | --- |
| `WasmVM` | Potten för beräkningstid och hanteringen av WASM-traps. |
| `WasmManager` | Funktionsflaggorna och tråden för epoktimern. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Skyddskontroller. |
| `WasmNetworkManager` | Nätverkskonstanter. |
| `FileStorageManager` | Gränser för antal filer och filnamn. |

## Relaterat

[Arkitektur](architecture.md) visar var epoktimern, världslänkaren och prop-länkaren finns. [Modulens livscykel](runtime-lifecycle.md) listar vilka anrop som tar tid ur potten. [Prestanda](performance.md) beskriver hur du håller dig inom budgeten.
