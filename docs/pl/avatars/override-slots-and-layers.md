---
title: "Sloty podmiany klipów i warstwy"
description: "Nazwy slotów podmiany klipów (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), stałe z nazwami warstw i wyłączanie warstw dłoni podczas odtwarzania emotek starszego typu."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

Przy odtwarzaniu emotek, zmianie stanu przełącznika, siadaniu i odtwarzaniu animacji śmierci gra wyszukuje sloty podmiany klipów pod określonymi nazwami w `AnimatorOverrideController` twojego awatara. Gra odwołuje się też po nazwie do czterech warstw komponentu Animator. Podczas odtwarzania emotki starszego typu ustawia wagi warstw `LeftHand` i `RightHand` na `0`, żeby gesty dłoni nie zakłócały animacji emotki.

## Sloty emotek

| Nazwa slotu | Nazwa domyślnego klipu | Rola |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Domyślna emotka 1 |
| `Emote2` | `Bow` | Domyślna emotka 2 |
| `Emote3` | `Die` | Domyślna emotka 3. Gra używa tego slotu również do tymczasowej podmiany animacji śmierci (zobacz niżej). |
| `Emote4` | `Backflip` | Domyślna emotka 4 |
| `Emote5` | `Point` | Domyślna emotka 5 |
| `Emote6` | `Sad` | Domyślna emotka 6 |
| `Emote7` | `Salute` | Domyślna emotka 7 |
| `Emote8` | `Dance` | Domyślna emotka 8 |

Obie kolumny są dostępne jako tablice. `AvatarAnimatorManager.DefaultEmoteSlotNames` zawiera nazwy slotów, których szuka `AnimatorOverrideController`, a `AvatarAnimatorManager.DefaultEmoteNames` zawiera nazwy domyślnych klipów.

Podczas konfiguracji awatara `FindLegacyEmotesAndToggles()` przegląda `_originalOverrides` i zapisuje w `_legacyOverrideEmoteNames` nazwę klipu zastępczego dla każdego slotu, w którym podmieniono klip. Menu wyświetla potem tę listę jako nazwy emotek (`AvatarAnimatorManager.GetLegacyEmoteNames()`). Gracze zobaczą więc nazwę, którą nadasz swojemu klipowi.

## Sloty przełączników

| Nazwa slotu | Indeks na liście przełącznika |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Etykiety w menu również pochodzą z nazw klipów zastępczych (`AvatarAnimatorManager.GetLegacyToggleNames()`). Domyślne etykiety to `Default, State 1..State 7`. Parametr całkowity `Toggle` w komponencie Animator wybiera aktywny slot (zobacz [Parametry komponentu Animator](/avatars/animator-parameters/)).

## Sloty specjalne

### `LocSitting`

`CVRSeat` używa tego slotu, gdy siedzisko ma własną animację siedzenia. `PlayerSetup.SetSittingAnimation(AnimationClip clip)` wykonuje to wywołanie.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

Standardowy kontroler nie ma domyślnego klipu o tej nazwie. Slot służy wyłącznie do przypisania klipu zastępczego.

:::note[Coming in public-nightly]
Od kompilacji 27075534 (2026-12-02) własna animacja siedzenia przypisana do siedziska trafia do slotu `LocSitting` we wszystkich kopiach twojego awatara, więc widzą ją też inni gracze. Gra ponownie przypisuje tę animację, jeśli awatar wczyta się albo zostanie zmieniony, gdy nadal siedzisz.
:::

### `Emote3` (animacja śmierci)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` tymczasowo podmienia klip w slocie `Emote3`, odtwarza go i przywraca poprzedni klip.

```csharp
PlayDeathAnimation(deathAnimation, time):
    _deathAnimationRunning = true;
    AnimatorManager.CancelEmote = true;
    AnimatorManager.Grounded = true;
    StartCoroutine(ProcessDeathAnimation(deathAnimation, time));

ProcessDeathAnimation:
    yield return new WaitForSeconds(0.05);
    AnimatorManager.SetOverrideAnimation("Emote3", deathAnimation);
    yield return new WaitForSeconds(0.05);
    AnimatorManager.Emote = 3;                  // play the slot
    StartCoroutine(ResetDeathAnimation(time));

ResetDeathAnimation:
    yield return new WaitForSeconds(time);
    AnimatorManager.CancelEmote = true;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.RestoreOverrideAnimation("Emote3");
    _deathAnimationRunning = false;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.CancelEmote = true;         // belt-and-braces
```

Jeśli masz własny klip zastępczy `Emote3` („Die”), gra przywróci go po zakończeniu animacji śmierci. Klip samej animacji śmierci dostarcza system walki świata.

## Stałe z nazwami warstw komponentu Animator

`AvatarDefinitions` deklaruje cztery nazwy warstw, do których odwołuje się gra.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Gra nigdy nie zmienia wagi warstwy `Toggles`. Ta stała służy do obsługi domyślnego kontrolera awatara i podmian klipów.

## Konfiguracja kontrolera

Podczas wczytywania awatara `AvatarAnimatorManager.SetupManager` sprawdza kontroler przypisany do komponentu Animator. Jeśli to `AnimatorOverrideController`, gra uzupełnia domyślnymi animacjami wszystkie sloty, w których nie podmieniono klipów (`CVRAnimatorManager.ReplaceDefaultAnimations`). W każdym innym przypadku zastępuje kontroler domyślnym kontrolerem awatara.

## Wagi warstw dłoni podczas odtwarzania emotek starszego typu

Na lokalnym awatarze `PlayerBase.LegacyEmoteCheck()` wykonuje się w każdej późnej aktualizacji i przekazuje wynik `AnimatorManager.IsLegacyEmotePlaying()` do `ApplyEmoteState`.

```csharp
public void ApplyEmoteState(bool isEmotePlaying)
{
    if (isEmotePlaying && !IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 0f);
        AnimatorManager.SetLayerWeight("RightHand", 0f);
        IsEmotePlaying = true;
    }
    else if (!isEmotePlaying && IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 1f);
        AnimatorManager.SetLayerWeight("RightHand", 1f);
        IsEmotePlaying = false;
    }
}
```

`IsLegacyEmotePlaying()` sprawdza bieżący klip w warstwie `Locomotion/Emotes` i zwraca `true`, jeśli jego nazwa zawiera `Emote` albo odpowiada nazwie jednej z emotek zastępczych. Odtwarzanie emotki z listy podmian, również twojej własnej, wyłącza więc na ten czas warstwy dłoni.

W przypadku zdalnego awatara klient gracza używającego awatara przesyła w pakiecie ruchu stan IK informujący o odtwarzaniu emotki. Każdy klient odbiorcy przekazuje ten stan do `ApplyEmoteState`, dzięki czemu dłonie zdalnego awatara zachowują się tak jak u gracza, który go używa.

Jeśli chcesz odtworzyć na warstwie `Locomotion/Emotes` klip, który nie jest emotką, i zachować wagi warstw dłoni, nazwa klipu nie może zawierać `Emote` ani pokrywać się z nazwą klipu zastępczego. Łatwo przypadkiem złamać ten warunek przy zmianie nazwy, więc najprościej umieścić taki klip na osobnej warstwie.
