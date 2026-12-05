---
title: Limieten
description: Hoeveel tijd, geheugen, opslagruimte en bandbreedte een CVR WASM-script krijgt, welke Unity-aanroepen begrensd zijn en welke WASM-functies uitstaan.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

Elke aanroep naar een script krijgt een rekenbudget in milliseconden uit de tijdreserve van zijn VM. Een wereld krijgt 10 tot 200 ms per aanroep uit een reserve van 10 s. Props en avatars krijgen 2 tot 50 ms uit een reserve van 0,5 s. Overschrijdt een aanroep het budget, dan stopt hij met een WASM-trap. Daarnaast begrenzen beveiligingsklassen de riskantere Unity-aanroepen, is het opslagquotum standaard 4 MB per wereld en geldt er voor netwerkverkeer een limiet van 8 KB/s per VM.

## Rekenbudget

De bron is `WasmScripting.WasmVM` (`StartEpochTimer`, `StopEpochTimer`). De CCK-versie van de klasse gebruikt de lokale variabelen hieronder.

Elke `WasmVM` houdt een tijdreserve in milliseconden bij. Vóór een aanroep vult de VM de reserve aan op basis van de tijd die sinds de vorige aanroep is verstreken, tot de maximale capaciteit. Het budget voor de aanroep is de beschikbare tijd in de reserve, met een minimum en een maximum per aanroep. Zodra de aanroep terugkeert, trekt de VM de werkelijk gebruikte tijd van de reserve af.

| Instelling | VM voor een wereld | VM voor een prop of avatar |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 200 ms per seconde | 50 ms per seconde |
| `minEpochTime` (minimum per aanroep) | 10 ms | 2 ms |
| `maxEpochTime` (maximum per aanroep) | 200 ms | 50 ms |

In de praktijk krijgt een wereldscript gemiddeld 200 ms rekentijd per verstreken seconde (20 %) en een prop- of avatarscript 50 ms per seconde (5 %). Gebruik je meer, dan raakt de tijdreserve op en krijgen latere aanroepen alleen het minimum. Na het eerste frame krijgt een aanroep altijd minstens het minimum en hoogstens het maximum, ook als de reserve leeg is.

Voor het eerste frame geldt een uitzondering. Tot de eerste verwerking van `PostFixedUpdate` klaar is, telt de hele reserve mee en gelden de gebruikelijke grenzen per aanroep niet. Een nieuwe VM begint met een volle reserve. Daardoor kunnen de initialisatie (`scripting_initialize`, `scripting_create_instance`, `scripting_deserialize_instance`) en de gebeurtenissen van het eerste frame samen tot 10 s gebruiken in een wereld of tot 0,5 s in een prop of avatar. Het budget loopt vanaf het moment dat de gastmodule de aanroep ontvangt totdat die terugkeert. Tijd die de aanroep in hostbindings doorbrengt, telt dus ook mee.

De thread `WasmEpochTimer` in `WasmManager` bewaakt dit budget. Hij wacht tot het budget op is en roept dan `Engine.IncrementEpoch()` aan. De epochdeadline van de store is 1. Bij de volgende epochcontrole stopt de gastmodule daardoor met een WASM-trap.

### Wat er bij een WASM-trap gebeurt

Dat hangt af van het moment. Tijdens de initialisatie (`CreateInstance` of `DeserializeInstance`) vangt de VM de `TrapException` op, schrijft die naar het logbestand en zet `IsCrashed = true`. Een gecrashte VM krijgt geen gebeurtenissen meer door.

Tijdens het doorgeven van gebeurtenissen (`Update`, fysica-, spel- en scriptgebeurtenissen) vangt `WasmVM` de WASM-trap in deze build niet op. De uitzondering komt in het logbestand van Unity terecht en de VM blijft volgende gebeurtenissen ontvangen. Een script dat elk frame het budget overschrijdt, geeft dus ook elk frame een WASM-trap.

Wil je een VM bewust stoppen, dan kun je die met `WasmUtils.CrashVM()` (`WasmUtils_fn_CrashVM_1`) als gecrasht markeren.

