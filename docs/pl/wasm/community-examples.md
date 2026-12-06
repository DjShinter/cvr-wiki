---
title: Projekty społeczności
description: Przykładowe projekty WASM udostępnione przez twórców CVR, ich zastosowania i zmiany potrzebne do zbudowania ich w aktualnym CCK.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

Twórcy udostępnili te projekty WASM w społeczności testerów CVR. Opisy projektów pokazują, jak działa każdy przykład i które wywołania trzeba zaktualizować, aby zbudować projekt w obecnej wersji CCK, 4.0.3-Preview.2-WASM. Większość starszych skryptów przestaje działać z tych samych powodów. Zamiast odczytu właściwości stosuje się wywołania metod (na przykład `Player.Username` zastąpiono przez `GetUsername()`), `BufferReaderWriter` rozdzielono na `BufferWriter` i `BufferReader`, a obsługę ruchu lokalnego gracza przeniesiono do `LocalPlayer.CharacterController`.

## Zmiany w API istotne przy migracji [#api-moves-to-check]

| Poprzednie API | Obecne API |
| --- | --- |
| `player.Username`, `player.UserId` | `player.GetUsername()`, `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` lub `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`, `SetVelocity`, `SetImmobilized`, `SignalDiscontinuity` | Te same metody udostępnia `LocalPlayer.CharacterController`, przy czym `SetPosition` przyjmuje flagę `updateGround` |

`LocalPlayer.PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera()` i `Respawn()` pozostają w API `LocalPlayer`.

## GB Emulator [#gb-emulator]

| Pole | Wartość |
| --- | --- |
| Identyfikator świata | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| Kod źródłowy | https://github.com/NotAKidoS/chilloutvr-gameboy |
| Katalog ROM-ów | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| Obsługa | Umieść pliki `.gb` we wskazanym katalogu. Aby przełączyć się na kolejny wykryty ROM, naciśnij w grze `Insert`. |

GB Emulator to kompletny emulator Game Boya działający w środowisku skryptowym WASM. Emuluje procesor, renderuje obraz z PPU, obsługuje mapper MBC3 i odwzorowuje sterowanie padem. Na jego przykładzie widać, jak rozbudowany projekt można uruchomić w tym środowisku.

Emulator wyszukuje ROM-y za pomocą `FileStorage.GetFiles()`, a następnie odczytuje zawartość zwykłych plików, co jest możliwe tylko w światach i wymaga uprawnienia `FileStorageReadRawFiles`. W każdej klatce emuluje procesor w metodzie `Update`, mieszcząc się w budżecie czasu na jedno wywołanie (50 ms dla maszyn wirtualnych światów w aktualnym buildzie gry). Obraz ekranu LCD renderuje do tekstury typu `Texture2D`.

Do pomiaru czasu emulator używa `System.Diagnostics.Stopwatch`. Walidator oznacza przestrzeń nazw `System.Diagnostics` jako zabronioną ze względu na `Process`. Jeśli jedynym użytym typem z tej przestrzeni jest `Stopwatch`, który służy wyłącznie do pomiaru czasu, komunikat można uznać za fałszywe ostrzeżenie.

Przed zbudowaniem projektu porównaj skrypty z zestawieniem zmian API powyżej. Świat musi poprosić o uprawnienia `FileStorageApiAllowed` i `FileStorageReadRawFiles`, a użytkownik musi je przyznać. Nazwa katalogu `Assets/test_UdonProgramSources/` pozostała po wcześniejszym porcie na Udon (VRChat), z którego zaadaptowano skrypty.

## Optime GBA [#optime-gba]

Kod źródłowy jest dostępny pod adresem https://github.com/Exterrata/CVROptimeGBA

Port emulatora Optime GBA ma własny katalog `Proxies/`, w którym znajdują się napisane ręcznie `WasmBehaviour`, `ExternallyVisibleAttribute` i warstwy pośrednie dla typów `Avatar`, `AvatarPoint`, `BufferReadWriter`, `FileStorage`, `LocalPlayer`, `Networking`, `Player`, `Prop` i `World`. Wszystkie powstały, zanim CCK zaczął dostarczać własne deklaracje API.

