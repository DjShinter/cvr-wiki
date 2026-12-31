---
title: Wereldinstellingen
description: "CVR.WorldSettings laat een wereldscript props of andere spelers lokaal verbergen voor een voorstelling of stilteruimte, met uitleg over wat de speler ziet."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

Met `CVR.WorldSettings` kan een wereldscript props of andere spelers voor de lokale speler verbergen, bijvoorbeeld in een bioscoopzaal, tijdens een voorstelling of bij een puzzel die alleen moet worden opgelost. Beide aanroepen hebben alleen invloed op wat op die ene client zichtbaar is en werken uitsluitend in wereldscripts.

## API-elementen [#members]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

De versie van de klasse in de CCK bevat ook `SetPropUsability`, `SetPenVisibility` en `SetPenUsability`, maar deze staan in commentaar en zijn niet beschikbaar voor scripts.

In prop- en avatarscripts compileren beide aanroepen zonder effect. Geen van beide heeft een getter of gebeurtenis. Houd de ingestelde waarden daarom bij in eigen velden. Een aanroep met de al ingestelde waarde heeft geen effect en toont geen melding.

## Zichtbaarheid van props [#prop-visibility]

`SetPropVisibility(false)` heeft vier gevolgen op deze client. Als de speler props heeft gespawnd, worden die voor iedereen verwijderd. De HUD toont "Your props were removed" met "This world hides props for you". De props van alle andere spelers worden uitgeschakeld, maar blijven geladen, zodat ze later direct weer zichtbaar zijn. Spawnen is geblokkeerd en het spel geeft bij een poging de melding "This world hides props for you". Props die andere spelers spawnen terwijl props verborgen zijn, worden pas gedownload zodra props weer zichtbaar mogen zijn.

`SetPropVisibility(true)` schakelt de props weer in. Props waarvan de download nog niet is begonnen, worden gedownload en verschijnen in de wereld. De verwijderde props van de lokale speler moet die speler opnieuw spawnen.

## Zichtbaarheid van spelers [#player-visibility]

`SetPlayerVisibility(false)` schakelt alle andere spelers op deze client uit, inclusief hun avatar en stem. Ook spelers die later aansluiten of van avatar wisselen, blijven verborgen. De HUD toont "Player visibility changed by world!" met "Other players are now hidden for you". Met `SetPlayerVisibility(true)` verschijnen de andere spelers weer, met de melding "Other players are now visible for you".

De andere spelers kunnen de lokale speler nog steeds zien en horen, omdat de instelling alleen op deze client van kracht is. Props worden niet beïnvloed.

## Betrokken spelers [#who-it-affects]

Een wereldscript draait op elke client. Een aanroep zonder voorafgaande controle verbergt dus props of spelers voor iedereen in de instantie, op iedere afzonderlijke client. Laat voor een wijziging bij één speler de beslissing op diens client plaatsvinden, bijvoorbeeld zodra de lokale speler een trigger betreedt.

Dit wereldscript staat op een triggercollider en verbergt de andere spelers voor de speler die zich in het triggergebied bevindt. Zodra die speler het gebied verlaat, worden de anderen weer zichtbaar:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## Bediening zonder script [#without-a-script]

De component `CVRWorld` van de wereld heeft twee openbare methoden met dezelfde werking, `SetPlayerPropVisibility(bool)` en `SetPlayerRemotePlayerVisibility(bool)`. Het spel ondersteunt beide in UnityEvents in werelden, zodat een knop of interactief object ze zonder code kan aanroepen.

## Herstel van zichtbaarheid [#when-it-resets]

Wanneer de speler de wereld verlaat, worden beide instellingen weer op zichtbaar gezet, zodat de wijzigingen geen invloed hebben op de volgende wereld. Binnen de wereld blijven de instellingen van kracht totdat een script ze wijzigt. Herstel daarom altijd de zichtbaarheid als de scène waarvoor ze verborgen waren, is afgelopen, ook in `OnDisable` zoals in het voorbeeld.

## Testen [#testing]

Build & Test opent de wereld in een lokale testinstantie waarin alleen de lokale speler aanwezig is. Een tweede client kan daar niet aansluiten. Upload de wereld en open dezelfde instantie vanaf een tweede client. Controleer of de HUD-melding één keer per wijziging verschijnt, of een op de tweede client gespawnde prop verdwijnt en weer tevoorschijn komt en of de tweede client de eerste nog steeds ziet wanneer op de eerste client de andere spelers verborgen zijn. In Play Mode van Unity zijn deze effecten niet zichtbaar, omdat de props, spelers en HUD alleen in het spel bestaan.

## Verwante onderwerpen [#related]

Zie [CVR-API](cvr-bindings.md#worldsettings) voor de overige onderdelen van de ChilloutVR-API en [Gebeurtenissen](../events.md) voor `OnPlayerTriggerEnter` en `OnPlayerTriggerExit`.