### Variabele frequentie van FixedUpdate

In CVR volgt `Time.fixedDeltaTime` de verversingsfrequentie van het scherm van de gebruiker en kan de waarde dus per client verschillen. Lees `Time.fixedDeltaTime` uit, want de standaardwaarde `0.02` van Unity is hier niet altijd van toepassing.

## Instellingen voor WASM-functies

`WasmManager.Awake()` stelt het volgende in.

| Functie | Instelling |
| --- | --- |
| Onderbreking via epochs | Ingeschakeld |
| Referentietypen | Ingeschakeld |
| Meerdere retourwaarden | Ingeschakeld |
| Bulkgeheugenbewerkingen | Ingeschakeld |
| Debuginformatie | Ingeschakeld |
| SIMD | Ingeschakeld |
| WASM-uitzonderingen | Ingeschakeld (`WithWasmExceptions(true)` in de configuratie van `CVR.Wasmtime`) |
| Threads | Uitgeschakeld |

## Geheugen

CVR stelt geen geheugenlimiet of begrenzer voor de store in. De standaardinstellingen van Wasmtime gelden dus. Als `memory.grow` uit de hand loopt, begrenzen alleen Wasmtime zelf en het hostproces de groei.

## Beveiligingsklassen

De gegenereerde bindings laten verschillende Unity-leden via beveiligingsklassen in de naamruimte `WasmScripting` lopen. De CCK bevat kopieën van die klassen. Bij een overtreding krijgt je script een `InvalidOperationException` als gewone uitzondering.

| Beveiligingsklasse | Wat de klasse afdwingt |
| --- | --- |
| `WasmTextureGuards` | Texturen mogen per as hoogstens 16384 groot zijn. Per textuur of rendertextuur geldt een maximum van 1 GiB. Je mag geen textuur zonder initialisatie aanmaken (`createUninitialized: true`). Het spel houdt de resultaten van `RenderTexture.GetTemporary` bij en geeft ze vrij wanneer de wereld wordt ontladen. |
| `WasmShaderGuards` | `Shader.SetGlobal*` accepteert alleen eigenschaps-ID's uit `Shader.PropertyToID` voor namen die beginnen met `_CCK`, `_AudioTexture` of `_Udon`. Gewijzigde globale shadereigenschappen worden teruggezet wanneer de wereld wordt ontladen. |
| `WasmGlobalStateGuards` | De grootte van `Physics.gravity` en `Physics2D.gravity` is maximaal 1000. De schaduwafstand wordt begrensd op 0 tot 10000 en de grenzen tussen schaduwcascades op 0 tot 1. Waarden moeten eindig zijn. Het spel houdt bij welke NavMesh-gegevens, koppelingen en agentinstellingen scripts aanmaken. |
| `WasmEngineGuards` | `Light.cullingMask` verwijdert altijd de lagen 13 tot en met 15 uit het masker (masker `57344`). `AudioClip.Create` vereist 1 tot 8 kanalen, 1000 tot 192000 Hz en maximaal 48.000.000 voor het aantal samples maal het aantal kanalen. `AddComponent<AudioSource>` stuurt de bron naar de SFX-mixergroep van de wereld. `Destroy` haalt het object van de lijst met nog op te ruimen objecten van de content. |
| `WasmInputGate` | `Input.GetKey`, `GetAxis`, `GetMouseButton` en vergelijkbare functies geven standaardwaarden terug zolang `WasmInputGate.BlockInput` actief is. |

Bij het ontladen van een wereld roept `WorldManager` de methode `WasmGlobalStateGuards.RestoreAll()` aan. Die zet `Time.timeScale` terug op 1 en de zwaartekracht op `(0, -9.81, 0)`, herstelt de botsingsmaskers voor 2D-lagen en de schaduwinstellingen en verwijdert alle NavMesh-gegevens, koppelingen en agentinstellingen die het script heeft aangemaakt.

