---
title: UdonSharp-ports
description: Vijf UdonSharp-pakketten uit de VRChat-community die naar CVR WASM zijn overgezet, met toelichting op de behouden functies en de benodigde aanpassingen per pakket.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "bc40654b6ced"
---

De vijf UdonSharp-pakketten op deze pagina komen uit de VRChat-community en zijn overgezet naar CVR WASM. Bij elk pakket staat de broncode met een toelichting op de functies die behouden konden blijven en wat er moest veranderen. Raadpleeg bij een overstap van UdonSharp eerst [Van UdonSharp naar WASM](/wasm/udonsharp-mapping/) voor een vergelijking van de API's. De pagina's over de pakketten laten vervolgens zien hoe de werkwijzen er in de praktijk uitzien.

## Codefragmenten [#snippets]

Bij [Overgezette UdonSharp-codefragmenten](/wasm/examples/ports/snippets/) staan zes korte voorbeelden uit de VRChat-documentatie (onder meer voor een draaiende kubus, teleportatie, het opvragen van spelers en communicatie tussen scriptinstanties) naast hun CVR WASM-versies. Zo is een werkwijze snel over te nemen zonder een heel pakket te hoeven overzetten.

## Pakketoverzicht [#the-packages]

| Pakket | Hoofdfunctie | Resultaat van de port |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stoel die zich automatisch aanpast aan de avatar | Deels: het station is verwijderd, de berekening op basis van bones gebruikt nu de avatarhoogte |
| [OpenFlight](/wasm/examples/ports/openflight/) | Vliegen met vleugels en detectie van vleugelslagen | Alleen de basis: vliegen met vleugelslagen vereist handtracking |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Muren beklimmen door ze vast te grijpen | Deels: het kijkpunt dient als benadering van de handtransform |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Andere spelers oppakken en verplaatsen | Aangepast: CVR regelt dit via expliciete berichten |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chatten in de wereld met een toetsenbord | Alleen de chatcontroller: de toetsenbordinterface is als oefening zelf uit te werken |

## Udon-functies zonder direct equivalent [#what-doesnt-translate-regardless-of-package]

Voor sommige Udon-concepten bestaat geen direct equivalent in CVR WASM. Pakketten die daarvan afhankelijk zijn, vereisen aanpassingen in de werking. Alleen namen zoeken en vervangen volstaat niet.

| Udon-concept | Aanpak in CVR WASM |
| --- | --- |
| VRChat-stations | WASM heeft geen station-API. Voeg een CVR Interactable toe met een Sit At Position-actie en koppel de gebeurtenissen On Enter Seat en On Exit Seat aan methoden met `[ExternallyVisible]` in het script. |
| Handtransforms en trackinggegevens | Voor `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` is er geen equivalent. Gebruik het kijkpunt bij het hoofd uit `Player.GetViewPoint()` als alternatief, of stuur de beweging aan met de assen van `CVRInput`. |
| Posities van bones | Voor `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` is er geen equivalent. Gebruik de scalaire waarde van `Player.GetCurrentHeight()` of laat de functie weg. |
| Velden met `UdonSynced` | Alle synchronisatie in WASM verloopt expliciet. Vervang die velden door `Networking.SendMessage` en `Networking.OnReceiveMessage` en gebruik `BufferWriter` / `BufferReader` voor het schrijven en uitlezen van berichtgegevens. |
| `OnDeserialization` / `RequestSerialization` | Er is geen equivalent. Stuur de toestand opnieuw rond zodra die verandert. |
| Downloadfuncties van VRChat | Er is geen downloadfunctie voor tekenreeksen of afbeeldingen. De wereldrechten bevatten het recht HTTPS Requests (`HttpApiAllowed` met `HttpAllowedDomains`), maar de huidige CCK-module biedt scripts geen API om de verzoeken uit te voeren. |

De volledige vergelijking staat op de pagina over de overeenkomsten tussen de API's.

## Installatie van de ports [#running-the-ports]

De bronbestanden van de ports zijn allemaal beschikbaar onder `/assets/examples/ports/<package>/`. Kopieer de scripts van het pakket naar de map `Assets/` van het Unity-project en koppel de velden zoals beschreven op de pagina van het pakket. Alle vijf de ports zijn bedoeld voor werelden.

Build & Test in de builder van de CCK laadt de wereld op de eigen client. Voor OpenFlight en HnFClimbing is dat voldoende. AAChair, PlayerPicker en UdonChat verzenden berichten tussen spelers. Upload daarom de wereld en test de scripts met een tweede client in dezelfde instantie (een andere speler of een tweede account). Elke pagina beschrijft wat er gecontroleerd moet worden.
