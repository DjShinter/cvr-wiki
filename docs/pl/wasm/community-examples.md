---
title: Przykłady od społeczności
description: Projekty WASM udostępnione przez twórców CVR, ich możliwości i poprawki potrzebne do kompilacji z aktualnym CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Twórcy udostępnili te projekty WASM w społeczności testerów CVR. Zobacz, co pokazuje każdy z nich i które wywołania trzeba zaktualizować, żeby skompilować skrypty z CCK 4.0.3-Preview.2-WASM. Większość starszych skryptów wymaga tych samych poprawek. Właściwości zastąpiono metodami (zamiast `Player.Username` użyj `GetUsername()`), `BufferReaderWriter` rozdzielono na `BufferWriter` i `BufferReader`, a obsługa ruchu lokalnego gracza trafiła do `LocalPlayer.CharacterController`.

## Zmiany w API do sprawdzenia

| Wcześniej | Teraz |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` lub `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Te same metody w `LocalPlayer.CharacterController` (`SetPosition` przyjmuje flagę `updateGround`) |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` i `Respawn()` nadal należą do `LocalPlayer`.

## GB Emulator

| Pole | Wartość |
| --- | --- |
| Identyfikator świata | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Źródło | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Katalog ROM-ów | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Obsługa | Umieść pliki `.gb` w podanym wyżej katalogu. Naciśnij w grze `Insert`, żeby przejść do następnego wykrytego ROM-u. |

To kompletny emulator Game Boya działający w WASM. Emuluje procesor, renderuje obraz z PPU, obsługuje mapper MBC3 i mapuje przyciski pada. Pokazuje, jak złożony projekt da się uruchomić w tym środowisku.

Emulator wyszukuje ROM-y przez `FileStorage.GetFiles()` i odczytuje je jako zwykłe pliki. Ta operacja jest dostępna tylko w światach i wymaga uprawnienia `FileStorageReadRawFiles`. Emulacja procesora działa w każdej klatce w `Update` i mieści się w budżecie czasu na wywołanie (50 ms dla maszyn wirtualnych światów w aktualnej kompilacji gry). Obraz ekranu LCD trafia do `Texture2D`.

Czas mierzy za pomocą `System.Diagnostics.Stopwatch`. Walidator oznacza przestrzeń nazw `System.Diagnostics` jako zabronioną ze względu na `Process`. Sam `Stopwatch` tylko mierzy czas, więc jeśli korzystasz wyłącznie ze Stopwatch, możesz uznać je za fałszywe ostrzeżenie.

Przed kompilacją sprawdź skrypty pod kątem zmian API z tabeli powyżej. Świat musi poprosić o uprawnienia `FileStorageApiAllowed` i `FileStorageReadRawFiles` i je otrzymać. Nazwa katalogu `Assets/test_UdonProgramSources/` została po wcześniejszym porcie na Udon (VRChat), z którego pochodzą skrypty.

## Optime GBA

Źródło kodu to https://github.com/Exterrata/CVROptimeGBA

Port emulatora Optime GBA zawiera własny katalog `Proxies/` z napisanymi ręcznie `WasmBehaviour`, `ExternallyVisibleAttribute` i warstwami pośrednimi dla typów (`Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop`, `World`). Powstały, zanim CCK dostarczał własne puste implementacje.

Dołączony plik `Proxies/WasmBehaviour.cs` przekazuje zdarzenia z `TriggerScriptEvent` za pomocą refleksji podczas działania. Wymaga więc ustawienia `CCKWasmProjectDescriptor.enableReflection = true`, które znacznie zwiększa rozmiar skompilowanego pliku `.wasm`.

Jeśli przenosisz projekt na aktualny CCK, usuń `Proxies/` i powierz przekazywanie zdarzeń generatorowi kodu źródłowego i pustym implementacjom CCK. Moduł będzie mniejszy, a refleksja może pozostać wyłączona. Zastąp warstwę pośrednią `BufferReadWriter` typami `BufferWriter` i `BufferReader`, a odwołania do właściwości w kodzie emulatora, takie jak `player.Username`, zamień na wywołania metod `Get*()`.

Ta wersja projektu jest starsza i wymaga tych zmian, żeby skompilować się z aktualnym CCK.

## Example Gimmicks World

| Pole | Wartość |
| --- | --- |
| Identyfikator świata | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Pakiet źródłowy | `WasmExamplesWorld.unitypackage` (wymaga ProBuildera, TextMeshPro i najnowszego WASM CCK) |

Świat zapisuje w logu zdarzenia graczy `join`, `leave` i `respawn`, a do tego ma sieciowy czat tekstowy. W strefie niszczenia rekwizyt najpierw się unosi, obraca i kurczy, po czym skrypt wywołuje `Prop.Destroy()`. Znajdziesz tu też klona lokalnego gracza, który działa jak lustro, miniaturowy świat wewnątrz świata z kamerą uwzględniającą zmianę skali i kilka prostych sposobów na zapisywanie informacji w logu.

Cztery z siedmiu skryptów w pakiecie wymagają drobnych poprawek pod aktualny CCK.

### Skrypty w pakiecie

| Skrypt | Stan | Uwagi |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Działa | Pusty komponent służy tylko jako znacznik. |
| `NetworkManager.cs` | Do poprawy | Zamień `sender.Username` na `sender.GetUsername()`. To wywołanie działa bez uprawnień. Tylko `GetUserId()` wymaga `AccessUserIdentity`. |
| `PlayerClone.cs` | Do poprawy | Metody `LocalPlayer.GetPosition()` i `GetRotation()` przeniesiono do `LocalPlayer.CharacterController`. `GetPlaySpaceScale()` działa jak wcześniej. |
| `PropDestroyer.cs` | Do poprawy | Zamień `prop.RootTransform` na `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Działa z ostrzeżeniem | `System.IO.Path.GetFileNameWithoutExtension(filePath)` operuje wyłącznie na ciągu znaków, ale walidator oznacza `System.IO.Path` jako zabroniony. Usuń ostrzeżenie, zastępując to wywołanie prostą metodą pomocniczą opartą na `LastIndexOf`. |
| `SmallWorld.cs` | Działa | Już korzysta z `GetPlaySpaceScale()`. |
| `TextWall.cs` | Do poprawy | `player.Username` występuje w czterech miejscach (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage`, `AddPlayerRespawnedMessage`). W każdym użyj `player.GetUsername()`. |

### Poprawki wymagane w aktualnym CCK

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

Fragment dotyczący `PlayerClone.cs` pokazuje, jak wywołać metody. Nazwy zmiennych w pakiecie mogą się różnić. Jeśli skrypt używa też `BufferReaderWriter` do składania wiadomości sieciowych, wprowadź zmiany dotyczące buforów z tabeli na początku strony.

### Sprawdzenie w walidatorze skryptów

Gdy wkleisz oryginalny `TextWall.cs` do [walidatora skryptów](validator.mdx), zobaczysz komunikat `` `Player.Username` not found `` (cztery wystąpienia), podpowiedź najbliższego dopasowania `GetUsername` i wiersz informacyjny `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Po poprawkach zostaje tylko informacja o zdarzeniach.

## Prosta lista dozwolonych

Taki wzorzec pozwala aktywować obiekt GameObject lub wywołać funkcję tylko dla użytkowników o określonych identyfikatorach. Przydaje się do udostępniania wyposażenia przyznawanego w nagrodę, nakładek administratora czy paneli debugowania widocznych tylko dla deweloperów.

### Oryginalny fragment (nieaktualny)

Opublikowany fragment korzysta ze starej właściwości `Player.UserId`, która nie kompiluje się z aktualnym CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Teraz użyj metody `GetUserId()`. Nadal wymaga ona uprawnienia świata `AccessUserIdentity`. Bez tego uprawnienia gra zwraca GUID złożony z samych zer (`00000000-0000-0000-0000-000000000000`), więc świat musi najpierw o nie poprosić.

### Poprawiona wersja (aktualny CCK)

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
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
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

Dawną właściwość `UserId` zastępuje metoda `GetUserId()`. Wystarczy raz wywołać `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`, by po uzyskaniu zgody `GetUserId()` mogła zwrócić prawdziwy identyfikator. Gdy użytkownik wyrazi zgodę, `OnWorldPermissionsChanged()` ponownie sprawdzi listę. Jeśli użytkownik odmówi, wynik wskaże, że nie ma go na liście, bez dodatkowego komunikatu. Sprawdzenie kończy się od razu bez zaśmiecania logu, jeśli brakuje wartości lub identyfikator jest pusty albo składa się z samych zer.

### Odczyt z innego skryptu

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

`Whitelist.IsWhitelisted` trzyma wynik pierwszego sprawdzenia w pamięci podręcznej, więc inne skrypty mogą go odczytywać bez wywoływania powiązań w każdej klatce.

## Przypomnienie o uprawnieniach

Wśród tych sposobów sprawdzania tożsamości gracza uprawnienia wymaga tylko lista dozwolonych. Skrypty `NetworkManager` i `TextWall` ze świata Example Gimmicks World wywołują `GetUsername()`, które działa bez uprawnień. Lista dozwolonych używa `GetUserId()`, które wymaga `AccessUserIdentity`. Bez niego otrzymasz GUID złożony z samych zer, więc świat musi poprosić o to uprawnienie. Strona [Uprawnienia świata](world-permissions.md) opisuje cały proces, od wysłania prośby po udzielenie zgody.

## Zobacz też

Wklej dowolny z powyższych skryptów do [walidatora skryptów](validator.mdx), żeby zobaczyć, jakie błędy zgłasza z aktualnym CCK. [Konwencje API](api-conventions.md) wyjaśniają, dlaczego właściwości zastąpiono metodami `Get*()`. [Dziennik zmian CCK](changelog/index.md) podaje, kiedy zmieniło się poszczególne API, a [Zdarzenia](events.md) opisują użyte wyżej zdarzenia gracza, rekwizytu i sieciowe.