De meeste leden met deze beveiligingscontroles zijn alleen beschikbaar in werelden. Zie [Architectuur](architecture.md#what-only-the-world-linker-has).

## Bestandsopslag

De volledige API staat bij [Bestandsopslag](file-storage.md). Hieronder staan de limieten.

| Limiet | Waarde |
| --- | --- |
| Standaardquotum | `4194304` bytes (4 MB) per wereld (`WorldPermissions.FileStorageStorageLimit`). De gebruiker kan het opslagquotum aanpassen op de pagina met wereldrechten. |
| Toegangsrecht | Je hebt het wereldrecht `FileStorageApiAllowed` nodig. De API bestaat alleen in de wereldlinker. In de huidige build van het spel heb je ook `FileStorageReadRawFiles` nodig om een bestand aan te maken. |
| Bestandsnamen en aantal bestanden | `MaxFileNameCharacterLimit` is 100 en `MaxFileLimit` is 1000 bestanden (`FileStorageManager`). Tekens uit `Path.GetInvalidFileNameChars()` worden verwijderd voordat het spel de lengte controleert. |

## Netwerkcommunicatie

Deze constanten komen uit `WasmNetworkManager`. Bij [Netwerkcommunicatie](networking.md) lees je hoe de wachtrij en het bundelen van berichten ermee omgaan.

| Constante | Waarde | Betekenis |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Aanhoudende verzendsnelheid per VM. De teller voor verzonden bytes loopt met deze snelheid terug. |
| `MaxBytesSendSpike` | 32768 | Een bundel blijft wachten zolang die de teller boven deze waarde zou brengen. |
| `MaxBytesQueued` | 262144 | Het spel laat berichten vallen als de wachtrij van de VM anders boven deze waarde zou komen. |
| `MaxBatchBytes` | 8128 | Maximale grootte van een bundel. Een bericht plus 15 bytes aan headers moet erin passen. Het spel laat payloads van meer dan 8113 bytes daarom vallen. |

## Opstartkosten

Bij de eerste build op een computer downloadt de CCK de .NET SDK, de WASI SDK en de CCK WASM-module naar de map met CVR-buildtools. Volgende builds gebruiken die downloads opnieuw. De client compileert de module de eerste keer dat hij die laadt en schrijft een geserialiseerde kopie naar de cache. Bij volgende keren laadt hij de module veel sneller door die kopie te deserialiseren.

## Wat je beter kunt vermijden

| Vermijd | Waarom en wat je kunt doen |
| --- | --- |
| Lange lussen in één gebeurtenis | Na het eerste frame is 50 ms de bovengrens per aanroep voor props en avatars. Met een lege tijdreserve blijft daar 2 ms van over. |
| Elk frame grote arrays aanmaken | Het gastgeheugen groeit en krimpt nooit. |
| Veel hostaanroepen per frame per behaviour | Voor elke aanroep moet de gastmodule naar de host overschakelen. Bewaar waarden in een cache en bundel het werk. |
| Elke speler in elk frame opvragen | Houd zelf een lijst bij met `OnPlayerJoined` en `OnPlayerLeft`. |

## Bron

| Type | Rol |
| --- | --- |
| `WasmVM` | Tijdreserve en afhandeling van WASM-traps. |
| `WasmManager` | Instellingen voor WASM-functies en de thread voor de epochtimer. |
| `WasmTextureGuards`, `WasmScripting.WasmShaderGuards`, `WasmScripting.WasmGlobalStateGuards`, `WasmScripting.WasmEngineGuards`, `WasmScripting.WasmInputGate` | Beveiligingsklassen. |
| `WasmNetworkManager` | Constanten voor netwerkcommunicatie. |
| `FileStorageManager` | Limieten voor het aantal bestanden en de lengte van de bestandsnamen. |

## Zie ook

[Architectuur](architecture.md) laat zien waar de timer en de linkers zitten. In [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) lees je welke aanroepen uit de tijdreserve putten. Bij [Prestaties](performance.md) lees je hoe je binnen het budget blijft.
