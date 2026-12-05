---
title: UdonSharp-ports
description: Vijf UdonSharp-pakketten uit de VRChat-community, overgezet naar CVR WASM, met uitleg over wat is overgenomen en wat moest veranderen.
tags: [wasm, ports, udonsharp, examples]
sourceHash: "5292c6fe3e4b"
---

Deze vijf UdonSharp-pakketten uit de VRChat-community zijn overgezet naar CVR WASM. Elk pakket heeft broncode en uitleg over wat je kunt overnemen en wat je moet aanpassen. Als je al met UdonSharp werkt, lees dan eerst de [vergelijking tussen UdonSharp en CVR WASM](/wasm/udonsharp-mapping/) om de API's naast elkaar te zien. Op deze pagina's zie je hoe je die aanroepen in de praktijk gebruikt.

## Codefragmenten

Wil je losse functies overzetten, bekijk dan de [overgezette UdonSharp-codefragmenten](/wasm/examples/ports/snippets/). Daar staan zes korte voorbeelden uit de VRChat-documentatie naast hun CVR WASM-versies, onder meer voor een draaiende kubus, teleporteren, spelers opvragen en communicatie tussen behaviours.

## De pakketten

| Pakket | Hoofdfunctie | Overgezet? |
| --- | --- | --- |
| [AAChair](/wasm/examples/ports/aachair/) | Stoel die zich automatisch aan de avatar aanpast | Deels. Het station is weggelaten en de berekening op basis van bones gebruikt nu de avatarhoogte. |
| [OpenFlight](/wasm/examples/ports/openflight/) | Vliegen met vleugels door met je handen te slaan | Alleen de basis. De vleugelslag hangt af van handtracking. |
| [HnFClimbing](/wasm/examples/ports/hnfclimbing/) | Muren beklimmen door je vast te grijpen | Deels. Het kijkpunt dient als benadering van de handtransform. |
| [PlayerPicker](/wasm/examples/ports/playerpicker/) | Andere spelers oppakken en verplaatsen | Aangepast. CVR regelt dit via expliciete berichten. |
| [UdonChat](/wasm/examples/ports/udonchat/) | Chat in de wereld met een toetsenbord | Alleen de chatcontroller. De toetsenbordinterface kun je zelf toevoegen. |

## Wat in elk pakket aanpassing vraagt

Sommige onderdelen van Udon hebben geen direct equivalent in CVR WASM. Als een pakket ervan afhankelijk is, moet je ook de werking aanpassen.

| Onderdeel van Udon | Aanpak in CVR WASM |
| --- | --- |
| Stations in VRChat | WASM heeft geen station-API. Gebruik de CCK-component `CVRSeat` en de UnityEvents `onEnterSeat` / `onExitSeat`. |
| Handtransforms en trackinggegevens | `VRCPlayerApi.GetTrackingData(LeftHand\|RightHand)` heeft geen equivalent. Gebruik het kijkpunt van het hoofd uit `Player.GetViewPoint()` of stuur beweging aan via de assen van `CVRInput`. |
| Boneposities | `VRCPlayerApi.GetBonePosition(HumanBodyBones.X)` heeft geen equivalent. Gebruik de hoogte uit `Player.GetCurrentHeight()` of laat de functie weg. |
| Velden met `UdonSynced` | In WASM regel je synchronisatie zelf. Gebruik `Networking.SendMessage` en `Networking.OnReceiveMessage` en schrijf en lees de gegevens met `BufferWriter` / `BufferReader`. |
| `OnDeserialization` / `RequestSerialization` | Er is geen equivalent. Stuur de toestand opnieuw rond zodra die verandert. |
| Downloadfuncties van VRChat | Bij de wereldrechten van CVR moet de gebruiker HTTP-toegang toestaan (`HttpApiAllowed` met `HttpAllowedDomains`). Er is geen component om tekenreeksen of afbeeldingen te downloaden. |

De vergelijkingspagina bevat het volledige overzicht.

## De ports gebruiken

De broncode van alle ports staat onder `/assets/examples/ports/<package>/`. Zet de benodigde `.cs`-bestanden in de map `Assets/` van je CVR WASM-project in Unity. Koppel de GameObject-velden zoals beschreven op de pagina van het pakket.
