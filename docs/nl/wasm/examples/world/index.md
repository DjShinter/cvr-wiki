---
title: Voorbeelden voor werelden
description: "De extra mogelijkheden en de beperkingen van WASM-scripts in werelden, met een overzicht van alle spelvoorbeelden."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Wereldscripts beschikken over alle bindings van propscripts, aangevuld met `FileStorage` (met toestemming), `WorldPermissions`, `WorldSettings`, `World` en de Unity-typen die alleen in werelden beschikbaar zijn. De scopecontrole staat wijzigingen toe zolang het doelobject deel uitmaakt van de geladen wereldscène. Voor de meeste spellen is een wereld de aangewezen plek, omdat ze permanente opslag nodig hebben en één speler de gedeelde toestand moet bepalen.

## Mogelijkheden van wereldscripts [#what-world-scripts-can-do]

Een wereldscript kan alles wat een propscript kan. Het kan bovendien de lokale speler verplaatsen en diens beweging instellen via `LocalPlayer.CharacterController`, onder meer met `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` en `IgnoreCollision`. Met `LocalPlayer.Respawn()` laat het script de lokale speler respawnen.

Een wereldscript kan gegevens per wereld bewaren met `FileStorage`. Daarvoor is `FileStorageApiAllowed` nodig en voor het aanmaken van bestanden in de huidige build ook `FileStorageReadRawFiles`. Met `WorldPermissions.Request(...)` vraagt het script de gebruiker om toestemming voor toegang tot identiteitsgegevens, HTTP of bestandsopslag. De methoden `WorldSettings.SetPropVisibility` en `WorldSettings.SetPlayerVisibility` werken. De overige methoden van `WorldSettings` in de CCK-stubs (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) hebben nog geen hostbinding en hebben dus geen effect. Het script kan ook `World.GetCurrentWorld().Name` en `ContentId` uitlezen.

Het wereldscript kan Transforms in de wereldscène uitlezen en wijzigen (scope `Self`), de positie en rotatie van portalen aanpassen met `Portal.SetPosition` en `SetRotation`, en gebruikmaken van `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` en `RenderParams`.

Stel de invoer in met `CVRInput.Set*` binnen de methode `OnInputReady()`. De VM van het wereldscript geeft de waarden direct na die gebeurtenis door aan het spel. Ontbreekt de methode, dan geeft de VM geen waarden door.

## Beperkingen van wereldscripts [#what-world-scripts-still-cannot-do]

De avatar van een andere speler is externe content, waardoor de scopecontrole wijzigingen aan de hiërarchie van die avatar weigert. Een client kan bovendien alleen de eigen lokale speler verplaatsen. Stuur voor de verplaatsing van een andere speler een bericht naar diens client en laat die client de verplaatsing uitvoeren.

Een wereldscript kan geen portalen aanmaken of props spawnen. Toegang tot het bestandssysteem en het netwerk is beperkt tot wat `FileStorage`, `Networking` en het HTTP-recht beschikbaar stellen. `[DefaultExecutionOrder]` bepaalt alleen de volgorde van scriptinstanties binnen één VM. Het attribuut bepaalt dus niet op welk moment scripts worden uitgevoerd ten opzichte van Unity- of CVR-systemen.

## Beproefde werkwijzen [#patterns-that-work]

Vraag de rechten in `Start` één keer aan en controleer in `OnWorldPermissionsChanged` opnieuw welke rechten zijn verleend.

Laat één speler de gedeelde toestand bepalen, zoals de score, de beurt en de spelfase. `Networking.GetInstanceOwner()` geeft in de huidige build geen echte speler terug. Laat elke client daarom uit `Player.GetAllPlayers()` de speler met het laagste netwerk-ID kiezen, zodat alle clients dezelfde speler aanwijzen. De hulpfunctie staat in [Netwerkcommunicatie](/wasm/networking#authority-patterns). Controleer bij elk inkomend bericht of het van die speler komt of van een andere speler die specifiek voor die rol is aangewezen. Stel de berichten samen met `BufferWriter` en lees ze uit met `BufferReader`. Een tag van één byte en enkele primitieve waarden leveren een compacter bericht op dan JSON, met een vaste, voorspelbare byte-indeling.

Omdat `FileStorage.WriteFile` het volledige bestand herschrijft, volstaat opslaan bij relevante gebeurtenissen of zodra een timer afloopt die bij elke wijziging opnieuw begint. Sla nooit bij elk frame op en werk ook de TMP-tekst op de HUD alleen bij wanneer de toestand verandert. Herstel na afloop van het spel de instellingen van de speler met `LocalPlayer.CharacterController.Reset()` of `ResetOverrideGravity()`.

## Veelgemaakte fouten [#common-mistakes]

Vermijd bewerkingen die per frame onbeperkt kunnen oplopen, zoals spelerslijsten doorzoeken of tijdelijke objecten aanmaken. Voor elke aanroep vanuit de host naar de gastmodule geldt een epochbudget, in de huidige build 50 ms voor VM's van wereldscripts. Zodra het budget op is, volgt een WASM-trap. De pagina [Prestaties](/wasm/performance/) beschrijft hoe scripts binnen dat budget blijven.

Het spel geeft `OnApplicationQuit` en andere niet-toegestane gebeurtenissen nooit door. Ook met het Unity-attribuut `[RuntimeInitializeOnLoadMethod]` wordt de code niet uitgevoerd. Gebruik `Start` of het CCK-attribuut `[WasmRuntimeInitializeOnLoadMethod]`.

Doordat `Time.time` bij het laden van een scène opnieuw begint, is de waarde ongeschikt om de werkelijke tijd te meten. Gebruik `DateTimeOffset.UtcNow` om verstreken tijd over meerdere sessies te bepalen.

## Spelvoorbeelden [#included-in-this-book]

| Voorbeeld | Kenmerken |
|---------|---------------|
| [Klikspel](/wasm/examples/world/clicker/) | Een oplopende teller met één knop en drempelwaarden waarbij objecten vrijkomen. |
| [Idle-spel](/wasm/examples/world/idle/) | Een voorraad grondstoffen die met de tijd groeit, ook tijdens afwezigheid van de speler. |
| [Visual novel](/wasm/examples/world/visual-novel/) | Een vertakkende dialoogstructuur waarvan de tekst geleidelijk in beeld verschijnt. |
| [Beurtspel](/wasm/examples/world/turn-based/) | Een rasterspel voor twee spelers waarin één speler elke zet valideert. |
| [RPG voor één speler](/wasm/examples/world/rpg/) | Spelerstatistieken, stijgen in niveau, voortgang opslaan en laden. |
| [RPG met netwerksynchronisatie](/wasm/examples/world/networked-rpg/) | Een versie voor meerdere spelers waarin één speler de toestand van de groep bepaalt. |

## Verwante onderwerpen [#related]

[Rechten](/wasm/permissions/) beschrijft het toegangsmodel, terwijl [Wereldrechten](/wasm/world-permissions/) uitlegt waarvoor gebruikers toestemming kunnen verlenen. [Bestandsopslag](/wasm/file-storage/) gaat over het bewaren van voortgang en [Netwerkcommunicatie](/wasm/networking/) over berichten tussen clients.
