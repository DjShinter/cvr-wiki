---
title: Världsinställningar
description: "CVR.WorldSettings: hur världsskript döljer props eller andra spelare för den lokala spelaren vid en show eller i ett tyst rum och vad spelaren ser."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

Med `CVR.WorldSettings` kan ett världsskript dölja props eller andra spelare för den lokala spelaren, till exempel i en biosalong, under en föreställning eller i ett pussel som ska lösas på egen hand. Båda anropen ändrar bara vad den enskilda klienten visar och fungerar enbart i världsskript.

## Medlemmar [#members]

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

CCK:s kopia av klassen innehåller också `SetPropUsability`, `SetPenVisibility` och `SetPenUsability`, men de är bortkommenterade och kan inte användas i skriptet.

I ett prop- eller avatarskript går båda anropen att kompilera men får ingen effekt. Inget av dem har en läsmetod eller en händelse, så skriptet behöver spara de inställda värdena i egna fält. Ett anrop med det värde som redan är inställt får ingen effekt och visar inget meddelande.

## Synlighet för props [#prop-visibility]

`SetPropVisibility(false)` har fyra effekter på den lokala klienten. Om spelaren har spawnat props tas de bort för alla, och HUD visar "Your props were removed" tillsammans med "This world hides props for you". Alla andra spelares props stängs av men ligger kvar i minnet så att de kan visas direkt senare. Spelaren kan inte spawna nya props, och spelet avvisar försöket med motiveringen "This world hides props for you". Props som andra spelare spawnar medan props är dolda laddas inte ner förrän props visas igen.

`SetPropVisibility(true)` visar props igen och låter props som väntar laddas ner och visas. Props som spelaren har fått borttagna måste spawnas på nytt.

## Synlighet för spelare [#player-visibility]

`SetPlayerVisibility(false)` stänger av alla andra spelare på den lokala klienten, inklusive deras avatarer och röster. Även spelare som ansluter eller byter avatar senare förblir dolda. HUD visar "Player visibility changed by world!" tillsammans med "Other players are now hidden for you". `SetPlayerVisibility(true)` visar och gör spelarna hörbara igen med meddelandet "Other players are now visible for you".

De andra spelarna kan fortfarande se och höra den lokala spelaren eftersom inställningen bara påverkar den lokala klienten. Props påverkas inte.

## Berörda spelare [#who-it-affects]

Ett världsskript körs på varje klient. Ett anrop som görs utan villkor döljer därför props eller spelare för alla i instansen, var och en på sin dator. Om bara en spelare ska påverkas behöver beslutet fattas på den spelarens klient, till exempel när den lokala spelaren går in i en utlösare.

Följande världsskript sitter på en collider som fungerar som utlösare och döljer andra spelare för den som befinner sig i zonen. När spelaren lämnar zonen visas de andra igen.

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

## Styrning utan skript [#without-a-script]

Världens `CVRWorld`-komponent har två publika metoder med samma funktion, `SetPlayerPropVisibility(bool)` och `SetPlayerRemotePlayerVisibility(bool)`. Spelet tillåter båda i Unity-händelser i världar, så en knapp eller ett interaktivt objekt kan anropa dem utan kod.

## Återställning [#when-it-resets]

Båda inställningarna återgår till synligt läge när spelaren lämnar världen, så de påverkar inte nästa värld. I den aktuella världen behåller inställningarna sina värden tills de ändras. Skriptet behöver därför alltid återställa synligheten när momentet som krävde ändringen är över, även i `OnDisable` som i exemplet ovan.

## Testning [#testing]

Med Build & Test hamnar spelaren ensam i en lokal testinstans som ingen annan klient kan ansluta till. Ladda upp världen och anslut till samma instans från en andra klient. Kontrollera att HUD-meddelandet visas en gång per ändring, att en prop som spawnats från den andra klienten försvinner och visas igen och att den andra klienten fortfarande ser den första medan den första har andra spelare dolda. Inget av detta syns i Unitys Play Mode, eftersom props, spelare och HUD bara finns i spelet.

## Vidare läsning [#related]

Se [CVR-API](cvr-bindings.md#worldsettings) för övriga delar av ChilloutVR:s API och [Händelser](../events.md) för `OnPlayerTriggerEnter` och `OnPlayerTriggerExit`.
