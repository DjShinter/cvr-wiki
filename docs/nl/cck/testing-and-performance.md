---
title: "Hulpmiddelen voor testen en prestaties"
description: "Hulpmiddelen in het spel voor het testen en optimaliseren van content, met Shader Performance Viewer, non-SPI-meldingen, MockHMD, gizmo’s, lokale testcontent, offline props en startopties."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR heeft eigen hulpmiddelen om content tijdens het spelen te controleren, als aanvulling op de Unity-editor. Zo kunnen onder meer shaderkosten, stereorendering en interacties direct in het spel worden getest.

De meeste renderhulpmiddelen staan in het Quick Menu op het tabblad Toolbox onder Developer Tools. Daar staan Toggle MockHMD, Force Multi-Pass en de pagina van Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer legt een heatmap met shaderkosten over het beeld, zowel in Desktop als in VR. Open het Quick Menu, ga naar Toolbox en Developer Tools, en open de pagina Shader Performance Viewer. Gebruik de grote schakelaar bovenaan om de viewer in of uit te schakelen.

Bij in- of uitschakelen laadt het spel de huidige wereld opnieuw. De schakelaar blijft na elke bediening vijf seconden vergrendeld. Wanneer de viewer voor het eerst in een sessie wordt ingeschakeld, bereidt het spel alle shaders voor voordat de wereld laadt. De eerste herlaadbeurt kan daardoor merkbaar langer duren. In het logboek staat de duur op de regel die begint met `Shader warmup completed in`.

De viewer heeft vier weergaven, waarvan er telkens één actief is. De knop van de actieve weergave is grijs. Instructions is de standaardweergave.

| Weergave | Betekenis per pixel | Standaardbereik van de heatmap |
| --- | --- | --- |
| Instruction Visualizer | Totaal aantal uitgevoerde shaderinstructies voor de pixel, opgeteld over elke draw die de pixel heeft geraakt. | 8192 |
| Texture Fetch Visualizer | Aantal textuurbemonsteringen door de shaders voor de pixel. | 256 |
| Overdraw Visualizer | Aantal keren dat naar de pixel is geschreven. | 128 |
| Surface Instruction Visualizer | Aantal instructies van alleen de laatste draw die de pixel schreef. Dit toont de shaderkosten van het zichtbare oppervlak zonder de achterliggende lagen mee te tellen. | 2048 |

De schuifregelaar Heatmap Range bepaalt welke waarde met de bovenkant van de heatmap overeenkomt. Het bereik volgt de formule `2^(16 × slider)`, van 16 bij de laagste stand tot 65536 bij de hoogste. De tekst boven de regelaar toont de huidige waarde. Alles boven het bereik verschijnt in cyaan. Bij het kiezen van een weergave springt de regelaar terug naar de standaardwaarde uit de tabel.

Gebruik de weergaven als volgt.

1. Laad de avatar of wereld en ga op een gebruikelijke kijkpositie staan.
2. Schakel de viewer in en wacht tot de wereld opnieuw is geladen.
3. Zoek met Surface Instruction eerst het duurste afzonderlijke materiaal. Schakel daarna over naar Instructions om te zien hoe de kosten van transparante effecten zich opstapelen.
4. Controleer met Overdraw deeltjes, haarvlakken, vachtlagen en overlappende transparante vlakken. Die zorgen er vaak voor dat dezelfde pixel meerdere keren wordt geschreven.
5. Schakel de viewer na afloop uit. Het spel laadt de wereld opnieuw.

## Content zonder single pass instanced-ondersteuning [#content-without-single-pass-instanced-support]

Het spel rendert VR met single pass instanced-stereo (SPI). Content die van vóór die overstap dateert, kan in VR verkeerd worden gerenderd, bijvoorbeeld in maar één oog. De API bewaart voor elke upload een compatibiliteitsversie (`NotSpi`, `ShouldBeSpi` of `Unity2022`, in `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`). Voor content met `NotSpi` toont het spel een waarschuwing en past het compatibiliteitsmaatregelen toe. De waarschuwing komt voort uit de uploadmarkering. Individuele shaders worden hiervoor niet gecontroleerd.