W dołączonym pliku `Proxies/WasmBehaviour.cs` obsługa `TriggerScriptEvent` przekazuje zdarzenia za pomocą refleksji podczas działania skryptu. Wymaga to ustawienia `CCKWasmProjectDescriptor.enableReflection = true`, które znacznie zwiększa rozmiar skompilowanego pliku `.wasm`.

Przy przenoszeniu projektu na aktualny CCK usuń katalog `Proxies/`, aby przekazywaniem zdarzeń zajęły się generator kodu źródłowego i deklaracje API z CCK. Moduł będzie wtedy mniejszy, a refleksja będzie mogła pozostać wyłączona. Zastąp warstwę pośrednią `BufferReadWriter` typami `BufferWriter` i `BufferReader`, a odwołania do właściwości w kodzie emulatora, takie jak `player.Username`, zamień na wywołania metod `Get*()`.

Ta starsza wersja projektu wymaga opisanych zmian, aby można ją było poprawnie zbudować w aktualnym CCK.

## Example Gimmicks World [#example-gimmicks-world]

| Pole | Wartość |
| --- | --- |
| Identyfikator świata | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| Pakiet źródłowy | `WasmExamplesWorld.unitypackage` (wymaga ProBuildera, TextMeshPro i najnowszej wersji WASM CCK) |

Świat zapisuje w logu zdarzenia graczy `join`, `leave` i `respawn` oraz udostępnia sieciowy czat tekstowy. W strefie niszczenia skrypt unosi propa, obraca go i zmniejsza, po czym wywołuje `Prop.Destroy()`. Klon lokalnego gracza pokazuje jego postać tak jak lustro, a wewnątrz świata działa jego pomniejszona wersja z kamerą, która uwzględnia zmianę skali. Przykład pokazuje również kilka prostych technik zapisywania informacji w logu.

Aby pakiet dało się zbudować w aktualnym CCK, cztery z siedmiu zawartych w nim skryptów wymagają drobnych poprawek.

### Skrypty w pakiecie [#scripts-in-the-package]

| Skrypt | Stan | Uwagi |
| --- | --- | --- |
| `CameraDepthHelper.cs` | Działa | Pusty komponent skryptu pełni funkcję znacznika, więc zmiany API go nie dotyczą. |
| `NetworkManager.cs` | Do poprawy | Zastąp `sender.Username` wywołaniem `sender.GetUsername()`, które działa bez uprawnień. Tylko `GetUserId()` wymaga uprawnienia `AccessUserIdentity`. |
| `PlayerClone.cs` | Do poprawy | Metody `LocalPlayer.GetPosition()` i `GetRotation()` są teraz dostępne w `LocalPlayer.CharacterController`, a `GetPlaySpaceScale()` pozostaje bez zmian. |
| `PropDestroyer.cs` | Do poprawy | Zamiast właściwości `prop.RootTransform` wywołaj metodę `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | Działa z ostrzeżeniem | Metoda `System.IO.Path.GetFileNameWithoutExtension(filePath)` przetwarza wyłącznie ciąg znaków, bez dostępu do systemu plików, ale walidator oznacza `System.IO.Path` jako zabronione API. Aby usunąć ostrzeżenie, zastąp wywołanie krótką metodą pomocniczą korzystającą z `LastIndexOf`. |
| `SmallWorld.cs` | Działa | Skrypt już korzysta z `GetPlaySpaceScale()`. |
| `TextWall.cs` | Do poprawy | Właściwość `player.Username` występuje w czterech miejscach (`AddGlobalUserText`, `AddPlayerJoinedMessage`, `AddPlayerLeftMessage` i `AddPlayerRespawnedMessage`). W każdym z nich zastąp odczyt właściwości wywołaniem `player.GetUsername()`. |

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

Fragment dotyczący `PlayerClone.cs` pokazuje sposób wywołania metod. W pakiecie nazwy zmiennych mogą być inne. Jeśli skrypt pakuje też dane wiadomości sieciowych za pomocą `BufferReaderWriter`, zastosuj zmiany dotyczące buforów opisane w tabeli na początku strony.

### Weryfikacja w walidatorze skryptów [#cross-reference-against-the-sandbox-validator]

Po wklejeniu niezmienionego skryptu `TextWall.cs` do [walidatora skryptów](validator.mdx) pojawia się komunikat `` `Player.Username` not found `` dla czterech wystąpień właściwości. Walidator podpowiada `GetUsername` jako najbliższe dopasowanie i wyświetla wpis informacyjny `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. Po wprowadzeniu poprawek walidator wyświetla tylko informację o zdarzeniach.

