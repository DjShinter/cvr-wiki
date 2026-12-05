---
title: Grænser
description: Hvor meget tid, hukommelse, lagerplads og båndbredde et CVR WASM-script får, hvilke Unity-kald der begrænses, og hvilke WASM-funktioner der er slået fra.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Hvert kald ind i et script får et beregningsbudget i millisekunder fra en tidspulje, der tilhører scriptets virtuelle maskine (VM). En verden får 10 til 200 ms pr. kald fra en pulje på 10 s. Props og avatarer får 2 til 50 ms fra en pulje på 0,5 s. Kald, der overskrider budgettet, afbrydes med en WASM-trap. Derudover sætter kontrolklasser grænser for de Unity-kald, der indebærer størst risiko. Fillageret er som standard begrænset til 4 MB pr. verden, og netværkstrafikken er begrænset til 8 KB/s pr. VM.

## Beregningsbudget

Koden ligger i `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). CCK's udgave af klassen bruger nedenstående navne på lokale variabler.

Hver `WasmVM` har en tidspulje, der måles i millisekunder. Før et kald fyldes puljen op til sin kapacitetsgrænse ud fra den faktiske tid, der er gået siden sidste kald. Kaldets budget er den tid, puljen rummer, afgrænset af et minimum og et maksimum. Når kaldet vender tilbage, trækkes den tid, kaldet faktisk tog, fra puljen.

| Indstilling | VM for en verden | VM for en prop eller avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms pr. sekund | 50 ms pr. sekund |
| `minEpochTime` (minimum pr. kald) | 10 ms | 2 ms |
| `maxEpochTime` (maksimum pr. kald) | 200 ms | 50 ms |

I praksis kan et verdensscript i gennemsnit bruge 200 ms på beregninger pr. sekund (20 %), mens et prop-script eller avatarscript kan bruge 50 ms (5 %). Bruger du mere, tømmes puljen, og efterfølgende kald får kun minimumsbudgettet. Efter det første billede ligger budgettet for hvert enkelt kald altid mellem minimum og maksimum, også når puljen er tom.

Det første billede er en undtagelse. Indtil den første udsendelse af `PostFixedUpdate` er færdig, kan kald bruge hele tidspuljen. En ny VM starter med fuld pulje, så opsætningen (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) og hændelserne i det første billede kan bruge op til 10 s i en verden eller 0,5 s på en prop eller avatar. Budgettet måles som den faktisk forløbne tid fra kaldet går ind i gæsten, til det vender tilbage. Tid brugt i værtsbindinger tæller derfor også med.

`WasmEpochTimer`-tråden i `WasmManager` håndhæver budgettet ved at vente, til tiden er gået, og derefter kalde `Engine.IncrementEpoch()`. Fristen for Wasmtimes Store er én epoke, så gæsten afbrydes med en WASM-trap næste gang, den tjekker epoken.

### Hvad sker der ved en WASM-trap?

Det afhænger af, hvornår afbrydelsen sker. Under opsætningen (`CreateInstance` eller `DeserializeInstance`) fanger VM'en `TrapException`, skriver den i loggen og sætter `IsCrashed = true`. Derefter modtager VM'en ingen flere hændelser.

Når en hændelse sendes videre (`Update`, fysikhændelser, spilhændelser og scripthændelser), fanger `WasmVM` i dette klientbuild ikke afbrydelsen. Undtagelsen ender i Unitys log, og VM'en modtager fortsat hændelser. Et script, der overskrider budgettet i hvert billede, bliver derfor også afbrudt i hvert billede.

Hvis du vil stoppe en VM med vilje, så brug `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) til at markere den som gået ned.

### Variabel frekvens for FixedUpdate

I CVR følger `Time.fixedDeltaTime` opdateringsfrekvensen på brugerens skærm, så værdien kan variere fra klient til klient. Læs `Time.fixedDeltaTime` frem for at regne med Unitys standardværdi på `0.02`.

## Funktionsflag for WASM

`WasmManager.Awake()` sætter disse flag.

| Funktion | Indstilling |
| --- | --- |
| Afbrydelse via epoker | Slået til |
| Referencetyper | Slået til |
| Flere returværdier | Slået til |
| Blokoperationer på hukommelsen | Slået til |
| Fejlfindingsoplysninger | Slået til |
| SIMD | Slået til |
| WASM-undtagelser | Slået til (`WithWasmExceptions(true)` i konfigurationen for `CVR.Wasmtime`) |
| Tråde | Slået fra |

## Hukommelse

Der er hverken sat en hukommelsesgrænse eller konfigureret en ressourcebegrænser for Wasmtimes Store, så Wasmtimes standardindstillinger gælder. Hvis `memory.grow` bliver ved med at udvide hukommelsen, begrænses væksten kun af Wasmtime og værtsprocessen.

## Kontrolklasser

De genererede bindinger sender flere Unity-medlemmer gennem kontrolklasser i navnerummet `WasmScripting`. CCK indeholder kopier af klasserne. Hvis et kald bryder en regel, kaster klassen `InvalidOperationException`, som dit script modtager som en almindelig undtagelse.

