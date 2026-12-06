---
title: UdonSharp-ports
description: Vijf UdonSharp-pakketten uit de VRChat-community, overgezet naar CVR WASM, met toelichting op de functies die behouden bleven en de aanpassingen die nodig waren.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

De vijf UdonSharp-pakketten op deze pagina komen uit de VRChat-community en zijn overgezet naar CVR WASM. Elk pakket bevat broncode en een toelichting op wat behouden kon blijven en wat moest worden aangepast. Raadpleeg bij een overstap van UdonSharp eerst [Van UdonSharp naar WASM](/wasm/udonsharp-mapping/) voor een vergelijking van de API's. De pakketpagina's laten vervolgens zien hoe die aanpakken in de praktijk werken.

## Codefragmenten [#snippets]

Raadpleeg [Overgezette UdonSharp-codefragmenten](/wasm/examples/ports/snippets/) om een werkwijze snel over te nemen zonder een heel pakket te hoeven overzetten. Die pagina zet zes korte voorbeelden uit de VRChat-documentatie naast hun CVR WASM-versies, onder meer voor een draaiende kubus, teleportatie, het opvragen van spelers en communicatie tussen scriptinstanties.

## Pakketoverzicht [#the-packages]

| Pakket | Hoofdfunctie | Resultaat van de port |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stoel die de zithoogte automatisch aanpast aan de avatar | Deels. De port laat het station weg en gebruikt de avatarhoogte voor de berekening die oorspronkelijk op bones berustte. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Vliegen met vleugels en detectie van vleugelslagen | Alleen de basis, omdat vliegen met vleugelslagen handtracking vereist. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Muren beklimmen door ze vast te grijpen | Deels. Het kijkpunt neemt de rol van de handtransform over. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Andere spelers oppakken en verplaatsen | Aangepast aan CVR, dat de verplaatsing via expliciete berichten regelt. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chatten in de wereld via een toetsenbord | Alleen de chatcontroller is overgezet. Werk de toetsenbordinterface zelf uit als oefening. |

## Udon-functies zonder direct equivalent [#what-doesnt-translate-regardless-of-package]

Voor sommige Udon-functies bestaat geen direct equivalent in CVR WASM. Pakketten die daarvan afhankelijk zijn, vragen daarom om wijzigingen in de werking. Alleen namen vervangen volstaat niet.

| Udon-functie | Aanpak in CVR WASM |
| --- | --- |
| VRChat-stations | WASM biedt geen station-API. Gebruik de CCK-component `CVRSeat` met de UnityEvents `onEnterSeat` / `onExitSeat`. |
| Handtransforms en trackinggegevens | Voor `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` is er geen equivalent. Gebruik het kijkpunt uit `Player.GetViewPoint()` als alternatief of stuur de beweging aan via de assen van `CVRInput`. |
| Posities van bones | Voor `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` is er geen equivalent. Gebruik de hoogte die `Player.GetCurrentHeight()` als getal teruggeeft of laat de functie weg. |
| Velden met `UdonSynced` | In WASM moet het script alle synchronisatie expliciet regelen. Vervang die velden door berichten via `Networking.SendMessage` en `Networking.OnReceiveMessage` en gebruik `BufferWriter` / `BufferReader` om de berichtgegevens te schrijven en uit te lezen. |
| `OnDeserialization` / `RequestSerialization` | Een tegenhanger ontbreekt. Stuur de toestand opnieuw rond zodra die verandert. |
| Downloadfuncties van VRChat | De wereldrechten van CVR kennen een optie voor HTTP-toegang (`HttpApiAllowed` met `HttpAllowedDomains`) die de gebruiker moet goedkeuren. Er is geen component voor het downloaden van tekenreeksen of afbeeldingen. |

Het volledige overzicht staat op de vergelijkingspagina.

## Installatie van de ports [#running-the-ports]

De bronbestanden van alle ports zijn beschikbaar onder `/assets/examples/ports/<package>/`. Kopieer de benodigde `.cs`-bestanden naar de map `Assets/` van het Unity-project voor CVR WASM en wijs de GameObjects toe aan de velden die de pakketpagina beschrijft.
