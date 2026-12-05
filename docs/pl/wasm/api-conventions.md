---
title: Konwencje API
description: Dlaczego typy CVR używają metod Get i Set, typy Unity nadal udostępniają właściwości i gdzie szukać przeniesionych elementów API WASM.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

API CVR używa jawnych metod `Get*()` i `Set*()`, żeby przypominać o koszcie przygotowania danych do przekazania przy każdym wywołaniu. W UnityEngine i bibliotekach nadal korzystasz ze zwykłych właściwości. W trakcie zamkniętych testów zakres API wciąż się zmienia i co jakiś czas pojawiają się zmiany niezgodne wstecznie. Jeśli właściwość, której używasz, nagle stała się metodą, sprawdź tę stronę.

## API dla twórców w CCK 4.0.3-Preview.2-WASM

### Dostęp przez metody w typach CVR

Każda operacja, która zwraca obiekt opakowujący obiekt hosta lub przekracza granicę maszyny wirtualnej, ma postać metody.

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

Przy każdym wywołaniu trzeba przygotować dane do przekazania między hostem a gościem. Koszt ten łatwiej zauważyć przy wywołaniu metody niż przy odczycie właściwości. Dzięki temu trudniej przeoczyć, że czytanie `player.Username` w często wykonywanej pętli za każdym razem oznacza wywołanie hosta i odebranie wyniku.

### Zachowane właściwości starszego typu

Przejście na metody objęło dotąd część typów CVR. W `CVR.Portal` wciąż jest kilka właściwości.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

W `CVR.World` `Name` i `ContentId` również nadal są właściwościami. W jednej z przyszłych wersji zapoznawczych mogą się zmienić w metody `Get*()`. W kompilacji gry public-scripting z 2026-11-28 (identyfikator kompilacji 27001621) wszystkie trzy funkcje hosta dla `World` i tak zgłaszają wyjątek `NotImplementedException`.

### Właściwości UnityEngine i TMPro

Kod Unity korzysta z właściwości, a powiązania zachowują ten sposób dostępu.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

W przypadku właściwości Unity, których dostępność zależy od zakresu, kod powiązania sprawdza zakres przy zapisie. Zwykle zapis wymaga `CVRScriptScopeContext.Self`. Szczegóły znajdziesz w [praktycznych zasadach na stronie Uprawnienia](permissions.md#rules-of-thumb).

## Typy statyczne w `WasmScripting`

Funkcje pomocnicze zebrano w klasach statycznych w przestrzeni nazw `WasmScripting`. CCK dostarcza ich deklaracje, które kompilują się do `Assembly-CSharp.dll`.

| Typ | Składowe |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (metoda zastępcza, która w bieżącej kompilacji gry nie zwraca rzeczywistego gracza, zobacz [Komunikację sieciową](networking.md#authority-patterns)), `Ping` (właściwość), `GetServerStartTime()`, `GetServerUptime()`, delegat `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Zamiast metod pomocniczych `CanUseFileStorage` i `RequestUseFileStorage`, których tu nie ma, wywołaj bezpośrednio `WorldPermissions.Request`. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` i właściwość statyczna `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (wynik ustala moduł gościa, bez importu funkcji hosta), `GetScopeContext(UnityEngine.Object)` i `GetOwnerContext()` (obie metody wywołują hosta). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Pakowanie danych wiadomości sieciowych w formacie binarnym. Zobacz [BufferReader i BufferWriter](api/buffer-reader-writer.md). |

Przestrzeń nazw `CVR` ma własne typy statyczne.

| Typ | Składowe |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Ruch, grawitacja, skoki, teleportacja i prędkość lokalnego gracza. Tu przeniesiono metody sterujące ruchem, takie jak `TeleportTo`, `SetPosition` i `SetVelocity`. Zobacz [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Tylko dla światów. |
| `CVR.CVRInput` | Wartości sygnałów sterowania i ich nadpisywanie. Zobacz [CVRInput](api/cvr-input.md). |

## Listy i tablice są kopiami

Jeśli właściwość lub metoda udostępniona przez powiązanie zwraca listę albo tablicę, tak jak `Dropdown.options`, `Mesh.vertices` lub `Renderer.materials`, skrypt za każdym razem dostaje nową kopię. Zmiana kopii (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) nie zmienia niczego w grze. Łatwo o tym zapomnieć, jeśli na co dzień piszesz kod w Unity. Zapisz wynik w zmiennej, zmień go i przypisz z powrotem (`renderer.materials = mats;`) albo użyj metody danego typu (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Element listy może nadal odsyłać do obiektu w grze. Na przykład `Dropdown.OptionData` jest uchwytem do takiego obiektu, więc bezpośrednia zmiana jego składowych działa.

## Usunięte i przeniesione elementy API

`BufferReaderWriter` został usunięty. Do zapisu użyj `BufferWriter`, a do odczytu `BufferReader`. Metody sterujące ruchem, w tym `LocalPlayer.SetPosition`, `SetVelocity` i `SetRotation`, przeniesiono do `LocalPlayer.CharacterController`.

Nazwę użytkownika możesz odczytać bez `AccessUserIdentity`. Tego uprawnienia świata wymaga tylko `GetUserId()`.

## Jak znaleźć przeniesiony element API

Jeśli wywołanie, które wcześniej się kompilowało, zwraca teraz `error CS1061: 'Player' does not contain a definition for 'Username'`, wykonaj po kolei poniższe kroki.

1. Sprawdź na tej stronie nową nazwę (`GetUsername()`).
2. Sprawdź deklaracje CCK (`CVR.Player`, `WasmScripting.Networking` i inne klasy deklarujące API w `Assembly-CSharp.dll`). To one określają, co jest dostępne w module gościa.
3. Jeśli nadal masz wątpliwości, poszukaj importu hosta w klasach powiązań CVR w grze (`PlayerBindings`, `PropBindings` itd.). Nazwy importów odpowiadają API gościa, więc `player.GetUsername()` to `Player_fn_GetUsername_1`.

## Powiązane strony

Na stronie [Funkcje hosta CVR](api/cvr-bindings.md) znajdziesz nazwy powiązań importowanych przez moduł WASM. [Pisanie skryptu](authoring.md) opisuje cały proces, a [Uprawnienia](permissions.md) wyjaśniają, dlaczego odczyt właściwości może zgłosić wyjątek.
