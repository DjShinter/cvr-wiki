---
title: Grenser
description: Så mye tid, minne, lagringsplass og båndbredde får et WASM-skript i CVR. Se hvilke Unity-kall som har grenser, og hvilke WASM-funksjoner som er slått av.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Hvert kall inn i et skript får et budsjett i millisekunder fra VM-ens beregningspott. En verden får 10 til 200 ms per kall fra en pott på 10 s, mens rekvisitter og avatarer får 2 til 50 ms fra en pott på 0,5 s. Et kall som går over budsjettet, utløser et WASM-avbrudd. Vaktklasser setter også grenser for Unity-kallene som trenger ekstra kontroll. Standardkvoten for fillagring er 4 MB per verden, og nettverkstrafikken er begrenset til 8 KB/s per VM.

## Beregningsbudsjett

Dette kommer fra `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). CCK-kopien av klassen bruker de lokale variablene i tabellen nedenfor.

Hver `WasmVM` har en beregningspott målt i millisekunder. Før et kall fylles potten opp etter hvor mye tid som har gått siden forrige kall, opp til pottens kapasitet. Kallet får det som er tilgjengelig i potten, justert til nedre eller øvre grense om nødvendig. Når kallet returnerer, trekkes tiden det faktisk brukte fra potten.

| Innstilling | VM for verden | VM for rekvisitt eller avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms per sekund | 50 ms per sekund |
| `minEpochTime` (nedre grense per kall) | 10 ms | 2 ms |
| `maxEpochTime` (øvre grense per kall) | 200 ms | 50 ms |

I praksis kan et verdensskript bruke 200 ms på beregning per sekund i snitt (20 %). Et rekvisittskript eller avatarskript kan bruke 50 ms i snitt (5 %). Bruker du mer, tømmes potten, og senere kall får bare minstebudsjettet. Etter det første bildet holder budsjettet for hvert kall seg mellom nedre og øvre grense, selv om potten er tom.

Det første bildet er unntaket. Fram til den første utsendingen av `PostFixedUpdate` er ferdig, er hele potten tilgjengelig som budsjett. Siden en ny VM starter med full pott, kan oppsettet (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) og hendelsene i det første bildet bruke opptil 10 s i en verden eller 0,5 s i en rekvisitt eller avatar. Budsjettet måler tiden fra kallet går inn i gjesten til det returnerer, så tiden i vertsbindingene teller også.

Tråden `WasmEpochTimer` i `WasmManager` håndhever budsjettet. Den venter til budsjettet er brukt opp og kaller så `Engine.IncrementEpoch()`. Fristen i Wasmtime-lageret er 1 epoke, så gjesten avbrytes ved neste epokekontroll.

### Hva skjer ved et WASM-avbrudd?

Det kommer an på når avbruddet skjer. Under oppsettet (`CreateInstance` eller `DeserializeInstance`) fanger VM-en `TrapException`, logger unntaket og setter `IsCrashed = true`. Deretter mottar VM-en ingen flere hendelser.

Ved utsending av hendelser (`Update`, fysikkhendelser, spillhendelser og skripthendelser) lar `WasmVM` unntaket gå videre i dette spillbygget. Unity logger unntaket, og VM-en fortsetter å motta hendelser. Et skript som går over budsjettet i hvert bilde, blir dermed også avbrutt i hvert bilde.

Hvis du vil stoppe en VM med vilje, kan du bruke `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) til å merke den som krasjet.

### Variabel frekvens for FixedUpdate

I CVR følger `Time.fixedDeltaTime` skjermens oppdateringsfrekvens hos brukeren, så verdien kan variere fra klient til klient. Les `Time.fixedDeltaTime` direkte, siden Unitys standardverdi på `0.02` kan avvike.

## WASM-funksjonsflagg

Flaggene settes i `WasmManager.Awake()`.

| Funksjon | Innstilling |
| --- | --- |
| Epokeavbrudd | Aktivert |
| Referansetyper | Aktivert |
| Flere returverdier | Aktivert |
| Minneoperasjoner på blokker | Aktivert |
| Feilsøkingsinformasjon | Aktivert |
| SIMD | Aktivert |
| WASM-unntak | Aktivert (`WithWasmExceptions(true)` i konfigurasjonen for `CVR.Wasmtime`) |
| Tråder | Ikke aktivert |

## Minne

Spillet bruker Wasmtimes standardinnstillinger uten å sette egne grenser for minne eller Wasmtime-lageret. Hvis `memory.grow` løper løpsk, er det bare grensene i Wasmtime og vertsprosessen som begrenser veksten.

## Grensekontroller

De genererte bindingene sender flere Unity-medlemmer gjennom vaktklasser i navnerommet `WasmScripting`. CCK inneholder kopier av klassene. Et brudd på en grense kaster `InvalidOperationException`, som skriptet ditt ser som et vanlig unntak.

