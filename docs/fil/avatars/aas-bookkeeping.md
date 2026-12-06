---
title: "Pamamahala ng mga parameter ng AAS"
description: "Mga parameter ng Animator na sini-sync ng Advanced Avatar Settings, paggamit ng budget na 3200 bits, ayos ng sync layout, mga pangalan ng parameter sa menu ng AAS at mga tuntunin sa pag-save sa profile."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Sa Advanced Avatar Settings (AAS) naipapasa sa ibang manlalaro ang mga value ng custom na parameter ng Animator. Nangyayari lamang ito kung naka-enable ang Advanced Avatar Settings sa avatar. Pinaghahatian ng mga parameter ang 3200 bits na nakalaan sa pag-sync. Kumokonsumo ng 32 bits ang bawat float o int at 8 bits ang bawat pangkat ng hanggang walong bool, kaya mananatiling lokal ang anumang hindi kasya. Kailangan ng mga entry sa menu para sa kulay at joystick ng mga parameter na may suffix sa pangalan (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`), at mga parameter lamang na ginagamit ng isang entry sa menu ang sine-save sa mga profile.

## Mga kundisyon sa pag-sync ng parameter [#which-parameters-sync]

Sa pag-load ng avatar, isang beses na tumatakbo ang `AvatarAnimatorManager.CreateParameterDefinition` para sa bawat parameter ng Animator. Para maisama sa sync layout, dapat naka-enable ang Advanced Avatar Settings (`avatarUsesAdvancedSettings`) sa `CVRAvatar`, valid at hindi nagsisimula sa `#` ang pangalan ng parameter. Kailangan ding kasya sa budget ang parameter, hindi ito `Trigger` o [core parameter](/avatars/animator-parameters/) at walang animation curve na kumokontrol dito.

Walang epekto sa pag-sync ang menu ng AAS. Kasama sa bilang ang lahat ng parameter sa controller na pasok sa mga kundisyon, kaya kumokonsumo pa rin ng budget ang mga parameter na naiwan sa controller kahit hindi na ginagamit. Kapag naka-disable ang Advanced Avatar Settings ng avatar, walang masi-sync na custom na parameter.

## Budget sa bits [#bit-budget]

Itinatakda sa `AvatarDefinitions` ang mga sumusunod na limitasyon.

```csharp
public const int AAS_MAX_SYNCED_BITS = 3200;
public const int AAS_FLOAT_BIT_USAGE = 32;
public const int AAS_INT_BIT_USAGE = 32;
public const int AAS_BOOL_BYTE_BIT_USAGE = 8;
```

| Uri ng parameter | Konsumo |
| --- | --- |
| `Float` | 32 bits |
| `Int` | 32 bits |
| `Bool` | 8 bits sa unang bool ng bawat pangkat ng walo at `0` sa pitong kasunod nito |
| `Trigger` | 0 (laging lokal) |

Isa-isang sinusuri ng laro ang mga parameter ayon sa pagkakasunod-sunod sa controller. Kapag lalampas sa 3200 bits ang kabuuan kung idaragdag ang isang parameter, lalaktawan iyon at mananatiling lokal, pero maaari pa ring magkasya ang mga kasunod na mas kaunti ang konsumo, gaya ng bool na may puwang pa sa byte na ginagamit na. Dahil walang babala kapag may nilaktawan, maglaan ng kaunting reserba sa budget.

## Sync layout [#sync-layout]

Pagkatapos ng setup, pinagpapangkat ng laro ang mga parameter na sini-sync. Nauuna ang mga float, kasunod ang mga int at panghuli ang mga bool. Nagtatalaga ito ng sync index sa bawat parameter at pinagsasama sa isang payload ang mga default na value. Kinukuha rin ng laro ang hash ng layout batay sa mga pangalan at type upang matiyak ng mga tumatanggap na client na pareho ang layout na binuo nila mula sa iisang avatar.

Tuwing nagsusulat ang client ng gumagamit ng avatar sa isang parameter na sini-sync, ina-update nito ang payload at minamarkahan ang kaukulang entry bilang nabago. Ipinapadala nito ang buong payload kasama ang hash ng layout o kaya ay isang delta na naglilista lamang ng mga nabagong entry ayon sa index. Tinatanggap lamang ng kabilang client ang buong payload kung tugma sa sarili nitong kopya ang hash ng layout at laki ng payload, samantalang isa-isang inilalapat ang mga entry sa delta. Walang ipinapadalang pagbabago pabalik ang mga remote na kopya.

:::note[Darating sa public-nightly]
Simula sa build 27128313 (2026-12-03), kung kailangan pang hintayin ang unang pose at mga setting ng gumagamit ng remote na avatar, ipinagpapaliban ng tumatanggap na client ang setup at hinahayaan munang inactive ang avatar. Dati itong ina-activate bago itago muli. Kung may dumating na buong payload habang naghihintay ang client, itinatabi muna iyon at saka sinusuri sa setup, bago ipaalam ng laro na nag-load na ang remote na avatar. Inilalapat lamang ang payload kung tugma ang hash ng layout at laki ng payload. Dahil ina-activate ang avatar bago simulan ang setup, tumatakbo pa rin ang `Awake` at `OnEnable` ng mga component at script bago mailapat ang mga value. Nagpapadala pa rin ang laro ng abisong nag-load na ang avatar kahit tinanggihan ang payload.
:::

## Mga entry sa menu ng AAS at pangalan ng mga parameter [#aas-menu-entries-and-parameter-names]

Sa setup, binabasa ng laro ang bawat `CVRAdvancedSettingsEntry` at ginagamit ang `machineName` nito upang itala kung aling mga parameter ng Animator ang kinokontrol ng entry.

| Uri ng entry | Mga parameter ng Animator |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Iba pang uri ng entry (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Kung `HairColor` ang pangalan ng color picker, kailangan sa controller ang mga float na parameter na `HairColor-r`, `HairColor-g` at `HairColor-b`. Walang isusulat ang color picker sa parameter na `HairColor` lamang ang pangalan.

Kapag tumutukoy ang isang entry sa menu sa pangalan ng parameter, minamarkahang `IsAAS` ang parameter upang maaari itong maisama sa profile.

## Mga profile [#profiles]

Tinitipon ng `GetAdditionalSettingsCurrent()` ang bawat parameter kung true ang `CanSaveToProfile` nito.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Sine-save lamang ang parameter kung valid ito, ginagamit ng isang entry sa menu ng AAS, hindi kabilang sa mga core parameter at walang animation curve na kumokontrol dito. Kapag script, driver o OSC lamang ang kumokontrol sa isang parameter, maisi-sync pa rin ito kung kasya sa budget, pero hindi ito nase-save sa profile.

Sa pag-load ng profile, tinatawag ng `ApplyAdvancedSettingsFileProfile(values)` ang `SetParameter` para sa bawat naka-save na value at ipinapaalam ang pagbabago sa menu gamit ang `SendAdvancedAvatarUpdate(name, value, markChange: false)`. Ganito rin inilalapat ng `ApplyDefaultAASProfile()` ang mga default na value ng avatar.

## Pagsusuri ng avatar [#inspecting-an-avatar]

May dalawang read-only na value sa `AvatarAnimatorManager` na maaaring basahin ng mga tool o mod.

| Property | Kahulugan |
| --- | --- |
| `SyncedParameterCount` | Kabuuang bilang ng mga parameter sa sync layout. |
| `AasLayoutHash` | Hash ng sync layout, na dapat magkapareho sa dalawang client para sa iisang avatar. |

Inalis na ang mga counter para sa bawat type (`AASBitUsage`, `AASSyncedFloatCount` at iba pa) at ang iisang dirty flag na dating makukuha sa mga naunang build ng laro.