| Situatie | Gedrag |
| --- | --- |
| Detailpagina’s van avatars en props | De pagina ontvangt de markering `NotSpi`, zodat het menu kan waarschuwen voordat de speler de avatar draagt of de prop spawnt. |
| Werelddetails | De wereldgegevens bevatten dezelfde markering. |
| Overstappen naar VR in een `NotSpi`-wereld | De melding “NonSpi World Detected” waarschuwt dat het spel de tragere multi-pass-rendering gebruikt en in die wereld geen shaders van avatars en props vervangt. |
| `NotSpi`-wereld in VR | Het spel gebruikt de handmatige multi-passmodus als terugvaloptie. |
| `NotSpi`-avatars en -props in een SPI-wereld in VR | Het spel probeert geschikte vervangende shaders te gebruiken. De logregel van het assetfilter bevat `AF0010`, zoals beschreven op [Spellogboeken](/logs/). |
| Desktop | Het spel past geen compatibiliteitsmaatregelen toe. |

Materiaalwissels uit animaties doorlopen dezelfde shaderfilters als de oorspronkelijke materialen van een object. Een materiaal dat pas door een animatie wordt toegewezen, krijgt daardoor ook een vervangende shader.

Met Force Multi-Pass onder Developer Tools rendert elke wereld in de handmatige multi-passmodus, alsof de wereld `NotSpi` is. Dit werkt alleen in VR, verdubbelt het renderwerk en vraagt bij de eerste inschakeling om bevestiging. Gebruik de schakelaar om het uiterlijk met en zonder deze modus te vergelijken.

## MockHMD [#mockhmd]

MockHMD simuleert stereorendering voor een linker- en rechteroog in Desktop. Daarmee kan zonder headset worden gecontroleerd of shaders in stereo goed werken. Kies Toggle MockHMD onder Developer Tools. Het spel vraagt om bevestiging en vraagt nogmaals om bevestiging als VR actief is, omdat omschakelen VR afsluit. Kies dezelfde optie opnieuw om terug te keren naar de gewone Desktop-modus.

Met MockHMD blijven de bediening en menu’s werken zoals in Desktop. De compatibiliteitsmaatregelen voor non-SPI uit de vorige sectie worden in deze modus niet toegepast. Daardoor laat de test precies zien hoe de eigen shaders in stereo renderen, maar kan oudere content van andere makers verkeerd worden weergegeven.

Met de startoptie `--xrloader=mockhmd` start het spel direct in MockHMD. WASM-scripts kunnen deze rendermodus herkennen via `CVRCameraRenderingMode.MockHMD`. Zie [CVR Camera](/wasm/api/cvr-camera).

## Gizmo’s tijdens het spelen [#runtime-gizmos]

Gizmo’s tonen tijdens het spelen de vorm en toestand van CCK-componenten, waaronder triggervolumes, pointervormen, grijpgebieden van pickups, bereik van interactables, movement parents, physics influencers en schadestralen. Standaard staan ze uit. Schakel ze in onder Experimental. Elk type heeft daar ook een eigen schakelaar.

| Instelling | Standaard | Functie |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | uit | Hoofdschakelaar. Zolang die uitstaat, tekent het spel geen gizmo’s. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | uit | Tekent gizmo’s vóór geometrie, zodat die ze niet bedekt. |
| Show text (`ExperimentalGizmosShowText`) | aan | Toont de tekstlabels die sommige gizmo’s toevoegen. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | aan | Toont gizmo’s voor objecten op de lokale avatar. Schakel dit uit als de eigen triggers en pointers het zicht belemmeren. |

De schakelaars per type staan standaard allemaal aan.

