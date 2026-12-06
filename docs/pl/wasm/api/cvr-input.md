---
title: Sterowanie w CVR
description: "CVR.CVRInput udostępnia sygnały ruchu i rozglądania się oraz stan przycisków lokalnego gracza w każdym skrypcie. Skrypty świata mogą również nadpisywać te wartości."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

Za pomocą `CVR.CVRInput` skrypty światów, propów i avatarów odczytują sygnały ruchu, rozglądania się, interakcji i chwytu oraz stan przycisków lokalnego gracza. Mogą też korzystać z wartości z poprzedniej klatki i różnic między klatkami. Metody `Set*` pozwalają nadpisać te sygnały, ale gra uwzględnia zmiany wyłącznie z maszyny wirtualnej świata i tylko wtedy, gdy świat definiuje `OnInputReady`.

W każdej klatce sterowania host kopiuje strukturę `CVRInputStruct` do pamięci modułu, więc API odczytuje te dane bez wywoływania funkcji hosta i bez dodatkowego kosztu.

## Przekazywanie sygnałów sterowania [#how-it-works]

W każdej klatce gry `CVRInputModuleWasm` tworzy z danych menedżera sterowania strukturę `CVRInputStruct` w metodzie `Update_Interaction`, po czym wyzwala `OnInputReady`. Każda maszyna `WasmVM` obsługuje to zdarzenie w `CallOnInputReady`. Kroki opisują obsługę zdarzenia z perspektywy kodu gry.

1. Podczas inicjalizacji wywołaj raz z maszyny wirtualnej eksportowaną przez moduł funkcję `CVR_Input_GetInputPointer()`, aby ustalić, gdzie moduł przechowuje stan sterowania.
2. W każdej klatce sterowania, o ile maszyna wirtualna nie uległa awarii i ma aktywne komponenty skryptów, przenieś po stronie hosta dotychczasową strukturę do slotu na dane z poprzedniej klatki, tuż za bieżącą strukturą. Następnie zapisz nową strukturę w miejscu bieżącej.
3. Jeśli komponenty skryptów w maszynie wirtualnej definiują `OnInputReady`, wywołaj z hosta `CVR_WasmBehaviour_OnInputReady` dla wszystkich aktywnych komponentów.
4. Po tym wywołaniu, wyłącznie dla maszyny wirtualnej świata (`ScriptContext.RunningInWorld`), odczytaj po stronie hosta strukturę z pamięci modułu i przypisz ją do `CVRInputModuleWasm.Instance.Input`. Moduł zapisuje te wartości w menedżerze sterowania, dzięki czemu nadpisane sygnały wpływają na sterowanie graczem.

Maszyny wirtualne propów i avatarów uczestniczą tylko w krokach od 1 do 3, więc zmiany zapisane przez ich skrypty pozostają w pamięci modułu i nie trafiają do gry. Odczyt nadal działa i pozwala skryptom propów wykrywać kliknięcia, ponieważ dla propów nie ma powiązania `UnityEngine.Input`, a próby odczytu przez to API zawsze zwracają `0` lub `false`.

## Przypisania przycisków [#which-button-is-which]

| Pole i bit stanu przycisku | Tryb desktopowy (domyślne przypisania) | Tryb VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | Lewy przycisk myszy (akcja Interact) | Spust na prawym kontrolerze |
| `GripRight`, `CVRButton.GripRight` | Prawy przycisk myszy (akcja Grab) | Chwyt na prawym kontrolerze |
| `InteractLeft`, `GripLeft` | Brak obsługi myszą | Spust i chwyt na lewym kontrolerze |

W trybie desktopowym moduł `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` przekazuje do pól interakcji i chwytu w menedżerze sterowania wartości akcji `Interact` i `Grab` z `DesktopControls`, przypisanych odpowiednio do `<Mouse>/leftButton` i `<Mouse>/rightButton`. Cały mechanizm znajduje się w `Assembly-CSharp.dll`. W trybie desktopowym pola przyjmują wartości `0` lub `1`, a w VR wartości są analogowe.

