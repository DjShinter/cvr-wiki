---
title: Funkcje hosta CVR
description: Wykaz importów modułu WASM CVR (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage) z informacją o dostępności w linkerach i zasadach sprawdzania dostępu.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

Skrypty korzystają z funkcji charakterystycznych dla ChilloutVR przez moduł importu `CVR`, który obejmuje między innymi obsługę graczy i propów, komunikację sieciową oraz przechowywanie plików. Zawiera 226 ręcznie napisanych funkcji hosta o nazwach takich jak `Player_fn_GetUserId_1`. Z powiązań World, WorldSettings, WorldPermissions i FileStorage mogą korzystać wyłącznie skrypty światów, a z pozostałych również skrypty propów i avatarów. Większość metod odczytu pomija `CheckAccess`, natomiast metody zmieniające stan sprawdzają właściciela i zakres dostępu.

Poniższe zestawienie dotyczy CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86) oraz buildu gry (public-scripting 2026-12-08, build 27217775, stabilne wydanie 2026.4.0 z obsługą skryptów). Moduł CCK importuje wszystkie 226 funkcji pod nazwami z gry. Deklaruje również 12 importów `CVRClone_*`, których gra nie definiuje. Kod odwołujący się do `CVR.CVRClone` można skompilować, a w każdym rodzaju skryptu dostępna jest dla niego tylko pusta implementacja (zobacz [Niedostępne API](not-exposed.md#in-the-module-but-not-callable)).

## Nazwy importów i oznaczenia w tabelach [#conventions]

Wszystkie importy należą do modułu `CVR`, a ich nazwy mają postać `<Type>_fn_<Method>_<n>` lub `<Type>_get_<Property>_<n>` (zobacz [Dokumentacja API](index.md#import-naming)).

Kolumna „API C#” wskazuje składową dostępną w kodzie skryptu dzięki deklaracjom CCK w przestrzeniach nazw `CVR` i `WasmScripting` (`Assembly-CSharp.dll`). Kolumny „Właściciel” i „Zakres dostępu” zawierają maski przekazywane do `CheckAccess(owner, scope, targetScope)`, a oznaczenie `none` wskazuje, że funkcja pomija wywołanie `CheckAccess`. Jeśli sprawdzenie maski zakresu dotyczy uchwytu przekazanego w argumencie, nazwa argumentu pojawia się w tej samej komórce, na przykład `Self (target)`. Pod każdym nagłówkiem podano dostępność w obu linkerach (linkerze świata i linkerze propów, który obsługuje propy i avatary) albo tylko w linkerze świata. Import zarezerwowany dla świata zwraca w skrypcie propa lub avatara wartość domyślną z pustej implementacji.

Wywołanie którejkolwiek z tych funkcji poza głównym wątkiem Unity powoduje zgłoszenie wyjątku `InvalidOperationException`.

W całym zestawieniu obowiązuje ograniczenie skryptów avatarów opisane na stronie [Dokumentacja API](index.md#world-linker-versus-prop-linker). W tym buildzie gry kontekst właściciela skryptu avatara ma wartość `None`, dlatego każda funkcja sprawdzająca maskę właściciela zgłasza w takim skrypcie wyjątek `WasmAccessDeniedException`, nawet gdy maska ma wartość `Any`. W skryptach avatarów działają wyłącznie funkcje oznaczone jako `none`.

## Player [#player]

Oba linkery udostępniają funkcje typu C# `CVR.Player`.

| Import | API C# | Właściciel | Zakres dostępu | Uwagi |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Zwraca także lokalnego gracza |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Zwraca `Guid.Empty`, jeśli światu nie przyznano uprawnienia `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Działa niezależnie od uprawnień świata |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | Identyfikator sieciowy typu `short`, który służy do wskazania adresata wiadomości |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Punkt widoku jako `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Punkt emisji głosu jako `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Zgłasza wyjątek `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Zgłasza wyjątek `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Zwraca `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Zwraca `CVR.Prop[]` |

Do zmiany pozycji lokalnego gracza użyj metod klasy [LocalPlayer.CharacterController](character-controller.md), na przykład `TeleportTo` lub `SetPosition`, ponieważ wymienione w tabeli funkcje `SetOrigin*` zgłaszają wyjątek.

## LocalPlayer [#localplayer]

Oba linkery udostępniają funkcje typu C# `CVR.LocalPlayer`. Za ruch i fizykę lokalnego gracza odpowiada zagnieżdżona klasa `LocalPlayer.CharacterController`, opisana osobno na stronie [LocalPlayer.CharacterController](character-controller.md).

| Import | API C# | Właściciel | Zakres dostępu | Uwagi |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | Uchwyt typu `Player` wskazujący lokalnego gracza |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Ukrywa głowę lokalnego avatara w obrazie z podanej kamery, która musi należeć do tej samej zawartości co skrypt |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Przy przenoszeniu starszych skryptów trzeba zaktualizować wywołania metod takich jak `LocalPlayer.SetPosition` / `SetVelocity` / `SetRotation` / `SetImmobilized` / `IgnoreCollision`, ponieważ metody te usunięto z `LocalPlayer`. Ich odpowiedniki udostępnia kontroler ruchu `LocalPlayer.CharacterController`.

## Avatar [#avatar]

Oba linkery udostępniają funkcje typu C# `CVR.Avatar`.

| Import | API C# | Właściciel | Zakres dostępu | Uwagi |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Zwraca avatara, do którego należy skrypt, lub `null`, jeśli skrypt działa poza avatarem |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Zakres dostępu nie ogranicza tej operacji, więc skrypt świata lub propa może ustawić wykluczone warstwy kolizji dowolnego avatara |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint [#avatarpoint]

Oba linkery udostępniają funkcje typu C# `CVR.AvatarPoint`. Obiekty tego typu zwracają metody `Player.GetViewPoint()` i `GetVoicePoint()`. Żadna z funkcji punktu avatara nie wywołuje `CheckAccess`.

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

Poniższe sygnatury pochodzą z deklaracji modułu CCK.

| API C# | Typ lub układ wyniku | Wartość zwracana przez grę |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Transformacja odniesienia lub `null`, jeśli avatar nie ma takiej transformacji (zobacz opis pod tabelą) |
| `Vector3 GetPointPosition()` | pozycja w układzie współrzędnych świata | Pozycja transformacji odniesienia lub punktu zastępczego, jeśli transformacja odniesienia jest niedostępna |
| `Vector3 GetLocalPointPosition()` | pozycja lokalna | Pozycja względem kości głowy dla punktu widoku lub względem kości nadrzędnej dla punktu emisji głosu |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Pozycja punktu po odjęciu pozycji obiektu głównego avatara |
| `Quaternion GetPointRotation()` | obrót w układzie współrzędnych świata | |
| `Quaternion GetLocalPointRotation()` | obrót lokalny | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Obrót punktu względem obrotu obiektu głównego avatara |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | kierunki w układzie współrzędnych świata | Kierunki osi transformacji odniesienia lub punktu zastępczego, jeśli transformacja odniesienia jest niedostępna |

Punkty tworzą `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` i `AvatarHeadPoint` z biblioteki `Assembly-CSharp.dll`. Przy wczytywaniu avatara gra tworzy transformację odniesienia punktu widoku jako element podrzędny kości głowy, a dla punktu emisji głosu używa kości wskazanej w polu Voice Parent avatara. Gra umieszcza transformację w pozycji odpowiedniego punktu i obraca ją tak, by jej oś skierowana do przodu pokrywała się z kierunkiem, w którym avatar jest zwrócony w spoczynku. Punkt widoku przemieszcza się więc i obraca wraz z kością głowy, przejmując również jej pochylenie. Punkt ten śledzi kość głowy niezależnie od kamery, więc jeśli kierunek celowania ma się dokładnie pokrywać z celownikiem, użyj `Camera.main` (zobacz [Kamery CVR](cvr-camera.md#the-players-view-cameramain)).

Jeśli avatar nie jest humanoidalny lub punkt oznaczono jako ukryty (w bieżącym buildzie gra nie ustawia tej flagi), każda metoda odczytu korzysta z punktu zastępczego położonego 1,6 m nad obiektem gracza. Punkt zastępczy przejmuje obrót obiektu gracza, więc jego wektor skierowany do przodu pozostaje poziomy. Transformacje odniesienia i punktu zastępczego należą do obiektów GameObject z tagiem `ABI_INTERNAL_OBJECT`, a zakres ich uchwytów, `ExternalContent`, pozwala odczytać transformacje bez możliwości ich przesunięcia.

## Prop [#prop]

Oba linkery udostępniają funkcje typu C# `CVR.Prop`, który opakowuje obiekt `CVRSpawnable`.

| Import | API C# | Właściciel | Zakres dostępu | Uwagi |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Zwraca prop, do którego należy skrypt, lub `null`, jeśli skrypt działa poza propem |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Wywołuje `CVRSpawnable.Delete()`. Działa w skryptach światów oraz w skrypcie propa na kliencie gracza, który go przywołał |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

Sprawdzenie „Any (target)” odrzuca uchwyt o zakresie `None`, czyli uchwyt do prefabu jako zasobu projektu.

## Portal [#portal]

Oba linkery udostępniają funkcje typu C# `CVR.Portal`.

| Import | API C# | Właściciel | Zakres dostępu | Uwagi |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Gra pomija wywołanie, gdy portal stracił ważność |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking [#networking]

Oba linkery udostępniają funkcje typu C# `WasmScripting.Networking`. Żadna z nich nie wywołuje `CheckAccess`. Sposób przesyłania wiadomości i obowiązujące limity opisuje strona [Komunikacja sieciowa](../networking.md).

| Import | API C# | Uwagi |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` lub `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Host otrzymuje `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Za dostarczenie kopii wiadomości lokalnemu klientowi odpowiada moduł WASM, ponieważ host nigdy nie umieszcza w kolejce wiadomości do tego klienta |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Zwraca prawdę, jeśli dodanie wiadomości zwiększyłoby rozmiar kolejki powyżej 262144 bajtów lub jeśli sama wiadomość z nagłówkami zajmującymi 15 bajtów przekracza limit partii, czyli 8128 bajtów |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Bieżące wykorzystanie chwilowego limitu wysyłania podzielone przez 32768. Funkcja zwraca wynik dzielenia bez ograniczania go do określonego przedziału |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | W tym buildzie działa tymczasowa implementacja, która pomija wyszukiwanie właściciela i zwraca bezpośrednio uchwyt `0`. Moduł WASM otrzymuje przez to obiekt opakowujący typu `Player`, który nie wskazuje żadnego gracza, więc porównanie `GetInstanceOwner() == LocalPlayer.PlayerObject` zawsze jest fałszywe. Zastosuj wzorzec wyboru gracza o najniższym identyfikatorze sieciowym ze strony [Komunikacja sieciowa](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Opóźnienie w milisekundach |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | W tym buildzie gry zwraca `0` |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Od bieżącego czasu uniksowego w milisekundach odejmuje czas uruchomienia serwera, więc w tym buildzie zwraca bieżący czas uniksowy |

Przychodzące wiadomości trafiają do funkcji `CVR_Networking_OnReceiveMessage` eksportowanej przez moduł WASM, a skrypt otrzymuje je za pośrednictwem delegata `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

Oba linkery udostępniają funkcje typu C# `WasmScripting.WasmUtils`. Funkcje `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` i `WasmUtils_fn_CrashVM_1` nie mają publicznych deklaracji w `CVR.CCK.Wasm`, ponieważ służą wyłącznie do wewnętrznych wywołań modułu WASM z CCK. Po stronie hosta część funkcji należy do `WasmScripting.UtilBindings`, a część do `WasmScripting.WasmUtilsBindings`.

| Import | API C# | Właściciel | Zakres dostępu | Uwagi |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Zakres dostępu przypisany uchwytowi po stronie hosta |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Kontekst właściciela bieżącej maszyny wirtualnej |
| `WasmUtils_fn_IsDestroyed_1` | środowisko uruchomieniowe | none | none | Zwraca prawdę, jeśli obiekt udostępniany przez warstwę opakowującą już nie istnieje. W edytorze to samo sprawdzenie wykonuje w C# metoda `ProxyExtensions.IsDestroyed()` |
| `WasmUtils_fn_AddWasmBehaviour_1` | środowisko uruchomieniowe | Any | Self (GameObject) | Dodaje komponent `WasmRuntimeBehaviour` i przekazuje identyfikator tego komponentu do wywołania `LateInitialize` |
| `WasmUtils_fn_CrashVM_1` | środowisko uruchomieniowe | none | none | Ustawia stan awarii maszyny wirtualnej i zgłasza wyjątek |

`WasmUtils.GetObjectContext()` nie wymaga importu funkcji hosta, ponieważ wynik dostarcza sam moduł WASM.

## World [#world]

Funkcje typu C# `CVR.World` udostępnia wyłącznie linker świata.

| Import | API C# | Uwagi |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | W tym buildzie gry zgłasza wyjątek `NotImplementedException` |
| `World_get_Name_1` | `Name` | Zgłasza wyjątek `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | Zgłasza wyjątek `NotImplementedException` |

## WorldSettings [#worldsettings]

Funkcje typu C# `CVR.WorldSettings` udostępnia wyłącznie linker świata. Ich działanie opisuje strona [Ustawienia świata](world-settings.md).

| Import | API C# | Właściciel | Zakres dostępu | Wywoływana metoda |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

Funkcje typu C# `WasmScripting.WorldPermissions` udostępnia wyłącznie linker świata. Za powiązania hosta zarówno w CCK, jak i w grze odpowiada klasa `WasmScripting.WorldPermissionsBindings`. Szczegóły opisuje strona [Uprawnienia świata](../world-permissions.md).

| Import | API C# | Właściciel | Zakres dostępu | Uwagi |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Odczytuje z pamięci modułu WASM zestaw uprawnień, o które wnioskuje skrypt, i może wyświetlić prośbę o ich przyznanie |

Zestaw przyznanych uprawnień trafia do funkcji `CVR_WorldPermissions_OnWorldPermissionsChanged` eksportowanej przez moduł WASM, a skrypt może go odczytać z `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

Funkcje typu C# `WasmScripting.FileStorage` udostępnia wyłącznie linker świata. Każda z nich sprawdza dostęp z parametrami `(Any, Any)`, po czym `FileStorageManager` zgłasza wyjątek, jeśli świat nie ma uprawnienia `FileStorageApiAllowed`. Zasady korzystania z tego API opisuje strona [Przechowywanie plików](../file-storage.md).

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

## API poza modułem CVR [#not-in-the-cvr-module]

Kilka interfejsów API związanych z CVR znajduje się poza tym modułem. `CVR.CVRInput` nie wymaga funkcji hosta, ponieważ odczytuje strukturę zapisaną przez hosta w pamięci modułu WASM (zobacz [Sterowanie w CVR](cvr-input.md)). CCK zawiera puste implementacje `CVR.CVRCamera`, dla których bieżący build nie udostępnia funkcji hosta (zobacz [Kamery CVR](cvr-camera.md)). Ręcznie napisane powiązania `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` oraz `GameObject.GetComponent*` / `AddComponent` należą do modułu importu `UnityEngine`, a ich implementacje znajdują się w przestrzeni nazw `WasmScripting.Bindings.Manual` w bibliotece `Assembly-CSharp.dll` (zobacz [Zakres powiązań API](bindings-surface.mdx)).

## Źródło [#source]

| Kod | Rola |
| --- | --- |
| Przestrzeń nazw `WasmScripting` w `Assembly-CSharp.dll` | Implementacje powiązań hosta w CCK |
| Puste implementacje CCK w przestrzeniach nazw `CVR` i `WasmScripting` (`Assembly-CSharp.dll`) | API C# używane przy kompilacji skryptu |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Implementacje powiązań w grze |
| `BindingManager` | Przypisanie grup powiązań do linkerów |
| `WasmNetworkManager` | Kolejka i limity komunikacji sieciowej |

## Powiązane tematy [#related]

[Dokumentacja API](index.md) omawia podział funkcji między linkery i sposób sprawdzania dostępu. Uzupełniają ją strony [LocalPlayer.CharacterController](character-controller.md) oraz [Uprawnienia i kontrola dostępu](../permissions.md).
