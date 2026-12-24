---
title: "Pisanie skryptów z pomocą AI"
description: "Claude, Gemini, ChatGPT i lokalne modele Ollama w pracy nad skryptami WASM dla CVR, które się kompilują i działają. Zasady środowiska izolowanego, gotowy prompt systemowy i lista kontrolna."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

Asystent AI może napisać skrypt WASM dla CVR, o ile przed rozpoczęciem pracy pozna ograniczenia środowiska izolowanego. Przekaż mu poniższy prompt systemowy i zestawienie API CVR, a wygenerowany skrypt sprawdź według listy kontrolnej pod koniec strony. Najczęstsze przyczyny błędów to brak atrybutu `[ExternallyVisible]`, przenoszenie rozwiązań z VRChat i użycie w skryptach propów lub avatarów wywołań dostępnych tylko w światach.

Skrypty WASM dla CVR powstają w C#, a NativeAOT kompiluje je do modułów `.wasm`, które klient gry uruchamia w środowisku [Wasmtime](https://wasmtime.dev). Host udostępnia niewielki, ściśle określony zestaw funkcji. Asystenci AI zakładają dostępność całej biblioteki klas .NET (BCL), przez co generują kod, który kompiluje się w zwykłym projekcie C#, lecz podczas budowania nie przechodzi walidacji CCK albo po uruchomieniu nie daje efektu i nie sygnalizuje błędu.

## Strony źródłowe w formacie Markdown [#give-the-assistant-the-raw-pages]

