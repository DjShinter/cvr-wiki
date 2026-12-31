---
title: Voorbeelden voor werelden
description: "De extra mogelijkheden van WASM-scripts in werelden ten opzichte van props, de beperkingen en het volledige overzicht van spelvoorbeelden."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

Wereldscripts hebben de meeste mogelijkheden. Naast alles wat in props beschikbaar is, kunnen ze gebruikmaken van `FileStorage` (met toestemming van de speler), `WorldPermissions`, `WorldSettings`, objecten aanmaken tijdens het uitvoeren en Unity-typen gebruiken die alleen in werelden beschikbaar zijn. Ze mogen elk object in de eigen scène van de wereld wijzigen. De meeste spellen horen thuis in een wereld, omdat ze voortgang moeten opslaan en een gedeelde speltoestand nodig hebben.

## Mogelijkheden van wereldscripts [#what-world-scripts-can-do]

Een wereldscript kan alles wat een propscript kan. Dat omvat onder meer het verplaatsen van de lokale speler en het instellen van diens beweging via `LocalPlayer.CharacterController` (`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` en meer), het laten respawnen van de speler via `LocalPlayer.Respawn()` en het verplaatsen van portalen met `Portal.SetPosition` en `SetRotation`. De volgende mogelijkheden zijn uitsluitend beschikbaar in werelden.

Met `FileStorage` kunnen gegevens per speler en per wereld worden bewaard. Daarvoor moet de speler `FileStorageApiAllowed` toestaan en in de huidige build ook `FileStorageReadRawFiles` voordat een nieuw bestand kan worden aangemaakt. `WorldPermissions.Request(...)` vraagt de speler om toegang tot identiteitsgegevens, bestandsopslag of HTTPS. Via `OnWorldPermissionsChanged` ontvangt het script de gekozen rechten. `WorldSettings.SetPropVisibility` en `WorldSettings.SetPlayerVisibility` werken. De CCK bevat in `WorldSettings` de methoden `SetPropUsability`, `SetPenVisibility` en `SetPenUsability` alleen als commentaar. Ze bestaan dus niet in Unity of de scriptmodule, waardoor een script dat ze aanroept niet compileert. `World.GetCurrentWorld()` bestaat, maar leidt in de huidige build tot een uitzondering (`NotImplementedException` in het logbestand van het spel). Hetzelfde geldt voor `Name` en `ContentId`.

Een wereldscript kan elk object in de scène van de wereld uitlezen en wijzigen, objecten aanmaken met `Instantiate`, `AddComponent`, `new GameObject()` en `new Material(...)` en gebruikmaken van `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` en `RenderParams`.

Wereldscripts kunnen ook de invoer van de speler aanpassen. In een methode met de naam `OnInputReady()` vervangen de waarden die via `CVRInput.Set*` worden ingesteld de invoer van de speler voor dat frame. Buiten `OnInputReady` en in props en avatars hebben die schrijfbewerkingen geen effect.

## Beperkingen van wereldscripts [#what-world-scripts-still-cannot-do]

