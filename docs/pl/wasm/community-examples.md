---
title: Projekty społeczności
description: Projekty WASM udostępnione przez twórców CVR, prezentowane w nich funkcje i poprawki potrzebne do zbudowania projektów w aktualnym CCK.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

Poniższe projekty WASM udostępnili twórcy ze społeczności testerów CVR. Przy każdym przykładzie opisano, co demonstruje i które wywołania trzeba dostosować do aktualnego CCK, 4.0.3-Preview.2-WASM. Większość starszych skryptów wymaga podobnych poprawek. Właściwości zastąpiono metodami (np. `Player.Username` to teraz `GetUsername()`), typ `BufferReaderWriter` rozdzielono na `BufferWriter` i `BufferReader`, a API ruchu lokalnego gracza przeniesiono do `LocalPlayer.CharacterController`.

## Zmiany API istotne przy migracji [#api-moves-to-check]

| Dawne API | Aktualne API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` lub `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Te same metody w `LocalPlayer.CharacterController` (`SetPosition` przyjmuje flagę `updateGround`) |

Składowe `LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` i `Respawn()` nadal należą do `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Pole | Wartość |
| --- | --- |
| Identyfikator świata | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Kod źródłowy | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Katalog ROM-ów | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` w aktualnym buildzie gry. Katalog otwiera przycisk Open Storage Folder na stronie uprawnień świata. |
| Obsługa | Umieść pliki `.gb` w powyższym katalogu. Naciśnij w grze `Insert`, aby przełączyć się na kolejny wykryty ROM. |

Kompletny emulator Game Boya działa w środowisku skryptowym WASM. Obejmuje emulację procesora, renderowanie obrazu z PPU, obsługę mappera MBC3 oraz mapowanie sterowania padem. Pokazuje, jak wymagające zadania może wykonywać to środowisko uruchomieniowe.

