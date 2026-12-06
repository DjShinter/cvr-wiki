---
title: Verdensinnstillinger
description: "CVR.WorldSettings lar verdensskript skjule propper eller andre spillere på den lokale spillerens klient."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Et verdensskript kan bruke `CVR.WorldSettings` til å skjule propper eller andre spillere for den lokale spilleren, for eksempel under en sekvens som skriptet styrer. Begge de virksomme metodene, `SetPropVisibility(bool)` og `SetPlayerVisibility(bool)`, påvirker hva den lokale spilleren ser og kan gjøre. Bare verdensskript har bindinger til dem, så i prop- og avatarskript går kallene til stubber uten virkning.

## Deklarasjon [#shape]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

I stubben står også `SetPropUsability`, `SetPenVisibility` og `SetPenUsability`, men metodene er kommentert ut og har ingen vertsbindinger. De kan derfor ikke kalles.

## Vertsbindinger [#host-bindings]

| Import fra modulen `CVR` | Eier | Tilgangsområde | Kall i spillet |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` registrerer `WorldSettingsBindings`, mens `BindProp` utelater dem. Det er derfor bare verdensskript som kan bruke metodene. Se [API-referansen](index.md#world-linker-versus-prop-linker).

## Synlighet for propper [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Ifølge dokumentasjonen i stubben kan den lokale spilleren verken sette ut propper eller se dem andre har satt ut så lenge synligheten er slått av. Spillet deaktiverer propper som allerede er satt ut, uten å laste dem ut, og setter nedlasting og instansiering av propper på pause.

Innstillingen gjelder bare på klienten der kallet skjer. Siden verdensskriptet kjører på alle klienter, får alle i instansen likevel innstillingen på sin egen maskin hvis du kaller metoden uten vilkår.

## Synlighet for spillere [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Ifølge dokumentasjonen i stubben kan den lokale spilleren verken se andre spillere eller bruke talechat mens synligheten er slått av. De andre spillerne kan fortsatt se den lokale spilleren, og innstillingen påvirker ikke propper eller penner.

## Merknader [#notes]

Innstillingene har verken lesemetoder eller endringshendelser. Bruk derfor egne felt til å holde rede på verdiene du setter.

Når verdenen lastes ut, gjør `WorldLoader` både propper og spillere synlige igjen, slik at innstillingene ikke følger med til neste verden. Så lenge verdenen er lastet inn, gjelder verdiene til du endrer dem. Sett derfor synligheten tilbake til `true` når den skriptstyrte sekvensen er over.

## Kilde [#source]

| Type | Rolle |
| --- | --- |
| `CVR.WorldSettings` | C#-API-et, inkludert metodene som er kommentert ut. |
| `WasmScripting.WorldSettingsBindings` | CCKs vertsbindinger. |
| `WorldSettingsBindings` | Spillets vertsbindinger. |

## Relaterte sider [#related]

Se [Vertsfunksjoner i CVR](cvr-bindings.md) og [Tillatelser](../permissions.md).
