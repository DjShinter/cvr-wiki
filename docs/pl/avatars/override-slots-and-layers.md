---
title: "Sloty podmiany klipów i warstwy"
description: "Sloty podmiany klipów (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), stałe określające nazwy warstw używanych przez grę i wpływ emotek starszego typu na wagi warstw dłoni."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Gra obsługuje emotki, przełączniki oraz animacje siedzenia i śmierci, wyszukując w `AnimatorOverrideController` avatara sloty podmiany klipów o określonych nazwach. Po nazwie odwołuje się też do czterech warstw komponentu Animator. Na czas odtwarzania emotki starszego typu gra ustawia wagi warstw `LeftHand` i `RightHand` na `0`, żeby animacje dłoni nie zakłócały emotki.

## Sloty emotek [#emote-slots]

| Nazwa slotu | Nazwa domyślnego klipu | Rola |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Domyślna emotka 1 |
| `Emote2` | `Bow` | Domyślna emotka 2 |
| `Emote3` | `Die` | Domyślna emotka 3. Gra tymczasowo podmienia ten klip także na potrzeby animacji śmierci (opis poniżej). |
| `Emote4` | `Backflip` | Domyślna emotka 4 |
| `Emote5` | `Point` | Domyślna emotka 5 |
| `Emote6` | `Sad` | Domyślna emotka 6 |
| `Emote7` | `Salute` | Domyślna emotka 7 |
| `Emote8` | `Dance` | Domyślna emotka 8 |

Nazwy z dwóch pierwszych kolumn są dostępne w tablicach. `AvatarAnimatorManager.DefaultEmoteSlotNames` zawiera nazwy slotów wyszukiwanych przez `AnimatorOverrideController`, a `AvatarAnimatorManager.DefaultEmoteNames` nazwy domyślnych klipów.

Przy konfiguracji avatara metoda `FindLegacyEmotesAndToggles()` przegląda `_originalOverrides` i dla każdego slotu z podmienionym klipem zapisuje jego nazwę w `_legacyOverrideEmoteNames`. Menu pobiera nazwy emotek z tej listy (`AvatarAnimatorManager.GetLegacyEmoteNames()`), dzięki czemu gracze widzą w nim nazwy nadane klipom przez twórcę.

## Sloty przełączników [#toggle-slots]

| Nazwa slotu | Indeks na liście stanów przełącznika |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Menu podobnie pobiera etykiety przełącznika z nazw klipów zastępczych (`AvatarAnimatorManager.GetLegacyToggleNames()`). Domyślnie wyświetla `Default, State 1..State 7`. O tym, który slot jest aktywny, decyduje parametr całkowity `Toggle`, opisany na stronie [Parametry komponentu Animator](/avatars/animator-parameters/).

## Sloty specjalne [#special-slots]

### `LocSitting` [#locsitting]

Komponent `CVRSeat` korzysta z tego slotu, gdy do siedzenia przypisano własną animację w polu `overrideAnimation`. Gdy gracz zmienia siedzenie, metoda `PlayerBase.SetSeat` stosuje animację w następujący sposób.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

Gra wykonuje tę operację w każdej kopii avatara, więc animację widzą także inni gracze. Zdalna kopia ustala, z którego siedzenia korzysta gracz, na podstawie flagi siedzenia i przypisanego obiektu nadrzędnego ruchu. Jeśli avatar wczyta się lub zostanie zmieniony, gdy gracz nadal siedzi, gra ponownie przypisuje klip. Przed wersją 2026.4.0 animacja siedzenia trafiała wyłącznie do lokalnej kopii avatara.

W standardowym kontrolerze slot służy wyłącznie do podmiany, ponieważ nie ma domyślnego klipu o tej nazwie.

### `Emote3` (animacja śmierci) [#emote3-death-animation]

Metoda `PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` podmienia klip w slocie `Emote3` na czas odtwarzania animacji śmierci, po czym przywraca poprzedni klip.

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

Jeśli do slotu `Emote3` („Die”) przypisano własny klip zastępczy, gra przywróci go po zakończeniu animacji śmierci. Klip animacji śmierci pochodzi z systemu walki skonfigurowanego w świecie, niezależnie od avatara.

## Stałe z nazwami warstw komponentu Animator [#animator-layer-name-constants]

Cztery nazwy warstw używanych przez grę są zapisane jako stałe w `AvatarDefinitions`.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

Gra nigdy nie zmienia wagi warstwy `Toggles`. Stała z nazwą tej warstwy jest używana w domyślnym kontrolerze avatara i przy podmianie klipów.

## Konfiguracja kontrolera [#controller-setup]

Gdy avatar się wczytuje, `AvatarAnimatorManager.SetupManager` sprawdza typ kontrolera animacji przypisanego do komponentu Animator. W kontrolerze typu `AnimatorOverrideController` gra wstawia domyślne animacje do wszystkich slotów bez klipów zastępczych (`CVRAnimatorManager.ReplaceDefaultAnimations`). Kontroler innego typu zastępuje domyślnym kontrolerem avatara z gry.

## Wagi warstw dłoni podczas odtwarzania emotek starszego typu [#legacy-emote-layer-weight-gating]

W każdej późnej aktualizacji lokalnego avatara metoda `PlayerBase.LegacyEmoteCheck()` przekazuje wynik `AnimatorManager.IsLegacyEmotePlaying()` do `ApplyEmoteState`.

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

Metoda `IsLegacyEmotePlaying()` sprawdza klip odtwarzany na warstwie `Locomotion/Emotes`. Zwraca `true`, jeśli w nazwie klipu występuje `Emote` lub nazwa pokrywa się z jedną z nazw emotek na liście podmian. Każda emotka z tej listy, w tym klip dodany przez twórcę, wyłącza więc warstwy dłoni na czas odtwarzania.

W zdalnych kopiach avatara gra pomija to sprawdzenie. Klient gracza korzystającego z avatara wysyła w pakiecie ruchu stan IK informujący o odtwarzaniu emotki, a każdy klient, który odbierze pakiet, przekazuje ten stan do `ApplyEmoteState`. Dzięki temu inni gracze widzą taki sam stan dłoni avatara jak gracz, który z niego korzysta.

Odtwarzanie klipu spoza emotek na warstwie `Locomotion/Emotes` nie zeruje wag warstw dłoni, o ile jego nazwa nie zawiera `Emote` i nie pokrywa się z nazwą klipu zastępczego. Ponieważ zmiana nazwy może przypadkiem naruszyć ten warunek, prostszym rozwiązaniem jest umieszczenie klipu na osobnej warstwie.
