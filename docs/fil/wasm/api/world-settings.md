---
title: Mga Setting ng World
description: "Gamit ang CVR.WorldSettings, puwedeng itago ng world script ang mga prop o ibang manlalaro para sa lokal na user."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Gamit ang `CVR.WorldSettings`, puwedeng itago ng world script ang mga prop o ibang manlalaro para sa lokal na user, halimbawa habang may eksenang kontrolado ng script. Dalawa ang gumaganang method, `SetPropVisibility(bool)` at `SetPlayerVisibility(bool)`. Pareho nilang binabago ang nakikita at nagagawa ng lokal na user. Para lang sa mga world script ang mga binding nito. Kapag tinawag mo ang mga ito sa prop o avatar script, mga stub lang ang tatanggap ng tawag kaya walang mangyayari.

## Mga method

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

Nasa stub din ang `SetPropUsability`, `SetPenVisibility` at `SetPenUsability`, pero naka-comment out ang mga ito at walang host binding, kaya hindi mo sila matatawag.

## Mga host binding

| Import (module na `CVR`) | May-ari | Saklaw | Tawag sa laro |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` lang ang nagrerehistro ng `WorldSettingsBindings`. Hindi ito nirerehistro ng `BindProp`, kaya sa mga world script lang gumagana ang mga ito. Tingnan ang [Reperensiya ng API](index.md#world-linker-versus-prop-linker).

## Visibility ng mga prop

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Ayon sa dokumentasyon ng stub, habang naka-off ang visibility ng mga prop, hindi makakapag-spawn ng prop ang lokal na user at hindi niya makikita ang mga prop na na-spawn ng iba. Naka-disable ang mga na-spawn nang prop pero naka-load pa rin, at pansamantalang hihinto ang pag-download at paggawa ng mga instance ng prop.

Lokal sa bawat client ang setting. Tumatakbo ang world script sa bawat client, kaya kung tatawagin mo ang method nang walang kondisyon, malalapat ito sa lahat ng nasa instance, sa kani-kanilang makina.

## Visibility ng mga manlalaro

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Ayon sa dokumentasyon ng stub, habang naka-off ang visibility ng mga manlalaro, hindi makikita ng lokal na user ang ibang user at hindi siya makakapag-usap gamit ang voice chat. Makikita pa rin siya ng ibang user, at walang epekto ito sa mga prop at pen.

## Mga tala

Walang getter o event para sa pagbabago ng alinmang setting, kaya gamitin ang sarili mong mga field para masubaybayan ang mga value na itinakda mo.

Ibinabalik ng `WorldLoader` sa visible ang dalawa kapag na-unload ang world, kaya hindi nadadala ang setting sa susunod na world. Sa loob ng world mo, mananatili ang setting hanggang baguhin mo ito. Ibalik ang visibility sa `true` kapag tapos na ang eksenang kontrolado ng script.

## Source

| Type | Gamit |
| --- | --- |
| `CVR.WorldSettings` | C# API at mga method na naka-comment out. |
| `WasmScripting.WorldSettingsBindings` | Host binding sa CCK. |
| `WorldSettingsBindings` | Host binding sa laro. |

## Kaugnay na mga pahina

Tingnan ang [Mga Host Function ng CVR](cvr-bindings.md) at [Mga Pahintulot](../permissions.md).
