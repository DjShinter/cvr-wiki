---
title: Grenser
description: Grenser for kjøretid, minne, lagringsplass og båndbredde for WASM-skript i CVR, med begrensninger for Unity-kall og oversikt over deaktiverte WASM-funksjoner.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Ved hvert kall inn i et skript henter den virtuelle maskinen (VM-en) et budsjett i millisekunder fra sin egen beregningspott. Verdener får fra 10 til 200 ms per kall fra en pott på 10 s, mens propper og avatarer får fra 2 til 50 ms fra en pott på 0,5 s. Overskrider kallet budsjettet, utløser det et WASM-avbrudd. Vaktklasser begrenser i tillegg Unity-kall som krever ekstra kontroll. Fillagring har en standardkvote på 4 MB per verden, og nettverkstrafikken har en grense på 8 KB/s per VM.

## Beregningsbudsjett [#compute-budget]

`WasmScripting.WasmVM` styrer tidsbudsjettet gjennom `StartEpochTimer` og `StopEpochTimer`. Variabelnavnene i tabellen er hentet fra de lokale variablene i CCKs kopi av klassen.

Hver `WasmVM` fører en beregningspott i millisekunder. Før et kall fyller VM-en på potten ut fra tiden som har gått siden forrige kall, opp til pottens kapasitet. Det som er tilgjengelig i potten, blir budsjettet for kallet, justert til nedre eller øvre grense ved behov. Når kallet returnerer, trekker VM-en tiden kallet faktisk brukte, fra potten.

| Innstilling | VM for verden | VM for prop eller avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms per sekund | 50 ms per sekund |
| `minEpochTime` (minste budsjett per kall) | 10 ms | 2 ms |
| `maxEpochTime` (største budsjett per kall) | 200 ms | 50 ms |

I praksis kan et verdensskript i gjennomsnitt bruke 200 ms på beregning for hvert sekund som går (20 %), mens et propskript eller avatarskript kan bruke 50 ms per sekund (5 %). Hvis skriptet bruker mer tid enn potten får tilført, tømmes potten, slik at senere kall bare får minstebudsjettet. Etter det første bildet ligger budsjettet for hvert kall alltid mellom nedre og øvre grense, også når potten er tom.

Fram til den første utsendingen av `PostFixedUpdate` er ferdig, kan kallet bruke hele potten uten de vanlige grensene. En ny VM starter med full pott, slik at oppsettet (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) og hendelsene i det første bildet kan bruke opptil 10 s i en verden og 0,5 s i en prop eller avatar. Budsjettet gjelder hele tiden som går fra kallet kommer inn i gjesten til det returnerer, så arbeidet i vertsbindingene teller også med.

Tråden `WasmEpochTimer` i `WasmManager` håndhever tidsbudsjettet ved å vente til tiden er ute og så kalle `Engine.IncrementEpoch()`. Wasmtime-lageret har en frist på én epoke, slik at gjestens kjøring avbrytes ved neste epokekontroll.

### Følger av et WASM-avbrudd [#what-a-trap-does]

Følgene av et avbrudd avhenger av når det skjer. Hvis avbruddet skjer under oppsettet (`CreateInstance` eller `DeserializeInstance`), fanger og logger VM-en `TrapException` og setter `IsCrashed = true`. En VM som er merket som krasjet, mottar ingen flere hendelser.

Hvis avbruddet skjer under utsending av hendelser (`Update`, fysikkhendelser, spillhendelser og skripthendelser), lar `WasmVM` unntaket gå videre til Unitys logg i denne spillbuilden. VM-en fortsetter å motta hendelser, slik at et skript som overskrider budsjettet i hvert bilde, også blir avbrutt i hvert bilde.

Vil du stoppe en VM fra skriptet, kan du merke den som krasjet med `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`).

### FixedUpdate-frekvens per klient [#variable-fixedupdate-rate]

