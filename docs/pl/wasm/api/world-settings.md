---
title: Ustawienia widoczności w świecie
description: "CVR.WorldSettings pozwala skryptowi świata ukrywać propy lub innych graczy przed lokalnym graczem, na przykład podczas pokazu lub w pokoju do odpoczynku. Opis tego, co gracz widzi po zmianie ustawień."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "514182765e19"
---

`CVR.WorldSettings` pozwala skryptowi świata ukrywać propy lub innych graczy przed lokalnym graczem, na przykład w sali kinowej, podczas pokazu lub przy łamigłówce do samodzielnego rozwiązania. Obie metody zmieniają jedynie to, co widać po stronie danego klienta, i działają wyłącznie w skryptach świata.

## Składowe [#members]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

W klasie dostarczanej przez CCK znajdują się również `SetPropUsability`, `SetPenVisibility` i `SetPenUsability`, ale są zakomentowane, więc skrypt nie ma do nich dostępu.

W skryptach propów i avatarów oba wywołania przechodzą kompilację, ale nic nie robią. Żadna z metod nie ma odpowiadającej jej metody odczytu ani zdarzenia, więc ustawione wartości trzeba przechowywać w polach skryptu. Powtórne ustawienie tej samej wartości nie wywołuje żadnego efektu ani komunikatu.

## Widoczność propów [#prop-visibility]

`SetPropVisibility(false)` wywołuje cztery zmiany po stronie klienta. Jeśli gracz ma przywołane propy, gra usuwa je u wszystkich graczy, a na HUD pojawia się komunikat "Your props were removed" z uzasadnieniem "This world hides props for you". Propy pozostałych graczy zostają wyłączone, lecz pozostają w pamięci, dzięki czemu później pojawiają się natychmiast. Gra blokuje przywoływanie propów i wyświetla powód odmowy "This world hides props for you". Propy przywołane przez innych graczy w tym czasie zostaną pobrane dopiero po przywróceniu widoczności.

`SetPropVisibility(true)` ponownie włącza propy oraz pozwala na pobranie i wyświetlenie oczekujących propów. Gracz musi ponownie przywołać własne propy, które zostały usunięte.

## Widoczność graczy [#player-visibility]

`SetPlayerVisibility(false)` wyłącza wszystkich pozostałych graczy po stronie tego klienta, wraz z ich avatarami i głosem. Ukrywa również graczy, którzy później dołączą lub zmienią avatar. Na HUD pojawia się komunikat "Player visibility changed by world!" z informacją "Other players are now hidden for you". `SetPlayerVisibility(true)` przywraca widoczność graczy i wyświetla komunikat "Other players are now visible for you".

Pozostali gracze nadal widzą i słyszą lokalnego gracza, ponieważ ustawienie dotyczy wyłącznie jego klienta. Propy pozostają bez zmian.

## Zakres działania [#who-it-affects]

Skrypt świata działa na każdym kliencie, więc wywołanie bez warunku ukrywa propy lub graczy przed wszystkimi uczestnikami instancji, na komputerze każdego z nich. Aby zmiana dotyczyła jednego gracza, warunek powinien być sprawdzany po stronie jego klienta, na przykład gdy lokalny gracz wchodzi do obszaru wyzwalacza.

Poniższy skrypt świata umieszczony na koliderze w trybie Is Trigger ukrywa pozostałych graczy przed osobą znajdującą się w strefie i przywraca ich widoczność po jej opuszczeniu.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## Działanie bez skryptu [#without-a-script]

Komponent `CVRWorld` świata ma dwie publiczne metody o takim samym działaniu, `SetPlayerPropVisibility(bool)` i `SetPlayerRemotePlayerVisibility(bool)`. Gra pozwala używać obu metod w zdarzeniach Unity w światach, więc przycisk lub obiekt interaktywny może je wywołać bez pisania kodu.

## Przywracanie ustawień [#when-it-resets]

Gdy gracz opuszcza świat, gra przywraca widoczność w obu ustawieniach, dzięki czemu nie mają one wpływu na kolejny świat. W obrębie świata ustawienia obowiązują do momentu ich zmiany. Po zakończeniu sceny wymagającej ukrywania zawsze przywróć widoczność, również w `OnDisable`, jak w powyższym przykładzie.

## Testowanie [#testing]

Opcja Build & Test uruchamia świat w jednoosobowej lokalnej instancji testowej, do której nie może dołączyć drugi klient. Prześlij świat i dołącz do tej samej instancji z drugiego klienta. Sprawdź, czy komunikat na HUD pojawia się raz przy każdej zmianie, czy prop przywołany przez drugiego klienta znika i powraca oraz czy drugi klient nadal widzi pierwszego, gdy ten ukryje graczy. Tryb Play Mode w Unity tego nie pokazuje, ponieważ propy, gracze i HUD istnieją tylko w grze.

## Powiązane strony [#related]

Pozostałe elementy API ChilloutVR opisuje [API CVR](cvr-bindings.md#worldsettings), a `OnPlayerTriggerEnter` i `OnPlayerTriggerExit` opisano na stronie [Zdarzenia](../events.md).
