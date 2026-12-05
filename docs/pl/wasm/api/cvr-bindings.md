---
title: Funkcje hosta CVR
description: Wszystkie importy modułu WASM CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), ich dostępność w linkerach i sprawdzanie dostępu.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

Wszystkie funkcje specyficzne dla CVR wywołujesz w skrypcie przez moduł importu `CVR`. Dotyczy to zarówno obsługi graczy i rekwizytów, jak i komunikacji sieciowej oraz przechowywania plików. Moduł zawiera 226 ręcznie napisanych funkcji hosta o nazwach takich jak `Player_fn_GetUserId_1`. Powiązania World, WorldSettings, WorldPermissions i FileStorage są dostępne tylko dla skryptów światów. Pozostałe są dostępne dla światów, rekwizytów i awatarów. Większość getterów pomija `CheckAccess`, a metody zmieniające stan sprawdzają właściciela i zakres dostępu.

Poniższe tabele dotyczą CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86) i kompilacji gry z gałęzi public-scripting z 2026-11-28 (kompilacja 27001621). Moduł CCK importuje wszystkie 226 funkcji gry pod tymi samymi nazwami. Deklaruje też 12 importów `CVRClone_*`, których gra nie definiuje. Kod używający `CVR.CVRClone` się kompiluje, ale dla każdego rodzaju skryptu dostępna jest tylko pusta implementacja (zobacz [Niedostępne API](not-exposed.md#in-the-module-but-not-callable)).

## Zapis w tabelach

Wszystkie importy znajdują się w module `CVR` i mają nazwy w formacie `<Type>_fn_<Method>_<n>` albo `<Type>_get_<Property>_<n>` (zobacz [Dokumentacja API](index.md#import-naming)).

Kolumna „API C#” podaje składową, której używasz w kodzie. Pochodzi ona z deklaracji CCK w przestrzeniach nazw `CVR` i `WasmScripting` (`Assembly-CSharp.dll`). Kolumny „Właściciel” i „Zakres” podają maski przekazywane do `CheckAccess(owner, scope, targetScope)`. Oznaczenie `none` wskazuje, że funkcja pomija wywołanie `CheckAccess`. Gdy maska zakresu jest sprawdzana dla uchwytu przekazanego jako argument, komórka podaje ten argument, na przykład `Self (target)`. Pod nagłówkami oznaczenie „oba” wskazuje linker świata i linker rekwizytów (dla rekwizytów i awatarów), a „świata” oznacza dostępność tylko dla skryptów światów. Gdy skrypt rekwizytu lub awatara wywoła import zarezerwowany dla świata, pusta implementacja zwróci wartość domyślną.

Każda funkcja zgłasza też wyjątek `InvalidOperationException`, jeśli wywołasz ją poza głównym wątkiem Unity.

Pamiętaj o ograniczeniu skryptów awatarów opisanym na stronie [Dokumentacja API](index.md#world-linker-versus-prop-linker). W tej kompilacji gry kontekst właściciela skryptu awatara ma wartość `None`. W takim skrypcie każda funkcja z maską właściciela zgłasza `WasmAccessDeniedException`, nawet z maską `Any`. Działają tylko funkcje oznaczone jako `none`.

## Player

Dostępne w obu linkerach. Typ C# `CVR.Player`.

| Import | API C# | Właściciel | Zakres | Uwagi |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Uwzględnia lokalnego gracza |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Zwraca `Guid.Empty`, jeśli świat nie ma przyznanego uprawnienia `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Działa niezależnie od uprawnień świata |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | Identyfikator sieciowy typu `short` używany do adresowania wiadomości |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Zwraca `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Zwraca `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Zgłasza wyjątek `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Zgłasza wyjątek `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Zwraca `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Zwraca `CVR.Prop[]` |

Do przesuwania lokalnego gracza użyj [LocalPlayer.CharacterController](character-controller.md), na przykład metod `TeleportTo` lub `SetPosition`. Wymienione wyżej funkcje `SetOrigin*` zgłaszają wyjątek.

## LocalPlayer

Dostępne w obu linkerach. Typ C# `CVR.LocalPlayer`. Za ruch i fizykę lokalnego gracza odpowiada zagnieżdżona klasa `LocalPlayer.CharacterController`, którą opisuje strona [LocalPlayer.CharacterController](character-controller.md).

| Import | API C# | Właściciel | Zakres | Uwagi |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | Uchwyt `Player` lokalnego gracza |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Ukrywa głowę lokalnego awatara w widoku z tej kamery. Kamera musi należeć do twojej zawartości |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Jeśli przenosisz starszy skrypt, zwróć uwagę na metody `LocalPlayer.SetPosition` / `SetVelocity` / `SetRotation` / `SetImmobilized` / `IgnoreCollision`. Usunięto je z `LocalPlayer`, a ich odpowiedniki znajdziesz w `LocalPlayer.CharacterController`.

## Avatar

Dostępne w obu linkerach. Typ C# `CVR.Avatar`.

| Import | API C# | Właściciel | Zakres | Uwagi |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Awatar, na którym działa skrypt. Poza awatarem zwraca `null` |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Skrypt świata lub rekwizytu może zmienić to ustawienie na dowolnym awatarze |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Dostępne w obu linkerach. Typ C# `CVR.AvatarPoint`, zwracany przez `Player.GetViewPoint()` i `GetVoicePoint()`. Wszystkie te funkcje pomijają `CheckAccess`.

| Import | API C# |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (układ współrzędnych świata) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (układ współrzędnych świata) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

Moduł CCK deklaruje poniższe sygnatury.

| API C# | Zwracana wartość | Co zwraca gra |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Transformacja odniesienia albo `null`, jeśli awatar jej nie ma (zobacz niżej) |
| `Vector3 GetPointPosition()` | pozycja w układzie świata | Pozycja transformacji odniesienia, a gdy jej nie ma, pozycja punktu zastępczego |
| `Vector3 GetLocalPointPosition()` | pozycja lokalna | Względem kości głowy (punkt widoku) lub kości nadrzędnej punktu emisji głosu |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Pozycja punktu pomniejszona o pozycję głównego obiektu awatara |
| `Quaternion GetPointRotation()` | obrót w układzie świata | |
| `Quaternion GetLocalPointRotation()` | obrót lokalny | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Obrót punktu względem obrotu głównego obiektu awatara |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | kierunki w układzie świata | Osie transformacji odniesienia, a gdy jej nie ma, osie punktu zastępczego |

Punkty tworzą `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` i `AvatarHeadPoint` w `Assembly-CSharp.dll`. Po załadowaniu awatara gra tworzy transformację odniesienia punktu widoku i podpina ją pod kość głowy awatara. W przypadku punktu emisji głosu używa kości wybranej w polu Voice Parent awatara. Umieszcza transformację w pozycji punktu widoku lub punktu emisji głosu i obraca ją tak, żeby jej oś do przodu była zgodna z kierunkiem, w którym awatar jest zwrócony w spoczynku. Punkt widoku porusza się i obraca wraz z kością głowy, także wtedy, gdy kość pochyla się w górę lub w dół. Jeśli kierunek celowania ma dokładnie odpowiadać celownikowi, użyj `Camera.main` (zobacz [Kamery CVR](cvr-camera.md#the-players-view-cameramain)).

Jeśli awatar nie jest humanoidalny albo punkt ma flagę ukrycia (w bieżącej kompilacji gry nic jej nie ustawia), każdy getter używa punktu zastępczego 1,6 m nad obiektem gracza. Punkt ma obrót tego obiektu, więc jego oś do przodu pozostaje pozioma. Transformacja odniesienia i transformacja zastępcza należą do obiektów oznaczonych tagiem `ABI_INTERNAL_OBJECT`. Ich uchwyty mają zakres `ExternalContent`, który pozwala odczytywać transformacje bez możliwości ich przesuwania.

## Prop

Dostępne w obu linkerach. Typ C# `CVR.Prop` opakowuje `CVRSpawnable`.

| Import | API C# | Właściciel | Zakres | Uwagi |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Rekwizyt, na którym działa skrypt. Poza rekwizytem zwraca `null` |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Wywołuje `CVRSpawnable.Delete()`. Działa w skryptach światów i w skrypcie rekwizytu na kliencie gracza, który go przywołał |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

„Any (target)” nadal odrzuca uchwyt o zakresie `None` (zasób typu prefab).

## Portal

Dostępne w obu linkerach. Typ C# `CVR.Portal`.

| Import | API C# | Właściciel | Zakres | Uwagi |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Gra pomija wywołanie, jeśli portal nie jest już ważny |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking

Dostępne w obu linkerach. Typ C# `WasmScripting.Networking`. Wszystkie te funkcje pomijają `CheckAccess`. Działanie wiadomości i ich limity opisano na stronie [Komunikacja sieciowa](../networking.md).

| Import | API C# | Uwagi |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` lub `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Host otrzymuje `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Lokalną kopię wiadomości obsługuje gość. Host nigdy nie dodaje wiadomości dla lokalnego klienta do kolejki |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Zwraca prawdę, jeśli kolejka przekroczyłaby 262144 bajtów albo pojedyncza wiadomość wraz z 15 bajtami nagłówków przekracza limit partii wynoszący 8128 bajtów |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Bieżące użycie chwilowego limitu wysyłania podzielone przez 32768. Wynik może przekroczyć 1 |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | W bieżącej kompilacji gry to tymczasowa implementacja. Zwraca surowy uchwyt `0`, więc gość dostaje obiekt opakowujący `Player`, który nie odpowiada żadnemu graczowi, a `GetInstanceOwner() == LocalPlayer.PlayerObject` nigdy nie jest prawdą. Wybierz gracza o najniższym identyfikatorze sieciowym według wzorca ze strony [Komunikacja sieciowa](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | W milisekundach |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Zwraca `0` w tej kompilacji gry |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Bieżący czas uniksowy w milisekundach pomniejszony o czas uruchomienia serwera. W tej kompilacji daje po prostu bieżący czas uniksowy |

Przychodzące wiadomości trafiają do eksportu gościa `CVR_Networking_OnReceiveMessage`. W skrypcie obsługujesz je przez delegat `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

Dostępne w obu linkerach. Typ C# `WasmScripting.WasmUtils`. Funkcje `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` i `WasmUtils_fn_CrashVM_1` nie mają publicznych deklaracji CCK w `CVR.CCK.Wasm`. Wywołuje je wewnętrznie moduł WASM z CCK. Twój kod nie wywołuje ich bezpośrednio. Po stronie hosta funkcje te są rozdzielone między `WasmScripting.UtilBindings` i `WasmScripting.WasmUtilsBindings`.

| Import | API C# | Właściciel | Zakres | Uwagi |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Zakres uchwytu widziany przez hosta |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Kontekst właściciela tej maszyny wirtualnej |
| `WasmUtils_fn_IsDestroyed_1` | środowisko uruchomieniowe | none | none | Zwraca prawdę, jeśli opakowany obiekt już nie istnieje. W edytorze `ProxyExtensions.IsDestroyed()` wykonuje to samo sprawdzenie w C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | środowisko uruchomieniowe | Any | Self (GameObject) | Dodaje `WasmRuntimeBehaviour` i wywołuje `LateInitialize` z jego identyfikatorem |
| `WasmUtils_fn_CrashVM_1` | środowisko uruchomieniowe | none | none | Oznacza maszynę wirtualną jako uszkodzoną i zgłasza wyjątek |

`WasmUtils.GetObjectContext()` działa w całości po stronie gościa i nie potrzebuje importu hosta.

## World

Dostępne w linkerze świata. Typ C# `CVR.World`.

| Import | API C# | Uwagi |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | W tej kompilacji gry zgłasza wyjątek `NotImplementedException` |
| `World_get_Name_1` | `Name` | Zgłasza wyjątek `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Zgłasza wyjątek `NotImplementedException` |

## WorldSettings

Dostępne w linkerze świata. Typ C# `CVR.WorldSettings`. Zobacz [Ustawienia świata](world-settings.md).

| Import | API C# | Właściciel | Zakres | Wywołuje |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

Dostępne w linkerze świata. Typ C# `WasmScripting.WorldPermissions`. Powiązanie hosta to `WasmScripting.WorldPermissionsBindings` zarówno w CCK, jak i w grze. Zobacz [Uprawnienia świata](../world-permissions.md).

| Import | API C# | Właściciel | Zakres | Uwagi |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Odczytuje zestaw wymaganych uprawnień z pamięci gościa i może wyświetlić prośbę o ich przyznanie |

Zestaw przyznanych uprawnień wraca przez eksport gościa `CVR_WorldPermissions_OnWorldPermissionsChanged`. Odczytasz go z `WorldPermissions.CurrentPermissions`.

## FileStorage

Dostępne w linkerze świata. Typ C# `WasmScripting.FileStorage`. Każda funkcja sprawdza dostęp z parametrami `(Any, Any)`. Następnie `FileStorageManager` zgłasza wyjątek, jeśli świat nie ma uprawnienia `FileStorageApiAllowed`. Zobacz [Przechowywanie plików](../file-storage.md).

| Import | API C# |
| --- | --- |
| `FileStorage_fn_ReadFile_1` | `ReadFile(string)` |
| `FileStorage_fn_ReadFile_2` | `ReadFile(string, int offset, int length)` |
| `FileStorage_fn_WriteFile_1` | `WriteFile(string, Span<byte>)` |
| `FileStorage_fn_WriteFile_2` | `WriteFile(string, Span<byte>, int offset)` |
| `FileStorage_fn_DeleteFile_1` | `DeleteFile(string)` |
| `FileStorage_fn_RenameFile_1` | `RenameFile(string, string)` |
| `FileStorage_fn_FileExists_1` | `FileExists(string)` |
| `FileStorage_fn_GetFiles_1` | `GetFiles()` |
| `FileStorage_fn_GetFileSize_1` | `GetFileSize(string)` |
| `FileStorage_fn_GetTotalSize_1` | `GetTotalSize()` |
| `FileStorage_fn_GetTotalCapacity_1` | `GetTotalCapacity()` |

## API poza modułem CVR

Kilka interfejsów API związanych z CVR działa poza tym modułem. `CVR.CVRInput` obywa się bez funkcji hosta, bo odczytuje strukturę zapisywaną przez hosta w pamięci gościa (zobacz [Sterowanie w CVR](cvr-input.md)). `CVR.CVRCamera` ma puste implementacje w CCK. W tej kompilacji brakuje dla nich funkcji hosta (zobacz [Kamery CVR](cvr-camera.md)). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` i `GameObject.GetComponent*` / `AddComponent` mają ręcznie napisane powiązania w module importu `UnityEngine`. Zaimplementowano je w przestrzeni nazw `WasmScripting.Bindings.Manual` w `Assembly-CSharp.dll` (zobacz [Zakres powiązań](bindings-surface.mdx)).

## Źródło

| Kod | Rola |
| --- | --- |
| Przestrzeń nazw `WasmScripting` w `Assembly-CSharp.dll` | Wersje powiązań hosta w CCK. |
| Puste implementacje CCK w przestrzeniach nazw `CVR` i `WasmScripting` (`Assembly-CSharp.dll`) | API C#, względem którego kompilujesz skrypt. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Wersje powiązań w grze. |
| `BindingManager` | Przydział grup powiązań poszczególnym linkerom. |
| `WasmNetworkManager` | Kolejka i limity komunikacji sieciowej. |

## Zobacz też

[Dokumentacja API](index.md) opisuje podział na linkery i zasady sprawdzania dostępu. Zobacz też [LocalPlayer.CharacterController](character-controller.md) i [Uprawnienia i kontrola dostępu](../permissions.md).