I CVR følger `Time.fixedDeltaTime` oppdateringsfrekvensen til brukerens skjerm, slik at verdien kan variere mellom klienter. Les `Time.fixedDeltaTime` direkte, siden verdien kan avvike fra Unitys standard på `0.02`.

## Funksjonsflagg for WASM [#wasm-feature-flags]

`WasmManager.Awake()` setter funksjonsflaggene i tabellen.

| Funksjon | Innstilling |
| --- | --- |
| Epokeavbrudd | Aktivert |
| Referansetyper | Aktivert |
| Flere returverdier | Aktivert |
| Operasjoner på minneblokker | Aktivert |
| Feilsøkingsinformasjon | Aktivert |
| SIMD | Aktivert |
| WASM-unntak | Aktivert med `WithWasmExceptions(true)` i konfigurasjonen for `CVR.Wasmtime` |
| Tråder | Ikke aktivert |

## Minne [#memory]

Spillet bruker standardinnstillingene i Wasmtime, siden det verken angir en egen minnegrense eller konfigurerer en ressursbegrenser for Wasmtime-lageret. Hvis skriptet kaller `memory.grow` ukontrollert, kan minnet fortsette å vokse helt til det når en grense i Wasmtime eller vertsprosessen.

## Grensekontroller [#guards]

De genererte bindingene lar vaktklasser i navnerommet `WasmScripting` kontrollere flere Unity-medlemmer. CCK har kopier av disse klassene. Når et kall bryter en grense, kaster vaktklassen `InvalidOperationException`, som skriptet mottar som et vanlig unntak.