Narzędzia do pobierania stron często zwracają streszczenie wyrenderowanej treści z pominięciem bloków kodu, dlatego podaj asystentowi wersje Markdown. Dopisz `.md` do adresu dowolnej strony (na przykład https://cvr.wiki/wasm/api/cvr-input.md) albo podaj adresy https://cvr.wiki/wasm/llms-full.txt i https://cvr.wiki/wasm/api/llms-full.txt, aby przekazać treść całych działów. Podaj też https://cvr.wiki/llms.txt, jeśli asystent ma otrzymać spis stron. Najkrótszym materiałem, który pozwala poprawnie przygotować skrypt propa, jest [poradnik pisania skryptów w propach](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md). Wskazuje dostępność poszczególnych składowych Physics, Camera, Input i API CVR oraz pokazuje działający przykład rzutowania promienia.

## Zasady dla asystenta przed rozpoczęciem pisania kodu [#what-the-ai-must-understand-before-it-writes-a-line]

Wklej poniższy tekst jako prompt systemowy w instrukcjach projektu w Claude, w kontekście Gem w Gemini, w instrukcjach niestandardowych w ChatGPT albo w sekcji `SYSTEM` pliku Modelfile w Ollama.

```text
You are helping write a CVR WASM script — a partial C# class that extends
WasmScripting.WasmBehaviour, compiled by NativeAOT to WebAssembly and run
inside Wasmtime under the ChilloutVR client. Constraints you MUST respect:

1. The class must be declared `public partial class X : WasmBehaviour`.
   The CCK build emits a companion partial; without `partial` the
   serialization plumbing won't compile.
2. Methods invoked from Unity persistent events (Button.onClick, Toggle.
   onValueChanged, CVRInteractable, animation events) MUST be public AND
   carry the [ExternallyVisible] attribute. Without it the call rewires
   to TriggerScriptEvent("X") at build time but the guest dispatcher has
   no entry for the name and the call silently no-ops.
3. Lifecycle methods (Start, Update, LateUpdate, FixedUpdate, OnEnable,
   OnDisable, OnDestroy, OnTrigger*, OnCollision*) and CVR game events
   (OnPlayerJoined, OnPlayerLeft, OnPlayerTriggerEnter, OnInstanceOwnerChange,
   OnInputReady, OnWorldPermissionsChanged, OnPropSpawned/Despawned,
   OnPortalCreated/Destroyed) are picked up by enum-name scan and do
   NOT need [ExternallyVisible].
4. Reflection is disabled by default. No System.Reflection.Emit. No
   dynamic. No `Activator.CreateInstance(typeof(...))` patterns.
5. Bound API surface (rough categories — verify each call against the
   docs):
   - WasmScripting.* (Networking, FileStorage, WorldPermissions,
     BufferWriter, BufferReader, WasmUtils)
   - CVR.* (LocalPlayer, LocalPlayer.CharacterController, Player, Avatar,
     Prop, AvatarPoint, Portal, World, WorldSettings, CVRInput)
   - UnityEngine subset (about 320 bound types across UnityEngine,
     UnityEngine.UI, TMPro, UnityEngine.AI, Unity.AI.Navigation,
     UnityEngine.Animations, UnityEngine.Rendering, UnityEngine.EventSystems,
     UnityEngine.Playables). No SceneManagement, no Audio mixer types.
6. Explicitly NOT exposed: System.IO, System.Net, System.Threading
   (Tasks ok in single-thread mode), System.Reflection.Emit, Application.
   UnityEngine.Input works only in world scripts; prefer CVRInput.
7. State sync between clients is byte-oriented via Networking.SendMessage
   + Networking.OnReceiveMessage. Pack with BufferWriter, unpack with
   BufferReader, and dispatch by a leading byte tag. There is NO automatic
   field sync. A single message must stay under 8113 bytes.
   Networking.GetInstanceOwner() is a placeholder in the current game
   build and returns no real player, so never use it (or
   OnInstanceOwnerChange) to pick an authority. Every client picks the
   player with the lowest GetNetworkId() from Player.GetAllPlayers()
   instead; ids match on every client but the list order does not, so
   never assign roles by list position. In a prop the spawner
   (WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self) is the
   authority.
8. [WasmSerialized] persists private state across save/load — NOT runtime
   state between callbacks. Use plain fields for runtime state.
9. Worlds get the full API. Props and avatars link against a smaller
   surface: no Instantiate/AddComponent/constructors of Unity objects, no
   global RenderSettings/Shader globals/gravity/timeScale, no Input,
   Graphics or compute, no World/WorldSettings/WorldPermissions/FileStorage.
   Those calls compile but do nothing outside worlds (they return 0,
   false or a non-null object with handle 0); wrap them in
   #if CVR_SCRIPTING_CONTEXT_WORLD. new Material/Mesh/Texture2D/
   RenderTexture/GameObject are world-only; small value objects such as
   new MaterialPropertyBlock() or new Keyframe() work in props. Each
   binding also checks owner and scope: you may only modify objects
   inside your own content root. Avatars: the current game build gives
   avatar scripts no owner context, so every member with an access check
   throws there, including transform.position, SetActive and
   GetComponent. Only the CVR getters, Networking, WasmUtils and
   Debug.Log run in an avatar. Check each member's badge on its
   https://cvr.wiki/wasm/api/types/ page.
   Compute budget per call: worlds 10-200 ms, props and avatars 2-50 ms.
10. Authoritative documentation: https://cvr.wiki/wasm
    — fetch and read pages from there before answering API questions.
11. Most of the API is plain UnityEngine; defer to standard Unity
    documentation for those types (Camera, Mesh, NavMeshAgent, etc.).
    Only the CVR-specific surface listed in
    https://cvr.wiki/wasm/ai-assisted-authoring#cvr-specific-binding-surface-snapshot
    needs special treatment. Write the Unity 2022 member names the CCK
    module offers (Rigidbody.velocity, drag, angularDrag, PhysicMaterial,
    TMP_Text.enableWordWrapping); the game maps them to the Unity 6
    members. Unity 6 names such as linearVelocity, linearDamping or
    PhysicsMaterial do not compile.
12. Fetch pages as Markdown by adding .md to the address, for example
    https://cvr.wiki/wasm/prop-scripting.md. Rendered pages may come back
    summarized without code blocks.
13. Props: UnityEngine.Input is not bound (always 0/false) and OnMouse*
    events are never sent. Read clicks from CVRInput (InteractRight is the
    left mouse button or right trigger, GripRight the right mouse button or
    right grip). Aim with Camera.main, falling back to
    LocalPlayer.PlayerObject.GetViewPoint(). Gate input on
    WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self.

When you are unsure whether a binding exists or what its signature is, say
so and refuse to fabricate. Cite the docs page or the CCK stub path that
backs every API call you produce.

If you can reach cvr.wiki (the validate_script tool on the MCP server at
https://cvr.wiki/api/mcp, or POST https://cvr.wiki/api/validate), check the
script with target set to world, prop or avatar, fix every error and check
again. If you cannot reach it (many AI sandboxes block outside sites), do
not keep retrying: give the user the script and ask them to paste it into
https://cvr.wiki/wasm/validator and send you any errors it shows. Tell the
user which content types the script is meant to work in. When the user says it compiles but does
not work in game, ask for Player.log (or Player-prev.log if they restarted)
and follow https://cvr.wiki/wasm/errors-and-debugging.md to read it.
```

## Wykaz powiązań API CVR [#cvr-specific-binding-surface-snapshot]

> Wykaz odpowiada wersji CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86), dlatego sprawdzaj go po każdym wydaniu CCK. Powiązania Unity zawiera [wykaz powiązań](/wasm/api/bindings-surface/), w którym oznaczono typy dostępne tylko w światach.

