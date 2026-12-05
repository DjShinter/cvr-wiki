---
title: Verdensinnstillinger
description: "Med CVR.WorldSettings kan et verdensskript skjule rekvisitter eller andre spillere for den lokale brukeren."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Med `CVR.WorldSettings` kan et verdensskript skjule rekvisitter eller andre spillere for den lokale brukeren, for eksempel under en sekvens som styres av skriptet. To metoder fungerer, `SetPropVisibility(bool)` og `SetPlayerVisibility(bool)`. Begge endrer hva den lokale brukeren kan se og gjøre. Metodene har bare bindinger i verdensskript. I rekvisitt- og avatarskript går kallene til stubber som ikke gjør noe.

## Deklarasjon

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

Stubben inneholder også `SetPropUsability`, `SetPenVisibility` og `SetPenUsability`. De er kommentert ut og mangler vertsbindinger, så du kan ikke kalle dem.

## Vertsbindinger

| Import (modulen `CVR`) | Eier | Tilgangsområde | Kall i spillet |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` registrerer `WorldSettingsBindings`, mens `BindProp` hopper over dem. Dermed får bare verdensskript disse bindingene. Se [API-referansen](index.md#world-linker-versus-prop-linker).

## Synlighet for rekvisitter

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Ifølge dokumentasjonen til stubben kan den lokale brukeren verken sette ut rekvisitter eller se rekvisitter som andre har satt ut, så lenge synligheten er slått av. Rekvisitter som allerede er satt ut, deaktiveres, men forblir lastet inn. Nedlasting og instansiering av rekvisitter settes på pause.

Innstillingen gjelder lokalt på hver klient. Verdensskriptet kjører på alle klienter, så hvis du kaller metoden uten en betingelse, gjelder innstillingen for alle i instansen, hver på sin egen maskin.

## Synlighet for spillere

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Ifølge dokumentasjonen til stubben kan den lokale brukeren verken se andre spillere eller bruke talechat mens synligheten er slått av. Andre spillere kan fortsatt se den lokale brukeren. Rekvisitter og penner påvirkes ikke.

## Merknader

Ingen av innstillingene har en lesemetode eller en hendelse som varsler om endringer, så hold oversikt over verdiene du setter, i dine egne felt.

`WorldLoader` gjør både rekvisitter og spillere synlige igjen når verdenen lastes ut. Dermed følger ingen av innstillingene med til neste verden. I din verden gjelder innstillingen til du endrer den, så husk å sette synligheten tilbake til `true` når sekvensen er over.

## Kilde

| Type | Rolle |
| --- | --- |
| `CVR.WorldSettings` | C#-API-et og de utkommenterte metodene. |
| `WasmScripting.WorldSettingsBindings` | Vertsbinding i CCK. |
| `WorldSettingsBindings` | Vertsbinding i spillet. |

## Relatert

Se [Vertsfunksjoner i CVR](cvr-bindings.md) og [Tillatelser](../permissions.md).