Wereldscripts kunnen props en avatars in de wereld niet wijzigen, omdat ze tot de content van anderen behoren. Een schrijfbewerking leidt tot een uitzondering met de melding dat het doelobject geen eigen content is. Het verwijderen van een prop is de uitzondering. `prop.Destroy()` verwijdert een prop die de lokale speler heeft gespawnd en verbergt de prop van een andere speler alleen op de lokale client, net als Hide in het menu. Omdat een wereldscript op elke client draait, verdwijnt de prop voor iedereen als de aanroep overal plaatsvindt ([CVR-API](/wasm/api/cvr-bindings/#prop)). Een wereldscript kan ook geen andere speler verplaatsen. Elke client kan alleen de eigen lokale speler verplaatsen. Stuur daarom een bericht en laat de client van die speler zelf de verplaatsing uitvoeren.

Wereldscripts kunnen geen portalen aanmaken of props spawnen en hebben buiten `FileStorage` en `Networking` geen toegang tot het bestandssysteem of netwerk. De wereldrechten omvatten HTTPS Requests, maar de huidige CCK-module biedt scripts geen API om die verzoeken daadwerkelijk uit te voeren. `[DefaultExecutionOrder]` compileert in de huidige CCK, maar heeft geen effect op de volgorde van de eigen scripts of andere onderdelen. Roep het ene script vanuit het andere aan als de volgorde van belang is.

## Bruikbare patronen [#patterns-that-work]

Vraag eenmalig toestemming in `Start` en verwerk de keuze in `OnWorldPermissionsChanged`. Deze methode wordt bij het laden van de wereld aangeroepen met de eerder opgeslagen keuzes en opnieuw zodra de speler nieuwe keuzes toepast.

Laat één speler de gedeelde toestand bepalen, bijvoorbeeld de score, de beurt of de spelfase. `Networking.GetInstanceOwner()` is hiervoor in de huidige build onbruikbaar, omdat de methode geen echte speler teruggeeft. Laat daarom elke client uit `Player.GetAllPlayers()` de speler met het laagste netwerk-ID kiezen, zodat alle clients dezelfde speler aanwijzen (zie de hulpfunctie bij [Netwerkcommunicatie](/wasm/networking#authority-patterns)). Controleer bij elk inkomend bericht of de afzender de speler is die de toestand bepaalt. Bouw berichten op met `BufferWriter` en lees ze uit met `BufferReader`. Een tag van 1 byte met enkele waarden is compacter en voorspelbaarder dan JSON.

`FileStorage.WriteFile` herschrijft het hele bestand. Sla daarom alleen op bij relevante gebeurtenissen of met een timer, nooit elk frame. Hetzelfde geldt voor de HUD. Werk de tekst alleen bij als de toestand verandert. Herstel bij het einde van het spel de instellingen van de speler met `LocalPlayer.CharacterController.Reset()` of `ResetOverrideGravity()`.

## Veelgemaakte fouten [#common-mistakes]

Vermijd werk zonder duidelijke bovengrens binnen één gebeurtenis, zoals elk frame lange spelerslijsten doorzoeken of grote tijdelijke objecten aanmaken. Elke aanroep naar het script krijgt een tijdsbudget van 10 tot 200 ms in een wereld. Een aanroep die langer duurt wordt afgebroken met een foutmelding in het logbestand van het spel. [Limieten](/wasm/limits/) bevat de exacte waarden en [Prestaties](/wasm/performance/) beschrijft hoe scripts daarbinnen kunnen blijven.

`OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` en `OnGUI` worden nooit aangeroepen. Unity's `[RuntimeInitializeOnLoadMethod]` en het CCK-attribuut `[WasmRuntimeInitializeOnLoadMethod]` zijn niet beschikbaar voor scripts en compileren niet. Plaats initialisatiecode daarom in `Awake` of `Start`.

`Time.time` telt de seconden sinds het opstarten van het spel en is daarom ongeschikt voor tijdmetingen over meerdere sessies of vergelijkingen tussen clients. Gebruik `DateTimeOffset.UtcNow`, dat binnen scripts de werkelijke UTC-tijd geeft.

## Wereldscripts testen [#testing-world-scripts]

Build & Test in de builder van de CCK laadt de wereld op de eigen client. Daarmee zijn spellen voor één speler, opslag en het toestemmingsverzoek te testen. Upload voor tests van netwerkcommunicatie de wereld en betreed dezelfde instantie vanaf een tweede client (een andere speler of een tweede account). Verwijder de betreffende map onder `%LOCALAPPDATA%\ChilloutVR\WorldData\` om de opslagbestanden en toestemmingskeuzes voor een wereld te wissen, zoals beschreven in [05: Kladblok met bestandsopslag](../05-file-storage-notepad.md). Build & Test gebruikt een eigen wereld-ID en heeft daardoor een andere map dan de geüploade wereld.

## Voorbeelden in dit onderdeel [#examples-in-this-section]

| Voorbeeld | Inhoud |
|---------|---------------|
| [Klikspel](/wasm/examples/world/clicker/) | Klikspel met één knop waarin bij drempelwaarden nieuwe mogelijkheden vrijkomen. |
| [Idle-spel](/wasm/examples/world/idle/) | Grondstoffen verzamelen op basis van tijd, inclusief offline voortgang. |
| [Visual novel](/wasm/examples/world/visual-novel/) | Vertakkende dialoogboom met geleidelijk verschijnende tekst. |
| [Beurtspel](/wasm/examples/world/turn-based/) | Spel op een raster voor twee spelers waarbij één speler elke zet controleert. |
| [RPG](/wasm/examples/world/rpg/) | Statistieken, niveauverhoging en opslag voor één speler. |
| [RPG met netwerksynchronisatie](/wasm/examples/world/networked-rpg/) | Multiplayerversie waarbij één speler de groep beheert. |

## Verwante onderwerpen [#related]

[Rechten](/wasm/permissions/) beschrijft het toegangsmodel en [Wereldrechten](/wasm/world-permissions/) de keuzes die de speler maakt. Raadpleeg voor opgeslagen gegevens [Bestandsopslag](/wasm/file-storage/) en voor berichten tussen clients [Netwerkcommunicatie](/wasm/networking/).
