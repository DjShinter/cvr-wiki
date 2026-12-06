---
title: Wereldinstellingen
description: "CVR.WorldSettings laat wereldscripts props of andere spelers voor de lokale speler verbergen."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Met `CVR.WorldSettings` kan een wereldscript props of andere spelers voor de lokale speler verbergen, bijvoorbeeld tijdens een gescripte scène. Beide werkende methoden, `SetPropVisibility(bool)` en `SetPlayerVisibility(bool)`, bepalen wat de lokale speler ziet en kan doen. Alleen wereldscripts krijgen hiervoor bindings. Prop- en avatarscripts krijgen stubs, waardoor de aanroepen geen effect hebben.

## API-signaturen [#shape]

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

De stub vermeldt `SetPropUsability`, `SetPenVisibility` en `SetPenUsability` alleen in commentaar. Voor deze methoden bestaat geen hostbinding, dus zijn ze niet aanroepbaar.

## Hostbindings [#host-bindings]

| Import (module `CVR`) | Eigenaarscontext | Scope | Aanroep in het spel |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

Alleen wereldscripts krijgen deze bindings, omdat `BindingManager.BindWorld` de klasse `WorldSettingsBindings` registreert en `BindProp` die registratie overslaat. Zie [API-naslag](index.md#world-linker-versus-prop-linker).

## Zichtbaarheid van props [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Zolang de zichtbaarheid is uitgeschakeld, kan de lokale speler volgens de documentatie bij de stub zelf geen props spawnen en blijven props die andere spelers spawnen buiten beeld. Het spel schakelt gespawnde props uit en houdt ze geladen. Intussen pauzeert het zowel het downloaden van props als het aanmaken van nieuwe instanties.

De instelling geldt per client. Omdat het wereldscript op elke client draait, heeft een onvoorwaardelijke aanroep effect voor iedereen in de instantie, steeds op het eigen apparaat.

## Zichtbaarheid van spelers [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Volgens de documentatie bij de stub ziet de lokale speler geen andere spelers zolang de zichtbaarheid is uitgeschakeld en kan die in die periode ook niet via spraak communiceren. Andere spelers kunnen de lokale speler nog wel zien en de instelling heeft geen invloed op props en pennen.

## Status en herstel van zichtbaarheid [#notes]

Voor deze instellingen is er geen getter of gebeurtenis die een wijziging meldt. Bewaar de ingestelde waarden daarom in velden van het script.

Bij het ontladen van de wereld herstelt `WorldLoader` de zichtbaarheid van zowel props als spelers, zodat de instellingen niet doorwerken in de volgende wereld. Zolang de wereld geladen blijft, geldt de laatst ingestelde waarde. Zet de zichtbaarheid daarom terug op `true` zodra de gescripte scène voorbij is.

## Bron [#source]

| Type | Functie |
| --- | --- |
| `CVR.WorldSettings` | C#-API, inclusief de methoden die met commentaar zijn uitgeschakeld. |
| `WasmScripting.WorldSettingsBindings` | Hostbinding van de CCK. |
| `WorldSettingsBindings` | Hostbinding van het spel. |

## Verwante onderwerpen [#related]

Meer informatie staat op de pagina's [CVR-hostfuncties](cvr-bindings.md) en [Rechten](../permissions.md).
