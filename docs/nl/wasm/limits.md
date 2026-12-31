---
title: Limieten
description: De beschikbare rekentijd, het geheugen, de bestandsopslag en de bandbreedte voor CVR WASM-scripts, de gevolgen van overschrijdingen, begrensde en geweigerde Unity-aanroepen en manieren om binnen de limieten te blijven.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "1eb92271faed"
---

Voor elk script geldt een tijdsbudget per aanroep, met beveiligingscontroles op risicovolle Unity-aanroepen, een opslagquotum per wereld en een netwerkbudget per geladen exemplaar van de content. Deze pagina beschrijft de limieten, de gevolgen van overschrijdingen en manieren om binnen het budget te blijven.

## Rekenbudget [#compute-budget]

Elk geladen exemplaar van de content (de wereld, elke gespawnde prop en elke avatar) heeft een tijdreserve die alle scriptinstanties ervan delen. Elke scriptaanroep spreekt die reserve aan, bijvoorbeeld een `Update`, een callback van de fysicasimulatie, een spelersgebeurtenis of een ontvangen bericht. De werkelijk verstreken tijd telt vanaf het begin van de scriptaanroep tot de terugkeer uit het script, inclusief de tijd die Unity- en CVR-aanroepen in beslag nemen.

| Instelling | Wereld | Prop of avatar |
| --- | --- | --- |
| Capaciteit van de tijdreserve | 10000 ms | 500 ms |
| Aanvulling van de tijdreserve | 200 ms per seconde | 50 ms per seconde |
| Minimale toegestane rekentijd per aanroep | 10 ms | 2 ms |
| Maximale toegestane rekentijd per aanroep | 200 ms | 50 ms |

Vóór elke aanroep wordt de tijdreserve aangevuld naar rato van de tijd die sinds de vorige aanroep is verstreken, tot aan de maximale capaciteit. De aanroep krijgt de resterende rekentijd, met toepassing van de onder- en bovengrens per aanroep. Na afloop gaat de gebruikte tijd van de reserve af. In de praktijk beschikt een wereldscript over ongeveer 200 ms rekentijd per verstreken seconde (20 %), en een prop- of avatarscript over ongeveer 50 ms (5 %). Bij een hoger verbruik raakt de reserve uitgeput en krijgt elke volgende aanroep alleen de minimale rekentijd.

Voor het eerste frame geldt een uitzondering. Tot het eerste fysicaframe van de content is uitgevoerd, mag een aanroep de volledige tijdreserve gebruiken zonder bovengrens per aanroep. Voor het aanmaken van de scriptinstanties, het herstellen van hun veldwaarden en de eerste reeks gebeurtenissen is daardoor maximaal 10 s beschikbaar in een wereld of 0,5 s in een prop of avatar.

### Gevolgen van een overschrijding [#what-a-call-that-runs-over-does]

Het spel breekt de aanroep onmiddellijk af en in het logbestand verschijnt een `TrapException`. De verdere gevolgen hangen af van het moment waarop dit gebeurt.

| Moment | Gevolg |
| --- | --- |
| Tijdens het aanmaken van de scriptinstanties en het herstellen van hun opgeslagen veldwaarden | In het logbestand verschijnt `WasmVM threw a trap exception:` met de oorzaak. Het spel markeert de scripts van de content als gecrasht. Geen enkele scriptinstantie in die content ontvangt nog gebeurtenissen. |
| Tijdens een latere gebeurtenis | In het logbestand verschijnt een `TrapException`. Het spel blijft de scripts van de content aanroepen, maar een module waarvan de uitvoering midden in de code is afgebroken, herstelt zich niet. Elke volgende aanroep voor die content mislukt onmiddellijk met een nieuwe `TrapException`. De scripts werken pas weer nadat de content opnieuw is geladen. De wijzigingen van de onderbroken aanroep blijven onvoltooid. |

