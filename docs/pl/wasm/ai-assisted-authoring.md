---
title: "Pisanie skryptów z pomocą AI"
description: "Claude, Gemini, ChatGPT lub model lokalny a kompilacja i działanie WASM w ChilloutVR: reguły środowiska izolowanego, prompt systemowy i lista kontrolna."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

Asystenci AI potrafią pisać skrypty WASM dla CVR, jeśli przed rozpoczęciem pracy poznają ograniczenia środowiska izolowanego. Przekaż asystentowi poniższy prompt systemowy i wykaz API udostępnianego przez CVR, a następnie sprawdź wygenerowany kod według listy kontrolnej pod koniec strony. Większość niedziałających skryptów AI ma podobne przyczyny: brak atrybutu `[ExternallyVisible]`, przyzwyczajenia z VRChat i wywołania dostępne tylko w światach użyte w skryptach propów lub avatarów.

Skrypty WASM dla CVR powstają w języku C# i są kompilowane z wyprzedzeniem do modułu WebAssembly, który gra uruchamia w środowisku izolowanym. Zakres API dostępnego dla skryptu jest niewielki i ściśle określony. Asystenci AI zakładają dostępność całej biblioteki .NET i API Unity. W efekcie generują kod, który kompiluje się w zwykłym projekcie C#, ale powoduje błąd podczas budowania w CCK lub nie działa w grze i nie zgłasza błędu.

## Strony dokumentacji w formacie Markdown [#give-the-assistant-the-raw-pages]

