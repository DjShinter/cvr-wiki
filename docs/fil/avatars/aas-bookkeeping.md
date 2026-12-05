---
title: "Pagsubaybay sa mga Parameter ng AAS"
description: "Aling mga parameter ng Animator ang sini-sync ng Advanced Avatar Settings, paano ginagamit ang 3200-bit na budget, paano binubuo ang sync layout, ano ang ginagawa ng AAS menu sa mga pangalan, at ano ang sine-save sa mga profile."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "01935c2abc87"
---

Sa Advanced Avatar Settings (AAS) dumadaan ang mga custom na parameter ng Animator mo para makarating sa ibang manlalaro. Sini-sync lang ang mga ito kapag naka-enable ang Advanced Avatar Settings sa avatar. May pinagsasaluhan silang budget na 3200 bits. Bawat float o int na sini-sync ay gumagamit ng 32 bits, at bawat grupo ng hanggang walong bool ay gumagamit ng 8 bits. Lokal lang ang anumang hindi kasya. Kailangan ng mga entry para sa kulay at joystick ng mga parameter na may suffix sa pangalan (`-r`/`-g`/`-b`, `-x`/`-y`/`-z`). Mga parameter lang na ginagamit ng isang menu entry ang sine-save sa mga profile.

## Aling mga parameter ang sini-sync

Kapag nag-load ang avatar, tumatakbo ang `AvatarAnimatorManager.CreateParameterDefinition` nang isang beses para sa bawat parameter ng Animator. Para mapasama ang parameter sa sync layout, kailangang naka-enable ang Advanced Avatar Settings (`avatarUsesAdvancedSettings`) sa `CVRAvatar` ng avatar, valid ang pangalan at hindi nagsisimula sa `#`, hindi ito `Trigger` o [core parameter](/avatars/animator-parameters/), hindi ito kontrolado ng animation curve, at kasya pa ito sa budget.

Kahit walang entry sa AAS menu, binibilang ang bawat parameter sa controller na pasok sa mga kundisyong iyon. Gumagamit pa rin ng budget ang mga parameter na naiwan sa controller kahit hindi mo na ginagamit ang mga ito. Kapag naka-off ang Advanced Avatar Settings ng avatar, walang custom na parameter na sini-sync.

## Budget sa bits

Nasa `AvatarDefinitions` ang mga limitasyon.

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
| `Bool` | 8 bits para sa unang bool sa bawat grupo ng walo, `0` para sa susunod na pito |
| `Trigger` | 0 (laging lokal) |

Isa-isang sinusuri ang mga parameter ayon sa pagkakasunod nila sa controller. Nilalaktawan ang parameter na magpapalampas sa kabuuang 3200 bits at mananatili itong lokal. Puwede pa ring magkasya ang mga kasunod na mas kaunti ang konsumo, gaya ng bool na maisasama sa isang byte na nasimulan na. Walang babala kapag may nilaktawang parameter, kaya mag-iwan ka ng kaunting allowance.

## Sync layout

Pagkatapos ng setup, inaayos ng laro ang mga parameter na sini-sync. Nauuna ang mga float, kasunod ang mga int, tapos ang mga bool. Binibigyan ang bawat isa ng sync index at pinagsasama ang mga default na value sa isang payload. Kinukuha rin ng laro ang hash ng layout mula sa mga pangalan at uri para masuri ng mga client na tumatanggap kung pareho ang layout na nabuo nila mula sa parehong avatar.

Sa client ng gumagamit ng avatar, ina-update ang payload tuwing may isinusulat sa parameter na sini-sync, at minamarkahan ang entry bilang nabago. Ipinapadala ang buong payload kasama ang hash ng layout, o isang delta na naglalaman lang ng mga nabagong entry ayon sa index. Tinatanggap lang ng client ang buong payload kapag tugma ang hash ng layout at laki sa sarili nitong layout at payload. Isa-isa nitong ina-apply ang mga entry sa delta. Walang ipinapadalang pagbabago pabalik ang mga remote na kopya.

:::note[Coming in public-nightly]
Mula sa build 27128313 (2026-12-03), kapag kailangang hintayin ng remote na avatar ang unang pose at settings ng gumagamit nito, pinapanatili itong inactive at ipinagpapaliban ng tumatanggap na client ang setup. Dati, ina-activate muna ito at saka itinatago ulit. Kung may dumating na buong payload habang naghihintay, itinatabi muna ito at sinusuri sa setup bago ianunsiyo ng laro na nag-load na ang remote na avatar. Ina-apply lang ang payload kung tugma ang hash ng layout at laki. Ina-activate ang avatar bago ang setup, kaya tumatakbo pa rin ang `Awake` at `OnEnable` ng mga component at script nito bago ma-apply ang mga value. Ipinapadala pa rin ang abisong nag-load na ang avatar kahit tinanggihan ang payload.
:::

## Mga entry sa AAS menu at pangalan ng mga parameter

Sa setup, binabasa ng laro ang bawat `CVRAdvancedSettingsEntry` at itinatala ang mga pangalan ng parameter ng Animator na kinokontrol nito batay sa `machineName` nito.

| Uri ng entry | Mga parameter ng Animator |
| --- | --- |
| `MaterialColor` | `<machineName>-r`, `<machineName>-g`, `<machineName>-b` |
| `Joystick3D`, `InputVector3` | `<machineName>-x`, `<machineName>-y`, `<machineName>-z` |
| `Joystick2D`, `InputVector2` | `<machineName>-x`, `<machineName>-y` |
| Lahat ng iba pa (`Slider`, `Dropdown`, `Toggle`, ...) | `<machineName>` |

Kung `HairColor` ang pangalan ng color picker mo, kailangan nito ng mga float na parameter na `HairColor-r`, `HairColor-g` at `HairColor-b` sa controller. Walang matatanggap na value mula sa picker ang iisang parameter na `HairColor` ang pangalan.

Kapag tinutukoy ng isang menu entry ang parameter sa pangalan nito, minamarkahan itong `IsAAS` para puwede itong i-save sa mga profile.

## Mga profile

Kinokolekta ng `GetAdditionalSettingsCurrent()` ang bawat parameter na may true na `CanSaveToProfile`.

```csharp
public bool CanSaveToProfile => isValid && !isCore && !IsReadOnly && IsAAS;
```

Mga valid na parameter lang na ginagamit ng isang AAS menu entry ang sine-save, basta hindi core parameter o kontrolado ng animation curve. Kung mga script, driver o OSC lang ang kumokontrol sa parameter mo, sini-sync pa rin ito kung kasya sa budget, pero hindi ito sine-save sa profile.

Para mag-load ng profile, tinatawag ng `ApplyAdvancedSettingsFileProfile(values)` ang `SetParameter` para sa bawat naka-save na value at inaabisuhan ang menu gamit ang `SendAdvancedAvatarUpdate(name, value, markChange: false)`. Ganoon din ang ginagawa ng `ApplyDefaultAASProfile()` para i-apply ang mga default na value ng avatar.

## Pagsusuri ng avatar

Kung gumagawa ka ng tool o mod, may dalawang read-only na value na puwede mong basahin sa `AvatarAnimatorManager`.

| Property | Kahulugan |
| --- | --- |
| `SyncedParameterCount` | Bilang ng mga parameter sa sync layout. |
| `AasLayoutHash` | Hash ng sync layout. Dapat pareho ang value na ibinibigay ng dalawang client para sa iisang avatar. |

Sa mga naunang build ng laro, may mga counter para sa bawat uri (`AASBitUsage`, `AASSyncedFloatCount` at iba pa) at isang dirty flag. Inalis na ang mga iyon.
