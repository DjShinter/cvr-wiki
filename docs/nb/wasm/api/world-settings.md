---
title: Verdensinnstillinger
description: "Skjul propper eller andre spillere lokalt med CVR.WorldSettings i verdensskript ved forestillinger eller i stille rom, og se hva spilleren da ser."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

Med `CVR.WorldSettings` kan et verdensskript skjule propper eller andre spillere for den lokale spilleren, for eksempel i en kinosal, under en forestilling eller i en oppgave som må løses alene. Begge kallene påvirker bare det spilleren ser på sin egen klient, og fungerer bare i verdensskript.

## Medlemmer [#members]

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

CCKs utgave av klassen inneholder også `SetPropUsability`, `SetPenVisibility` og `SetPenUsability`, men disse er kommentert ut og er dermed utilgjengelige for skriptet.

I prop- og avatarskript kompilerer begge kallene uten å ha noen virkning. Ingen av dem har en lesemetode eller en hendelse, så hold oversikt over innstillingene i egne felt. Hvis et kall angir samme verdi som allerede er satt, skjer det ingenting, og spillet viser ingen melding.

## Synlighet for propper [#prop-visibility]

`SetPropVisibility(false)` endrer fire ting på denne klienten. Hvis spilleren har satt ut propper, slettes de for alle, og HUD viser «Your props were removed» med teksten «This world hides props for you». Spillet deaktiverer alle andre spilleres propper, men beholder dem innlastet, slik at de kan vises igjen med en gang senere. Spilleren får heller ikke sette ut propper. Spillet avviser forsøket med begrunnelsen «This world hides props for you». Propper som andre spillere setter ut mens propper er skjult, lastes først ned når propper blir synlige igjen.

`SetPropVisibility(true)` aktiverer proppene igjen og lar propper som venter, lastes ned og vises. Spilleren må sette ut sine slettede propper på nytt.

## Synlighet for spillere [#player-visibility]

`SetPlayerVisibility(false)` deaktiverer alle andre spillere på denne klienten, inkludert avatarer og stemmer. Spillere som kommer inn i instansen eller bytter avatar senere, forblir også skjult. HUD viser «Player visibility changed by world!» med teksten «Other players are now hidden for you». `SetPlayerVisibility(true)` gjør dem synlige igjen med meldingen «Other players are now visible for you».

De andre spillerne kan fortsatt se og høre den lokale spilleren, siden innstillingen bare gjelder denne klienten. Propper påvirkes ikke.

## Hvilke spillere som påvirkes [#who-it-affects]

Et verdensskript kjører på alle klienter. Et kall uten et vilkår skjuler derfor propper eller spillere for alle i instansen, hver på sin egen klient. Hvis du vil påvirke én spiller, må avgjørelsen tas på den spillerens klient, for eksempel når den lokale spilleren går inn i et triggervolum.

Dette verdensskriptet sitter på en triggercollider, skjuler de andre spillerne for den som befinner seg i sonen, og viser dem igjen når spilleren forlater den:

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

## Oppsett uten skript [#without-a-script]

Komponenten `CVRWorld` på verdenen har to offentlige metoder med samme virkning, `SetPlayerPropVisibility(bool)` og `SetPlayerRemotePlayerVisibility(bool)`. Spillet lar deg bruke begge i UnityEvent i verdener, slik at en knapp eller et interaktivt objekt kan kalle dem uten kode.

## Tilbakestilling av innstillingene [#when-it-resets]

Begge innstillingene går tilbake til synlig når spilleren forlater verdenen, slik at de ikke påvirker neste verden. I verdenen beholder de verdiene du setter, helt til du endrer dem. Gjenopprett derfor synligheten når scenen som krevde innstillingen, er over, også i `OnDisable` som i eksempelet ovenfor.

## Testing [#testing]

En verden som startes med Build & Test, plasserer deg alene i en lokal testinstans. Ingen annen klient kan bli med der. Last opp verdenen og gå inn i samme instans fra en annen klient. Kontroller at HUD-meldingen vises én gang per endring, at en prop som settes ut på den andre klienten, forsvinner og kommer tilbake, og at den andre klienten fortsatt ser den første mens den første har skjult andre spillere. Unitys Play Mode viser ingen av disse virkningene, fordi proppene, spillerne og HUD bare finnes i spillet.

## Relatert [#related]

Se [CVR-API-et](cvr-bindings.md#worldsettings) for resten av ChilloutVR-API-et og [Hendelser](../events.md) for `OnPlayerTriggerEnter` og `OnPlayerTriggerExit`.
