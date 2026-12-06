---
title: Limieten
description: Limieten voor rekentijd, geheugen, bestandsopslag en netwerkverkeer van WASM-scripts in CVR, met een overzicht van begrensde Unity-aanroepen en uitgeschakelde WASM-functies.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Voor iedere scriptaanroep bepaalt de VM op basis van de tijdreserve een rekenbudget in milliseconden. Uit een reserve van 10 s krijgt een wereld 10 tot 200 ms per aanroep, terwijl props en avatars 2 tot 50 ms per aanroep krijgen uit een reserve van 0,5 s. Zodra een aanroep het budget overschrijdt, breekt een WASM-trap de uitvoering af. Daarnaast begrenzen beveiligingsklassen Unity-aanroepen die extra risico’s met zich meebrengen, geldt voor bestandsopslag een standaardquotum van 4 MB per wereld en is het netwerkverkeer begrensd op 8 KB/s per VM.

## Rekenbudget [#compute-budget]

Het rekenbudget is geïmplementeerd in `WasmScripting.WasmVM` (`StartEpochTimer` en `StopEpochTimer`). De tabel noemt de lokale variabelen uit de CCK-versie van die klasse.

Elke `WasmVM` houdt een tijdreserve bij in milliseconden. Vóór een aanroep vult de VM die reserve aan naar rato van de werkelijk verstreken tijd sinds de vorige aanroep, tot maximaal de capaciteit van de reserve. De VM neemt de beschikbare tijd als rekenbudget en past daarop het minimum en maximum per aanroep toe. Na afloop trekt de VM de werkelijk gebruikte tijd van de reserve af.

| Instelling | VM voor een wereld | VM voor een prop of avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms per seconde | 50 ms per seconde |
| `minEpochTime` (ondergrens per aanroep) | 10 ms | 2 ms |
| `maxEpochTime` (bovengrens per aanroep) | 200 ms | 50 ms |

Een wereldscript kan zo gemiddeld 200 ms rekentijd per verstreken seconde gebruiken (20 %), tegenover 50 ms per seconde (5 %) voor een prop- of avatarscript. Als een script sneller tijd verbruikt dan de VM aanvult, loopt de reserve leeg en krijgen volgende aanroepen alleen het minimumbudget. Na het eerste frame valt het budget per aanroep altijd tussen de onder- en bovengrens, ook als de reserve leeg is.

Het eerste frame vormt een uitzondering. Tot de eerste afhandeling van `PostFixedUpdate` is afgerond, is de hele reserve beschikbaar en gelden de grenzen per aanroep niet. Omdat een nieuwe VM met een volle reserve begint, hebben de initialisatie (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) en de gebeurtenissen van het eerste frame samen maximaal 10 s in een wereld of 0,5 s in een prop of avatar. Voor het budget telt alle tijd vanaf binnenkomst in de gastmodule tot het einde van de aanroep, inclusief de tijd die de aanroep in hostbindings doorbrengt.

De thread `WasmEpochTimer` in `WasmManager` wacht tot de tijd voor de aanroep is verstreken en roept dan `Engine.IncrementEpoch()` aan. De epochdeadline van de store bedraagt één epoch, waardoor de gastmodule bij de eerstvolgende epochcontrole stopt met een WASM-trap.

### Afhandeling van WASM-traps [#what-a-trap-does]

De afhandeling hangt af van het moment waarop de trap optreedt. Tijdens de initialisatie (`CreateInstance` of `DeserializeInstance`) vangt de VM de `TrapException` op, schrijft die naar het logbestand en stelt `IsCrashed = true` in. Vanaf dat moment ontvangt de VM geen gebeurtenissen meer.

Als de trap optreedt bij het doorgeven van gebeurtenissen (`Update`, fysicagebeurtenissen, spelgebeurtenissen en scriptgebeurtenissen), vangt `WasmVM` de uitzondering in deze build niet op. Unity schrijft de uitzondering naar het logbestand en de VM blijft gebeurtenissen ontvangen. Overschrijdt een script in elk frame zijn budget, dan treedt dus in elk frame opnieuw een WASM-trap op.

