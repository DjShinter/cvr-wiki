---
title: Voorbeelden voor werelden
description: "Wat een WASM-script in een wereld meer kan dan op een prop, welke beperkingen er blijven en welke spelvoorbeelden er zijn."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Wereldscripts krijgen alle bindings van props, plus `FileStorage` (met toestemming), `WorldPermissions`, `WorldSettings`, `World` en Unity-typen die alleen in werelden beschikbaar zijn. De scopecontrole staat wijzigingen aan objecten toe als die deel uitmaken van de geladen wereldscène. De meeste spellen horen thuis in een wereld, want die hebben permanente opslag en een beheerder voor de gedeelde toestand nodig.

## Wat wereldscripts kunnen

Een wereldscript kan alles wat een propscript kan. Via `LocalPlayer.CharacterController` kun je ook de lokale speler verplaatsen en de beweging instellen, met onder meer `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` en `IgnoreCollision`. Met `LocalPlayer.Respawn()` laat je de speler respawnen.

Gebruik `FileStorage` voor opslaggegevens per wereld. Daarvoor is `FileStorageApiAllowed` nodig, en om in de huidige build bestanden te maken ook `FileStorageReadRawFiles`. Met `WorldPermissions.Request(...)` vraag je toegang tot de identiteit van de gebruiker, HTTP of bestandsopslag. `WorldSettings.SetPropVisibility` en `WorldSettings.SetPlayerVisibility` werken. De overige `WorldSettings`-methoden in de CCK-stubs (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) hebben nog geen hostbinding en doen niets. Een wereldscript kan ook `World.GetCurrentWorld().Name` en `ContentId` uitlezen.

Je kunt transforms in de wereldscène (scope `Self`) uitlezen en wijzigen, portalen verplaatsen met `Portal.SetPosition` / `SetRotation` en `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` en `RenderParams` gebruiken.

Invoer schrijven met `CVRInput.Set*` werkt binnen een methode `OnInputReady()`. Wereld-VM's kopiëren de waarden direct na die gebeurtenis terug naar het spel. Zonder die methode worden de waarden niet gekopieerd.

## Wat wereldscripts niet kunnen

De scopecontrole weigert wijzigingen aan de hiërarchie van de avatar van een andere speler, want die avatar is externe content. Elke client kan alleen zijn eigen lokale speler verplaatsen. Wil je een andere speler verplaatsen, stuur dan een bericht en laat de client van die speler de verplaatsing uitvoeren.

Een wereldscript kan geen portalen maken of props spawnen. Toegang tot het bestandssysteem en het netwerk verloopt via `FileStorage`, `Networking` en het HTTP-recht. Met `[DefaultExecutionOrder]` regel je alleen de volgorde van behaviours binnen één VM. Het heeft geen invloed op de volgorde ten opzichte van Unity- of CVR-systemen.

## Aanpak die werkt

Vraag rechten één keer aan in `Start` en controleer ze opnieuw in `OnWorldPermissionsChanged`.

Laat één speler de gedeelde toestand beheren, zoals de score, wie aan de beurt is of de spelfase. `Networking.GetInstanceOwner()` geeft in de huidige build geen echte speler terug. Laat elke client daarom via `Player.GetAllPlayers()` de speler met het laagste netwerk-ID kiezen. Zo komen alle clients bij dezelfde speler uit (zie de hulpfunctie in [Netwerkcommunicatie](/wasm/networking#authority-patterns)). Controleer bij elk inkomend bericht of de afzender de verwachte beheerder is (de gekozen speler of een specifiek aangewezen speler). Bouw berichten op met `BufferWriter` en lees ze uit met `BufferReader`. Een tag van één byte en een paar primitieve waarden zijn compacter dan JSON en leveren een voorspelbare byte-indeling op.

`FileStorage.WriteFile` herschrijft het hele bestand. Sla alleen op bij relevante gebeurtenissen of nadat de wijzigingen een korte tijd zijn uitgebleven. Werk ook de TMP-tekst op de HUD alleen bij als de toestand verandert. Zet je wijzigingen aan de speler na afloop van het spel terug met `LocalPlayer.CharacterController.Reset()` of `ResetOverrideGravity()`.

## Veelgemaakte fouten

Vermijd werk dat per frame kan blijven oplopen, zoals spelerslijsten doorzoeken of tijdelijke objecten maken. Elke aanroep van de host naar de gastmodule heeft een epochbudget (50 ms voor wereld-VM's in de huidige build). Als dat budget op is, geeft de VM een WASM-trap. In [Prestaties](/wasm/performance/) lees je hoe je binnen het budget blijft.

`OnApplicationQuit` en andere niet-toegestane gebeurtenissen worden nooit doorgegeven. Unity voert je code met `[RuntimeInitializeOnLoadMethod]` ook niet uit. Gebruik `Start` of `[WasmRuntimeInitializeOnLoadMethod]` uit de CCK.

`Time.time` begint bij een nieuwe scène opnieuw. Gebruik `DateTimeOffset.UtcNow` om tijd te meten over meerdere sessies.

## De voorbeelden

| Voorbeeld | Wat je leert |
|---------|---------------|
| [Klikspel](/wasm/examples/world/clicker/) | Met één knop een teller verhogen en bij drempelwaarden objecten vrijspelen. |
| [Idle-spel](/wasm/examples/world/idle/) | Grondstoffen genereren op basis van verstreken tijd, ook als je offline bent. |
| [Visual novel](/wasm/examples/world/visual-novel/) | Vertakkende dialogen bouwen waarvan de tekst geleidelijk verschijnt. |
| [Beurtspel](/wasm/examples/world/turn-based/) | Een spel op een raster voor twee spelers, met één beheerder die elke zet controleert. |
| [RPG](/wasm/examples/world/rpg/) | Statistieken, niveaus, opslaan en laden in een spel voor één speler. |
| [RPG met netwerksynchronisatie](/wasm/examples/world/networked-rpg/) | Een versie voor meerdere spelers waarin één beheerder de groep aanstuurt. |

## Zie ook

[Rechten](/wasm/permissions/) behandelt het toegangsmodel en [Wereldrechten](/wasm/world-permissions/) legt uit waarvoor de gebruiker toestemming geeft. In [Bestandsopslag](/wasm/file-storage/) lees je hoe je voortgang bewaart en in [Netwerkcommunicatie](/wasm/networking/) hoe je berichten tussen clients verstuurt.
