---
title: Sterowanie w CVR
description: "CVR.CVRInput pozwala odczytać ruch, rozglądanie się i stan przycisków lokalnego gracza w dowolnym skrypcie, a w skrypcie świata także nadpisać te sygnały."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Za pomocą `CVR.CVRInput` odczytasz sygnały sterowania lokalnego gracza, w tym ruch, rozglądanie się, interakcję, chwyt i stan przycisków. Masz też dostęp do wartości z poprzedniej klatki i różnic między klatkami. Odczyt działa w światach, rekwizytach i awatarach. W skrypcie świata możesz również nadpisać sygnały metodami `Set*`. Zmiany trafią do gry wyłącznie z maszyny wirtualnej świata i tylko wtedy, gdy świat definiuje `OnInputReady`.

Odczyt nie wymaga wywołania żadnej funkcji hosta. W każdej klatce sterowania host kopiuje `CVRInputStruct` do pamięci modułu, więc odczyt nie wiąże się z dodatkowym kosztem.

## Jak to działa

W każdej klatce `CVRInputModuleWasm` gry tworzy strukturę `CVRInputStruct` na podstawie danych z menedżera sterowania. Robi to w `Update_Interaction`. Następnie wyzwala `OnInputReady`. Każda maszyna `WasmVM` obsługuje to zdarzenie w `CallOnInputReady`:

1. Podczas inicjalizacji maszyna wirtualna raz wywołuje funkcję `CVR_Input_GetInputPointer()` eksportowaną przez moduł, żeby ustalić, gdzie moduł przechowuje stan sterowania.
2. W każdej klatce sterowania, jeśli maszyna wirtualna działa i ma aktywne komponenty, host przenosi dotychczasową strukturę do slotu „last”, tuż za bieżącą strukturą, po czym zapisuje nowe dane.
3. Jeśli komponenty maszyny wirtualnej definiują `OnInputReady`, host wywołuje `CVR_WasmBehaviour_OnInputReady` dla wszystkich aktywnych komponentów.
4. Po tym wywołaniu host odczytuje strukturę z powrotem wyłącznie w maszynie wirtualnej świata (`ScriptContext.RunningInWorld`) i przypisuje ją do `CVRInputModuleWasm.Instance.Input`. Moduł zapisuje te wartości w menedżerze sterowania, dzięki czemu możesz przejąć sterowanie graczem.

W maszynach wirtualnych rekwizytów i awatarów wykonywane są tylko kroki od 1 do 3. Wszystko, co skrypt zapisze, zostaje w pamięci jego modułu. Odczyt nadal działa. W skrypcie rekwizytu w ten sposób odczytasz kliknięcia, bo `UnityEngine.Input` nie ma dla rekwizytów powiązania i zawsze zwraca tam `0` lub `false`.

## Który przycisk odpowiada któremu polu

| Pole i bit przycisku | Tryb desktopowy (domyślne przypisania) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Lewy przycisk myszy (akcja Interact) | Spust prawego kontrolera |
| `GripRight`, `CVRButton.GripRight` | Prawy przycisk myszy (akcja Grab) | Chwyt prawego kontrolera |
| `InteractLeft`, `GripLeft` | Bez przypisania do myszy | Spust i chwyt lewego kontrolera |

Za przypisania w trybie desktopowym odpowiada `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`. Wypełnia pola interakcji i chwytu menedżera sterowania danymi z akcji `Interact` i `Grab` w `DesktopControls`, przypisanych do `<Mouse>/leftButton` i `<Mouse>/rightButton`. Cały ten kod znajduje się w `Assembly-CSharp.dll`. W trybie desktopowym wartości wynoszą `0` lub `1`, a w VR są analogowe.