Roep `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) aan om een VM bewust te stoppen door die als gecrasht te markeren.

### Variabele frequentie van FixedUpdate [#variable-fixedupdate-rate]

Omdat `Time.fixedDeltaTime` in CVR de verversingsfrequentie van het scherm van de gebruiker volgt, kan de waarde per client verschillen. Lees daarom `Time.fixedDeltaTime` uit en ga niet uit van de Unity-standaardwaarde `0.02`.

## Instellingen voor WASM-functies [#wasm-feature-flags]

`WasmManager.Awake()` bepaalt welke WASM-functies zijn ingeschakeld.

| Functie | Instelling |
| --- | --- |
| Onderbreking via epochs | Ingeschakeld |
| Referentietypen | Ingeschakeld |
| Meerdere retourwaarden | Ingeschakeld |
| Bulkgeheugenbewerkingen | Ingeschakeld |
| Debuginformatie | Ingeschakeld |
| SIMD | Ingeschakeld |
| WASM-uitzonderingen | Ingeschakeld via `WithWasmExceptions(true)` in de configuratie van `CVR.Wasmtime` |
| Threads | Uitgeschakeld |

## Geheugen [#memory]

CVR configureert geen geheugenlimiet of begrenzer voor de store, zodat de standaardinstellingen van Wasmtime gelden. Bij aanhoudende groei door `memory.grow` stellen alleen Wasmtime zelf en het hostproces grenzen.

## Beveiligingsklassen [#guards]

De gegenereerde bindings gebruiken beveiligingsklassen in de naamruimte `WasmScripting` om aanroepen van verschillende Unity-API-elementen te controleren. De CCK bevat kopieën van die klassen. Als een aanroep niet door een beveiligingscontrole komt, ontvangt het script een `InvalidOperationException` als gewone uitzondering.

| Beveiligingsklasse | Wat de klasse afdwingt |
| --- | --- |
| `WasmTextureGuards` | De maximale textuurafmeting is 16384 per as, met een limiet van 1 GiB per textuur of rendertextuur. De controle weigert het aanmaken van een textuur zonder initialisatie (`createUninitialized: true`). Het spel houdt bij welke rendertexturen `RenderTexture.GetTemporary` teruggeeft en geeft ze vrij zodra het de wereld ontlaadt. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepteert alleen de eigenschaps-ID’s die `Shader.PropertyToID` teruggeeft voor namen die beginnen met `_CCK`, `_AudioTexture` of `_Udon`. Bij het ontladen van de wereld herstelt het spel de waarden van gewijzigde globale shadereigenschappen. |
| `WasmGlobalStateGuards` | De grootte van `Physics.gravity` en `Physics2D.gravity` bedraagt hoogstens 1000. Voor de schaduwafstand geldt een bereik van 0 tot 10000 en voor de grenzen tussen schaduwcascades een bereik van 0 tot 1. De waarden moeten eindig zijn. Het spel registreert de NavMesh-gegevens, koppelingen en agentinstellingen die scripts aanmaken. |
| `WasmEngineGuards` | Bij `Light.cullingMask` vallen de lagen 13 tot en met 15 altijd uit het laagmasker (masker `57344`). `AudioClip.Create` vereist 1 tot 8 kanalen en een samplefrequentie van 1000 tot 192000 Hz. Het product van het aantal samples en het aantal kanalen mag hoogstens 48.000.000 zijn. `AddComponent<AudioSource>` koppelt de audiobron aan de SFX-mixergroep van de wereld. `Destroy` schrapt het object van de opruimlijst van de content. |
| `WasmInputGate` | Functies als `Input.GetKey`, `GetAxis` en `GetMouseButton` geven hun standaardwaarden terug zolang `WasmInputGate.BlockInput` actief is. |

Wanneer een wereld wordt ontladen, roept `WorldManager` de methode `WasmGlobalStateGuards.RestoreAll()` aan. Die herstelt `Time.timeScale` naar 1 en de zwaartekracht naar `(0, -9.81, 0)`, zet de botsingsmaskers voor 2D-lagen en de schaduwinstellingen terug en verwijdert alle NavMesh-gegevens, koppelingen en agentinstellingen die het script heeft aangemaakt.

[Architectuur](architecture.md#what-only-the-world-linker-has) vermeldt welke API-elementen uitsluitend in werelden beschikbaar zijn. Dat geldt ook voor de meeste API-elementen met deze beveiligingscontroles.

## Bestandsopslag [#file-storage]

De tabel geeft de limieten voor bestandsopslag. De pagina [Bestandsopslag](file-storage.md) beschrijft de volledige API.

| Limiet | Waarde |
| --- | --- |
| Standaardquotum | `4194304` bytes (4 MB) per wereld (`WorldPermissions.FileStorageStorageLimit`), aanpasbaar door de gebruiker op de pagina met wereldrechten. |
| Toegangsrecht | Voor de API, die alleen in de wereldlinker beschikbaar is, geldt het wereldrecht `FileStorageApiAllowed`. Om bestanden aan te maken is in de huidige build ook `FileStorageReadRawFiles` vereist. |
| Lengte van bestandsnamen en aantal bestanden | `MaxFileNameCharacterLimit` begrenst bestandsnamen op 100 tekens en `MaxFileLimit` het aantal bestanden op 1000 (`FileStorageManager`). Het spel verwijdert tekens uit `Path.GetInvalidFileNameChars()` voordat het de lengte controleert. |

## Netwerkcommunicatie [#networking]

`WasmNetworkManager` definieert de onderstaande constanten. [Netwerkcommunicatie](networking.md) beschrijft hoe ze het gedrag van de wachtrij en het bundelen van berichten bepalen.

| Constante | Waarde | Betekenis |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | De verzendsnelheid die een VM langdurig kan aanhouden. De teller voor verzonden bytes daalt met dit aantal bytes per seconde. |
| `MaxBytesSendSpike` | 32768 | Het spel houdt een bundel tegen zolang verzending de teller boven deze grens zou brengen. |
| `MaxBytesQueued` | 262144 | Het spel verwerpt berichten die de wachtrij van de VM boven deze grens zouden brengen. |
| `MaxBatchBytes` | 8128 | De maximale omvang van een bundel. Omdat een bericht samen met 15 bytes aan headers in één bundel moet passen, verwerpt het spel payloads van meer dan 8113 bytes. |

## Opstartkosten [#startup-cost]

Bij de eerste build op een computer downloadt de CCK de .NET SDK, de WASI SDK en de WASM-module van de CCK naar de map met CVR-buildtools, waar ze voor volgende builds beschikbaar blijven. De client compileert de module bij het eerste laden en bewaart een geserialiseerde kopie in de cache. Daarna gaat het laden veel sneller doordat de client die kopie deserialiseert.

## Valkuilen bij scriptontwikkeling [#things-to-avoid]

| Te vermijden handeling | Gevolg of alternatief |
| --- | --- |
| Lange lussen bij de afhandeling van één gebeurtenis | Na het eerste frame geldt voor props en avatars een harde bovengrens van 50 ms per aanroep. Bij een lege tijdreserve is slechts 2 ms beschikbaar. |
| In elk frame geheugen toewijzen voor grote arrays | Als het gastgeheugen hierdoor groeit, is die groei blijvend. |
| Veel hostaanroepen per scriptinstantie in elk frame | Bij iedere aanroep gaat de uitvoering over van de gastmodule naar de host. Bewaar waarden in een cache en bundel het werk. |
| Alle spelers in elk frame opvragen | Houd met `OnPlayerJoined` en `OnPlayerLeft` een eigen spelerslijst bij. |

## Bron [#source]

| Type | Rol |
| --- | --- |
| `WasmVM` | Beheer van de tijdreserve en afhandeling van WASM-traps. |
| `WasmManager` | Instellingen voor WASM-functies en de timerthread die het budget bewaakt. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Beveiligingsklassen. |
| `WasmNetworkManager` | Constanten voor netwerkcommunicatie. |
| `FileStorageManager` | Beperkt het aantal bestanden en de lengte van bestandsnamen. |

## Verwante onderwerpen [#related]

[Architectuur](architecture.md) plaatst de timer en de linkers in de runtime. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) geeft aan welke aanroepen de tijdreserve aanspreken. [Prestaties](performance.md) beschrijft hoe scripts binnen het rekenbudget kunnen blijven.