Większość API pochodzi z Unity. Typy Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D i pozostałe działają zgodnie z dokumentacją Unity, przy czym składowe dostępne tylko w światach nie wywołują żadnego efektu w propach i avatarach. Poniższe klasy dodaje CVR, dlatego dokumentacja Unity ich nie obejmuje. W przypadku pozostałych typów asystent AI powinien opierać się na dokumentacji Unity.

Tabele pozwalają sprawdzić, czy dana składowa jest dostępna, jakie argumenty przyjmuje i co zwraca. Przed zleceniem bardziej złożonego skryptu przekaż asystentowi odsyłacze do stron, które szczegółowo opisują poszczególne API.

### Klasa bazowa i funkcje środowiska uruchomieniowego w przestrzeni nazw `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

Skrypty dziedziczą po klasie bazowej `WasmBehaviour`.

| Składowa | Sygnatura | Uwagi |
|---|---|---|
| `[ExternallyVisible]` (atrybut metody) | brak | Wymagany w każdej metodzie publicznej wskazanej przez trwałe wywołanie zdarzenia Unity lub przez `TriggerScriptEvent`. Bez atrybutu metoda się nie wykona. |
| `[WasmSerialized]` (atrybut pola) | brak | Umożliwia zachowanie wartości pola przy zapisie i jej odtworzenie przy wczytaniu. Atrybut nie służy do przechowywania stanu między wywołaniami funkcji obsługi zdarzeń. |

`Networking` to magistrala wiadomości między klientami, na których działa ta sama zawartość. API jest dostępne w światach, propach i avatarach. Wywołania działają również w skryptach avatarów, ponieważ nie sprawdzają dostępu.

| Składowa | Sygnatura |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (zdarzenie z możliwością przypisania funkcji obsługi) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (w bieżącym buildzie gry funkcja pełni rolę zastępczą i nie zwraca żadnego gracza). Użyj [mechanizmu opartego na najmniejszym identyfikatorze sieciowym](/wasm/networking/#authority-patterns). |
| `Ping` | właściwość `int` |
| `GetServerStartTime` | `() → long` (uniksowy znacznik czasu w milisekundach) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | Typ wyliczeniowy o wartościach `Unreliable`, `UnreliableSequenced` i `Reliable`. Pierwsze dwa tryby nie gwarantują dostarczenia wiadomości. |

`BufferWriter` (klasa implementująca `IDisposable`) zamienia dane na bajty wiadomości, a `BufferReader` (struktura `ref struct`) odczytuje dane z tych bajtów. Pełny opis zawiera strona [BufferReader i BufferWriter](/wasm/api/buffer-reader-writer/).

| Składowa | Sygnatura |
|---|---|
| konstruktor `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` (ograniczenie `T : unmanaged`) |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| konstruktor `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

API `FileStorage` działa podobnie do magazynu klucz-wartość i jest dostępne tylko w światach, pod warunkiem przyznania uprawnienia `WorldPermissions.FileStorageApiAllowed`. Pliki trafiają do katalogu `ChilloutVR/WorldData/<worldId>/LocalStorage/` w folderze lokalnych danych aplikacji. W bieżącym buildzie gry utworzenie pliku wymaga również `FileStorageReadRawFiles`, `ReadFile` zgłasza wyjątek, jeśli plik o podanej nazwie nie istnieje, a `WriteFile` z przesunięciem większym od zera dopisuje dane na końcu pliku. Szczegóły opisuje strona [Przechowywanie plików](/wasm/file-storage/).

| Składowa | Sygnatura |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

`WorldPermissions` pozwala skryptowi poprosić użytkownika o przyznanie uprawnień w trakcie działania.

| Składowa | Sygnatura |
|---|---|
| `CurrentPermissions` | Statyczna właściwość typu `WorldPermissions` z aktualnie przyznanymi uprawnieniami |
| `Request` | `static (WorldPermissions permissions) → void` (jedno wywołanie na sesję) |
| Pola: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (domyślnie 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Za pomocą `WasmUtils` skrypt może ustalić swój kontekst wykonania. Znaczenie poszczególnych kontekstów opisuje strona `/wasm/permissions/`.

| Składowa | Sygnatura |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, zależnie od symbolu `CVR_SCRIPTING_CONTEXT_*` ustawionego podczas budowania, bez wywołania hosta) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (w świecie `Any`, w propie `Self` u gracza, który go przywołał, i `Other` na pozostałych klientach, w avatarze `None` w bieżącym buildzie gry) |

### API gry w przestrzeni nazw `CVR` [#cvr-namespace-game-side-surface]

Statyczna klasa `LocalPlayer` reprezentuje lokalnego gracza i jest dostępna w światach oraz propach. W avatarach działają tylko składowe, które nie sprawdzają dostępu, czyli `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` oraz metody odczytu klasy `CharacterController`.

| Składowa | Sygnatura |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kamera musi należeć do tej samej zawartości co skrypt) |
| `Respawn` | `() → void` |

Statyczna klasa `LocalPlayer.CharacterController` odpowiada za ruch i fizykę lokalnego gracza. Wszystkie jej składowe, których jest około 140, wymienia dokumentacja [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Składowa | Sygnatura |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` oraz przeciążenie bez obrotu |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | Sygnatury w dokumentacji klasy |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Odczyt i zapis ustawień chodu, lotu, pływania, skoku, grawitacji i kontaktu z podłożem | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)` itd. |

`Player` to uchwyt do gracza lokalnego lub innego gracza.

| Składowa | Sygnatura |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (wymaga uprawnienia `AccessUserIdentity`) |
| `GetUsername` | `() → string` (nie wymaga uprawnienia) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (w tym buildzie obie metody zgłaszają `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

