---
title: Sterowanie w CVR
description: "CVR.CVRInput odczytuje ruch, rozglądanie i stan przycisków lokalnego gracza w skryptach światów, propów i avatarów. Skrypt świata może je nadpisać."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

Za pomocą `CVR.CVRInput` skrypt odczytuje sygnały sterowania gracza korzystającego z lokalnego komputera, czyli ruch, rozglądanie się, interakcję, chwyt, skok i sprint, a także wartości z poprzedniej klatki sterowania. Odczyt działa w skryptach światów, propów i avatarów i nie wiąże się z dodatkowym kosztem, ponieważ gra przekazuje skryptowi wartości raz na klatkę sterowania. Skrypt świata może także nadpisywać sygnały sterowania.

## Źródło sygnałów sterowania [#whose-input-you-read]

`CVRInput` zawsze udostępnia sygnały sterowania lokalnego gracza. Skrypt propa lub avatara działa na każdym kliencie, który wczytał tę zawartość i zezwala na wykonywanie jej skryptów. Każda kopia odczytuje więc sygnały sterowania własnego gracza, niezależnie od tego, kto przywołał propa lub korzysta z avatara. Przed obsłużeniem sygnału ustal, która kopia skryptu ma na niego reagować.

| Skrypt | Reaguje tylko na sterowanie | Warunek |
| --- | --- | --- |
| Propa | Gracza, który przywołał propa | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| Avatara | Gracza korzystającego z avatara | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| Świata | Każdego gracza na jego własnym kliencie | Sprawdzanie zbędne |

Poniższy skrypt propa zlicza naciśnięcia spustu wyłącznie u gracza, który przywołał propa.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public int presses;

    void Update()
    {
        // Every client runs this prop script and reads its own player's input.
        // Count only the spawner's clicks.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        bool held = CVRInput.GetButtonDown(CVRButton.InteractRight);
        bool pressed = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
        if (pressed) presses++;
    }
}
```

## Przypisania przycisków [#which-button-is-which]

| Pole i przycisk | Tryb desktopowy | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Lewy przycisk myszy (Interact) | Spust na prawym kontrolerze |
| `GripRight`, `CVRButton.GripRight` | Prawy przycisk myszy (Grab) | Chwyt na prawym kontrolerze |
| `InteractLeft`, `GripLeft` | Brak przypisania do myszy | Spust i chwyt na lewym kontrolerze |
| `CVRButton.Jump` | Spacja | Przycisk skoku przypisany na kontrolerze |
| `CVRButton.Sprint` | Shift | Przycisk sprintu przypisany na kontrolerze |
| `Movement` | Klawisze ruchu | Drążek ruchu |
| `Look` | Ruch myszy | Drążek obrotu |

W trybie desktopowym sygnały interakcji i chwytu mają wartości `0` lub `1`. W VR są to wartości analogowe od 0 do 1. Tabela podaje stałe przypisania klawiatury i myszy, których w bieżącym buildzie gry nie można zmienić. Gdy gracz ustawi Keyboard Sprint Mode na Always, Sprint jest aktywny przez cały czas, więc `CVRButton.Sprint` może wskazywać wciśnięcie nawet bez przytrzymania klawisza Shift. `CVRInput` nie udostępnia informacji o otwartym menu ani o wpisywaniu tekstu. [Poradnik pisania skryptów do propów](../prop-scripting.md) pokazuje, jak zapobiec reagowaniu propa na kliknięcia przeznaczone dla menu.

## Odczyt sygnałów sterowania [#reading]

Wartości pochodzą z ostatniej klatki sterowania, dlatego są aktualne w `Update` i późniejszych zdarzeniach.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class InputRead : WasmBehaviour
{
    void Update()
    {
        // Buttons (see the caveats below before you use the other helpers)
        bool sprinting    = CVRInput.GetButtonDown(CVRButton.Sprint);    // held now
        bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);    // held last input frame
        bool jumpPressed  = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);

        // Analog values
        Vector3 move  = CVRInput.Movement;
        Vector2 look  = CVRInput.Look;
        float trigger = CVRInput.InteractRight;   // 0..1
        float grip    = CVRInput.GripLeft;        // 0..1

        // Previous input frame
        Vector3 lastMove = CVRInput.LastMovement;
    }
}
```

| Wartość bieżąca | Poprzednia klatka sterowania | Różnica między klatkami |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## Rozbieżności w wynikach odczytu w module 0.0.86 [#caveats-in-module-0086]

