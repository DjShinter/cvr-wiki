---
title: Ustawienia świata
description: "CVR.WorldSettings pozwala skryptowi świata ukryć rekwizyty lub innych graczy przed lokalnym graczem."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Za pomocą `CVR.WorldSettings` skrypt świata może ukryć rekwizyty lub innych graczy przed lokalnym graczem, na przykład na czas sceny sterowanej skryptem. Dwie działające metody, `SetPropVisibility(bool)` i `SetPlayerVisibility(bool)`, wpływają na to, co lokalny gracz widzi i co może zrobić. Powiązania tych metod są dostępne tylko dla skryptów świata. W skryptach rekwizytów i awatarów importy prowadzą do pustych implementacji, więc wywołania nic nie robią.

## Sygnatury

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

W deklaracji API występują też `SetPropUsability`, `SetPenVisibility` i `SetPenUsability`. Są zakomentowane i nie mają powiązań po stronie hosta, więc nie możesz ich wywołać.

## Powiązania hosta

| Import (moduł `CVR`) | Właściciel | Zakres | Wywołanie w grze |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` rejestruje `WorldSettingsBindings`. W `BindProp` tej rejestracji nie ma, więc powiązania trafiają wyłącznie do skryptów świata. Zobacz [Dokumentację API](index.md#world-linker-versus-prop-linker).

## Widoczność rekwizytów

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Zgodnie z dokumentacją deklaracji API po wyłączeniu widoczności lokalny gracz nie może przywoływać rekwizytów i nie widzi rekwizytów przywołanych przez innych. Rekwizyty już przywołane stają się nieaktywne, ale pozostają w pamięci. Pobieranie rekwizytów i tworzenie ich instancji zostają wstrzymane.

Ustawienie dotyczy pojedynczego klienta. Skrypt świata działa jednak u każdego gracza, więc jeśli wywołasz metodę bez żadnego warunku, ustawienie zadziała u wszystkich w instancji, u każdego na jego komputerze.

## Widoczność graczy

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Zgodnie z dokumentacją deklaracji API po wyłączeniu widoczności lokalny gracz nie widzi innych graczy i nie może rozmawiać przez czat głosowy. Inni nadal widzą lokalnego gracza. Ustawienie nie wpływa na rekwizyty ani pisaki.

## Uwagi

Żadne z tych ustawień nie ma metody odczytu ani zdarzenia zmiany, więc zapisuj ustawione wartości we własnych polach.

Przy wyładowaniu świata `WorldLoader` przywraca oba ustawienia widoczności, więc nie przechodzą one do następnego świata. W twoim świecie ustawienie obowiązuje, dopóki go nie zmienisz. Po zakończeniu sceny przywróć widoczność, ustawiając `true`.

## Źródło

| Typ | Rola |
| --- | --- |
| `CVR.WorldSettings` | API C# i zakomentowane metody. |
| `WasmScripting.WorldSettingsBindings` | Powiązanie hosta w CCK. |
| `WorldSettingsBindings` | Powiązanie hosta w grze. |

## Powiązane strony

Zobacz [Funkcje hosta CVR](cvr-bindings.md) i [Uprawnienia](../permissions.md).