| Grensekontroll | Hva den håndhever |
| --- | --- |
| `WasmTextureGuards` | Teksturdimensjoner på opptil 16384 per akse og maksimalt 1 GiB per tekstur eller rendertekstur. Oppretting av uinitialiserte teksturer (`createUninitialized: true`) avvises. Resultatene fra `RenderTexture.GetTemporary` spores og frigjøres når verdenen lastes ut. |
| `WasmShaderGuards` | `Shader.SetGlobal*` godtar bare egenskaps-ID-er fra `Shader.PropertyToID` for navn som begynner med `_CCK`, `_AudioTexture` eller `_Udon`. Globale verdier som er endret, tilbakestilles når verdenen lastes ut. |
| `WasmGlobalStateGuards` | Størrelsen på `Physics.gravity` og `Physics2D.gravity` er begrenset til 1000. Skyggeavstanden begrenses til 0 til 10000 og kaskadedelingene til 0 til 1. Verdiene må være endelige. NavMesh-data, forbindelser og agentinnstillinger som skript oppretter, spores. |
| `WasmEngineGuards` | `Light.cullingMask` fjerner alltid lag 13 til 15 fra masken (maske `57344`). `AudioClip.Create` krever 1 til 8 kanaler og 1000 til 192000 Hz. Produktet av antall lydprøver og antall kanaler kan være høyst 48 000 000. `AddComponent<AudioSource>` sender lyden til verdenens SFX-miksergruppe. `Destroy` fjerner objektet fra innholdets oppryddingsliste. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` og lignende returnerer standardverdier mens `WasmInputGate.BlockInput` er satt. |

Når en verden lastes ut, kaller `WorldManager` funksjonen `WasmGlobalStateGuards.RestoreAll()`. Den setter `Time.timeScale` tilbake til 1 og tyngdekraften tilbake til `(0, -9.81, 0)`, gjenoppretter kollisjonsmaskene for 2D-lagene og skyggeinnstillingene, og fjerner NavMesh-data, forbindelser og agentinnstillinger som skriptet opprettet.

De fleste medlemmene med grensekontroll er bare tilgjengelige i verdener. Se [Arkitektur](architecture.md#what-only-the-world-linker-has).

## Fillagring

Hele API-et er beskrevet under [Fillagring](file-storage.md). Tabellen viser grensene.

| Grense | Verdi |
| --- | --- |
| Standardkvote | `4194304` byte (4 MB) per verden (`WorldPermissions.FileStorageStorageLimit`). Brukeren kan endre lagringskvoten på siden for verdenstillatelser. |
| Tillatelse | Krever verdenstillatelsen `FileStorageApiAllowed`. API-et finnes bare i verdenslenkeren. For å opprette en fil i det gjeldende spillbygget trenger du også `FileStorageReadRawFiles`. |
| Filnavn og antall filer | `MaxFileNameCharacterLimit` er 100 tegn, og `MaxFileLimit` er 1000 filer (`FileStorageManager`). Tegnene fra `Path.GetInvalidFileNameChars()` fjernes før lengden sjekkes. |

## Nettverk

Konstantene kommer fra `WasmNetworkManager`. Se [Nettverk](networking.md) for hvordan meldingskøen og puljene bruker dem.

| Konstant | Verdi | Betydning |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Sendefrekvens en VM kan holde over tid, i byte per sekund. Telleren for sendte byte går ned med denne hastigheten. |
| `MaxBytesSendSpike` | 32768 | En pulje holdes tilbake så lenge den ville ha fått telleren til å gå over denne verdien. |
| `MaxBytesQueued` | 262144 | Meldinger forkastes hvis de ville fått VM-ens kø til å overskride denne verdien. |
| `MaxBatchBytes` | 8128 | Største tillatte pulje. En enkelt melding må få plass sammen med 15 byte med meldingshoder, så meldingsinnhold på over 8113 byte forkastes. |

## Oppstartskostnad

Første gang du bygger med CCK på en maskin, lastes .NET SDK, WASI SDK og WASM-modulen for CCK ned til mappen med CVR-byggeverktøyene. Senere bygg bruker de samme verktøyene. På klientsiden kompileres modulen første gang den lastes inn, og klienten skriver en serialisert kopi til bufferen. Senere kan klienten deserialisere kopien, noe som går mye raskere.

## Dette bør du unngå

| Unngå | Hvorfor og hva du kan gjøre i stedet |
| --- | --- |
| Lange løkker i én hendelse | Rekvisitter og avatarer får aldri mer enn 50 ms per kall etter første bilde. En tom beregningspott gir deg 2 ms. |
| Allokering av store tabeller i hvert bilde | Gjesteminnet vokser og krymper aldri. |
| Mange vertskall per skriptkomponent i hvert bilde | Hvert kall krysser grensen til verten. Ta vare på verdier som kan gjenbrukes, og samle arbeidet i puljer. |
| Oppslag for alle spillere i hvert bilde | Hold en egen liste oppdatert med `OnPlayerJoined` og `OnPlayerLeft`. |

## Kilde

| Type | Innhold |
| --- | --- |
| `WasmVM` | Beregningspott og håndtering av WASM-avbrudd. |
| `WasmManager` | Funksjonsflagg og tråden for epoketidtakeren. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Grensekontroller. |
| `WasmNetworkManager` | Nettverkskonstanter. |
| `FileStorageManager` | Grenser for antall filer og lengden på filnavn. |

## Se også

[Arkitektur](architecture.md) viser hvor tidtakeren og lenkerne ligger. [Livssyklusen til skript](runtime-lifecycle.md) viser hvilke kall som bruker av beregningspotten, og [Ytelse](performance.md) forklarer hvordan du holder deg innenfor budsjettet.