| Instelling per gizmotype | Toepassing |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Pointers (elke contactzender, zie [CVR Pointer](/cck/components/cvr-pointer)) |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Triggers op avatars ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | Triggers op props ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) en schadegetallen van [Object Health](/cck/components/object-health) |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) en [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | Lua-scripts die eigen gizmo’s tekenen, zie [DebugAPI](/lua/api/debug-api) |

Het contactsysteem tekent pointer- en triggergizmo’s alleen voor contacten binnen 15 meter van de camera. Triggergizmo’s zijn beschikbaar voor triggers op avatars en props.

Show Own Gizmos werkt op basis van lagen. Als de optie uitstaat, slaat het spel gizmo’s op de lokale spelerslaag over (laag 8, waarop de lokale avatar staat).

### Gizmo’s van één object [#hiding-one-objects-gizmo]

Neem `[NoGizmo]` op in de naam van een GameObject om de gizmo’s van componenten op dat object te verbergen. Het spel vergelijkt de naam hoofdlettergevoelig, eenmaal wanneer de component voor het eerst wordt ingeschakeld. Een naamswijziging tijdens het spelen heeft dus geen effect. Dit geldt voor componenten die zelf een gizmo registreren, zoals interactables, pickups, movement parents, physics influencers, force applicators, damage raycasters, benen, wielen en Lua-behaviours. Het contactsysteem tekent pointer- en triggergizmo’s en leest deze naam niet.

## Lokale testbuilds [#testing-local-builds]

Met Build & Test bouwt de CCK de content en geeft de bundel via een koppeling `chilloutvr://test/...` door aan het draaiende spel. Zo is testen mogelijk zonder upload. Dit werkt voor avatars, werelden en props. De HUD toont “Loading local test avatar”, “Loading local test prop” of “Loading local test world”.

Bij het laden van een lokale testwereld verbreekt het spel eerst de verbinding met de huidige instantie. De speler komt alleen in een lokale testinstantie terecht. Op de detailpagina van die instantie staat alleen dat er geen details beschikbaar zijn.

### Lokale testavatars en andere spelers [#local-test-avatars-and-other-players]

Als een lokale testavatar in een online instantie wordt geladen, meldt het spel de wijziging aan de server als lokale test. De andere spelers downloaden de testbundel nooit. Hun clients tonen in plaats daarvan de vervangende avatar voor content die niet kan worden geladen, met het label “Content Incompatible”.

Zolang de speler een lokale testavatar draagt, stuurt het spel geen Advanced Avatar Settings van die avatar door. Andere spelers ontvangen de parameterwaarden dus niet. Avatarwisselingen zijn begrensd in frequentie. Als builds en tests elkaar te snel opvolgen, toont de HUD “Switching avatar too fast” met “Others still see your previous avatar”.

Bij het opnieuw laden van een lokale testavatar gebruikt het spel hetzelfde bestand op schijf. Het haalt de laatst geüploade avatar niet op. Als het bestand weg is, bijvoorbeeld doordat de CCK bij een nieuwe testbundel de vorige verwijdert, wordt niets opnieuw geladen en meldt het logboek dit.

## Offline props [#spawning-props-offline]

Geüploade props kunnen zonder verbinding met een instantie worden gespawnd, bijvoorbeeld in een lokale testwereld. Het spel haalt de propgegevens op via de API en spawnt de prop alleen lokaal. Er wordt niets gesynchroniseerd en de lokale speler geldt als de speler die de prop heeft gespawnd. Logica die alleen voor de eigenaar draait, werkt daardoor lokaal.

De gebruikelijke controles blijven gelden. De wereld moet props toestaan, het contentfilter van de speler moet ze toelaten en de wereld mag ze voor die speler niet verbergen. Offline props tellen ook mee voor de proplimiet per speler.

Offline props en props van instanties blijven gescheiden. Het spel verwijdert offline gespawnde props zodra de speler verbinding maakt met een instantie. Het verwijdert props uit een instantie zodra de speler de verbinding verbreekt.

## Startopties voor tests [#launch-options-for-testing]

Voer startopties in via de eigenschappen van het spel in Steam. [ChilloutVR op Linux](/linux) vermeldt de opties voor video en VR.

| Startoptie | Functie |
| --- | --- |
| `--xrloader=mockhmd` | Start het spel in MockHMD-modus. |
| `--safe-mode` | Laadt de standaardavatar en standaardthuiswereld en schakelt de OSC-serverinstelling uit. Gebruik dit als de eigen avatar of thuiswereld het spel laat vastlopen. Houd Left Ctrl, Left Shift en S ingedrukt wanneer het spel na aanmelding de wereld betreedt om zonder startoptie de standaardavatar en -thuiswereld te laden. |
| `--profile=<name>` | Bewaart de aanmelding in een apart bestand voor de ingevoerde profielnaam, zodat een testaccount naast het hoofdaccount aangemeld kan blijven. Tekens die in bestandsnamen niet zijn toegestaan, worden verwijderd. |
| `--videoplayer-debug` | Schakelt uitgebreide logregistratie in voor de VLC-videobackend, bijvoorbeeld om problemen met een videospeler in een wereld op te sporen. |