Narzędzia do pobierania stron często zwracają streszczenie wyrenderowanej strony z pominięciem bloków kodu. Wskaż więc asystentowi kopie stron w formacie Markdown. Dodaj `.md` do adresu dowolnej strony (na przykład https://cvr.wiki/wasm/api/cvr-input.md) lub przekaż asystentowi adresy https://cvr.wiki/wasm/llms-full.txt i https://cvr.wiki/wasm/api/llms-full.txt obejmujące całe działy oraz https://cvr.wiki/llms.txt zawierający indeks stron. W przypadku skryptu propa najkrótsze rzetelne wprowadzenie stanowi [Poradnik pisania skryptów propów](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md). Określa dostępność poszczególnych składowych Physics, Camera, Input i API CVR oraz zawiera działający przykład rzutowania promienia.

## Ograniczenia, które AI musi uwzględnić przed napisaniem kodu [#what-the-ai-must-understand-before-it-writes-a-line]

Wklej poniższy tekst jako prompt systemowy do instrukcji projektu w Claude, kontekstu Gem w Gemini, instrukcji niestandardowych w ChatGPT lub sekcji `SYSTEM` pliku Modelfile w Ollama.

```text
You are helping write a CVR WASM script — a partial C# class that extends
WasmScripting.WasmBehaviour, compiled by NativeAOT to WebAssembly and run
inside Wasmtime under the ChilloutVR client. Constraints you MUST respect:

1. The class must be declared `public partial class X : WasmBehaviour`.
   The CCK build emits a companion partial; without `partial` the
   serialization plumbing won't compile.
2. Methods invoked from Unity persistent events (Button.onClick, Toggle.
   onValueChanged, CVRInteractable Method Call actions) MUST be public,
   take no argument or one int/float/string/bool/Object, AND carry the
   [ExternallyVisible] attribute. Without it the call rewires to
   TriggerScriptEvent("X") at build time, but the script has no entry
   for the name and the call silently does nothing. Animation events
   cannot call a script: the game strips all but a few built-in ones.
   Name the event CustomTrigger and put a CVRInteractable on the
   Animator's object with an On Custom Trigger action doing a Method
   Call instead.
3. Lifecycle methods (Start, Update, LateUpdate, FixedUpdate, OnEnable,
   OnDisable, OnDestroy, OnTrigger*, OnCollision*) and CVR game events
   (OnPlayerJoined, OnPlayerLeft, OnPlayerTriggerEnter, OnInstanceOwnerChange,
   OnInputReady, OnWorldPermissionsChanged, OnPropSpawned/Despawned,
   OnPortalCreated/Destroyed) are found by their names and do NOT need
   [ExternallyVisible].
4. Reflection is disabled by default. No System.Reflection.Emit. No
   dynamic. No `Activator.CreateInstance(typeof(...))` patterns.
5. Bound API surface (rough categories — verify each call against the
   docs):
   - WasmScripting.* (FileStorage, WorldPermissions, BufferWriter,
     BufferReader, WasmUtils)
   - CVR.* (LocalPlayer, LocalPlayer.CharacterController, Player,
     Avatar, Prop, AvatarPoint, Portal, World, WorldSettings, CVRInput)
   - Networking and SendType are in CVR in the game but in WasmScripting
     in the CCK copy Unity compiles against: always add both
     `using CVR;` and `using WasmScripting;` and never write either
     namespace out.
   - UnityEngine subset (about 320 bound types across UnityEngine,
     UnityEngine.UI, TMPro, UnityEngine.AI, Unity.AI.Navigation,
     UnityEngine.Animations, UnityEngine.Rendering, UnityEngine.EventSystems,
     UnityEngine.Playables). No SceneManagement, no Audio mixer types.
6. Explicitly NOT exposed: System.IO, System.Net, System.Threading
   (Tasks ok in single-thread mode), System.Reflection.Emit, Application.
   StartCoroutine, Invoke, InvokeRepeating and the WaitFor* types are
   not in the build either; run timers from Update.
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
8. Private fields set in the inspector need [SerializeField], as in
   Unity. [WasmSerialized] on a private field is not shown in the
   inspector; it only carries the value the field holds in the editor
   at build time. Neither attribute is a save system, and neither is
   needed for runtime state between callbacks; use plain fields for
   that, and FileStorage (worlds only) to keep data between visits.
9. Worlds get the full API. Props and avatars get a smaller set of
   calls: no Instantiate/AddComponent/constructors of Unity objects, no
   global RenderSettings/Shader globals/gravity/timeScale, no Input,
   Graphics or compute, no World/WorldSettings/WorldPermissions/FileStorage.
   Those calls compile but do nothing outside worlds (they return 0,
   false or a non-null object that is not real); wrap them in
   #if CVR_SCRIPTING_CONTEXT_WORLD. AddComponent<T>() with one of your
   own WasmBehaviour classes throws in every content type in the current
   game build (it only works in the CCK's test mode in Unity), so put
   that script on its object in Unity, unticked, and set enabled = true
   instead. new Material/Mesh/Texture2D/
   RenderTexture/GameObject are world-only; small value objects such as
   new MaterialPropertyBlock() or new Keyframe() work in props. The game
   also checks what each call may touch: you may only modify objects
   inside your own world, prop or avatar. Avatars: the current game build
   gives avatar scripts no owner, so almost every Unity call throws
   there, including transform.position, SetActive and GetComponent. Only the CVR getters, Networking, WasmUtils and
   Debug.Log run in an avatar. Check each member's badge on its
   https://cvr.wiki/wasm/api/types/ page.
   Compute budget per call: worlds 10-200 ms, props and avatars 2-50 ms.
   Catch Exception and read e.GetBaseException().Message. Never catch a
   specific type: Release builds turn every game error into
   WasmRemoteException, Debug builds wrap every exception,
   WasmRemoteException is missing from the CCK copy Unity compiles
   against, and catch (WasmAccessDeniedException) does not compile in
   the WASM build.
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
14. Unity compiles every script too, against the CCK's own copy of the
    API and without the WASM build's implicit usings, so write out
    `using System;`, `using System.Linq;` and the rest. CVR.CVRUtils
    (CrashVM) exists only in the WASM build; keep it inside
    #if CVR_SCRIPTING_ENVIRONMENT.
15. Testing: Unity's Play Mode treats every object as the script's own
    and every script as the owner, so access errors, avatar throws and
    the AddComponent failure never show there; test in the game. In the
    current game build Build & Test does not spawn props (the HUD shows
    "Loading local test prop" and nothing appears), so a prop must be
    uploaded and spawned. Build & Test content exists only on the user's
    own client and a test world runs offline, so networking and
    owner-only code need uploaded content and a second client.

When you are unsure whether a binding exists or what its signature is, say
so and refuse to fabricate. Cite the docs page or the CCK type that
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

## Wykaz powiązań API CVR (stan na określoną wersję) [#cvr-specific-binding-surface-snapshot]

> Wykaz dotyczy CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86), więc po każdym wydaniu CCK sprawdź jego aktualność. Wykaz API Unity wraz z oznaczeniami typów dostępnych tylko w światach znajduje się na stronie [Zakres powiązań API](/wasm/api/bindings-surface/).

Większość dostępnego API pochodzi z Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D i pozostałe typy działają zgodnie z dokumentacją Unity, z wyjątkiem składowych dostępnych tylko w światach, które w propach i avatarach nie mają skutku. Poniżej znajdują się klasy dodane przez CVR, których dokumentacja Unity nie obejmuje. W pozostałych przypadkach asystent AI powinien kierować się dokumentacją Unity. Tabele pozwalają sprawdzić dostępność składowych, ich argumenty i wartości zwracane. Poszczególne strony API opisują je szczegółowo, więc przekaż asystentowi ich adresy przed zleceniem bardziej złożonego zadania.

### Przestrzeń nazw `WasmScripting`: klasa bazowa skryptu i usługi dostępne podczas działania [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` to klasa bazowa skryptów.

| Składowa | Sygnatura | Uwagi |
|---|---|---|
| `[ExternallyVisible]` (atrybut metody) | brak | Wymagany przy każdej metodzie publicznej wywoływanej przez trwałe wywołanie zdarzenia Unity lub `TriggerScriptEvent`. Bez niego wywołanie nie ma skutku. |
| `[WasmSerialized]` (atrybut pola) | brak | Przenosi wartość pola prywatnego z edytora do buildu bez wyświetlania pola w panelu Inspector. W przypadku pól ustawianych w tym panelu użyj `[SerializeField]`. Atrybut nie służy do trwałego zapisu danych ani do przechowywania stanu podczas działania skryptu. |

`BufferWriter` (klasa, `IDisposable`) i `BufferReader` (typ `ref struct`) służą do pakowania i rozpakowywania bajtów wiadomości. Pełny opis zawiera strona [BufferReader i BufferWriter](/wasm/api/buffer-reader-writer/).

| Składowa | Sygnatura |
|---|---|
| `BufferWriter` (konstruktor) | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)`, gdzie `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` (konstruktor) | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` to API dostępne tylko w światach, działające podobnie do magazynu par klucz-wartość. Wymaga uprawnienia `WorldPermissions.FileStorageApiAllowed`. Pliki znajdują się w folderze `ChilloutVR/WorldData/<worldId>/LocalStorage/` w katalogu lokalnych danych aplikacji. W bieżącym buildzie gry utworzenie pliku wymaga również uprawnienia `FileStorageReadRawFiles`. Metoda `ReadFile` zgłasza wyjątek przy próbie odczytu pliku o nieistniejącej nazwie, a `WriteFile` z przesunięciem większym od 0 dopisuje dane na końcu całego pliku. Szczegóły opisuje strona [Przechowywanie plików](/wasm/file-storage/).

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

