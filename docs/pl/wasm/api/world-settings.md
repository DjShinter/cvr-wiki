---
title: Ustawienia widoczności w świecie
description: "Za pomocą CVR.WorldSettings skrypt świata może ukryć propy lub innych graczy po stronie lokalnego gracza."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

Za pomocą `CVR.WorldSettings` skrypt świata może ukryć propy lub innych graczy przed lokalnym graczem, na przykład na czas sceny sterowanej skryptem. Obie działające metody, `SetPropVisibility(bool)` i `SetPlayerVisibility(bool)`, zmieniają zarówno to, co lokalny gracz widzi, jak i to, co może zrobić. Gra udostępnia powiązania tych metod tylko skryptom świata. W skryptach propów i avatarów importy prowadzą do pustych implementacji, więc wywołania nie mają efektu.

## Sygnatury metod [#shape]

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

Deklaracja API zawiera również `SetPropUsability`, `SetPenVisibility` i `SetPenUsability`. Te metody występują jedynie w komentarzu i nie mają powiązań hosta, więc nie można ich wywołać.

## Powiązania hosta [#host-bindings]

| Import (moduł `CVR`) | Właściciel | Zakres | Wywołanie w grze |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` rejestruje `WorldSettingsBindings` tylko w linkerze świata. Ponieważ `BindProp` pomija tę rejestrację, z powiązań mogą korzystać wyłącznie skrypty świata. Oba linkery opisuje [Dokumentacja API](index.md#world-linker-versus-prop-linker).

## Widoczność propów [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

Jak wynika z dokumentacji w deklaracji API, po wyłączeniu widoczności propów lokalny gracz nie może ich przywoływać ani zobaczyć tych przywołanych przez innych graczy. Gra wyłącza już przywołane propy bez usuwania ich z pamięci, a także wstrzymuje pobieranie propów i tworzenie ich instancji.

Ustawienie obowiązuje osobno na każdym kliencie. Ponieważ jednak skrypt świata działa na wszystkich klientach, po bezwarunkowym wywołaniu metody klient każdego gracza w instancji zmieni to ustawienie u siebie.

## Widoczność graczy [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

Zgodnie z dokumentacją w deklaracji API wyłączenie widoczności graczy sprawia, że lokalny gracz przestaje widzieć innych graczy i traci możliwość komunikacji głosowej. Pozostali gracze nadal go widzą, a ustawienie nie wpływa na propy ani pisaki.

## Utrzymywanie i przywracanie ustawień [#notes]

Żadne z ustawień nie udostępnia metody odczytu ani zdarzenia zmiany, więc zapisuj ustawione wartości w polach skryptu.

Gdy gra wyładowuje świat, `WorldLoader` przywraca widoczność propów i graczy, dzięki czemu ustawienia z tego świata nie obowiązują w następnym. W obrębie tego samego świata ustawienie obowiązuje do kolejnej zmiany, więc po zakończeniu sceny sterowanej skryptem przywróć widoczność, przekazując `true`.

## Kod źródłowy [#source]

| Typ | Rola |
| --- | --- |
| `CVR.WorldSettings` | Deklaracja API C# wraz z metodami pozostawionymi w komentarzu. |
| `WasmScripting.WorldSettingsBindings` | Powiązania hosta w CCK. |
| `WorldSettingsBindings` | Powiązania hosta w grze. |

## Powiązane strony [#related]

Uzupełnieniem opisu są strony [Funkcje hosta CVR](cvr-bindings.md) i [Uprawnienia](../permissions.md).
