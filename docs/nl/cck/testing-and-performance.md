---
title: "Hulpmiddelen voor testen en prestaties"
description: "Hulpmiddelen in het spel voor het testen en optimaliseren van content, waaronder Shader Performance Viewer, de terugvaloptie voor non-SPI-content, MockHMD, runtimegizmo's, logbestanden, lokale testcontent, de voorvertoning van Lookalikes, offline props en handige startopties."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR biedt verschillende hulpmiddelen om content ook in het spel zelf te controleren, als aanvulling op de Unity-editor. Deze pagina beschrijft waar de hulpmiddelen staan, wat ze weergeven, in welke logbestanden het verloop van het laden van content terug te vinden is en wat andere spelers tijdens tests zien.

De meeste renderhulpmiddelen staan in het Quick Menu op het tabblad Toolbox, onder de categorie Developer Tools. Daar staan Toggle MockHMD, Force Multi-Pass en de pagina Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer legt de shaderkosten als heatmap over het beeld, zowel in desktopmodus als in VR. Open het Quick Menu, ga naar Toolbox en vervolgens naar Developer Tools en open de pagina Shader Performance Viewer. Met de grote schakelaar bovenaan wordt de viewer in- of uitgeschakeld.

Bij het in- en uitschakelen van de viewer laadt het spel de huidige wereld opnieuw. Na elke bediening blijft de schakelaar vijf seconden vergrendeld. De eerste keer dat de viewer tijdens een sessie wordt ingeschakeld, bereidt het spel alle shaders voor voordat de wereld laadt. Daardoor kan het herladen de eerste keer merkbaar langer duren. De benodigde tijd staat in het logbestand op een regel die begint met `Shader warmup completed in`.

De viewer heeft vier weergaven, waarvan er telkens één actief is. De knop van de actieve weergave is grijs. Standaard is Instructions actief.

| Weergave | Betekenis per pixel | Standaardbereik van de heatmap |
| --- | --- | --- |
| Instruction Visualizer | Het totale aantal shaderinstructies dat voor die pixel is uitgevoerd, opgeteld over alle draw calls die de pixel raakten. | 8192 |
| Texture Fetch Visualizer | Het aantal keren dat de shaders voor die pixel een textuur hebben gesampled. | 256 |
| Overdraw Visualizer | Het aantal schrijfacties naar de pixel. | 128 |
| Surface Instruction Visualizer | Het aantal instructies van uitsluitend de laatste draw call die naar de pixel schreef. Dit toont de shaderkosten van het zichtbare oppervlak, zonder de kosten van de achterliggende lagen op te tellen. | 2048 |

De schuifregelaar Heatmap Range bepaalt welke waarde overeenkomt met het maximum van de heatmap. Het bereik neemt exponentieel toe volgens de formule `2^(16 × slider)`, van 16 in de laagste stand tot 65536 in de hoogste. De tekst erboven toont het ingestelde getal. Alle waarden boven het bereik worden in cyaan weergegeven. Bij het wisselen van weergave wordt de schuifregelaar teruggezet naar de bijbehorende standaardwaarde uit de tabel.

Een praktische werkwijze:

1. Laad de avatar of wereld en neem een positie in vanwaar de content gewoonlijk wordt bekeken.
2. Schakel de viewer in en wacht tot de wereld opnieuw is geladen.
3. Begin met Surface Instruction om het duurste afzonderlijke materiaal te vinden. Schakel vervolgens over naar Instructions om te zien hoe de kosten van meerdere transparante effecten bij elkaar optellen.
4. Controleer met Overdraw deeltjes, haarvlakken, vachtlagen en overlappende transparante vlakken. Die veroorzaken vaak meerdere schrijfacties naar dezelfde pixel.
5. Schakel de viewer na de test uit. Het spel laadt de wereld opnieuw.

## Content zonder single pass instanced-ondersteuning [#content-without-single-pass-instanced-support]

