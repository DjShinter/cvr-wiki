---
title: Konwencje API WASM
description: Dlaczego API CVR udostępnia metody Get i Set, typy Unity zachowują właściwości i gdzie znajdują się przeniesione elementy API WASM.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

W API CVR metody `Get*()` i `Set*()` sygnalizują, że każde wywołanie wymaga przygotowania danych do przekazania między modułem WASM a hostem. W API UnityEngine i bibliotek nadal obowiązuje zwykły dostęp przez właściwości. Zakres API wciąż się zmienia w trakcie zamkniętych testów, a część zmian łamie zgodność wsteczną. Gdy właściwość okazuje się teraz metodą, na tej stronie można sprawdzić jej aktualną postać.

## API dla twórców w CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### Metody dostępu w typach CVR [#methods-not-properties-on-cvr-types]

Operacje, które zwracają opakowany obiekt hosta lub przekraczają granicę maszyny wirtualnej, mają postać metod.

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

Przy każdym wywołaniu trzeba przygotować dane do przekazania między hostem a modułem WASM. Zapis w postaci metody uwidacznia koszt, który łatwo przeoczyć przy odczycie właściwości, zwłaszcza w pętli o dużej liczbie iteracji, gdzie każdy odczyt `player.Username` oznacza osobne wywołanie hosta i odebranie wyniku.

### Właściwości zachowane w typach CVR [#legacy-properties-that-remain]

Część typów CVR nadal udostępnia właściwości. Na przykład w `CVR.Portal` pozostało ich kilka.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Typ `CVR.World` wciąż udostępnia `Name` i `ContentId` jako właściwości, choć w przyszłym wydaniu testowym mogą je zastąpić metody `Get*()`. W buildzie gry public-scripting z 2026-11-28 (identyfikator buildu 27001621) wszystkie trzy funkcje hosta dla `World` zgłaszają wyjątek `NotImplementedException`.

### Właściwości UnityEngine i TMPro [#unityengine--tmpro-unchanged]

Powiązania zachowują dostęp przez właściwości znany z kodu Unity.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Jeśli dostęp do właściwości Unity zależy od zakresu, klasa powiązań sprawdza go przy zapisie, który zwykle wymaga `CVRScriptScopeContext.Self`. Szczegóły opisują [typowe reguły dostępu](permissions.md#rules-of-thumb).

## Typy statyczne w `WasmScripting` [#static-types-in-wasmscripting]

Funkcje pomocnicze są dostępne w klasach statycznych w przestrzeni nazw `WasmScripting`. Ich deklaracje dostarcza CCK, a kompilator umieszcza je w `Assembly-CSharp.dll`.

| Typ | Składowe |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (metoda zastępcza, która w bieżącym buildzie gry nie zwraca żadnego rzeczywistego gracza, por. [Komunikacja sieciowa](networking.md#authority-patterns)), `Ping` (właściwość), `GetServerStartTime()`, `GetServerUptime()`, delegat `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. API nie udostępnia metod pomocniczych `CanUseFileStorage` ani `RequestUseFileStorage`, więc wywołaj bezpośrednio `WorldPermissions.Request`. |
| `WasmScripting.WorldPermissions` | Metoda `Request(WorldPermissions)` i właściwość statyczna `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (moduł WASM sam ustala wynik, bez importowania funkcji hosta), `GetScopeContext(UnityEngine.Object)` i `GetOwnerContext()` (obie metody wywołują hosta). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Pakowanie wiadomości sieciowych w formacie binarnym. Opis na stronie [BufferReader i BufferWriter](api/buffer-reader-writer.md). |

Osobny zestaw typów statycznych udostępnia przestrzeń nazw `CVR`.

| Typ | Składowe |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Ruch, grawitacja, skoki, teleportacja i prędkość lokalnego gracza. Do tego typu przeniesiono metody sterowania ruchem, w tym `TeleportTo`, `SetPosition` i `SetVelocity`. Szczegóły na stronie [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` i `SetPlayerVisibility(bool)`, dostępne tylko w światach. |
| `CVR.CVRInput` | Wartości sygnałów sterowania i ich nadpisywanie. Szczegóły na stronie [CVRInput](api/cvr-input.md). |

## Kopie list i tablic [#lists-and-arrays-are-copies]

Każdy odczyt właściwości lub wywołanie metody zwracającej listę albo tablicę przez powiązanie, jak w przypadku `Dropdown.options`, `Mesh.vertices` czy `Renderer.materials`, daje skryptowi nową kopię. Zmiana kopii (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) nie ma wpływu na grę, co łatwo przeoczyć osobom przyzwyczajonym do zwykłego kodu Unity. Zapisz wynik w zmiennej, wprowadź zmiany i przypisz wartość z powrotem (`renderer.materials = mats;`) albo użyj metody udostępnionej przez typ (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Sama lista jest kopią, ale jej elementy mogą nadal wskazywać obiekty w grze. Na przykład element `Dropdown.OptionData` jest uchwytem do takiego obiektu, więc bezpośrednia zmiana jego składowych odnosi skutek.

## Usunięte i przeniesione elementy API [#known-removed-surface]

Z API usunięto `BufferReaderWriter`. Do zapisu używaj `BufferWriter`, a do odczytu `BufferReader`. Metody sterowania ruchem, w tym `LocalPlayer.SetPosition`, `SetVelocity` i `SetRotation`, przeniesiono do `LocalPlayer.CharacterController`.

Odczyt nazwy użytkownika nie wymaga uprawnienia `AccessUserIdentity`. Tego uprawnienia świata wymaga wyłącznie metoda `GetUserId()`.

## Dlaczego wcześniej działające wywołanie nie przechodzi kompilacji? [#how-to-tell-if-a-surface-has-moved]

Jeśli wywołanie wcześniej się kompilowało, a teraz kompilator zgłasza `error CS1061: 'Player' does not contain a definition for 'Username'`, wykonaj poniższe kroki w podanej kolejności.

1. Sprawdź na tej stronie, pod jaką nazwą element jest teraz dostępny (`GetUsername()`).
2. Zajrzyj do deklaracji API w CCK. To `CVR.Player`, `WasmScripting.Networking` i pozostałe klasy deklarujące API w bibliotece `Assembly-CSharp.dll` określają, z których składowych może korzystać moduł WASM.
3. Jeśli deklaracje CCK nie rozstrzygają sprawy, odszukaj import hosta w klasach powiązań CVR w grze (`PlayerBindings`, `PropBindings` itd.). Nazwy importów odpowiadają API modułu WASM, więc wywołanie `player.GetUsername()` korzysta z importu `Player_fn_GetUsername_1`.

## Powiązane strony [#related]

[Funkcje hosta CVR](api/cvr-bindings.md) podają nazwy powiązań, których moduł WASM używa bezpośrednio w importach. Proces pisania skryptu opisuje strona [Pisanie skryptu WASM](authoring.md), a [Uprawnienia](permissions.md) wyjaśniają, dlaczego odczyt właściwości może zgłosić wyjątek.