`CVRInput` nie informuje o otwarciu menu ani o wpisywaniu tekstu. Nadal nie wiadomo, czy gra zeruje sygnały interakcji i chwytu, gdy menu ma fokus. Jeśli rekwizyt ma ignorować kliknięcia kierowane do menu, zobacz [Poradnik pisania skryptów do rekwizytów](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Odczyt

```csharp
// Buttons
// WasPressedThisFrame and WasReleasedThisFrame both fire on any change, see Caveats
bool jumpPressed = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);
bool sprinting = CVRInput.GetButtonDown(CVRButton.Sprint);     // held now
bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);  // held last frame

// Analog
Vector3 move  = CVRInput.Movement;
Vector2 look  = CVRInput.Look;
float trigger = CVRInput.InteractRight;   // 0..1
float grip    = CVRInput.GripLeft;        // 0..1

// Previous frame and delta
Vector3 lastMove  = CVRInput.LastMovement;
Vector3 moveDelta = CVRInput.MovementDelta;
```

| Bieżąca klatka | Poprzednia klatka | Różnica |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

Wartości pochodzą z najnowszej klatki sterowania, więc są aktualne w `Update` i późniejszych zdarzeniach.

## Na co uważać w module 0.0.86

W module WASM 0.0.86 dla CCK metody pomocnicze działają inaczej, niż sugerują ich nazwy.

| Składowa | Co faktycznie zwraca |
| --- | --- |
| `GetButtonDown(b)` | `true` w każdej klatce, w której przycisk jest wciśnięty, także przy przytrzymaniu |
| `WasButtonDown(b)` | `true`, jeśli przycisk był wciśnięty w poprzedniej klatce sterowania |
| `WasPressedThisFrame(b)` | `true`, gdy stan przycisku zmienił się w tej klatce, zarówno po naciśnięciu, jak i po puszczeniu |
| `WasReleasedThisFrame(b)` | tę samą wartość co `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` i pozostałe różnice | wartość z poprzedniej klatki pomniejszoną o bieżącą, więc znak jest odwrotny niż przy typowej różnicy |

Aby wykryć naciśnięcie lub puszczenie przycisku, porównaj jego stan w obu klatkach.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## Przyciski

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

Typ `CVRButton` w grze ma te same wartości.

## Nadpisywanie sterowania (skrypty świata)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Metody zapisu zmieniają strukturę w pamięci modułu. Żeby gra odebrała te zmiany, skrypt musi działać w maszynie wirtualnej świata, a przynajmniej jeden komponent w świecie musi definiować `OnInputReady`. Host odczytuje strukturę z powrotem dopiero po obsłużeniu tego zdarzenia.

Ustawiaj wartości w samej metodzie `OnInputReady`. Przed każdym wywołaniem host zapisuje w strukturze najnowsze sygnały sterowania, więc ustawienia z `Update` znikną w następnej klatce sterowania.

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

Moduł sterowania wykrywa naciśnięcie i puszczenie przycisków interakcji i chwytu na podstawie zmian ich stanu. Jeśli wymusisz stan wciśnięty w jednej klatce i wyłączysz go w kolejnej, gra potraktuje to jako naciśnięcie i puszczenie przycisku.

## OnInputReady

`void OnInputReady()` uruchamia się raz na klatkę sterowania w każdym komponencie, który definiuje tę metodę, niezależnie od maszyny wirtualnej. To zdarzenie powtarza się, więc nie służy do jednorazowej inicjalizacji. Zadbaj, żeby obsługa tego zdarzenia trwała krótko. Działa w ramach aktualizacji sterowania i ma ten sam budżet obliczeń na wywołanie co inne zdarzenia (zobacz [Limity](../limits.md)).

## CVRInputStruct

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

Taki układ danych host kopiuje do pamięci modułu. Zaraz za nim umieszcza kopię z poprzedniej klatki. Zwykle wystarczy odczytać właściwości `CVRInput`.

## Zobacz też

Na stronie [Zdarzenia](../events.md) znajdziesz opis `OnInputReady` i sposobu jego wywoływania. Aby zmienić fizykę ruchu, użyj [LocalPlayer.CharacterController](character-controller.md). Strona [Zakres powiązań](bindings-surface.mdx) opisuje dostępność `UnityEngine.Input` wyłącznie w skryptach świata.