`CVRInput` nie udostępnia informacji o tym, czy menu jest otwarte lub czy trwa wpisywanie tekstu. Nie potwierdzono, czy gra sama zeruje sygnały interakcji i chwytu, gdy menu ma fokus. Sposób pomijania w skrypcie propa kliknięć przeznaczonych dla menu opisuje [poradnik pisania skryptów do propów](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## Odczyt sygnałów sterowania [#reading]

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

| Wartość bieżąca | Wartość z poprzedniej klatki | Różnica między klatkami |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

W `Update` i późniejszych zdarzeniach dostępne są aktualne wartości z ostatniej klatki sterowania.

## Rozbieżności w wynikach odczytu w module 0.0.86 [#caveats-in-module-0086]

Nazwy składowych modułu WASM 0.0.86 dla CCK nie zawsze oddają sposób, w jaki moduł odczytuje stany przycisków i oblicza różnice między klatkami.

| Składowa | Zwracana wartość |
| --- | --- |
| `GetButtonDown(b)` | `true` przez cały czas przytrzymania przycisku, także w klatkach po naciśnięciu |
| `WasButtonDown(b)` | `true`, gdy w poprzedniej klatce sterowania przycisk był wciśnięty |
| `WasPressedThisFrame(b)` | `true` przy każdej zmianie stanu przycisku w bieżącej klatce, zarówno po naciśnięciu, jak i po zwolnieniu |
| `WasReleasedThisFrame(b)` | Taka sama wartość jak w przypadku `WasPressedThisFrame(b)` |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` i pozostałe różnice | Wartość z poprzedniej klatki pomniejszona o bieżącą, więc wynik ma znak przeciwny do różnicy liczonej w zwykłej kolejności. |

Naciśnięcie i zwolnienie przycisku można rozróżnić, porównując jego stan w bieżącej i poprzedniej klatce.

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

Typ `CVRButton` wbudowany w grę używa tych samych wartości.

## Nadpisywanie sygnałów sterowania w skryptach świata [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

Metody zapisu zmieniają strukturę w pamięci modułu. Host odczytuje ją dopiero po przekazaniu zdarzenia, dlatego nadpisane wartości trafiają do gry tylko ze skryptu działającego w maszynie wirtualnej świata i pod warunkiem, że przynajmniej jeden komponent skryptu w świecie definiuje `OnInputReady`.

Ustaw wartości w metodzie `OnInputReady`, ponieważ host przed każdym przekazaniem zdarzenia zapisuje w strukturze najnowsze sygnały sterowania i w następnej klatce zastąpi nimi wartości ustawione w `Update`.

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

Moduł sterowania wykrywa naciśnięcie i zwolnienie przycisków interakcji i chwytu na podstawie zmian ich stanu. Gdy skrypt wymusi stan wciśnięty w jednej klatce i zwolniony w następnej, gra zarejestruje najpierw naciśnięcie, a potem zwolnienie przycisku.

## OnInputReady [#oninputready]

Mimo nazwy `void OnInputReady()` nie służy do jednorazowej inicjalizacji. Każda maszyna wirtualna wywołuje tę metodę raz na klatkę sterowania w każdym komponencie skryptu, który ją definiuje. Ogranicz pracę wykonywaną w tej metodzie, ponieważ zdarzenie jest przekazywane w trakcie aktualizacji sterowania i podlega temu samemu limitowi obliczeń na wywołanie co pozostałe zdarzenia (zobacz [Limity](../limits.md)).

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

Host kopiuje do pamięci modułu strukturę w podanym układzie, a bezpośrednio za nią umieszcza kopię z poprzedniej klatki. W praktyce odczyt odbywa się zwykle przez właściwości `CVRInput`, bez sięgania bezpośrednio do struktury.

## Powiązane tematy [#related]

Strona [Zdarzenia](../events.md) opisuje `OnInputReady` i sposób przekazywania tego zdarzenia. Do zmiany fizyki ruchu zamiast sygnałów sterowania służy [LocalPlayer.CharacterController](character-controller.md). [Wykaz powiązań API](bindings-surface.mdx) wskazuje, że `UnityEngine.Input` jest dostępne wyłącznie w skryptach świata.
