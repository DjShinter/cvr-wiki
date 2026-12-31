---
title: Verdensindstillinger
description: "Med CVR.WorldSettings kan et verdensscript skjule props eller andre spillere for den lokale spiller, f.eks. under en forestilling eller i et stille rum. Siden beskriver også, hvad spilleren oplever."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "514182765e19"
---

Med `CVR.WorldSettings` kan et verdensscript skjule props eller andre spillere for den lokale spiller, f.eks. i en biografsal, under en forestilling eller i en gåde, der skal løses alene. Begge kald ændrer kun, hvad spilleren på den enkelte klient oplever, og virker kun i verdensscripts.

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

CCK's kopi af klassen indeholder også `SetPropUsability`, `SetPenVisibility` og `SetPenUsability`, men de er udkommenteret og kan ikke bruges i scriptet.

I propscripts og avatarscripts kan begge kald kompileres, men har ingen virkning. Ingen af dem har en læsemetode eller en hændelse, så gem de angivne værdier i scriptets egne felter. Hvis en metode kaldes med den værdi, den allerede har, sker der ingenting, og spillet viser ingen besked.

## Synlighed for props [#prop-visibility]

`SetPropVisibility(false)` ændrer fire ting på denne klient. Har spilleren spawnet props, slettes de for alle, og HUD viser "Your props were removed" med teksten "This world hides props for you". Alle andre spilleres props deaktiveres, men forbliver indlæst, så de straks kan vises igen. Spillet blokerer spawning af props med begrundelsen "This world hides props for you". Props, som andre spillere spawner, mens de er skjult, hentes først, når props igen bliver synlige.

`SetPropVisibility(true)` aktiverer de skjulte props igen og lader de ventende props blive hentet og vist. Spillerens slettede props kommer ikke tilbage. Spilleren skal selv spawne dem igen.

## Synlighed for spillere [#player-visibility]

`SetPlayerVisibility(false)` skjuler alle andre spillere på denne klient, både deres avatarer og deres stemmer. Spillere, der senere kommer ind i instansen eller skifter avatar, forbliver også skjult. HUD viser "Player visibility changed by world!" med teksten "Other players are now hidden for you". `SetPlayerVisibility(true)` gør dem synlige og hørbare igen med beskeden "Other players are now visible for you".

De andre spillere kan stadig se og høre den lokale spiller, fordi indstillingen kun påvirker denne klient. Props påvirkes ikke.

## Berørte spillere [#who-it-affects]

Et verdensscript kører på alle klienter. Et kald uden en betingelse skjuler derfor props eller spillere for alle i instansen, hver på deres egen computer. Hvis ændringen kun skal gælde én spiller, skal betingelsen afgøres på den pågældende spillers klient, f.eks. når den lokale spiller går ind i en triggerzone.

Dette verdensscript sidder på en trigger-collider, skjuler andre spillere for den spiller, der befinder sig i zonen, og viser dem igen, når spilleren forlader den.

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

## Uden scripts [#without-a-script]

Komponenten `CVRWorld` på verdenen har to offentlige metoder med samme funktion, `SetPlayerPropVisibility(bool)` og `SetPlayerRemotePlayerVisibility(bool)`. Spillet tillader begge i UnityEvents i verdener, så en knap eller et interaktivt objekt kan kalde dem uden kode.

## Nulstilling [#when-it-resets]

Når spilleren forlader verdenen, nulstilles begge indstillinger, så props og spillere igen er synlige i næste verden. I din verden gælder indstillingerne, indtil du ændrer dem. Gendan derfor altid synligheden, når den sekvens, der krævede ændringen, er slut, også i `OnDisable` som i eksemplet ovenfor.

## Test [#testing]

Med Build & Test placeres du alene i en lokal testinstans, som en anden klient ikke kan tilslutte sig. Upload verdenen, og gå ind i samme instans fra en anden klient. Kontrollér, at HUD-beskeden vises én gang pr. ændring, at en prop spawnet på den anden klient forsvinder og kommer tilbage, og at den anden klient stadig ser den første, mens den første har skjult andre spillere. Unitys Play Mode viser intet af dette, fordi props, spillere og HUD kun findes i spillet.

## Relaterede sider [#related]

Se [CVR-API'et](cvr-bindings.md#worldsettings) for resten af ChilloutVR-API'et og [Hændelser](../events.md) for `OnPlayerTriggerEnter` og `OnPlayerTriggerExit`.
