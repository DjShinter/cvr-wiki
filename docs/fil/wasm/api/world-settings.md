---
title: Mga Setting ng World
description: "Maaaring gamitin ng world script ang CVR.WorldSettings upang itago ang mga prop o remote na manlalaro para sa lokal na user."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Maaaring gamitin ng script sa world ang `CVR.WorldSettings` upang itago ang mga prop o ibang manlalaro sa paningin ng lokal na user, halimbawa sa isang eksenang kontrolado ng script. Parehong nakaaapekto sa nakikita at nagagawa ng lokal na user ang dalawang gumaganang method, ang `SetPropVisibility(bool)` at `SetPlayerVisibility(bool)`. Mga script lamang sa world ang may binding para sa mga ito. Sa mga script sa prop o avatar, mga stub ang tumutugon sa mga import kaya walang epekto ang mga tawag.

## Mga method ng WorldSettings [#shape]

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

Nasa stub din ang `SetPropUsability`, `SetPenVisibility` at `SetPenUsability`. Nasa komento ang mga ito at walang host binding, kaya hindi matatawag ang mga method na ito.

## Mga host binding [#host-bindings]

| Import (sa module na `CVR`) | May-ari | Saklaw | Tawag na isinasagawa ng laro |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

Sa `BindingManager.BindWorld` lamang nirerehistro ang `WorldSettingsBindings`. Walang gayong pagpaparehistro sa `BindProp`, kaya sa mga script lamang sa world gumagana ang dalawang method. Nasa [Reperensiya ng API](index.md#world-linker-versus-prop-linker) ang detalye tungkol sa mga linker.

## Visibility ng mga prop [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Ayon sa dokumentasyon ng stub, habang naka-off ang visibility ng mga prop, hindi makapag-spawn ng prop ang lokal na user at hindi rin nakikita ang mga prop na na-spawn ng iba. Nadi-disable ang mga prop na na-spawn na ngunit nananatiling naka-load, habang pansamantalang hinihinto ang pag-download ng mga prop at ang paggawa ng mga instance nito.

Sa client kung saan ginawa ang tawag lamang may bisa ang setting. Gayunman, tumatakbo ang script ng world sa bawat client, kaya kung tatawagin ang method nang walang kondisyon, malalapat ang setting sa lahat ng nasa instance, sa kani-kanilang makina.

## Visibility ng mga manlalaro [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Ayon sa dokumentasyon ng stub, habang naka-off ang visibility ng mga manlalaro, hindi makikita ng lokal na user ang ibang user at hindi magagamit ang voice chat. Nakikita pa rin ng ibang user ang lokal na user, at walang epekto ang setting sa mga prop at pen.

## Pagsubaybay at pag-reset ng mga setting [#notes]

Walang getter o event na nagsasaad ng pagbabago para sa alinmang setting, kaya itala sa mga field ng script ang mga value na itinakda.

Kapag na-unload ang world, ginagawang visible muli ng `WorldLoader` ang mga prop at manlalaro para hindi madala ang setting sa susunod na world. Habang nasa parehong world, may bisa ang setting hanggang baguhin ito. Ibalik sa `true` ang visibility sa pagtatapos ng eksenang kontrolado ng script.

## Pinagmulan [#source]

| Uri | Gamit |
| --- | --- |
| `CVR.WorldSettings` | C# API at mga method na nasa komento. |
| `WasmScripting.WorldSettingsBindings` | Host binding sa CCK. |
| `WorldSettingsBindings` | Host binding sa laro. |

## Mga kaugnay na pahina [#related]

Kaugnay ng mga setting na ito ang [Mga Host Function ng CVR](cvr-bindings.md) at [Mga Pahintulot](../permissions.md).