Bij een niet-afgevangen uitzondering in het script vangt het spel de uitzondering aan het einde van de gebeurtenis op, legt die vast in het logbestand en gaat verder (zie [Compileerfouten en foutopsporing](errors-and-debugging.md#exceptions-in-your-script)). Roep `CVRUtils.CrashVM()` uit de naamruimte `CVR` aan om alle scripts van de content bewust te stoppen. In het logbestand verschijnt `Purposely crashing the WasmVM.` en geen enkele scriptinstantie in die content ontvangt nog gebeurtenissen. `CVRUtils` bestaat uitsluitend in de WASM-build en ontbreekt in de versie van de API waartegen Unity de scripts in de CCK compileert. Plaats de aanroep daarom binnen `#if CVR_SCRIPTING_ENVIRONMENT`.

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Frequentie van de fysicasimulatie [#physics-rate]

`FixedUpdate` draait met een andere frequentie dan de gebruikelijke 50 simulatiestappen per seconde van Unity. Het spel stelt `Time.fixedDeltaTime` in op basis van de verversingsfrequentie van de headset in VR of de frameratelimiet in desktopmodus (144 als er geen limiet is). De frequentie ligt tussen 30 en 144 simulatiestappen per seconde en het spel verlaagt die stapsgewijs als frames langer duren. De waarde verschilt per speler en kan tijdens het spelen veranderen. Lees daarom `Time.fixedDeltaTime` uit.

## Threads en geheugen [#threads-and-memory]

Scripts draaien op één thread. Er zijn geen workerthreads en ook code met `async` wordt op dezelfde thread voortgezet. Met `await` is dus geen parallelle uitvoering mogelijk.

Het spel stelt zelf geen geheugenlimiet voor een script. Geheugen dat een script toewijst, wordt niet teruggegeven zolang de content geladen blijft, ook als de garbagecollector dat geheugen binnen het script heeft vrijgegeven. Het geheugen voor een eenmalig toegewezen grote array blijft daardoor de hele sessie in gebruik.

## Beveiligingscontroles [#guards]

Het spel controleert de argumenten van een aantal Unity-aanroepen die het spel of andere content kunnen schaden. Een geweigerde aanroep leidt in het script tot een uitzondering met de onderstaande melding (in het logbestand staat `InvalidOperationException`; [Uitzonderingen in scripts](errors-and-debugging.md#exceptions-in-your-script) beschrijft hoe die op te vangen zijn). Bij overschrijding van een begrensde waarde past het spel de waarde zonder foutmelding aan. De meeste van deze aanroepen zijn alleen beschikbaar in wereldscripts.

| Aanroepen | Limiet | Melding bij weigering |
| --- | --- | --- |
| Texturen en rendertexturen aanmaken | Maximaal 16384 pixels per zijde en 1 GiB per textuur | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` of `RenderTexture size is too large: ...` |
| Texturen aanmaken met `createUninitialized: true` | Geweigerd | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Alleen ID's die `Shader.PropertyToID` heeft teruggegeven voor een naam die begint met `_CCK`, `_AudioTexture` of `_Udon` | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| `Physics.gravity` of `Physics2D.gravity` instellen | Eindige vector met een lengte van maximaal 1000 | `Physics.gravity magnitude is capped at 1000.` (of `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, NavMesh-gebiedskosten en `NavMesh.avoidancePredictionTime` | De waarden moeten eindig zijn. Het spel begrenst de schaduwafstand op 0 tot 10000, de cascadegrenzen op 0 tot 1 en de voorspellingstijd op 0 tot 60 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Laag- of gebiedsindex van 0 tot 31 | `Layer index must be 0..31.` of `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Alleen agentinstellingen die de scripts van de betreffende wereld hebben aangemaakt | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | Lagen 13 tot en met 15 worden altijd uit het masker verwijderd | Geen, het spel past de waarde aan |
| `AudioClip.Create` | 1 tot 8 kanalen, 1000 tot 192000 Hz, minstens één sample en maximaal 48.000.000 voor het aantal samples vermenigvuldigd met het aantal kanalen | `AudioClip.Create: invalid length/channels/frequency.` of `AudioClip.Create: clip is too large to be created at runtime.` |

Audio Sources die een script met `AddComponent` toevoegt, worden naar de mixer voor geluidseffecten van de wereld geleid. `AudioSource.PlayClipAtPoint` telt in een wereldscript als wereldgeluid en in andere scripts als propgeluid.

Bij het ontladen van een wereld maakt het spel de globale wijzigingen van wereldscripts ongedaan. `Time.timeScale` gaat terug naar 1 en de zwaartekracht naar `(0, -9.81, 0)`. Het spel herstelt de standaardwaarden van de botsingsmaskers voor 2D-lagen en de schaduwinstellingen, zet de door scripts ingestelde globale shadereigenschappen terug, geeft vastgehouden tijdelijke rendertexturen vrij en verwijdert de aangemaakte NavMesh-gegevens, links en agentinstellingen.

## Bestandsopslag [#file-storage]

De volledige API staat op de pagina [Bestandsopslag](file-storage.md).

| Limiet | Waarde |
| --- | --- |
| Quotum | De keuze van de speler op de pagina met rechten: 4 MB als de speler de standaardwaarde uit het verzoek heeft geaccepteerd, en 0 als er nooit een antwoord is gegeven. Per opgeslagen bestand tellen de gegevens, 129 bytes extra en de bestandsnaam mee. Bij overschrijding leidt een schrijfbewerking tot een uitzondering en wordt niets geschreven. |
| Bestanden | 1000 per wereld, inclusief het indexbestand van het spel zelf. |
| Bestandsnamen | Maximaal 100 ASCII-tekens, zonder tekens die Windows in bestandsnamen verbiedt. |
| Beschikbaarheid | Alleen wereldscripts nadat de speler File Storage heeft toegestaan. Voor het aanmaken van bestanden is in de huidige build ook Read User Files nodig. |

## Netwerkcommunicatie [#networking]

[Netwerkcommunicatie](networking.md) beschrijft hoe deze limieten het gedrag van de wachtrij en het bundelen van berichten bepalen. Elk geladen exemplaar van de content heeft een eigen budget.

| Limiet | Waarde | Gevolg van overschrijding |
| --- | --- | --- |
| Berichtgrootte | 8113 bytes aan payload | Het spel verwerpt het bericht bij de aanroep van `SendMessage` zonder foutmelding |
| Doorlopende verzendsnelheid | 8 KB per seconde | Berichten blijven in de wachtrij staan |
| Burstbudget | 32 KB | Berichten wachten tot het budget weer is aangevuld |
| Wachtrij | 256 KB | Het spel verwerpt nieuwe berichten zonder foutmelding |

## Opstartkosten [#startup-cost]

Bij de eerste CCK-build op een computer downloadt de CCK de .NET SDK, de WASI SDK en de CCK WASM-module naar de map met CVR-buildtools. Volgende builds gebruiken die bestanden opnieuw. Het spel werkt op dezelfde manier. Bij het eerste laden van de content compileert het spel de module en bewaart het resultaat in de cache. Volgende keren gaat het laden veel sneller doordat het spel de cache gebruikt.

## Werken binnen de limieten [#staying-inside-the-limits]

| Te vermijden | Gevolg en alternatief |
| --- | --- |
| Lange lussen binnen één gebeurtenis | Bij props en avatars is 50 ms de absolute bovengrens per aanroep. Bij een lege tijdreserve is slechts 2 ms beschikbaar. Verdeel het werk over meerdere frames. |
| In elk frame geheugen toewijzen voor grote arrays | Het geheugengebruik groeit en het geheugen wordt niet teruggegeven. Wijs het geheugen één keer toe en hergebruik het. |
| Veel Unity- of CVR-aanroepen per frame per scriptinstantie | Elke aanroep kost tijd door de overgang naar het spel. Bewaar waarden in een cache en bundel het werk (zie [Prestaties](performance.md)). |
| Alle spelers in elk frame opvragen | Houd een eigen spelerslijst bij met `OnPlayerJoined` en `OnPlayerLeft`. |
| In elk frame de toestand versturen | Verstuur de toestand zodra die verandert en houd frequente berichten klein. |

## Verwante onderwerpen [#related]

[Prestaties](performance.md) beschrijft hoe scripts binnen het rekenbudget blijven. [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) geeft aan welke aanroepen dit budget aanspreken en [Compileerfouten en foutopsporing](errors-and-debugging.md) toont de logregels die bij overschrijding van de limieten verschijnen.
