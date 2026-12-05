---
title: Uprawnienia świata
description: Dodatkowe uprawnienia, o które skrypt świata w ChilloutVR może poprosić użytkownika, między innymi dostęp do identyfikatora użytkownika, miejsce na pliki z określonym limitem i dostęp do domen HTTP.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Niektóre operacje skrypt świata może wykonać dopiero po uzyskaniu zgody użytkownika. Przez `WorldPermissions.Request(...)` skrypt może poprosić o rzeczywisty identyfikator użytkownika, miejsce na pliki z określonym limitem, odczyt zwykłych plików lub dostęp do wskazanych domen HTTPS. Użytkownik sprawdza prośbę na stronie uprawnień. Decyzje są zapisywane osobno dla każdego świata w pliku `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` w lokalnym folderze danych aplikacji. API udostępnia wyłącznie linker dla światów, więc skrypty rekwizytów i awatarów nie mogą z niego korzystać.

## Zestaw uprawnień

Po stronie modułu WASM zestaw ten to `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`), a po stronie hosta `WasmWorldPermissions`.

| Pole | Wartość domyślna w module WASM | Działanie |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Bez tego uprawnienia `Player.GetUserId()` zwraca `Guid.Empty` jako ciąg znaków. `GetUsername()` działa niezależnie od tego ustawienia. |
| `FileStorageApiAllowed` | `false` | Bez tego uprawnienia każde wywołanie `FileStorage` zgłasza wyjątek. |
| `FileStorageReadRawFiles` | `false` | Pozwala przy odczycie sięgnąć po zwykłe pliki, które użytkownik umieścił w folderze `LocalStorage` świata. W bieżącej kompilacji gry to uprawnienie jest również potrzebne do utworzenia nowego pliku. Szczegóły znajdziesz na stronie [Przechowywanie plików](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Limit miejsca w bajtach. |
| `HttpApiAllowed` | `false` | Gra zapisuje i rozsyła wartość tego pola. W tej kompilacji host nie udostępnia powiązania HTTP. |
| `HttpAllowedDomains` | brak | Każdy wpis musi zaczynać się od `https://`. W przeciwnym razie żądanie zgłasza wyjątek z komunikatem „only https protocol is allowed in http api”. |

Host ma własne wartości początkowe. Jeśli świat nie ma zapisanego pliku uprawnień, host używa nowego `WasmWorldPermissions`, w którym wszystkie flagi są wyłączone, a limit miejsca wynosi 0, dopóki użytkownik nie zatwierdzi prośby.

## Jak przebiega prośba o uprawnienia

1. Przy wczytywaniu świata stworzonego przez użytkownika zdarzenie `CVRGameEventSystem.World.OnWorldLoad` powoduje, że `WorldPermissionsManager` wczytuje `WasmPermissions.json` lub przyjmuje pusty zestaw domyślny. Następnie wyzwala `OnPermissionsChanged` i zeruje flagę wyświetlenia prośby w tej sesji. Maszyny wirtualne świata, które definiują `OnWorldPermissionsChanged`, otrzymują bieżący zestaw uprawnień.
2. Skrypt wywołuje `WorldPermissions.Request(permissions)`. Odpowiada mu funkcja hosta `WorldPermissions_fn_Request_1(structPtr)` w module `CVR`, dostępna tylko przez linker dla światów. Funkcja odczytuje strukturę `WorldPermissionsMarshalStruct` z pamięci modułu WASM i konwertuje ją na postać używaną przez hosta.
3. `RequestNewPermissions` otwiera stronę tylko wtedy, gdy w tej sesji nie wyświetlono jeszcze prośby, a żądany zestaw różni się od bieżącego. Zestawy porównuje `IsContentsSame`. Świat może więc wyświetlić prośbę najwyżej raz przy każdym wczytaniu.
4. `WasmPermissionsPage` pokazuje przełącznik dla każdej flagi, suwak limitu miejsca, listę żądanych domen tylko do odczytu, przycisk otwierający folder zapisu oraz przycisk Apply.
5. Po wybraniu Apply metoda `AcceptPermissions` zapisuje `WasmPermissions.json`. Jeśli zapis dotyczy bieżącego świata, wyzwala `OnPermissionsChanged` i zastępuje `CurrentPermissions`.
6. Maszyna wirtualna wywołuje funkcję eksportowaną przez moduł WASM, `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. Moduł przekazuje zdarzenie do każdego komponentu, który definiuje `OnWorldPermissionsChanged`. Tylko maszyny wirtualne świata subskrybują to zdarzenie.

## Suwak limitu miejsca

Suwak w `WasmPermissionsPage` ma 46 ustalonych wartości od 1 KB do 16 GB (`17179869184` bajtów).

## Pliki na dysku

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` to identyfikator opublikowanego świata. Układ plików znajdziesz na stronie [Przechowywanie plików](file-storage.md).

## Związek ze sprawdzaniem dostępu

Uprawnienia świata obowiązują dodatkowo, obok podziału na linkery oraz sprawdzania właściciela i zakresu opisanych na stronie [Uprawnienia](permissions.md). Nie da się nimi przyznać rekwizytowi ani awatarowi dostępu do miejsca na pliki, bo linker dla rekwizytów w ogóle nie udostępnia funkcji `FileStorage`.

## Odczyt bieżącego stanu

API modułu WASM udostępnia bieżący zestaw uprawnień jako `WorldPermissions.CurrentPermissions`. Zwykle wystarczy poprosić o uprawnienia raz i obsłużyć `OnWorldPermissionsChanged`. To zdarzenie jest też wyzwalane raz podczas wczytywania świata, z zapisanym stanem.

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

## Źródło

| Typ | Rola |
|------|------|
| `WasmWorldPermissions` | Zestaw uprawnień po stronie hosta. |
| `WorldPermissionsManager` | Wczytuje i zapisuje uprawnienia oraz wyświetla prośbę raz na sesję. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Struktura przekazywana z modułu WASM do hosta i sprawdzanie prefiksu `https://`. |
| `WasmPermissionsPage` | Interfejs i zestaw wartości suwaka. |
| `WasmScripting.WorldPermissions` | API po stronie modułu WASM. |

## Powiązane strony

Strona [Uprawnienia](permissions.md) opisuje sprawdzanie dostępu, które obowiązuje zawsze. Na stronie [Przechowywanie plików](file-storage.md) znajdziesz API, które odblokowują te uprawnienia. [Komunikacja sieciowa](networking.md) w obrębie instancji działa bez uprawnień świata.