## Prosta lista dozwolonych użytkowników [#simple-whitelist]

Lista identyfikatorów użytkowników może decydować o tym, czy skrypt aktywuje obiekt GameObject lub wywoła funkcję obsługi zdarzenia. Taki mechanizm sprawdza się przy wyposażeniu przyznawanym w nagrodę, nakładkach administratora i panelach debugowania widocznych wyłącznie dla deweloperów.

### Oryginalny fragment kodu (nieaktualny) [#original-snippet-outdated]

Opublikowany fragment korzysta z dawnej właściwości `Player.UserId`, dlatego nie przechodzi kompilacji w aktualnym CCK.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

Właściwość zastąpiła metoda `GetUserId()`, która nadal wymaga uprawnienia świata `AccessUserIdentity`. Bez niego gra zwraca identyfikator GUID złożony z samych zer (`00000000-0000-0000-0000-000000000000`) zamiast identyfikatora użytkownika, więc świat musi najpierw poprosić o uprawnienie.

### Wersja poprawiona dla aktualnego CCK [#fixed-version-current-cck]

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

W poprawionym fragmencie dawną właściwość `UserId` zastępuje metoda `GetUserId()`. Wystarczy raz wywołać `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })`, aby po uzyskaniu zgody `GetUserId()` zwracała właściwy identyfikator zamiast identyfikatora z samych zer. Gdy użytkownik zaakceptuje prośbę, `OnWorldPermissionsChanged()` ponownie sprawdza listę. Jeśli użytkownik odmówi, skrypt bez dodatkowego komunikatu traktuje go jako osobę spoza listy. W przypadku braku wartości, pustego ciągu albo identyfikatora z samych zer sprawdzenie kończy się przed porównaniem identyfikatorów i nie generuje zbędnych wpisów w logu.

### Odczyt wyniku z innego skryptu [#consuming-from-another-script]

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

Właściwość `Whitelist.IsWhitelisted` przechowuje wynik pierwszego sprawdzenia, więc inne skrypty mogą go odczytywać bez wywoływania powiązań w każdej klatce.

## Uprawnienia do odczytu danych gracza [#permissions-reminder]

Spośród pokazanych tu sposobów odczytu danych gracza uprawnienia wymaga tylko mechanizm listy dozwolonych użytkowników. Skrypty `NetworkManager` i `TextWall` ze świata Example Gimmicks World wywołują `GetUsername()`, które działa bez dodatkowego uprawnienia. Lista dozwolonych użytkowników korzysta z `GetUserId()`, a ta metoda bez `AccessUserIdentity` zwraca identyfikator GUID złożony z samych zer. Świat musi więc poprosić o to uprawnienie. Strona [Uprawnienia świata](world-permissions.md) opisuje cały proces od wysłania prośby po przyznanie uprawnienia.

## Powiązane strony [#related]

Wklej dowolny z omawianych skryptów do [walidatora skryptów](validator.mdx), aby sprawdzić, jakie błędy zgłasza dla aktualnego CCK. [Konwencje API](api-conventions.md) wyjaśniają, dlaczego właściwości zastąpiono metodami `Get*()`, a [dziennik zmian CCK](changelog/index.md) wskazuje, w której wersji zmieniło się poszczególne API. Strona [Zdarzenia](events.md) opisuje użyte w przykładach zdarzenia gracza, propa i komunikacji sieciowej.