| Grensekontroll | Regler og virkemåte |
| --- | --- |
| `WasmTextureGuards` | Teksturer og renderteksturer kan ha dimensjoner på opptil 16 384 per akse og bruke høyst 1 GiB hver. Klassen avviser forsøk på å opprette uinitialiserte teksturer (`createUninitialized: true`) og holder oversikt over resultatene fra `RenderTexture.GetTemporary`, slik at spillet kan frigjøre dem når det laster ut verdenen. |
| `WasmShaderGuards` | `Shader.SetGlobal*` godtar bare egenskaps-ID-er fra `Shader.PropertyToID` der egenskapsnavnet begynner med `_CCK`, `_AudioTexture` eller `_Udon`. Når spillet laster ut verdenen, tilbakestiller det de globale verdiene som er endret. |
| `WasmGlobalStateGuards` | Klassen begrenser størrelsen på `Physics.gravity` og `Physics2D.gravity` til 1000, skyggeavstanden til intervallet fra 0 til 10 000 og kaskadegrensene til intervallet fra 0 til 1. Verdiene må være endelige. Klassen holder også oversikt over NavMesh-data, forbindelser og agentinnstillinger som skript oppretter. |
| `WasmEngineGuards` | Ved skriving til `Light.cullingMask` fjerner klassen alltid lag 13 til 15 fra masken (maske `57344`). `AudioClip.Create` krever fra 1 til 8 kanaler og fra 1000 til 192 000 Hz, og antallet lydprøver ganget med antallet kanaler kan være høyst 48 000 000. `AddComponent<AudioSource>` kobler lydkilden til verdenens SFX-miksergruppe. `Destroy` tar objektet ut av oppryddingslisten for innholdet. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` og tilsvarende metoder returnerer standardverdiene sine så lenge `WasmInputGate.BlockInput` er satt. |

Ved utlasting av en verden kaller `WorldManager` metoden `WasmGlobalStateGuards.RestoreAll()`, som setter `Time.timeScale` tilbake til 1 og tyngdekraften tilbake til `(0, -9.81, 0)`. Metoden gjenoppretter også kollisjonsmaskene for 2D-lagene og skyggeinnstillingene og fjerner NavMesh-data, forbindelser og agentinnstillinger som skriptet har opprettet.

[Arkitektur](architecture.md#what-only-the-world-linker-has) viser hvilke medlemmer som er forbeholdt verdener. Det gjelder de fleste medlemmene som har grensekontroll.

## Fillagring [#file-storage]

[Fillagring](file-storage.md) beskriver hele API-et. Grensene for bruk av API-et står i tabellen.

| Grense | Verdi |
| --- | --- |
| Standardkvote | `4194304` byte (4 MB) per verden (`WorldPermissions.FileStorageStorageLimit`). På siden for verdenstillatelser kan brukeren endre lagringskvoten. |
| Tillatelse | API-et krever verdenstillatelsen `FileStorageApiAllowed` og finnes bare i verdenslenkeren. I gjeldende spillbuild krever filoppretting også `FileStorageReadRawFiles`. |
| Filnavn og antall filer | `MaxFileNameCharacterLimit` setter grensen til 100 tegn, og `MaxFileLimit` setter grensen til 1000 filer (`FileStorageManager`). Spillet fjerner tegnene som `Path.GetInvalidFileNameChars()` returnerer, før det kontrollerer lengden på filnavnet. |

## Nettverk [#networking]

`WasmNetworkManager` definerer konstantene i tabellen. [Nettverk](networking.md) forklarer hvordan de styrer meldingskøen og sendingen i puljer.

| Konstant | Verdi | Betydning |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Sendehastigheten en VM kan holde over tid, i byte per sekund. Telleren for sendte byte synker med samme antall byte per sekund. |
| `MaxBytesSendSpike` | 32768 | Spillet venter med å sende en pulje så lenge puljen ville løftet telleren over denne grensen. |
| `MaxBytesQueued` | 262144 | Spillet forkaster meldinger som ville gjort at VM-ens kø overskred grensen. |
| `MaxBatchBytes` | 8128 | Maksimal størrelse på en pulje. En enkelt melding må få plass sammen med 15 byte til meldingshoder, så spillet forkaster meldinger med mer enn 8113 byte innhold. |

## Tidsbruk ved første build og innlasting [#startup-cost]

Første gang du bygger med CCK på en maskin, laster CCK ned .NET SDK, WASI SDK og CCKs WASM-modul til mappen for CVRs byggeverktøy, slik at senere builds kan bruke de samme verktøyene. Klienten kompilerer modulen ved første innlasting og skriver en serialisert kopi til mellomlageret. Ved senere innlastinger deserialiserer den kopien, noe som går langt raskere.

## Ressurskrevende skriptmønstre [#things-to-avoid]

| Mønster å unngå | Konsekvens og eventuelt alternativ |
| --- | --- |
| Lange løkker i én hendelse | Etter første bilde er 50 ms den øvre grensen per kall i propper og avatarer. Når beregningspotten er tom, får kallet bare 2 ms. |
| Minnetildeling til store tabeller for hvert bilde | Gjesteminnet vokser uten å krympe igjen. |
| Mange vertskall fra hver skriptkomponent for hvert bilde | Hvert kall innebærer en overgang fra gjesten til verten. Mellomlagre verdier og samle arbeidet i puljer. |
| Gjentatte oppslag om alle spillerne for hvert bilde | Før en egen spillerliste og oppdater den med `OnPlayerJoined` og `OnPlayerLeft`. |

## Kilde [#source]

| Type | Ansvarsområde |
| --- | --- |
| `WasmVM` | Beregningspotten og håndtering av WASM-avbrudd. |
| `WasmManager` | Funksjonsflaggene og tråden som håndhever epokefristen. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Grensekontroll av Unity-kall. |
| `WasmNetworkManager` | Nettverkskonstanter. |
| `FileStorageManager` | Grensene for filantall og filnavnlengde. |

## Se også [#related]

[Arkitektur](architecture.md) viser hvor tidtakeren og lenkerne ligger, mens [Skriptets livssyklus](runtime-lifecycle.md) beskriver hvilke kall som bruker tid fra beregningspotten. [Ytelse](performance.md) forklarer hvordan du kan holde skriptet innenfor budsjettet.