W module WASM 0.0.86 dla CCK nazwy metod pomocniczych do odczytu stanu przycisków i właściwości opisujących różnice między klatkami nie oddają ich rzeczywistego działania.

| Składowa | Rzeczywista wartość zwracana |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` przez cały czas przytrzymania przycisku, także w klatkach po naciśnięciu |
| `bool WasButtonDown(CVRButton button)` | `true`, gdy przycisk był wciśnięty w poprzedniej klatce sterowania |
| `bool WasPressedThisFrame(CVRButton button)` | `true` przy zmianie stanu przycisku w bieżącej klatce, zarówno po naciśnięciu, jak i po zwolnieniu |
| `bool WasReleasedThisFrame(CVRButton button)` | Taka sama wartość jak w przypadku `WasPressedThisFrame` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` i pozostałe różnice | Wartość z poprzedniej klatki pomniejszona o bieżącą, więc wynik ma znak przeciwny do różnicy liczonej w zwykłej kolejności |

Naciśnięcie i zwolnienie przycisku można wykryć, porównując stan przytrzymania w obu klatkach.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Przyciski [#buttons]

```csharp
[Flags]
public enum CVRButton : ulong
{
    Jump          = 1ul << 0,
    Sprint        = 1ul << 1,
    InteractRight = 1ul << 2,
    InteractLeft  = 1ul << 3,
    GripRight     = 1ul << 4,
    GripLeft      = 1ul << 5,
}
```

## Nadpisywanie sygnałów sterowania (skrypty świata) [#overriding-world-scripts]

```csharp
public static void SetButton(CVRButton button, bool state);
public static void SetAllButtons(CVRButton buttons);
public static void SetMovement(Vector3 movement);
public static void SetLook(Vector2 look);
public static void SetInteractRight(float interact);
public static void SetInteractLeft(float interact);
public static void SetGripRight(float grip);
public static void SetGripLeft(float grip);
```

Ustawione wartości zastępują rzeczywiste sygnały sterowania gracza na daną klatkę sterowania i obejmują ruch, rozglądanie się, skok, sprint, interakcję i chwyt. Obowiązują trzy warunki. Musi to być skrypt świata, przynajmniej jeden komponent skryptu w świecie musi definiować `OnInputReady`, a wartości należy ustawić wewnątrz `OnInputReady`. Gra przed każdym wywołaniem zapisuje najnowsze sygnały sterowania, a zmienione wartości przejmuje bezpośrednio po nim. W propach i avatarach metody zapisu kompilują się, lecz zmieniają tylko kopię wartości dostępną w skrypcie. Zmiany nie trafiają do gry.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class AutoWalk : WasmBehaviour
{
    public bool active;

    void OnInputReady()
    {
        if (!active) return;
        CVRInput.SetMovement(Vector3.forward);
        CVRInput.SetButton(CVRButton.Jump, false);   // block jumping
    }
}
```

Gra interpretuje zmiany stanu przycisków interakcji i chwytu jako ich naciśnięcie lub zwolnienie. Wymuszenie stanu wciśniętego w jednej klatce i zwolnionego w następnej powoduje więc kliknięcie.

## OnInputReady [#oninputready]

`void OnInputReady()` wykonuje się raz na klatkę sterowania w każdym włączonym komponencie skryptu na lokalnym kliencie, o ile komponent definiuje tę metodę. Dotyczy to skryptów światów, propów i avatarów. Mimo nazwy zdarzenie nie służy do jednorazowej inicjalizacji. Gra wywołuje je w trakcie aktualizacji sterowania. Obowiązuje ten sam budżet czasu co dla pozostałych zdarzeń (zobacz [Limity](../limits.md)), dlatego ogranicz ilość wykonywanej w nim pracy.

## CVRInputStruct [#cvrinputstruct]

```csharp
public struct CVRInputStruct
{
    public CVRButton Buttons;
    public Vector3   Move;
    public Vector2   Look;
    public float     InteractRightValue;
    public float     InteractLeftValue;
    public float     GripRightValue;
    public float     GripLeftValue;
}
```

Struktura przedstawia dane jednej klatki sterowania. W praktyce do odczytu zwykle służą właściwości `CVRInput`.

## Powiązane tematy [#related]

Strona [Zdarzenia](../events.md) opisuje `OnInputReady` wraz z pozostałymi zdarzeniami. Do zmiany fizyki ruchu zamiast sygnałów sterowania służy [LocalPlayer.CharacterController](character-controller.md). `UnityEngine.Input` działa wyłącznie w skryptach świata, zobacz [Zakres API UnityEngine](unity-surface.md#input).
