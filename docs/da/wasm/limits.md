---
title: Grænser
description: Grænserne for tid, hukommelse, lagerplads og båndbredde i CVR WASM-scripts samt begrænsede Unity-kald og deaktiverede WASM-funktioner.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Når klienten kalder et script, afsætter scriptets virtuelle maskine (VM) et beregningsbudget i millisekunder fra sin tidspulje. Verdener får 10 til 200 ms pr. kald fra en pulje på 10 s, mens props og avatarer får 2 til 50 ms fra en pulje på 0,5 s. Overskrider et kald sit budget, afbryder Wasmtime det med en WASM-trap. Kontrolklasser begrænser desuden de mest risikable Unity-kald, fillageret har som standard en kvote på 4 MB pr. verden, og hver VM kan højst sende 8 KB/s over netværket.

## Beregningsbudget [#compute-budget]

Koden til beregningsbudgettet ligger i `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). Tabellen bruger navnene på de lokale variabler i CCK's udgave af klassen.

Hver `WasmVM` har en tidspulje målt i millisekunder. Før et kald fylder VM'en puljen op i takt med den tid, der er gået siden sidste kald, dog højst til puljens kapacitetsgrænse. Den tid, der er tilbage i puljen, afgør, hvor meget tid kaldet får, inden for et fast minimum og maksimum. Efter kaldet trækker VM'en den tid, kaldet faktisk tog, fra puljen.

| Indstilling | VM for en verden | VM for en prop eller avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms pr. sekund | 50 ms pr. sekund |
| `minEpochTime` (minimum pr. kald) | 10 ms | 2 ms |
| `maxEpochTime` (maksimum pr. kald) | 200 ms | 50 ms |

Det giver et verdensscript i gennemsnit 200 ms til beregninger pr. sekund (20 %), mens et propscript eller avatarscript får 50 ms pr. sekund (5 %). Hvis scriptet bruger tid hurtigere, end puljen fyldes op, tømmes den, og de efterfølgende kald får kun minimumsbudgettet. Fra og med det andet billede får et kald aldrig mere end maksimum eller mindre end minimum, selv hvis puljen er tom.

For det første billede gælder en særregel. Indtil VM'en har færdigbehandlet den første `PostFixedUpdate`-hændelse, kan kald bruge hele tidspuljen uden de normale grænser pr. kald. Da puljen er fuld ved opstart, kan opsætningen (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) og hændelserne i det første billede bruge op til 10 s i en verden eller 0,5 s på en prop eller avatar. Tiden måles, fra gæsten modtager kaldet, til den returnerer, så arbejdet i værtsbindingerne også tæller med.

Timertråden `WasmEpochTimer` i `WasmManager` venter, indtil budgettet er opbrugt, og kalder så `Engine.IncrementEpoch()`. Epokefristen for Wasmtimes Store er sat til én epoke, så Wasmtime afbryder gæsten med en WASM-trap, næste gang gæsten kontrollerer epoken.

### Håndtering af WASM-traps [#what-a-trap-does]

Følgerne af en WASM-trap afhænger af, hvornår afbrydelsen sker. Hvis den sker under opsætningen (`CreateInstance` eller `DeserializeInstance`), fanger VM'en `TrapException`, skriver undtagelsen til loggen og sætter `IsCrashed = true`, så VM'en ikke længere modtager hændelser.

Under fordeling af hændelser (`Update`, fysikhændelser, spilhændelser og scripthændelser) fanger `WasmVM` ikke undtagelsen i det nuværende klientbuild. Undtagelsen ender i Unitys log, mens VM'en fortsat modtager hændelser. Et script, der bruger mere end sit budget i hvert billede, bliver derfor også afbrudt i hvert billede.

Hvis du har brug for at standse en VM, markerer `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) den som gået ned.

### Variabel frekvens for FixedUpdate [#variable-fixedupdate-rate]

I CVR afhænger `Time.fixedDeltaTime` af skærmens opdateringsfrekvens hos den enkelte bruger, så værdien kan variere mellem klienter. Læs derfor `Time.fixedDeltaTime` i scriptet, da Unitys standardværdi på `0.02` ikke gælder på alle klienter.

## Funktionsflag for WASM [#wasm-feature-flags]

`WasmManager.Awake()` indstiller funktionsflagene som vist i tabellen.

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

## Hukommelse [#memory]

CVR anvender Wasmtimes standardindstillinger uden at sætte en hukommelsesgrænse eller konfigurere en ressourcebegrænser for Wasmtimes Store. Hvis `memory.grow` bliver ved med at udvide hukommelsen, begrænses væksten alene af Wasmtimes egne grænser og værtsprocessen.

## Kontrolklasser [#guards]

De genererede bindinger fører kald til flere Unity-medlemmer gennem kontrolklasserne i navnerummet `WasmScripting`, og CCK leverer kopier af klasserne. Når et kald bryder en regel, kaster kontrolklassen `InvalidOperationException`, som scriptet modtager som en almindelig undtagelse.

