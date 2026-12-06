---
title: Uprawnienia świata
description: Uprawnienia, o które skrypt świata może wystąpić do użytkownika, w tym dostęp do jego identyfikatora, miejsce na pliki z określonym limitem oraz dostęp do wskazanych domen HTTP.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Skrypt świata potrzebuje zgody użytkownika, by wykonać niektóre operacje. Za pomocą `WorldPermissions.Request(...)` składa wniosek o dostęp do rzeczywistego identyfikatora użytkownika, miejsce na pliki z określonym limitem, odczyt zwykłych plików lub dostęp do wskazanych domen HTTPS. Użytkownik rozpatruje wniosek na stronie uprawnień, a gra zapisuje decyzje oddzielnie dla każdego świata w pliku `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` w lokalnym katalogu danych aplikacji. To API udostępnia wyłącznie linker świata, więc skrypty propów i avatarów nie mają do niego dostępu.

## Zestaw uprawnień [#the-permission-set]

Zestaw uprawnień po stronie modułu WASM reprezentuje typ `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`), a po stronie hosta typ `WasmWorldPermissions`.

| Pole | Wartość domyślna w module WASM | Działanie |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Jeśli uprawnienie jest wyłączone, `Player.GetUserId()` zwraca `Guid.Empty` w postaci ciągu znaków. Dostępność `GetUsername()` nie zależy od tego uprawnienia. |
| `FileStorageApiAllowed` | `false` | Przy wyłączonym uprawnieniu każde wywołanie API `FileStorage` zgłasza wyjątek. |
| `FileStorageReadRawFiles` | `false` | Gdy odczyt nie znajdzie pliku zapisanego przez API, to uprawnienie pozwala sięgnąć po zwykły plik umieszczony przez użytkownika w katalogu `LocalStorage` świata. W bieżącym buildzie gry jest ono potrzebne także do utworzenia nowego pliku, co opisano na stronie [Przechowywanie plików](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Ilość dostępnego miejsca wyrażona w bajtach. |
| `HttpApiAllowed` | `false` | Gra zapisuje i rozsyła wartość pola, choć ten build nie udostępnia powiązania hosta dla HTTP. |
| `HttpAllowedDomains` | brak | Wpisy muszą zaczynać się od `https://`, w przeciwnym razie żądanie zgłasza wyjątek z komunikatem „only https protocol is allowed in http api”. |

Podane w tabeli wartości domyślne dotyczą modułu WASM. Jeśli świat nie ma zapisanego pliku uprawnień, host przyjmuje nowy zestaw `WasmWorldPermissions`, w którym wszystkie flagi pozostają wyłączone, a limit miejsca wynosi 0 do czasu zatwierdzenia wniosku przez użytkownika.

## Przebieg wnioskowania o uprawnienia [#request-flow]

1. Wczytaj świat utworzony przez użytkownika. W reakcji na `CVRGameEventSystem.World.OnWorldLoad` menedżer `WorldPermissionsManager` wczytuje plik `WasmPermissions.json` lub przyjmuje domyślny pusty zestaw, po czym wyzwala `OnPermissionsChanged` i zeruje flagę wyświetlenia prośby o zgodę w tej sesji. Maszyny wirtualne świata z obsługą `OnWorldPermissionsChanged` otrzymują bieżący zestaw uprawnień.
2. Wywołaj w skrypcie `WorldPermissions.Request(permissions)`. Odpowiadająca mu funkcja hosta `WorldPermissions_fn_Request_1(structPtr)` należy do modułu `CVR`, a jej powiązanie udostępnia tylko linker świata. Funkcja odczytuje strukturę `WorldPermissionsMarshalStruct` z pamięci modułu WASM i konwertuje dane na format hosta.
3. Aby otworzyć stronę uprawnień, wystąp o zestaw inny niż bieżący, zanim w tej sesji pojawi się prośba o zgodę. Metoda `RequestNewPermissions` otwiera stronę tylko po spełnieniu obu warunków, a zestawy porównuje za pomocą `IsContentsSame`. Po każdym wczytaniu świata prośba może się więc pojawić najwyżej raz.
4. Przejrzyj wniosek na stronie `WasmPermissionsPage`. Strona zawiera przełącznik dla każdej flagi, suwak limitu miejsca, listę domen z wniosku w postaci tekstu tylko do odczytu, przycisk otwierający katalog przechowywania plików oraz przycisk Apply.
5. Wybierz Apply, aby zatwierdzić wniosek. Metoda `AcceptPermissions` zapisze plik `WasmPermissions.json`. Jeśli zapis dotyczy aktualnie wczytanego świata, metoda wyzwoli `OnPermissionsChanged` i zastąpi bieżący zestaw `CurrentPermissions`.
6. Obsłuż zmianę uprawnień w komponencie skryptu. Maszyna wirtualna wywołuje eksportowaną funkcję modułu WASM `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`, a moduł przekazuje zdarzenie do każdego komponentu skryptu, który definiuje `OnWorldPermissionsChanged`. Zdarzenie subskrybują wyłącznie maszyny wirtualne świata.

## Suwak limitu miejsca [#storage-slider]

Suwak na stronie `WasmPermissionsPage` pozwala wybrać jedną z 46 ustalonych wartości od 1 KB do 16 GB (`17179869184` bajtów).

## Pliki na dysku [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

W ścieżce `{worldId}` oznacza identyfikator opublikowanego świata. Rozmieszczenie plików na dysku opisano na stronie [Przechowywanie plików](file-storage.md).

## Uprawnienia świata a sprawdzanie dostępu [#relation-to-access-checks]

Uprawnienia świata uzupełniają podział funkcji między linkery oraz reguły sprawdzania właściciela i zakresu dostępu opisane na stronie [Uprawnienia i kontrola dostępu](permissions.md). Za ich pomocą można przyznać miejsce na pliki tylko światu, bo linker propa nie udostępnia żadnej funkcji `FileStorage` skryptom propów ani avatarów.

## Odczyt bieżącego zestawu uprawnień [#reading-the-current-state]

API modułu WASM udostępnia bieżący zestaw uprawnień przez `WorldPermissions.CurrentPermissions`. Zwykle wystarczy złożyć wniosek raz i reagować na `OnWorldPermissionsChanged`. To zdarzenie uruchamia się również raz przy wczytywaniu świata i przekazuje zapisany stan.

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## Typy źródłowe [#source]

| Typ | Rola |
|------|------|
| `WasmWorldPermissions` | Reprezentuje zestaw uprawnień po stronie hosta. |
| `WorldPermissionsManager` | Odczytuje i zapisuje uprawnienia oraz wyświetla prośbę o zgodę najwyżej raz na sesję. |
| `WorldPermissionsBindings` | Udostępnia funkcję hosta `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Przechowuje dane przekazywane między modułem WASM a hostem i sprawdza, czy wpisy zaczynają się od `https://`. |
| `WasmPermissionsPage` | Udostępnia interfejs uprawnień oraz ustalone wartości suwaka. |
| `WasmScripting.WorldPermissions` | Udostępnia API modułowi WASM. |

## Powiązane strony [#related]

Strona [Uprawnienia i kontrola dostępu](permissions.md) opisuje reguły sprawdzania dostępu obowiązujące niezależnie od uprawnień świata, a strona [Przechowywanie plików](file-storage.md) omawia API udostępniane po ich przyznaniu. [Komunikacja sieciowa](networking.md) w obrębie instancji nie wymaga uprawnień świata.