| Kontrolklasse | Regler |
| --- | --- |
| `WasmTextureGuards` | Teksturens mål må højst være 16384 pr. akse, og hver tekstur eller rendertekstur må højst fylde 1 GiB. Kald, der opretter teksturer uden initialisering (`createUninitialized: true`), afvises. Resultater fra `RenderTexture.GetTemporary` registreres og frigives, når verdenen fjernes fra hukommelsen. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepterer kun egenskabs-id'er fra `Shader.PropertyToID` for navne, der begynder med `_CCK`, `_AudioTexture` eller `_Udon`. Ændrede globale værdier nulstilles, når verdenen fjernes fra hukommelsen. |
| `WasmGlobalStateGuards` | Størrelsen af `Physics.gravity` og `Physics2D.gravity` må højst være 1000. Skyggeafstanden begrænses til intervallet fra 0 til 10000, og grænserne mellem skyggekaskader begrænses til intervallet fra 0 til 1. Værdierne skal være endelige. NavMesh-data, forbindelser og agentindstillinger, som scripts opretter, registreres. |
| `WasmEngineGuards` | `Light.cullingMask` fjerner altid lag 13 til 15 fra masken (maske `57344`). `AudioClip.Create` kræver 1 til 8 kanaler, 1000 til 192000 Hz og et produkt på højst 48.000.000, når antallet af samples ganges med antallet af kanaler. `AddComponent<AudioSource>` sender lydkilden til verdenens SFX-mixergruppe. `Destroy` fjerner objektet fra indholdets oprydningsliste. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` og lignende kald returnerer standardværdier, mens `WasmInputGate.BlockInput` er slået til. |

Når en verden fjernes fra hukommelsen, kalder `WorldManager` `WasmGlobalStateGuards.RestoreAll()`. Det sætter `Time.timeScale` tilbage til 1 og tyngdekraften til `(0, -9.81, 0)`, gendanner kollisionsmaskerne for 2D-lagene og skyggeindstillingerne og fjerner NavMesh-data, forbindelser og agentindstillinger, som scriptet har oprettet.

De fleste medlemmer med ekstra kontrol er forbeholdt verdener. Du finder dem under [Arkitektur](architecture.md#what-only-the-world-linker-has).

## Fillager

Hele API'et er beskrevet under [Fillager](file-storage.md). Disse grænser gælder.

| Grænse | Værdi |
| --- | --- |
| Standardkvote | `4194304` byte (4 MB) pr. verden (`WorldPermissions.FileStorageStorageLimit`). Brugeren kan ændre kvoten på siden med verdenstilladelser. |
| Tilladelse | Kræver verdenstilladelsen `FileStorageApiAllowed`. API'et findes kun i verdenslinkeren. I det nuværende klientbuild kræver filoprettelse også `FileStorageReadRawFiles`. |
| Filnavne og antal filer | `MaxFileNameCharacterLimit` er 100 tegn, og `MaxFileLimit` er 1000 filer (`FileStorageManager`). Tegn fra `Path.GetInvalidFileNameChars()` fjernes, før længden kontrolleres. |

## Netværk

Konstanterne kommer fra `WasmNetworkManager`. [Netværk](networking.md) forklarer, hvordan de bruges til at styre køen og samle beskeder.

| Konstant | Værdi | Betydning |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Afsendelseshastighed over tid pr. VM. Tælleren for afsendte byte falder med denne hastighed. |
| `MaxBytesSendSpike` | 32768 | En gruppe beskeder holdes tilbage, så længe afsendelsen ville bringe tælleren over denne grænse. |
| `MaxBytesQueued` | 262144 | Beskeder kasseres, hvis de ville få den enkelte VM's kø til at overstige denne grænse. |
| `MaxBatchBytes` | 8128 | Maksimal størrelse på en gruppe beskeder. En enkelt besked skal kunne være der sammen med 15 byte til beskedhoveder, så datapakker på over 8113 byte kasseres. |

## Opstartsomkostninger

Ved det første CCK-build på en maskine henter CCK .NET SDK, WASI SDK og CCK's WASM-modul til mappen med CVR's buildværktøjer. Senere builds genbruger dem. Klienten gør noget lignende. Første gang modulet indlæses, kompilerer klienten det og gemmer en serialiseret kopi i cachen. Ved senere indlæsninger deserialiserer den kopien, hvilket er meget hurtigere.

## Det bør du undgå

| Undgå | Hvorfor, og hvad du kan gøre i stedet |
| --- | --- |
| Lange løkker i én hændelse | Props og avatarer får højst 50 ms pr. kald. Hvis puljen er tom, får du kun 2 ms. |
| At allokere store arrays i hvert billede | Gæstens hukommelse vokser og bliver aldrig mindre igen. |
| Mange værtskald pr. billede for hver scriptkomponent | Hvert kald går fra gæst til vært. Gem værdier i cachen, og saml arbejdet i færre kald. |
| At forespørge på alle spillere i hvert billede | Hold din egen liste opdateret med `OnPlayerJoined` og `OnPlayerLeft`. |

## Kilde

| Type | Dækker |
| --- | --- |
| `WasmVM` | Tidspulje og håndtering af WASM-traps. |
| `WasmManager` | Funktionsflag og epoketimerens tråd. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Kontrolklasser. |
| `WasmNetworkManager` | Netværkskonstanter. |
| `FileStorageManager` | Grænser for antal filer og længden på filnavne. |

## Se også

[Arkitektur](architecture.md) viser, hvor timeren og linkerne ligger. [Kørselsforløb](runtime-lifecycle.md) viser, hvilke kald der trækker på tidspuljen, og [Ydeevne](performance.md) gennemgår, hvordan du holder dig inden for budgettet.