`WorldPermissions` pozwala poprosić gracza o uprawnienia podczas działania skryptu.

| Składowa | Sygnatura |
|---|---|
| `CurrentPermissions` | statyczna `WorldPermissions` (aktualny stan przyznanych uprawnień) |
| `Request` | `static (WorldPermissions permissions) → void` (pytanie o zgodę pojawia się najwyżej raz na wczytanie świata, zob. [Uprawnienia świata](/wasm/world-permissions/)) |
| Pola: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (domyślnie 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` pozwala skryptowi ustalić kontekst, w którym działa. Strona `/wasm/permissions/` wyjaśnia znaczenie poszczególnych kontekstów. Do buildu Release wyjątki zgłaszane przez grę docierają jako `WasmRemoteException`, a do buildu Debug w postaci opakowanych wyjątków. Przechwytuj więc `Exception` i odczytuj `GetBaseException()` ([Wyjątki w skrypcie](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| Składowa | Sygnatura |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, ustalany podczas budowania przez symbol `CVR_SCRIPTING_CONTEXT_*`, bez wywołania gry) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (światy: `Any`, propy: `Self` u gracza, który przywołał propa, i `Other` u pozostałych, avatary: `None` w bieżącym buildzie gry) |

### Przestrzeń nazw `CVR`: API gry [#cvr-namespace-game-side-surface]

`Networking` umożliwia wymianę wiadomości między klientami, na których działa ta sama zawartość. W grze ta klasa i `SendType` należą do przestrzeni nazw `CVR`, natomiast w deklaracjach API CCK używanych przez kompilator Unity znajdują się w `WasmScripting`. Dlatego użyj obu dyrektyw `using`. API działa w światach, propach i avatarach, także w skryptach avatarów, choć kopia avatara u gracza, który z niego korzysta, nie może wysyłać wiadomości do pozostałych kopii ([Komunikacja sieciowa](/wasm/networking/#avatar-scripts)).

| Składowa | Sygnatura |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (zdarzenie, do którego można przypisać metodę) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (w bieżącym buildzie gry to pusta implementacja, która nie zwraca rzeczywistego gracza, więc zastosuj [wybór gracza o najniższym identyfikatorze sieciowym](/wasm/networking/#authority-patterns)) |
| `Ping` | właściwość `int` |
| `GetServerStartTime` | `() → long` (w bieżącym buildzie gry zwraca 0) |
| `GetServerUptime` | `() → long` (w bieżącym buildzie gry zwraca aktualny czas uniksowy w ms według zegara gracza) |
| `SendType` | typ wyliczeniowy: `Unreliable`, `UnreliableSequenced`, `Reliable` (w obu pierwszych trybach brak gwarancji dostarczenia) |

Statyczna klasa `LocalPlayer` reprezentuje gracza korzystającego z danego klienta gry. Jest dostępna w światach i propach. W avatarach działają tylko składowe `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` i metody odczytu klasy `CharacterController`.

| Składowa | Sygnatura |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kamera musi należeć do tej samej zawartości co skrypt) |
| `Respawn` | `() → void` |

Statyczna klasa `LocalPlayer.CharacterController` odpowiada za ruch i fizykę lokalnego gracza. Ma około 140 składowych, które opisano na stronie [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Składowa | Sygnatura |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` i przeciążenie bez rotacji |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | zob. wskazana strona |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Odczyt i zapis ustawień chodzenia, latania, pływania, skakania, grawitacji i podłoża | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` to uchwyt do lokalnego lub innego gracza.

| Składowa | Sygnatura |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (wymaga uprawnienia `AccessUserIdentity`) |
| `GetUsername` | `() → string` (bez dodatkowych uprawnień) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (zgłaszają wyjątek w tym buildzie, przechwytuj `Exception` zamiast `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` i `Portal` to uchwyty do zawartości użytkowników, a nazwy ich składowych są zgodne z konwencją `Get*()`.

| Składowa | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statyczne) | `() → Avatar[]` | `() → Prop[]` | nie dotyczy |
| `GetCurrentAvatar` / `GetCurrentProp` (statyczne) | `() → Avatar` | `() → Prop` | nie dotyczy |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | właściwość `Spawner → Player` |
| `GetName` / `GetContentId` | obie `() → string` | obie `() → string` | nie dotyczy |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | tak samo | właściwości `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | nie dotyczy | nie dotyczy | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | nie dotyczy | nie dotyczy | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | nie dotyczy | nie dotyczy | `() → bool` |
| `Destroy` | nie dotyczy | `() → void` | nie dotyczy |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | nie dotyczy |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | obie | obie | nie dotyczy |

`AvatarPoint` określa punkt widoku lub pozycję źródła głosu gracza. Punkt widoku jest obiektem podrzędnym kości głowy avatara, dlatego jego kierunek do przodu odpowiada orientacji tej kości i może różnić się od kierunku kamery. Do celowania wzdłuż celownika użyj `Camera.main`. Szczegóły opisuje [sekcja AvatarPoint na stronie API CVR](api/cvr-bindings.md#avatarpoint).

| Składowa | Sygnatura |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` to uchwyt do bieżącego świata dostępny wyłącznie w światach. W bieżącym buildzie gry każda składowa zgłasza wyjątek w skryptach światów (w logu pojawia się `NotImplementedException`, ale skrypt otrzymuje `WasmRemoteException`, w buildzie Debug opakowany w inny wyjątek). Przechwytuj więc `Exception` albo pomiń to API.

| Składowa | Sygnatura |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | właściwość `string` |

Statyczna klasa `WorldSettings` jest dostępna tylko w światach.

| Składowa | Sygnatura |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Statyczna klasa `CVRInput` udostępnia sygnały sterowania gracza we wszystkich typach zawartości. Gra uwzględnia zmiany wprowadzone metodami `Set*` tylko wtedy, gdy skrypt świata wywołuje je w `OnInputReady`. Szczegóły opisuje strona [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` i `CVRPortableCamera` istnieją tylko w deklaracjach API CCK używanych przez kompilator Unity. API używane podczas budowania skryptu nie zawiera żadnej z tych klas, więc skrypt z odwołaniem do nich kompiluje się w Unity, ale w CCK powoduje błąd budowania (`CS0246` lub `CS0103`, lub `CS0234` przy zapisie `CVR.CVRCamera`). Użyj `Camera.main` oraz własnych kamer (więcej na stronie [Kamery CVR](/wasm/api/cvr-camera/)). Metoda `CVRUtils.CrashVM()` służy do celowego zatrzymania skryptów zawartości i istnieje tylko w buildzie WASM, więc umieść ją wewnątrz `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Składowa | Sygnatura |
|---|---|
| `IsDestroyed` (metoda rozszerzająca typ `object`) | `() → bool` (zwraca wartość true, gdy obiekt wskazywany przez referencję został zniszczony, sprawdzenie `obj == null` daje ten sam wynik) |

Wykaz obejmuje całe API dodane przez CVR. Poza nim asystent AI może korzystać tylko ze standardowego API UnityEngine i opisanego wyżej standardowego API `WasmScripting`. Pozostałe wywołania są wymyślone i asystent powinien odmówić ich użycia.

## Adresy stron dokumentacji dla asystenta AI [#urls-to-feed-the-ai-or-have-it-fetch]

Poniższe strony zawierają informacje, na które warto przeznaczyć część okna kontekstu asystenta.

| Strona | Zawartość przydatna asystentowi |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Wszystkie składowe API CVR według kategorii. |
| `/wasm/api/unity-surface/` | Działanie API Unity w skryptach, dozwolony zakres modyfikacji obiektów, typy i składowe dostępne tylko w światach, limity bezpieczeństwa i właściwe nazwy z Unity 2022. |
| `/wasm/api/types/` | Osobna strona dla każdego typu, obejmująca wszystkie składowe z powiązaniami i typy zawartości, w których działają, na przykład `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | Ograniczenia środowiska izolowanego, które pozwalają uniknąć wielokrotnych pytań o przyczynę niedziałania np. `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` i inne atrybuty. |
| `/wasm/events/` | Dokładne nazwy i sygnatury zdarzeń. |
| `/wasm/permissions/` | Dozwolone wywołania i dostęp do obiektów w światach, propach i avatarach. |
| `/wasm/world-permissions/` | Pytanie gracza o uprawnienia `AccessUserIdentity`, `FileStorageApiAllowed` i limit miejsca na dane oraz obsługa częściowej zgody. |
| `/wasm/unity-events-rewiring/` | Szczegółowy opis działania `[ExternallyVisible]` i skutków pominięcia atrybutu. |
| `/wasm/serialization/` | Działanie `[WasmSerialized]` i wykaz wartości z panelu Inspector, które trafiają do skryptu. |
| `/wasm/networking/` | Przeciążenia `Networking.SendMessage`, przykłady użycia `BufferWriter` i `BufferReader` oraz tryby wysyłania. |
| `/wasm/api/buffer-reader-writer/` | Dokładna składnia pakowania i rozpakowywania wiadomości (narzędzia AI często wymyślają przeciążenia). |
| `/wasm/errors-and-debugging/` | Wszystkie identyfikatory błędów walidatora wraz ze sposobami ich usunięcia oraz analiza logu gry, gdy skrypt się kompiluje, ale nie działa. |
| `/wasm/examples/` i `/wasm/examples/ports/` | Działające wzorce, w tym przykłady przenoszenia skryptów z UdonSharp na WASM. |

Jeśli narzędzie może pobierać strony internetowe (Claude przez WebFetch, Gemini przez odwołania do źródeł, ChatGPT przez przeglądanie internetu), poleć mu pobrać strony pod tymi adresami, aby korzystało z dokumentacji zamiast opierać się na danych treningowych.

## Wskazówki dla poszczególnych narzędzi [#tool-specific-notes]

| Narzędzie | Miejsce na blok ograniczeń | Typowe problemy i wskazówki |
| --- | --- | --- |
| Claude | Instrukcje projektu, z adresami stron w sekcji „Odsyłacze” tego samego bloku. Włącz WebFetch i poleć asystentowi przeczytać stronę z powiązaniami przed odpowiedzią na pytania o API. | Generuje długie komentarze dokumentacyjne XML, więc poproś o komentarze jednowierszowe bez bloków `<summary>`. Po zapoznaniu się z jednym przykładem użycia `BufferWriter` i `BufferReader` poprawnie stosuje te wzorce. |
| Gemini | Konfiguracja Gem. Odwołanie do adresu publicznej dokumentacji sprawdza się w praktyce. | Szybciej wraca do propozycji w rodzaju „użyję po prostu `System.Net.Http`”, więc co kilka wiadomości poleć mu ponownie oprzeć odpowiedź na dokumentacji. Myli też klasę `Player` z CVR z klasą `VRCPlayerApi` z VRChat. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Instrukcje niestandardowe lub projekt. | Modele rozumujące dobrze planują tabelę znaczników wiadomości, więc poproś o opis formatu binarnego wiadomości przed napisaniem kodu. Model 4o wystarcza do skryptów w jednym pliku. W przypadku większych projektów lepiej zacząć od etapu planowania. |
| Ollama i modele lokalne | Zwięzła sekcja `SYSTEM` pliku Modelfile, ponieważ modele lokalne szybciej tracą kontekst. | Przy zadaniach wykraczających poza najprostszy skrypt unikaj modeli mających mniej niż około 8 miliardów parametrów. Większe zadania podziel na etapy (planowanie wykorzystania API, pisanie i przegląd kodu), z których każdy mieści się w mniejszym oknie kontekstu. |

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

Najczęstszą przyczyną niedziałania skryptu bez komunikatu o błędzie jest brak atrybutu `[ExternallyVisible]` w metodzie przypisanej do komponentu Button. Kod wygląda poprawnie, przechodzi kompilację i daje się przesłać, ale kliknięcie przycisku nie wywołuje reakcji. W kodzie wygenerowanym przez AI odszukaj wszystkie metody wskazane przez `Button.onClick` i sprawdź, czy mają ten atrybut.

Powiązanie `UnityEngine.Input.GetKey(...)` jest dostępne tylko w skryptach światów. W propach i avatarach użyj `CVR.CVRInput.GetButtonDown(CVRButton.X)` lub odczytaj osie `CVRInput.Movement` i `Look`.

`System.IO.File`, `StreamReader` i `Path.Combine` są niedostępne. Trwały zapis danych odbywa się przez `WasmScripting.FileStorage` wyłącznie w skryptach światów. Niektórzy asystenci AI wymyślają metodę pomocniczą `FileStorage.WriteAllText`, choć istnieje tylko `WriteFile(name, Span<byte>)` i przeciążenie z argumentem `offset`. Niedostępne są też `HttpClient` i `UnityWebRequest`. W bieżącym buildzie gry nie ma API HTTP dla skryptów, a gra jedynie zapisuje uprawnienie HTTP świata.

Stosowanie wszędzie `async Task` nie pomaga, ponieważ skrypty działają jednowątkowo. Konstrukcja `async/await` działa, ale nie zapewnia równoległego wykonywania kodu, a wątki robocze są niedostępne. Metody `GameObject.Find` i `Transform.Find` mają powiązania (rodzina metod `FindObjectOfType` ich nie ma), ale wyszukiwanie jest powolne, więc lepiej przypisywać referencje w panelu Inspector.

Narzędzia AI trenowane na kodzie UdonSharp z VRChat generują między innymi `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` i `SendCustomNetworkEvent`, które nie mają tu zastosowania. Odpowiedniki opisuje strona [Przenoszenie skryptów z UdonSharp](/wasm/udonsharp-mapping/). Dotyczy to również zdarzenia interakcji VRChat `override void Interact()`, którego w WASM nie ma. Połącz komponent `CVRInteractable` z metodą przez UnityEvent i oznacz metodę atrybutem `[ExternallyVisible]`.

Asystenci zakładają również, że `[WasmSerialized]` zachowuje stan skryptu między wywołaniami metod lub zapisuje go między wizytami. Atrybut jedynie przenosi wartość pola prywatnego z edytora do buildu. Stan podczas działania skryptu przechowuje się w zwykłych polach, a dane, które mają przetrwać do następnej wizyty, zapisuje się przez `FileStorage`.

## Lista kontrolna przed publikacją [#verification-checklist-before-you-ship]

1. Sprawdź, czy deklaracja klasy zawiera `public partial` i czy klasa dziedziczy po `WasmScripting.WasmBehaviour`.
2. Sprawdź, czy każda metoda trwale przypisana do UnityEvent ma modyfikator `public` i atrybut `[ExternallyVisible]` oraz czy nazwy metod przypisanych w panelu Inspector dokładnie odpowiadają nazwom w skrypcie.
3. Upewnij się, że skrypt nie importuje `System.IO`, `System.Net` ani `System.Reflection.Emit` i nie korzysta ze złożonych mechanizmów z `System.Threading.Tasks`.
4. Sprawdź, czy każdemu wywołaniu API Unity i CVR odpowiada składowa na właściwej stronie w `/wasm/api/types/` lub w wykazie `/wasm/api/cvr-bindings/`. Aby szybko skontrolować kod, przekaż AI skrypt wraz z tymi stronami w kontekście i poproś o wskazanie wywołań, których asystent nie potrafi powiązać z dokumentacją.
5. Sprawdź, czy kod sieciowy używa `BufferWriter` i `BufferReader`, a przy odbiorze wiadomości porównuje `sender` z oczekiwanym źródłem (graczem zarządzającym stanem o najniższym identyfikatorze sieciowym, graczem, który przywołał propa, docelowym identyfikatorem itd.) i sprawdza długość wiadomości przed jej odczytem.
6. Sprawdź, czy pola prywatne ustawiane w panelu Inspector mają `[SerializeField]` i czy atrybutu `[WasmSerialized]` nie ma przy licznikach ani tablicach selected[].
7. Upewnij się, że w kodzie nie ma wpisanych na stałe danych poufnych. Model zagrożeń jest taki sam jak w Lua, ponieważ każdy bajt skryptu trafia do każdego klienta.
8. Sprawdź, czy żaden skrypt nie dodaje własnych klas `WasmBehaviour` za pomocą `AddComponent<T>()`, ponieważ ta metoda zgłasza wtedy wyjątek w bieżącym buildzie gry. Umieść skrypt na odpowiednim obiekcie w Unity, wyłącz komponent, jeśli początkowo ma być nieaktywny, i włączaj go z kodu za pomocą `enabled = true`.
9. Przetestuj skrypt również w grze, poza trybem Play Mode w Unity. Świat sprawdź za pomocą Build & Test, a propa prześlij i przywołaj (w bieżącym buildzie gry Build & Test nie przywołuje propów). Działanie komunikacji sieciowej i kodu dostępnego tylko dla właściciela sprawdź na przesłanej zawartości z użyciem drugiego klienta.

## Co zrobić, gdy asystent AI nie może rozwiązać problemu? [#what-to-do-when-the-ai-is-stuck]

Pokaż asystentowi stronę API odpowiedniego typu CVR (na przykład `CVR.Player`), która zawiera dokładne sygnatury. W przypadku składowej Unity przekaż stronę jej typu z informacją o dostępności powiązania i odsyłaczami do dokumentacji Unity. Jeśli to nie wystarczy, poproś o krótki program testowy używający tylko dwóch lub trzech powiązań budzących wątpliwości i prześlij go do gry. Im mniejszy skrypt, tym szybciej można znaleźć przyczynę problemu.

Jeśli problem dotyczy wywoływania metod przez zdarzenia, wklej asystentowi wpisy `[RewireUnityEvents]` z logu budowania. Zwykle widać w nich przyczynę, gdy przycisk podświetla się po wskazaniu, ale kliknięcie nie wywołuje metody.

Jeśli skrypt kompiluje się, ale działa niepoprawnie w grze, przekaż AI plik `Player.log`. [Sekcja dla asystentów AI na stronie Błędy kompilatora i debugowanie](/wasm/errors-and-debugging/#for-ai-assistants) opisuje przebieg diagnostyki, lokalizację logu i wpisy, których należy szukać.

Jeśli jedno narzędzie nie potrafi rozwiązać problemu, wypróbuj inne. Claude, Gemini i ChatGPT mają różne ograniczenia, więc drugi asystent często zauważa przyczynę, która umknęła pierwszemu.

## Powiązane strony [#see-also]

[Pierwszy skrypt WASM](/wasm/quickstart/) pokazuje, jak napisać skrypt ręcznie, a [Pisanie skryptu WASM](/wasm/authoring/) opisuje cały cykl pracy. [Przepinanie wywołań zdarzeń Unity](/wasm/unity-events-rewiring/) szczegółowo wyjaśnia działanie `[ExternallyVisible]`, a [Uprawnienia i kontrola dostępu](/wasm/permissions/) opisują dozwolone wywołania i dostęp do obiektów w poszczególnych typach zawartości. [Przenoszenie skryptów z UdonSharp](/wasm/udonsharp-mapping/) pomaga asystentom AI i twórcom korzystającym z doświadczeń z VRChat, a [Przykłady](/wasm/examples/) zawierają wzorce, z których AI może się uczyć.