Emulator wyszukuje ROM-y za pomocą `FileStorage.GetFiles()` i odczytuje je jako pliki należące do gracza. Jest to możliwe tylko w świecie i wymaga uprawnienia Read User Files (`FileStorageReadRawFiles`). W każdej klatce emulacja procesora odbywa się w metodzie `Update` i mieści się w limicie czasu dla świata wynoszącym najwyżej 200 ms na wywołanie i około 200 ms na sekundę (patrz [Limity](limits.md#compute-budget)). Obraz wyświetlacza LCD trafia do tekstury typu `Texture2D`.

Do pomiaru czasu służy `System.Diagnostics.Stopwatch`, który można skompilować i uruchomić w skrypcie. Walidator nadal oznacza dyrektywę `using System.Diagnostics;` jako błąd `CVR0002`, przez co walidacja kończy się niepowodzeniem. Użyj pełnej nazwy `System.Diagnostics.Stopwatch` i pomiń dyrektywę `using`. Walidator nie zgłosi wtedy żadnego komunikatu dotyczącego tego typu.

Przed zbudowaniem projektu sprawdź, czy uwzględnia wymienione powyżej zmiany API. Świat musi poprosić o uprawnienia `FileStorageApiAllowed` i `FileStorageReadRawFiles`, a gracz musi je przyznać. Nazwa katalogu `Assets/test_UdonProgramSources/` w repozytorium to pozostałość po wcześniejszym porcie na Udon (VRChat), z którego pochodzą zaadaptowane skrypty.

## Optime GBA [#optime-gba]

Kod źródłowy: https://github.com/Exterrata/CVROptimeGBA

Port emulatora Optime GBA zawiera własny katalog `Proxies/` z napisanymi ręcznie `WasmBehaviour`, `ExternallyVisibleAttribute` oraz warstwami pośrednimi dla typów (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Powstały one, zanim CCK udostępnił własne deklaracje API.

Kod w pliku `Proxies/WasmBehaviour.cs` przekazuje zdarzenia `TriggerScriptEvent` przez refleksję podczas działania. Wymaga zatem ustawienia `CCKWasmProjectDescriptor.enableReflection = true`, co znacznie zwiększa rozmiar skompilowanego modułu `.wasm`.

Przy dostosowywaniu projektu do aktualnego CCK usuń katalog `Proxies/`. Przekazywanie zdarzeń przejmą generator kodu źródłowego i deklaracje API dostarczane z CCK. Moduł będzie mniejszy, a refleksja może pozostać wyłączona. Zastąp warstwę pośrednią `BufferReadWriter` typami `BufferWriter` i `BufferReader`, a odwołania do właściwości w kodzie emulatora (np. `player.Username`) zamień na wywołania metod `Get*()`.

Projekt pochodzi ze starszej wersji API. Bez tych zmian nie można go poprawnie zbudować w aktualnym CCK.

## Example Gimmicks World [#example-gimmicks-world]

| Pole | Wartość |
| --- | --- |
| Identyfikator świata | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Pakiet źródłowy | `WasmExamplesWorld.unitypackage` (wymaga ProBuilder, TextMeshPro i najnowszego WASM CCK) |

Świat rejestruje w logu zdarzenia graczy `join`, `leave` i `respawn` oraz udostępnia sieciowy czat tekstowy. Zawiera strefę niszczenia propów, która unosi, obraca i zmniejsza propa przed wywołaniem `Prop.Destroy()`. Są w nim również klon gracza, który renderuje lokalnego gracza podobnie jak lustro, miniaturowy świat (świat w zmienionej skali wewnątrz głównego świata, z kamerą uwzględniającą zmianę skali) i kilka prostych sposobów rejestrowania informacji w logu.

Cztery z siedmiu skryptów w pakiecie wymagają drobnych zmian, aby działać w aktualnym CCK.

### Skrypty w pakiecie [#scripts-in-the-package]

| Skrypt | Stan | Uwagi |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Działa | Pusty komponent skryptu służy jako znacznik, więc zmiany API nie mają na niego wpływu. |
| `NetworkManager.cs` | Do poprawy | Zastąp `sender.Username` metodą `sender.GetUsername()`, która nie wymaga uprawnienia. Tylko `GetUserId()` wymaga `AccessUserIdentity`. |
| `PlayerClone.cs` | Do poprawy | Metody `LocalPlayer.GetPosition()` i `GetRotation()` przeniesiono do `LocalPlayer.CharacterController`. Metoda `GetPlaySpaceScale()` nie uległa zmianie. |
| `PropDestroyer.cs` | Do poprawy | Zastąp `prop.RootTransform` metodą `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | W większości działa | Metoda `System.IO.Path.GetFileNameWithoutExtension(filePath)` operuje tylko na ciągu znaków i poprawnie się kompiluje, ale walidator oznacza `System.IO.Path` jako błąd `CVR0003`. Prosta metoda pomocnicza wykorzystująca `LastIndexOf` pozwala usunąć ten błąd. |
| `SmallWorld.cs` | Działa | Korzysta już z `GetPlaySpaceScale()`. |
| `TextWall.cs` | Do poprawy | Właściwość `player.Username` występuje w czterech miejscach (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). Każde wystąpienie zastąp metodą `player.GetUsername()`. |

### Poprawki wymagane przez aktualny CCK [#required-edits-for-current-cck]

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

Fragment `PlayerClone.cs` pokazuje składnię wywołań, a nazwy zmiennych w pakiecie mogą się różnić. Jeśli skrypt pakuje również wiadomości sieciowe przy użyciu `BufferReaderWriter`, zastosuj zmiany dotyczące buforów z tabeli na początku strony.

### Weryfikacja w walidatorze skryptów [#cross-reference-against-the-sandbox-validator]

Po wklejeniu niezmienionego skryptu `TextWall.cs` do [walidatora skryptów](validator.mdx) kompilacja kończy się błędem `CS1061` ('Player' does not contain a definition for 'Username') przy każdym z czterech wystąpień właściwości. Pojawia się też komunikat informacyjny `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Po poprawkach pozostaje tylko ten komunikat o zdarzeniach.

## Prosta lista dozwolonych użytkowników [#simple-whitelist]

Prosty mechanizm wykorzystuje listę identyfikatorów użytkowników, aby ograniczyć dostęp do obiektu GameObject lub wywołanie funkcji obsługi zdarzenia. Przydaje się na przykład do udostępniania wyposażenia w nagrodę, nakładek administracyjnych i paneli debugowania przeznaczonych wyłącznie dla deweloperów.

### Pierwotny fragment kodu (nieaktualny) [#original-snippet-outdated]

Pierwotnie opublikowany kod korzysta z dawnej właściwości `Player.UserId`, więc nie kompiluje się w aktualnym CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Właściwość zastąpiono metodą `GetUserId()`, która nadal zależy od uprawnienia świata `AccessUserIdentity`. Bez niego gra zwraca identyfikator GUID złożony z samych zer (`00000000-0000-0000-0000-000000000000`) zamiast rzeczywistego identyfikatora użytkownika. Świat musi więc najpierw poprosić o to uprawnienie.

### Poprawiona wersja (aktualny CCK) [#fixed-version-current-cck]

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;
    private bool _checkNextFrame;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

Zamiast pierwotnej właściwości `UserId` kod korzysta z metody `GetUserId()`. Jednokrotne wywołanie `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` pozwala po uzyskaniu zgody odczytać przez `GetUserId()` rzeczywisty identyfikator zamiast identyfikatora GUID z samych zer. Gdy gracz zatwierdzi prośbę o uprawnienie, `OnWorldPermissionsChanged()` planuje sprawdzenie na następną klatkę, ponieważ podczas tego wywołania `GetUserId()` nadal uwzględnia poprzednią decyzję gracza. Jeśli gracz odmówi, skrypt bez dodatkowego komunikatu traktuje go jako osobę spoza listy dozwolonych. Sprawdzenie kończy się od razu, gdy wartość to null, pusty ciąg znaków lub identyfikator z samych zer, bez zaśmiecania logu komunikatami.

### Odczyt wyniku z innego skryptu [#consuming-from-another-script]

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

Właściwość `Whitelist.IsWhitelisted` przechowuje wynik, dzięki czemu inne skrypty mogą go sprawdzać w każdej klatce niewielkim kosztem aż do uzyskania odpowiedzi.

## Wymagane uprawnienia [#permissions-reminder]

Spośród tych przykładów tylko mechanizm listy dozwolonych użytkowników wymaga uprawnienia. Skrypty `NetworkManager` i `TextWall` ze świata Example Gimmicks World wywołują `GetUsername()`, które działa bez dodatkowego uprawnienia. Lista dozwolonych użytkowników korzysta z `GetUserId()`. Ta metoda wymaga `AccessUserIdentity`, bez którego zwraca identyfikator GUID z samych zer, więc świat musi poprosić o ustawienie tej flagi. Strona [Uprawnienia świata](world-permissions.md) opisuje, co widzi gracz, jak działa częściowe przyznawanie uprawnień i jak ponownie przetestować prośbę o uprawnienia.

## Powiązane strony [#related]

Wklej dowolny z powyższych skryptów do [walidatora skryptów](validator.mdx), aby sprawdzić, jakie błędy pojawią się w aktualnym CCK. [Konwencje API](api-conventions.md) wyjaśniają powody zastąpienia właściwości metodami `Get*()`, a [dziennik zmian CCK](changelog/index.md) wskazuje, kiedy zmieniły się poszczególne części API. Strona [Zdarzenia](events.md) opisuje zdarzenia gracza, propa i komunikacji sieciowej użyte w przykładach.
