---
title: Verdensindstillinger
description: "Med CVR.WorldSettings kan et verdensscript skjule props eller andre spillere for den lokale spiller."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Med `CVR.WorldSettings` kan et verdensscript skjule props eller andre spillere for den lokale spiller, f.eks. under en scriptstyret sekvens. De to metoder `SetPropVisibility(bool)` og `SetPlayerVisibility(bool)` påvirker både, hvad den lokale spiller ser, og hvad spilleren kan gøre. Kun verdensscripts har bindinger til metoderne, så i avatarscripts og propscripts ender kaldene i stubbe uden virkning.

## Signaturer [#shape]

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

I stubben er `SetPropUsability`, `SetPenVisibility` og `SetPenUsability` udkommenteret, og de tre metoder kan ikke kaldes, fordi de mangler værtsbindinger.

## Værtsbindinger [#host-bindings]

| Import (modul `CVR`) | Ejer | Adgangsområde | Kald i spillet |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

Kun verdensscripts får bindingerne, fordi `BindingManager.BindWorld` registrerer `WorldSettingsBindings`, mens `BindProp` udelader klassen. Valget af linker er beskrevet i [API-referencen](index.md#world-linker-versus-prop-linker).

## Synlighed for props [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Ifølge dokumentationen til stubben kan den lokale spiller hverken spawne props eller se props, som andre har spawnet, når synligheden er slået fra. Klienten deaktiverer de props, der allerede er spawnet, men beholder dem indlæst og sætter hentning og instansiering af props på pause.

Hver klient har sin egen indstilling, men fordi verdensscriptet kører på alle klienter, træder ændringen i kraft lokalt hos alle spillere i instansen, hvis du kalder metoden uden en betingelse.

## Synlighed for spillere [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Når spillernes synlighed er slået fra, kan den lokale spiller ifølge dokumentationen til stubben hverken se andre spillere eller bruge talechatten. De andre spillere kan stadig se den lokale spiller, og indstillingen påvirker hverken props eller tegnepenne.

## Registrering og nulstilling af værdier [#notes]

Gem de værdier, du angiver, i scriptets egne felter, da ingen af indstillingerne har en læsemetode eller en hændelse, der udløses, når værdien ændres.

Når klienten fjerner verdenen fra hukommelsen, gør `WorldLoader` både props og spillere synlige igen, så indstillingerne ikke følger med til den næste verden. I din verden gælder værdierne, indtil du ændrer dem, så sæt synligheden tilbage til `true`, når sekvensen slutter.

## Kilde [#source]

| Type | Rolle |
| --- | --- |
| `CVR.WorldSettings` | C#-API'et, inklusive de udkommenterede metoder. |
| `WasmScripting.WorldSettingsBindings` | CCK's værtsbinding. |
| `WorldSettingsBindings` | Spillets værtsbinding. |

## Relaterede sider [#related]

Se også [CVR-værtsfunktioner](cvr-bindings.md) og [Tilladelser](../permissions.md).