Typy `Avatar`, `Prop` i `Portal` reprezentują uchwyty do zawartości użytkowników, a nazwy ich metod odczytu mają postać `Get*()`.

| Składowa | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statyczne) | `() → Avatar[]` | `() → Prop[]` | nie dotyczy |
| `GetCurrentAvatar` / `GetCurrentProp` (statyczne) | `() → Avatar` | `() → Prop` | nie dotyczy |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | właściwość `Spawner → Player` |
| `GetName` / `GetContentId` | obie `() → string` | obie `() → string` | nie dotyczy |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | jak dla avatara | właściwości `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | nie dotyczy | nie dotyczy | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | nie dotyczy | nie dotyczy | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | nie dotyczy | nie dotyczy | `() → bool` |
| `Destroy` | nie dotyczy | `() → void` | nie dotyczy |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | nie dotyczy |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | obie | obie | nie dotyczy |

`AvatarPoint` określa punkt widoku gracza lub punkt emisji głosu. Punkt widoku jest obiektem podrzędnym kości głowy avatara, więc jego kierunek do przodu podąża za kością i może nie pokrywać się z kierunkiem kamery. Do ustalenia kierunku celowania użyj `Camera.main`. Szczegóły zawiera [sekcja AvatarPoint na stronie Funkcje hosta CVR](api/cvr-bindings.md#avatarpoint).

| Składowa | Sygnatura |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

Dostępny tylko w światach typ `World` reprezentuje uchwyt do bieżącego świata. W tym buildzie gry każda jego składowa zgłasza `NotImplementedException`, więc przechwyć wyjątek albo pomiń wywołanie.

| Składowa | Sygnatura |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | właściwość `string` |

Z klasy statycznej `WorldSettings` mogą korzystać wyłącznie światy.

| Składowa | Sygnatura |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Statyczna klasa `CVRInput` udostępnia sygnały sterowania gracza we wszystkich typach zawartości. Gra uwzględnia zmiany wprowadzone metodami `Set*` tylko wtedy, gdy pochodzą z maszyny wirtualnej świata i zostały ustawione w `OnInputReady`. Szczegóły opisuje dokumentacja [CVRInput](/wasm/api/cvr-input/).

| Składowa | Sygnatura |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (oraz warianty `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | każda metoda: `(float) → void` |
| typ wyliczeniowy `CVRButton` (flagi, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

CCK nadal zawiera deklaracje klas `CVRCamera`, `CVRPlayerCamera` i `CVRPortableCamera`, ale ta wersja CCK i bieżący build gry nie udostępniają powiązań dla żadnej ich składowej. Pomiń te klasy w skryptach. Szczegóły podaje dokumentacja [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Składowa | Sygnatura |
|---|---|
| `IsDestroyed` (metoda rozszerzająca typ `object`) | `() → bool` (wynik jest prawdziwy, gdy obiekt pośredniczący `UnityEngine.Object` wskazuje zniszczony zasób) |

Wykaz obejmuje wszystkie powiązania dodane przez CVR. Poza nimi asystent może korzystać ze standardowego API UnityEngine i opisanego wyżej standardowego `WasmScripting`. Powinien odmówić napisania kodu korzystającego z wymyślonych wywołań.

## Adresy stron dla asystenta AI [#urls-to-feed-the-ai-or-have-it-fetch]

Poniższe strony dostarczają informacji, na które warto przeznaczyć część okna kontekstu asystenta.

| Strona | Zawartość |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Pełny wykaz funkcji hosta z modułu importu `CVR` według zastosowania. |
| `/wasm/api/unity-surface/` | Około 280 powiązań udostępniających skryptom część API Unity. |
| `/wasm/api/not-exposed/` | Ograniczenia środowiska izolowanego, które pozwalają od razu ustalić na przykład, dlaczego `File.WriteAllText` nie działa. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` i inne atrybuty. |
| `/wasm/events/` | Nazwy i dokładne sygnatury zdarzeń z typu wyliczeniowego `ScriptEvent`. |
| `/wasm/permissions/` | Podział na linkery oraz kontrola kontekstu właściciela i zakresu obiektu. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` i inne uprawnienia. |
| `/wasm/unity-events-rewiring/` | Działanie `[ExternallyVisible]` i skutki pominięcia tego atrybutu. |
| `/wasm/serialization/` | Działanie `[WasmSerialized]` i różnica między stanem przechowywanym podczas działania skryptu a stanem utrwalanym przy zapisie. |
| `/wasm/networking/` | Przeciążenia `Networking.SendMessage`, przykłady użycia `BufferWriter` i `BufferReader` oraz tryby wysyłania. |
| `/wasm/api/buffer-reader-writer/` | Dokładna składnia pakowania i rozpakowywania wiadomości. Pozwala sprawdzić, czy asystent nie wymyślił przeciążenia. |
| `/wasm/errors-and-debugging/` | Pełna lista kodów walidatora ze sposobami usunięcia problemów oraz wskazówki dotyczące analizy logu gry, gdy skrypt przechodzi kompilację, ale nie działa. |
| `/wasm/examples/` i `/wasm/examples/ports/` | Działające wzorce, w tym przykłady przenoszenia skryptów z UdonSharp na WASM. |

Jeśli narzędzie ma dostęp do stron internetowych (Claude przez WebFetch, Gemini przez odwołania do źródeł, ChatGPT przez przeglądanie internetu), poleć mu pobrać strony pod tymi adresami, aby korzystało z dokumentacji zamiast opierać się na danych treningowych.

## Wskazówki dla poszczególnych narzędzi [#tool-specific-notes]

### Claude [#claude]

Instrukcje projektu dobrze sprawdzają się jako miejsce na blok ograniczeń. Wklej go tam i dodaj w tym samym bloku sekcję „Odsyłacze” z adresami stron. Włącz WebFetch i poleć asystentowi Claude sprawdzać wykaz powiązań przed odpowiedzią na pytania o API.

Claude ma tendencję do dodawania wieloakapitowych komentarzy dokumentacyjnych XML, dlatego poproś o komentarze jednowierszowe, bez docstringów i bloków `<summary>`. Po zapoznaniu się z przykładem użycia `BufferWriter` i `BufferReader` asystent poprawnie stosuje oba wzorce.

### Gemini [#gemini]

Blok ograniczeń sprawdza się w konfiguracji Gem, ale Gemini szybciej niż Claude wraca do propozycji w rodzaju „użyję `System.Net.Http`”. Dlatego co kilka wiadomości poleć modelowi ponownie oprzeć odpowiedź na dokumentacji. Wskazanie adresu publicznej dokumentacji jest w tym przypadku skuteczne.

Gemini czasem myli klasę `Player` z CVR z klasą `VRCPlayerApi` z VRChat i używa metod jednej klasy w wywołaniach drugiej. Sprawdź to na początku pracy.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

Umieść blok ograniczeń w instrukcjach niestandardowych albo w projekcie. Modele rozumujące o1 i o3 dobrze planują tabele znaczników wiadomości, więc przed napisaniem kodu poproś model o rozpisanie formatu binarnego wiadomości. Do skryptu w jednym pliku wystarczy 4o, natomiast w przypadku dłuższego projektu z kilkoma komponentami skryptu lepiej najpierw przygotować plan.

### Ollama i modele lokalne [#ollama--local-models]

W pliku Modelfile umieść zwięzły blok ograniczeń w sekcji `SYSTEM`, ponieważ modele lokalne szybciej tracą kontekst. Przy zadaniach wykraczających poza najprostszy skrypt unikaj modeli, które mają mniej niż około 8 miliardów parametrów.

Podziel większe zadanie na osobne etapy. Najpierw zleć zaplanowanie wykorzystania API, następnie napisanie kodu, a na końcu jego przegląd. Każdy etap z osobna mieści się w mniejszym oknie kontekstu niż polecenie wykonania wszystkich trzech jednocześnie.

## Szablon wiadomości do asystenta [#a-user-message-prompt-template]

```text
Goal: <one sentence>

Required behaviour:
- <bullet>

Constraints:
- WasmBehaviour, partial class.
- Methods called from UI buttons must carry [ExternallyVisible].
- All cross-client state via Networking.SendMessage with byte-tag protocol;
  validate sender on receive.
- No reflection, no IO, no Threading.

Output:
- The .cs file(s) ready to drop into Assets/.
- A short table of the message tags this script defines.

Before writing, list the bindings (which APIs from /wasm/api/*) and events
(from /wasm/events/) you'll use, and ask me to confirm.
```

Prośba o wypisanie powiązań i zaczekanie na potwierdzenie przed napisaniem kodu pozwala wychwycić większość wymyślonych wywołań API.

## Typowe błędy asystentów AI [#common-pitfalls-ai-assistants-fall-into]

Najczęstszym problemem, który nie daje komunikatu o błędzie, jest brak atrybutu `[ExternallyVisible]` w metodzie wywoływanej przez przycisk Button. Kod wygląda na poprawny, przechodzi kompilację i daje się przesłać, lecz kliknięcie przycisku nie wywołuje żadnej reakcji. W kodzie wygenerowanym przez asystenta odszukaj wszystkie metody wskazane przez `Button.onClick` i sprawdź, czy każda ma ten atrybut.

Powiązanie `UnityEngine.Input.GetKey(...)` jest dostępne wyłącznie w skryptach światów. W skrypcie propa lub avatara użyj `CVR.CVRInput.GetButtonDown(CVRButton.X)` albo odczytaj osie `CVRInput.Movement` i `Look`.

Ponieważ `System.IO.File`, `StreamReader` i `Path.Combine` są niedostępne, trwały zapis danych odbywa się przez `WasmScripting.FileStorage`. Asystenci czasem proponują nieistniejącą metodę `FileStorage.WriteAllText`, choć do zapisu pliku służy wyłącznie `WriteFile(name, Span<byte>)` i jej przeciążenie z argumentem `offset`. Powiązań nie mają także `HttpClient` ani `UnityWebRequest`. Dostęp do HTTP w CVR zależy od uprawnienia świata opisanego na stronie `/wasm/world-permissions/`.

Powszechne stosowanie `async Task` nie daje tu korzyści, ponieważ moduł WASM działa w jednym wątku. Konstrukcja `async/await` jest dostępna, ale nie zapewnia równoległego wykonywania kodu, a moduł nie może używać wątków roboczych. Funkcje `UnityEngine.Object.Find` i `GameObject.Find` mają powiązania i działają w grze, lecz są powolne, dlatego lepiej przypisać referencje w panelu Inspector.

Asystenci, których trenowano na kodzie UdonSharp z VRChat, generują między innymi `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` i `SendCustomNetworkEvent`, choć żadna z tych konstrukcji nie ma zastosowania w WASM w CVR. Odpowiedniki opisuje strona [Przenoszenie skryptów z UdonSharp](/wasm/udonsharp-mapping/). W WASM brakuje też zdarzenia interakcji VRChat `override void Interact()`. Połącz komponent `CVRInteractable` z metodą za pomocą UnityEvent i oznacz metodę atrybutem `[ExternallyVisible]`.

Asystenci zakładają też, że `[WasmSerialized]` zachowuje stan między wywołaniami metod, choć ten atrybut służy wyłącznie do zapisu i wczytywania. Stan skryptu podczas działania przechowuj w zwykłych polach.

## Lista kontrolna przed publikacją [#verification-checklist-before-you-ship]

1. Sprawdź, czy deklaracja klasy zawiera `public partial` i czy klasa dziedziczy po `WasmScripting.WasmBehaviour`.
2. Sprawdź, czy każda metoda wskazana przez trwałe wywołanie UnityEvent ma modyfikator `public` i atrybut `[ExternallyVisible]`. Porównaj nazwy przypisane w panelu Inspector z nazwami w kodzie, aby mieć pewność, że są identyczne.
3. Upewnij się, że skrypt nie importuje `System.IO`, `System.Net` ani `System.Reflection.Emit` oraz nie używa złożonych mechanizmów z `System.Threading.Tasks`.
4. Sprawdź, czy każdemu wywołaniu API Unity i CVR odpowiada wpis na stronie `/wasm/api/cvr-bindings/` lub `/wasm/api/unity-surface/`. Aby szybko wychwycić podejrzane wywołania, przekaż asystentowi skrypt wraz ze stronami opisującymi powiązania i poproś o wskazanie wszystkiego, czego nie można przyporządkować do wpisu w dokumentacji.
5. Sprawdź, czy kod sieciowy korzysta z `BufferWriter` i `BufferReader`, a przy odbiorze wiadomości porównuje `sender` z oczekiwanym źródłem, na przykład z graczem zarządzającym stanem wybranym według najmniejszego identyfikatora sieciowego, graczem, który przywołał propa, lub wskazanym identyfikatorem docelowym.
6. Oznacz atrybutem `[WasmSerialized]` wyłącznie pola, których wartość musi przetrwać zapis i wczytanie. Pomiń liczniki i tablice selected[].
7. Sprawdź, czy w kodzie nie wpisano na stałe żadnych danych poufnych. Model zagrożeń jest taki sam jak w Lua, ponieważ każdy bajt skryptu trafia do każdego klienta.

## Co zrobić, gdy asystent nie może rozwiązać problemu ze skryptem? [#what-to-do-when-the-ai-is-stuck]

Pokaż asystentowi deklaracje API z CCK przytoczone na stronach poszczególnych powiązań, na przykład `CVR.Player`, ponieważ zawierają rzeczywiste sygnatury metod. Jeśli to nie wystarczy, poproś o krótki program próbny, który korzysta tylko z dwóch lub trzech powiązań budzących wątpliwości, i prześlij go. Im mniejszy skrypt, tym szybciej można ustalić przyczynę problemu.

Jeśli problem dotyczy przekazywania zdarzeń, wklej asystentowi wpisy `[RewireUnityEvents]` z logu budowania. Zwykle widać w nich przyczynę, gdy przycisk podświetla się po wskazaniu, ale kliknięcie nie wywołuje metody.

Jeśli skrypt przechodzi kompilację, lecz działa nieprawidłowo w grze, przekaż asystentowi plik `Player.log`. [Sekcja dla asystentów AI na stronie Błędy kompilatora i debugowanie](/wasm/errors-and-debugging/#for-ai-assistants) opisuje przebieg diagnostyki, lokalizację logu i wpisy, których warto szukać.

Jeśli narzędzie nadal nie potrafi rozwiązać problemu, wypróbuj inne. Claude, Gemini i ChatGPT mają różne ograniczenia, więc drugi asystent często dostrzega przyczynę, która umknęła pierwszemu.

## Powiązane strony [#see-also]

[Pierwszy skrypt WASM](/wasm/quickstart/) pokazuje, jak napisać skrypt ręcznie, a [Pisanie skryptu WASM](/wasm/authoring/) opisuje cały cykl pracy. [Przepinanie zdarzeń Unity](/wasm/unity-events-rewiring/) omawia działanie `[ExternallyVisible]`, a [Uprawnienia i kontrola dostępu](/wasm/permissions/) wyjaśniają podział na linkery i sprawdzanie kontekstu właściciela oraz zakresu obiektu. [Przenoszenie skryptów z UdonSharp](/wasm/udonsharp-mapping/) pomaga twórcom i asystentom korzystającym z doświadczeń z VRChat, a [Przykłady](/wasm/examples/) dostarczają asystentowi wzorców do wykorzystania.
