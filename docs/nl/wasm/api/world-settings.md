---
title: Wereldinstellingen
description: "Met CVR.WorldSettings kan een wereldscript props of andere spelers verbergen voor de lokale speler."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Met `CVR.WorldSettings` kan een wereldscript props of andere spelers verbergen voor de lokale speler, bijvoorbeeld tijdens een scène die je met een script aanstuurt. De twee werkende methoden, `SetPropVisibility(bool)` en `SetPlayerVisibility(bool)`, veranderen allebei wat de lokale speler ziet en kan doen. Alleen wereldscripts krijgen bindings voor deze methoden. In een prop- of avatarscript komen de imports uit op stubs en hebben de aanroepen geen effect.

## API-signatuur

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

De stub bevat ook `SetPropUsability`, `SetPenVisibility` en `SetPenUsability`. Deze methoden staan in commentaar en hebben geen hostbinding, dus je kunt ze niet aanroepen.

## Hostbindings

| Import (module `CVR`) | Eigenaar | Scope | Aanroep in het spel |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` registreert `WorldSettingsBindings`. Die registratie ontbreekt in `BindProp`, waardoor alleen wereldscripts deze bindings krijgen. Zie [API-naslag](index.md#world-linker-versus-prop-linker).

## Zichtbaarheid van props

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Volgens de documentatie bij de stub kan de lokale speler geen props spawnen en ziet die ook geen props die anderen spawnen zolang de zichtbaarheid uitstaat. Gespawnde props worden uitgeschakeld, maar blijven geladen. Het downloaden en instantiëren van props wordt gepauzeerd.

De instelling geldt per client. Het wereldscript draait op elke client, dus als je de methode zonder voorwaarde aanroept, geldt de instelling voor iedereen in de instantie op het eigen apparaat.

## Zichtbaarheid van spelers

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Volgens de documentatie bij de stub ziet de lokale speler geen andere spelers en kan die niet via spraak communiceren zolang de zichtbaarheid uitstaat. Andere spelers kunnen de lokale speler nog steeds zien. De instelling heeft geen invloed op props en pennen.

## Opmerkingen

Beide instellingen hebben geen getter en geen gebeurtenis die wijzigingen doorgeeft. Houd de ingestelde waarden daarom bij in je eigen velden.

`WorldLoader` zet beide instellingen bij het ontladen van de wereld terug op zichtbaar, zodat ze niet doorwerken in de volgende wereld. Binnen je wereld blijft de instelling gelden tot je die wijzigt. Zet de zichtbaarheid dus terug op `true` zodra de scène voorbij is.

## Bron

| Type | Rol |
| --- | --- |
| `CVR.WorldSettings` | C#-API en de methoden die in commentaar staan. |
| `WasmScripting.WorldSettingsBindings` | Hostbinding van de CCK. |
| `WorldSettingsBindings` | Hostbinding van het spel. |

## Zie ook

Zie [CVR-hostfuncties](cvr-bindings.md) en [Rechten](../permissions.md).
