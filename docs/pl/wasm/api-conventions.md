---
title: Konwencje API WASM
description: Budowa API WASM w ChilloutVR, metody Get i Set w typach CVR, właściwości typów Unity, importowane przestrzenie nazw, kopie list i przeniesione elementy API.
tags: [wasm, api, conventions]
sourceHash: "2fd8e211de19"
---

Typy CVR w API WASM korzystają z metod `Get` i `Set`, a typy Unity zachowują właściwości znane z Unity. Strona opisuje te konwencje, potrzebne przestrzenie nazw, zachowania różniące się od zwykłego kodu Unity oraz nazwy zmienione w ostatnich wydaniach CCK. API nadal się zmienia w trakcie zamkniętych testów, więc warto tu zajrzeć, gdy wcześniej działające wywołanie przestaje przechodzić kompilację.

## Metody w typach CVR [#methods-on-cvr-types]

Niemal wszystkie składowe typów CVR (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` i pozostałych) zwracające dane gry są metodami. Dzięki temu w kodzie wyraźnie widać, że każde wywołanie pobiera odpowiedź z gry. Odczytaj wartość raz na klatkę i zachowaj ją w zmiennej lokalnej, zamiast wielokrotnie wywoływać tę samą metodę odczytu w pętli.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

Przykład działa w skryptach światów i propów. W skrypcie avatara `GetUsername()` i `root.position` zgłaszają wyjątki (patrz [Skrypty avatarów](permissions.md#avatar-scripts)).

Zachowano kilka właściwości. `LocalPlayer.PlayerObject` i `Networking.Ping` pobierają dane z gry przy każdym odczycie. Typ `Portal` nadal udostępnia właściwości `Spawner`, `RootObject` i `RootTransform` obok metod `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` i `IsAnchored()`. Typ `World` zawiera metodę `World.GetCurrentWorld()` oraz właściwości `Name` i `ContentId`, ale w obecnym buildzie gry wszystkie trzy zawodzą w skryptach świata. Gra zgłasza `NotImplementedException`, który dociera do skryptu jako `WasmRemoteException` z komunikatem `The method or operation is not implemented.`

## Właściwości typów Unity [#properties-on-unity-types]

Typy Unity z powiązaniami API zachowują swoje właściwości i metody, takie jak `transform.position`, `rigidbody.mass`, `light.color`, `text.text` w komponencie `TextMeshProUGUI`. Każdy dostęp nadal wymaga wywołania gry, a metody zapisu działają tylko na obiektach w zawartości, do której należy skrypt (patrz [Dostęp skryptu do obiektów](permissions.md#reading-and-changing)). Nie wszystkie składowe Unity mają powiązania. Przed użyciem składowej sprawdź [Dokumentację typów](/wasm/api/types/).

Typy wartościowe, takie jak `Vector3`, `Quaternion`, `Color`, `Matrix4x4` i `Mathf`, działają w całości wewnątrz modułu, więc obliczenia na nich nie wymagają wywołań gry.

## Importowane przestrzenie nazw [#namespaces-to-import]

Każdy skrypt zacznij od `using CVR;` i `using WasmScripting;`, a typów API używaj bez przedrostka przestrzeni nazw. Niektóre typy, na przykład `Networking` i `SendType`, należą do innych przestrzeni nazw w edytorze Unity niż w module. W pełni kwalifikowana nazwa działająca w jednym środowisku może więc powodować błąd kompilacji w drugim.

| Typ | Zastosowanie |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` oraz odpowiednik z `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` i delegat `OnReceiveMessage`. W obecnym buildzie gry `GetServerStartTime()` zwraca 0, więc `GetServerUptime()` zwraca po prostu bieżący czas uniksowy w milisekundach, a `GetInstanceOwner()` nie zwraca rzeczywistego gracza. Patrz [Komunikacja sieciowa](networking.md). |
| `BufferWriter`, `BufferReader` | Pakowanie i rozpakowywanie wiadomości sieciowych. Patrz [BufferReader i BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Tylko w skryptach świata, za zgodą gracza. Patrz [Przechowywanie plików](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` i `CurrentPermissions`. Tylko w skryptach świata. Patrz [Uprawnienia świata](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Tylko w skryptach świata. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)` i `GetObjectContext()`, która zwraca typ zawartości, dla którego zbudowano moduł, bez wywoływania gry. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Ruch, grawitacja, skoki, teleportacja i prędkość lokalnego gracza. Patrz [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Sygnały sterowania lokalnego gracza oraz ich nadpisywanie w światach. Patrz [Sterowanie w CVR](api/cvr-input.md). |

Typ `Avatar` istnieje zarówno jako `CVR.Avatar`, jak i `UnityEngine.Avatar`. Po zaimportowaniu obu przestrzeni nazw samo `Avatar` powoduje błąd kompilacji (`CS0104`). Dodaj `using Avatar = CVR.Avatar;`, jak w powyższym przykładzie.

## Kopie list i tablic [#lists-and-arrays-are-copies]

Składowa z powiązaniem API zwracająca listę lub tablicę, na przykład `Dropdown.options`, `Mesh.vertices` lub `Renderer.materials`, za każdym razem przekazuje skryptowi nową kopię. Modyfikacja tej kopii, na przykład przez `dropdown.options.Add(...)` lub `mesh.vertices[0] = ...`, nie zmienia niczego w grze. Odczytaj wartość do zmiennej, zmodyfikuj ją i przypisz z powrotem (`renderer.materials = mats;`) albo użyj metody danego typu przeznaczonej do zmiany (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Obiekty wewnątrz takiej listy działają inaczej. Element taki jak `Dropdown.OptionData` jest referencją do rzeczywistego obiektu, więc można go modyfikować bezpośrednio.

## Wywołania bez efektu [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` i `Debug.DrawRay` przechodzą kompilację, ale niczego nie rysują. Wywołania dostępne tylko w światach przechodzą kompilację w skryptach propów i avatarów, gdzie zwracają wartości domyślne (patrz [Działanie skryptów](architecture.md#what-only-world-scripts-can-call)). Niektóre składowe zadeklarowano w module WASM CCK, ale gra nie udostępnia ich powiązań. Dotyczy to na przykład wszystkich składowych `CVR.CVRClone`. Ich listę zawiera strona [Niedostępne API](api/not-exposed.md).

## Przeniesione elementy API [#names-that-have-moved]

Usunięto `BufferReaderWriter`. Do zapisu służy teraz `BufferWriter`, a do odczytu `BufferReader`. Metody `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` i pozostałe wywołania dotyczące ruchu przeniesiono do `LocalPlayer.CharacterController`. Dane gracza dostępne dawniej przez właściwości, na przykład `player.Username`, są teraz dostępne przez metody takie jak `player.GetUsername()`.

Odczyt nazwy użytkownika nie wymaga uprawnień. Tylko `GetUserId()` zależy od uprawnienia świata `AccessUserIdentity` i w razie jego braku zwraca identyfikator złożony z samych zer.

Gdy wcześniej działające wywołanie przestaje przechodzić kompilację z błędem takim jak `error CS1061: 'Player' does not contain a definition for 'Username'`, najpierw poszukaj metody o odpowiadającej nazwie (`GetUsername()`), a następnie sprawdź stronę typu w [Dokumentacji typów](/wasm/api/types/) lub wklej skrypt do [Walidatora skryptów](validator.mdx), który wyświetla istniejące składowe i sugeruje najbardziej zbliżoną nazwę.

## Powiązane strony [#related]

[API CVR](api/cvr-bindings.md) zawiera wszystkie wywołania CVR i zasady ich działania, [Pisanie skryptów](authoring.md) opisuje reguły dotyczące klas skryptów, a [Dostęp skryptu do obiektów](permissions.md) wyjaśnia przyczyny wyjątków przy wywołaniach.
