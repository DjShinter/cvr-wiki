---
title: Verdensindstillinger
description: "CVR.WorldSettings lader et verdensscript skjule props eller andre spillere for den lokale bruger."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Med `CVR.WorldSettings` kan dit verdensscript skjule props eller andre spillere for den lokale bruger, f.eks. under en sekvens, du styrer med et script. De to metoder `SetPropVisibility(bool)` og `SetPlayerVisibility(bool)` ændrer, hvad den lokale bruger kan se og gøre. Kun verdensscripts har bindinger til metoderne. I avatar- og prop-scripts ender kaldene i tomme stubs.

## Signaturer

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

Stubben indeholder også `SetPropUsability`, `SetPenVisibility` og `SetPenUsability`. Metoderne er kommenteret ud og mangler værtsbindinger, så du kan ikke kalde dem.

## Værtsbindinger

| Import (modulet `CVR`) | Ejer | Adgangsområde | Kald i spillet |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` registrerer `WorldSettingsBindings`. Metoderne er derfor kun tilgængelige for verdensscripts, da `BindProp` udelader de bindinger. Se [API-reference](index.md#world-linker-versus-prop-linker).

## Synlighed for props

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Ifølge dokumentationen til stubben kan den lokale bruger hverken spawne props eller se props, som andre har spawnet, mens synligheden er slået fra. Props, der allerede er spawnet, deaktiveres og forbliver indlæst. Download og instansiering af props sættes på pause.

Indstillingen gælder lokalt på hver klient. Verdensscriptet kører på alle klienter, så hvis du kalder metoden uden en betingelse, gælder den for alle i instansen på hver deres klient.

## Synlighed for spillere

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Ifølge dokumentationen til stubben kan den lokale bruger hverken se andre brugere eller kommunikere med stemmen, mens synligheden er slået fra. Andre brugere kan stadig se den lokale bruger. Props og tegnepenne fungerer som før.

## Bemærkninger

Indstillingerne har hverken læsemetoder eller hændelser ved ændringer. Gem de værdier, du sætter, i dine egne felter.

`WorldLoader` gør både props og spillere synlige igen, når verdenen fjernes fra hukommelsen. Indstillingerne følger derfor ikke med over i den næste verden. Indstillingen gælder i din verden, indtil du ændrer den. Sæt synligheden tilbage til `true`, når sekvensen er slut.

## Kilde

| Type | Rolle |
| --- | --- |
| `CVR.WorldSettings` | C#-API'et og de udkommenterede metoder. |
| `WasmScripting.WorldSettingsBindings` | Værtsbinding i CCK. |
| `WorldSettingsBindings` | Værtsbinding i spillet. |

## Se også

Se [CVR-værtsfunktioner](cvr-bindings.md) og [Tilladelser](../permissions.md).