| Kontrolklasse | Regler |
| --- | --- |
| `WasmTextureGuards` | Teksturer og renderteksturer må højst måle 16384 langs hver akse og fylde 1 GiB hver. Klassen afviser oprettelse af teksturer uden initialisering (`createUninitialized: true`) og registrerer resultaterne fra `RenderTexture.GetTemporary`. Spillet frigiver disse resultater, når verdenen fjernes fra hukommelsen. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepterer kun de egenskabs-id'er, som `Shader.PropertyToID` har dannet ud fra navne, der begynder med `_CCK`, `_AudioTexture` eller `_Udon`. Når verdenen fjernes fra hukommelsen, nulstiller spillet de globale værdier, som scriptet har sat. |
| `WasmGlobalStateGuards` | Størrelsen af `Physics.gravity` og `Physics2D.gravity` må højst være 1000. Klassen holder skyggeafstanden mellem 0 og 10000 og grænserne mellem skyggekaskader inden for intervallet fra 0 til 1. Værdierne skal være endelige. Klassen registrerer også de NavMesh-data, forbindelser og agentindstillinger, som scripts opretter. |
| `WasmEngineGuards` | `Light.cullingMask` udelader altid lag 13 til 15 (maske `57344`). `AudioClip.Create` kræver 1 til 8 kanaler og en samplingsfrekvens på 1000 til 192000 Hz, og antallet af samples ganget med antallet af kanaler må højst være 48.000.000. `AddComponent<AudioSource>` knytter lydkilden til verdenens SFX-mixergruppe, og `Destroy` fjerner objektet fra indholdets oprydningsliste. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` og tilsvarende kald giver standardværdier, så længe flaget `WasmInputGate.BlockInput` er sat. |

Når en verden fjernes fra hukommelsen, kalder `WorldManager` `WasmGlobalStateGuards.RestoreAll()`, som sætter `Time.timeScale` tilbage til 1 og tyngdekraften til `(0, -9.81, 0)`. Kaldet gendanner også 2D-lagenes kollisionsmasker og skyggeindstillingerne og fjerner de NavMesh-data, forbindelser og agentindstillinger, som scriptet har oprettet.

Som det fremgår af [Arkitektur](architecture.md#what-only-the-world-linker-has), er de fleste af de medlemmer, kontrolklasserne omfatter, forbeholdt verdener.

## Fillager [#file-storage]

[Fillager](file-storage.md) dækker hele API'et. Tabellen viser de grænser, der gælder for det.

| Grænse | Værdi |
| --- | --- |
| Standardkvote | `4194304` byte (4 MB) pr. verden (`WorldPermissions.FileStorageStorageLimit`). På siden med verdenstilladelser kan brugeren ændre kvoten. |
| Tilladelse | API'et findes kun i verdenslinkeren og kræver verdenstilladelsen `FileStorageApiAllowed`. I det nuværende klientbuild kræves også `FileStorageReadRawFiles` for at oprette en fil. |
| Filnavne og antal filer | `MaxFileNameCharacterLimit` sætter en grænse på 100 tegn pr. filnavn, og `MaxFileLimit` sætter en grænse på 1000 filer (`FileStorageManager`). Tegn, som `Path.GetInvalidFileNameChars()` returnerer, fjernes fra filnavnet, før længden kontrolleres. |

## Netværk [#networking]

Tabellen viser konstanterne fra `WasmNetworkManager`, og [Netværk](networking.md) gennemgår, hvordan de styrer beskedkøen og samlingen af beskeder.

| Konstant | Værdi | Betydning |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Grænsen for, hvor hurtigt en VM kan sende over tid. Tælleren for afsendte byte falder med denne hastighed. |
| `MaxBytesSendSpike` | 32768 | Afsendelsen af en gruppe beskeder venter, så længe den ville få tælleren til at overskride grænsen. |
| `MaxBytesQueued` | 262144 | En besked kasseres, hvis den ville få køen for den pågældende VM til at overskride grænsen. |
| `MaxBatchBytes` | 8128 | Det maksimale antal byte i en gruppe beskeder. En enkelt besked skal kunne være i gruppen sammen med 15 byte til beskedhoveder, så beskeder med over 8113 byte nyttedata kasseres. |

## Første build og indlæsning [#startup-cost]

Første gang CCK bygger på en maskine, henter det .NET SDK, WASI SDK og sit WASM-modul til mappen med CVR's buildværktøjer, så de kan genbruges ved senere builds. Klienten kompilerer modulet ved første indlæsning og gemmer en serialiseret kopi i cachen. Næste gang kan klienten nøjes med at deserialisere kopien, hvilket går meget hurtigere.

## Ydeevneproblemer og alternativer [#things-to-avoid]

| Belastning | Konsekvenser og alternativer |
| --- | --- |
| Lange løkker under en enkelt hændelse | På props og avatarer er grænsen 50 ms pr. kald, og er puljen tom, får kaldet kun 2 ms. |
| Allokering af store arrays i hvert billede | Gæstens hukommelse vokser, men skrumper aldrig igen. |
| Mange værtskald pr. scriptkomponent i hvert billede | Hvert kald krydser grænsen fra gæst til vært, så gem værdierne i cachen og saml arbejdet i færre kald. |
| Forespørgsler på alle spillere i hvert billede | Vedligehold en liste over spillerne med `OnPlayerJoined` og `OnPlayerLeft`. |

## Kilde [#source]

| Type | Rolle |
| --- | --- |
| `WasmVM` | Styrer tidspuljen og håndterer WASM-traps. |
| `WasmManager` | Indstiller funktionsflagene og står for tråden, der styrer epoketimeren. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Kontrolklasser. |
| `WasmNetworkManager` | Definerer netværkskonstanterne. |
| `FileStorageManager` | Begrænser antallet af filer og længden på filnavnene. |

## Relaterede sider [#related]

[Arkitektur](architecture.md) viser, hvor timeren og linkerne ligger, mens [Kørselsforløb](runtime-lifecycle.md) gennemgår de kald, der trækker på tidspuljen. I [Ydeevne](performance.md) kan du læse, hvordan du holder scriptet inden for budgettet.