Het spel rendert VR met single pass instanced-stereo (SPI). Content die vóór de overstap op SPI is gebouwd, kan in VR verkeerd worden weergegeven, bijvoorbeeld in slechts één oog. De API kan een upload nog steeds als non-SPI markeren, maar het spel waarschuwt niet langer voor zulke uploads en vervangt de shaders ervan ook niet meer. Volgens de releaseopmerkingen van 2026.6.0 passen de servers van ChilloutVR de content nu aan zodat deze met SPI wordt gerenderd (zie [Contentfilters](/cck/content-filtering#shaders-without-single-pass-instanced-support)). De markering is afkomstig van de upload. Het spel controleert de shaders zelf niet.

| Situatie | Gedrag |
| --- | --- |
| Non-SPI-wereld in VR | Het spel rendert met de handmatige multi-passmodus als terugvaloptie. Bij het omschakelen naar VR in zo'n wereld vraagt het spel niet langer om bevestiging. |
| Desktop | Het spel past geen compatibiliteitsmaatregelen toe. |

Met de schakelaar Force Multi-Pass onder Developer Tools rendert het spel alle werelden in de handmatige multi-passmodus, alsof het non-SPI-werelden zijn. Dit heeft alleen effect in VR, verdubbelt het renderwerk en het spel vraagt bij de eerste inschakeling om bevestiging. Vergelijk met deze schakelaar het uiterlijk van content met en zonder de terugvaloptie.

## MockHMD [#mockhmd]

MockHMD simuleert in desktopmodus stereorendering voor VR, met een linker- en een rechteroog. Zo is zonder headset te controleren of shaders goed werken bij stereorendering. Kies Toggle MockHMD in de categorie Developer Tools. Het spel vraagt om bevestiging. Als VR op dat moment actief is, vraagt het spel opnieuw om bevestiging, omdat de omschakeling VR afsluit. Kies dezelfde optie nogmaals om terug te keren naar de gewone desktopmodus.

Tijdens MockHMD blijft het spel de speler behandelen als een speler in desktopmodus. De bediening en menu's werken dus zoals in desktopmodus. De eerder beschreven compatibiliteitsmaatregelen voor non-SPI worden in deze modus niet toegepast, zodat de eigen shaders precies zo zichtbaar zijn als ze in stereo renderen. Daar is het hulpmiddel voor bedoeld, maar daardoor kan ook oudere content van andere makers verkeerd worden weergegeven.

Met de startoptie `--xrloader=mockhmd` kan het spel direct in MockHMD starten. Het type `CVRCameraRenderingMode` dat de CCK in Unity toont, met de waarde `MockHMD`, ontbreekt in de API waartegen WASM-scripts worden gebouwd. Een script dat het gebruikt, kan daardoor niet worden gebouwd (zie [CVR Camera](/wasm/api/cvr-camera)).

## Runtimegizmo's [#runtime-gizmos]

Runtimegizmo's tekenen tijdens het spelen de vorm en toestand van verschillende CCK-componenten, zoals triggergebieden, pointervormen, grijpgebieden van pickupobjecten, interactiebereiken, movement parents, physics influencers en schadestralen. Standaard staan ze uit. Schakel ze in via Settings, op het tabblad Experimental onder Runtime Gizmos. Daar staat ook per gizmotype een afzonderlijke schakelaar.

| Instelling | Standaard | Functie |
| --- | --- | --- |
| Enable Gizmos | uit | Hoofdschakelaar. Wanneer deze uitstaat, tekent het spel niets. |
| Render on Top | uit | Tekent gizmo's vóór de geometrie, zodat ze er niet achter verdwijnen. |
| Show Text | aan | Toont de tekstlabels van bepaalde gizmo's, zoals de tags van pointers en triggers. |
| Show Own Gizmos | aan | Tekent gizmo's voor objecten op de lokale avatar. Schakel deze optie uit wanneer de eigen triggers en pointers het zicht belemmeren. |

Alle schakelaars voor afzonderlijke typen staan standaard aan.

| Instelling per gizmotype | Toepassing |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Alle pointers, ook de pointers die het spel aan spelers toevoegt (zie [CVR Pointer](/cck/components/cvr-pointer)) |
| Advanced Avatar Trigger | Triggers van avatars ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | Triggers van props ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) en schadegetallen op [Object Health](/cck/components/object-health) |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) en [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Lua-scripts die zelf gizmo's tekenen, zie [DebugAPI](/lua/api/debug-api) |

Het spel tekent pointer- en triggergizmo's alleen binnen 15 meter van de camera. Triggergizmo's worden getekend voor triggers op avatars en props, maar niet voor triggers die bij een wereld horen.

"Show Own Gizmos" werkt op basis van lagen. Als de optie uitstaat, slaat het spel de gizmo's van de laag van de lokale speler over (laag 8, waarop de lokale avatar zich bevindt).

### Gizmo's van één object verbergen [#hiding-one-objects-gizmo]

Voeg `[NoGizmo]` ergens in de naam van een GameObject toe om te voorkomen dat het spel runtimegizmo's tekent voor de componenten op dat object. De controle is hoofdlettergevoelig en vindt eenmaal plaats, zodra de component voor het eerst wordt ingeschakeld. Het hernoemen van het object tijdens het spelen heeft daarom geen effect. Dit geldt voor interactables, pickupobjecten, movement parents, physics influencers, force applicators, damage raycasters, benen, wielen en Lua-behaviours. Pointer- en triggergizmo's lezen de naam niet uit, waardoor `[NoGizmo]` deze niet verbergt.

## Logbestanden bij ontbrekende content [#logs-that-explain-missing-content]

Met twee andere schakelaars op het tabblad Experimental worden extra regels naar `Player.log` geschreven (zie [Logbestanden van het spel](/logs/) voor de locatie). Beide instellingen leveren in een drukke instantie veel logregels op. Schakel ze daarom na gebruik weer uit.

| Instelling | Gelogde informatie |
| --- | --- |
| Content Filter, Enable Verbose Logging | Alle componenten die het spel uit een avatar, prop of wereld verwijdert en alle UnityEvent-aanroepen die het uitschakelt, met de reden. Ook de tijd die het kostte om de content bij het laden te controleren wordt vastgelegd. Zie [Vaststellen wat is verwijderd](/cck/allowed-components#finding-out-what-was-removed) voor de logregels. |
| Synced Objects, Enable Verbose Logging | Regels die beginnen met `[sync]` over gesynchroniseerde props en wereldobjecten: wie de eigenaar is en het eigenaarschap opeist, gemiste updates (`missed 1 relay(s), asking for a resync`) en een gesynchroniseerde waarde die afwijkt van de Animator-parameter. Die laatste regel eindigt op "so something is writing the parameter without going through the spawnable". |

Andere regels worden altijd geschreven. Zoek naar de volgende regels wanneer een avatar of de bijbehorende Lookalike niet verschijnt.

| Logregel | Betekenis |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Het contentfilter heeft het downloaden van een avatar geblokkeerd. De redenen worden aangeduid met namen zoals `Visibility`, `Explicit`, `MaxDownloadSize` of `MaxDecompressedSize`. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | De server heeft de avatar van een speler aangekondigd. Als de serververwerking is mislukt, eindigt de regel op `, failed job <id>`. |
| `Lookalike for avatar <id> could not be read: <reason>` | Een gedownload Lookalike-bestand kon niet worden gelezen. Bij een mislukte download verschijnt in plaats daarvan `Unable to finish download job for lookalike/<id>`. Als dit bij het laden voor de eerste keer gebeurt, toont de lokale client de vervangende figuur voor die speler. |
| `Lookalike for avatar <id> could not be created: <reason>` | Een Lookalike-bestand is gelezen, maar een detailniveau kon niet worden opgebouwd. Hierbij geldt dezelfde regel. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (of `its rig could not be built`) | Wear Lookalike is mislukt. |

[Lookalikes](/avatars/lookalikes#log-lines) beschrijft de redenen en [Serververwerking](/cck/content-filtering#server-processing) vermeldt de logregels voor uploads waarvan de verwerking is mislukt.

## Lokale testbuilds [#testing-local-builds]

Met de knop Build & Test bouwt de CCK de content en geeft deze de bundel via een koppeling `chilloutvr://test/...` door aan het actieve spel. Zo is testen zonder upload mogelijk. Dit werkt bij avatars en werelden en de HUD toont "Loading local test avatar" of "Loading local test world". In de huidige spelbuild werkt dit niet met props. De HUD toont wel "Loading local test prop", maar de prop spawnt niet en andere spelers ontvangen niets. Upload de prop en spawn deze vervolgens (dat kan ook offline, zie [Offline props spawnen](#spawning-props-offline)).

Bij het laden van een lokale testwereld verbreekt het spel eerst de verbinding met de huidige instantie. De speler komt alleen in een lokale testinstantie terecht. Op de detailpagina van die instantie staat uitsluitend dat er geen details beschikbaar zijn.

### Lokale testavatars en andere spelers [#local-test-avatars-and-other-players]

Bij het laden van een lokale testavatar in een online instantie meldt het spel de wijziging aan de server als lokale test, zonder de bundel te versturen. Andere spelers downloaden deze testbuild nooit. Hun clients tonen op de plaats van de speler de vervangende figuur in de kleuren van die speler (alleen de Lookalike als de server deze verstuurt), met de status Incompatible onder het naamplaatje.

Zolang de lokale speler een testavatar draagt, verstuurt het spel de Advanced Avatar Settings niet. Andere spelers ontvangen dus geen parameterwaarden. Avatarwisselingen zijn begrensd in frequentie. Bij te snel achter elkaar bouwen en testen toont de HUD "Switching avatar too fast" met "Others still see your previous avatar".

Bij het herladen van een lokale testavatar laadt het spel opnieuw hetzelfde bestand op schijf, zonder de laatst geüploade avatar op te halen. Als het bestand verdwenen is (de CCK verwijdert de vorige testbundel wanneer deze een nieuwe maakt), wordt niets opnieuw geladen en vermeldt het logbestand dit. Het spel onderscheidt lokale testbundels aan de hand van de bestandsnaam, bestandsgrootte en het tijdstip van de laatste wijziging. Ook een nieuwe build van dezelfde grootte wordt daardoor als nieuwe bundel geladen.

### Voorvertoning van een Lookalike [#previewing-your-lookalike]

Met Wear Lookalike in het Lookalike-paneel op de detailpagina van een eigen geüploade avatar draagt de lokale speler de Lookalike van die avatar op de eigen client (zie [Lookalikes](/avatars/lookalikes#wearing-your-lookalike)). Voor andere spelers geldt dit als lokale test. Zij zien de vervangende figuur met de status Incompatible en het spel stuurt geen avatarinstellingen door. Reload Avatar beëindigt de voorvertoning door de eerder gedragen avatar te laden. Ook bij een avatarwisseling stopt de voorvertoning.

## Offline props spawnen [#spawning-props-offline]

Eigen geüploade props kunnen zonder verbinding met een instantie worden gespawnd, bijvoorbeeld in een lokale testwereld. Bij het spawnen zonder verbinding haalt het spel de gegevens van de prop op via de API en spawnt het de prop uitsluitend lokaal. Er wordt niets gesynchroniseerd en de lokale speler geldt als de speler die de prop heeft gespawnd. Logica die alleen voor de eigenaar wordt uitgevoerd, werkt hierdoor lokaal.

Als de servers van ChilloutVR de prop nog verwerken, toont de HUD Prop is being processed. Zodra de verwerking is voltooid, spawnt de prop, mits de speler zich nog in dezelfde wereld bevindt. Als de verwerking is mislukt of gepauzeerd, toont de HUD Cannot spawn prop met de reden (zie [Serververwerking](/cck/content-filtering#server-processing)).

De gebruikelijke controles blijven gelden. De wereld moet props toestaan, props moeten in het contentfilter van de speler zijn ingeschakeld en de wereld mag ze niet verbergen voor die speler. Offline props tellen ook mee voor de proplimiet per speler.

Offline props en props in instanties blijven gescheiden. Het spel verwijdert offline gespawnde props zodra de speler verbinding maakt met een instantie. Props die in een instantie zijn gespawnd, worden verwijderd zodra de speler de verbinding verbreekt.

## Startopties voor tests [#launch-options-for-testing]

Voer startopties in via de eigenschappen van het spel in Steam. Zie [ChilloutVR op Linux](/linux) voor de opties voor video en VR.

| Startoptie | Functie |
| --- | --- |
| `--xrloader=mockhmd` | Start het spel in MockHMD-modus. |
| `--safe-mode` | Laadt de standaardavatar en standaardthuiswereld in plaats van de eigen avatar en thuiswereld en schakelt de instelling voor de OSC-server uit. Gebruik deze optie als de eigen avatar of thuiswereld het spel laat vastlopen. Houd Left Ctrl, Left Shift en S ingedrukt wanneer het spel na aanmelding de wereld betreedt om ook zonder startoptie de standaardavatar en standaardthuiswereld te laden. |
| `--profile=<name>` | Bewaart de aanmeldgegevens in een apart bestand voor de opgegeven profielnaam, zodat een testaccount naast het hoofdaccount aangemeld kan blijven. Tekens die in bestandsnamen niet zijn toegestaan, worden verwijderd. |
| `--videoplayer-debug` | Schakelt uitgebreide logregistratie in voor de VLC-videobackend, bijvoorbeeld om problemen met een videospeler in een wereld op te sporen. |
