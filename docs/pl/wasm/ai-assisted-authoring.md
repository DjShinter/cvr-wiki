---
title: "Pisanie skryptów z pomocą AI"
description: "Jak używać Claude, Gemini, ChatGPT lub lokalnego modelu Ollama do pisania skryptów WASM dla CVR, które się kompilują i działają. Zasady środowiska izolowanego, gotowy prompt systemowy i lista kontrolna."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

Asystent AI może napisać skrypt WASM dla CVR, jeśli na początku wyjaśnisz mu ograniczenia środowiska izolowanego. Daj mu poniższy prompt systemowy i zestawienie API dostępnego w CVR, a potem sprawdź wynik według listy kontrolnej pod koniec strony. Najczęściej problemy wynikają z braku `[ExternallyVisible]`, nawyków przeniesionych z VRChat albo użycia w rekwizycie lub awatarze wywołań dostępnych tylko w światach.

NativeAOT kompiluje skrypty C# do modułów `.wasm`, które klient CVR uruchamia w [Wasmtime](https://wasmtime.dev). Host udostępnia niewielki, ściśle określony zestaw funkcji. Asystenci AI zakładają, że mają do dyspozycji całą bibliotekę standardową .NET (BCL), i potrafią napisać kod, który przechodzi kompilację w zwykłym projekcie C#, ale odpada przy walidacji podczas kompilacji w CCK albo nic nie robi w grze i nie zgłasza błędu.

## Udostępnij asystentowi strony w formacie Markdown

Narzędzia do pobierania stron często zwracają streszczenie wyrenderowanego tekstu bez bloków kodu. Podaj asystentowi wersję w Markdown. Dopisz `.md` do adresu dowolnej strony (na przykład https://cvr.wiki/wasm/api/cvr-input.md) albo podaj adresy https://cvr.wiki/wasm/llms-full.txt i https://cvr.wiki/wasm/api/llms-full.txt, jeśli potrzebujesz całych działów, oraz https://cvr.wiki/llms.txt, jeśli potrzebujesz spisu stron. Przy pisaniu skryptu do rekwizytu wystarczy na początek [Poradnik pisania skryptów do rekwizytów](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md). Podaje dostępność poszczególnych składowych Physics, Camera, Input i API CVR oraz działający przykład rzutowania promienia.

## Co AI musi wiedzieć przed napisaniem pierwszej linijki [#what-the-ai-must-understand-before-it-writes-a-line]

Wklej poniższy tekst jako prompt systemowy. W Claude użyj instrukcji projektu, w Gemini kontekstu Gem, w ChatGPT instrukcji niestandardowych, a w Ollama wpisu `SYSTEM` w pliku Modelfile.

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
    needs special treatment.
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

## Zestawienie powiązań właściwych dla CVR [#cvr-specific-binding-surface-snapshot]

> Zestawienie dotyczy CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86). Sprawdzaj je po każdym wydaniu CCK. Powiązania Unity znajdziesz na stronie [Wykaz powiązań](/wasm/api/bindings-surface/), gdzie oznaczono typy dostępne tylko w światach.

Większość API pochodzi z Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D i pozostałe typy działają tak, jak opisuje dokumentacja Unity. Składowe dostępne tylko w światach nic nie robią w rekwizytach i awatarach. Poniższe klasy dodaje CVR, więc nie znajdziesz ich w dokumentacji Unity. Przy pozostałych klasach asystent może korzystać z dokumentacji Unity.

W tabelach sprawdzisz, czy dana składowa istnieje, jakie argumenty przyjmuje i co zwraca. Przed zleceniem bardziej złożonego skryptu podaj asystentowi odsyłacze do szczegółowej dokumentacji poszczególnych API.

### Przestrzeń nazw `WasmScripting`: klasa bazowa i funkcje środowiska uruchomieniowego

Twoje skrypty dziedziczą po klasie bazowej `WasmBehaviour`.

| Składowa | Sygnatura | Uwagi |
|---|---|---|
| `[ExternallyVisible]` (atrybut metody) | brak | Wymagany na każdej metodzie publicznej wywoływanej przez trwałe wywołania zdarzeń Unity lub przez `TriggerScriptEvent`. Bez niego wywołanie nic nie robi. |
| `[WasmSerialized]` (atrybut pola) | brak | Pozwala odtworzyć wartość pola przy wczytaniu. Stan między wywołaniami metod trzymaj w zwykłych polach. |

`Networking` pozwala przesyłać wiadomości między klientami, którzy uruchomili tę samą zawartość. Jest dostępny w światach, rekwizytach i awatarach. Jego wywołania działają także w skryptach awatarów, bo nie sprawdzają dostępu.

| Składowa | Sygnatura |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (zdarzenie, do którego możesz przypisać funkcję) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (w obecnej kompilacji gry nie zwraca rzeczywistego gracza. Zamiast tego [wybierz gracza o najniższym identyfikatorze sieciowym](/wasm/networking/#authority-patterns)) |
| `Ping` | właściwość `int` |
| `GetServerStartTime` | `() → long` (czas uniksowy w milisekundach) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | typ wyliczeniowy `Unreliable`, `UnreliableSequenced`, `Reliable` (pierwsze dwa tryby wysyłają bez gwarancji dostarczenia) |

`BufferWriter` (klasa implementująca `IDisposable`) i `BufferReader` (struktura `ref struct`) zapisują i odczytują bajty wiadomości. Pełny opis znajdziesz na stronie [BufferReader i BufferWriter](/wasm/api/buffer-reader-writer/).

| Składowa | Sygnatura |
|---|---|
| konstruktor `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)`, przy ograniczeniu `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| konstruktor `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` działa podobnie do magazynu klucz-wartość. Jest dostępne tylko w światach i wymaga uprawnienia `WorldPermissions.FileStorageApiAllowed`. Pliki znajdują się w `ChilloutVR/WorldData/<worldId>/LocalStorage/` w folderze lokalnych danych aplikacji. W obecnej kompilacji gry utworzenie pliku wymaga również `FileStorageReadRawFiles`, `ReadFile` zgłasza wyjątek przy próbie odczytu nieistniejącego pliku, a `WriteFile` z przesunięciem większym od 0 dopisuje dane na końcu pliku. Szczegóły znajdziesz na stronie [Przechowywanie plików](/wasm/file-storage/).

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

`WorldPermissions` prosi gracza o uprawnienia podczas działania skryptu.

| Składowa | Sygnatura |
|---|---|
| `CurrentPermissions` | statyczna właściwość `WorldPermissions` (aktualnie przyznane uprawnienia) |
| `Request` | `static (WorldPermissions permissions) → void` (raz na sesję) |
| Pola: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (domyślnie 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` pozwala skryptowi ustalić, w jakim kontekście działa. Na stronie `/wasm/permissions/` znajdziesz opis każdego kontekstu.

| Składowa | Sygnatura |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, ustalany podczas kompilacji przez symbol `CVR_SCRIPTING_CONTEXT_*`, bez wywołania hosta) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (światy: `Any`, rekwizyty: `Self` u gracza, który przywołał obiekt, i `Other` u pozostałych, awatary: `None` w obecnej kompilacji gry) |

### Przestrzeń nazw `CVR`: API gry

Statyczna klasa `LocalPlayer` reprezentuje gracza korzystającego z tego klienta. Jest dostępna w światach i rekwizytach. W awatarach działają tylko składowe, które nie sprawdzają dostępu, czyli `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` i metody odczytu z `CharacterController`.

| Składowa | Sygnatura |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (kamera musi należeć do twojej zawartości) |
| `Respawn` | `() → void` |

Statyczna klasa `LocalPlayer.CharacterController` obsługuje ruch i fizykę lokalnego gracza. Ma około 140 składowych. Wszystkie znajdziesz na stronie [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Składowa | Sygnatura |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` oraz przeciążenie bez obrotu |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | zobacz dokumentację klasy |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Odczyt i zapis ustawień chodzenia, latania, pływania, skakania, grawitacji i kontaktu z podłożem | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` to uchwyt lokalnego lub innego gracza.

| Składowa | Sygnatura |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (wymaga `AccessUserIdentity`) |
| `GetUsername` | `() → string` (bez dodatkowych uprawnień) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (w tej kompilacji zgłaszają `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` i `Portal` to uchwyty do zawartości użytkownika. Ich metody odczytu stosują konwencję nazw `Get*()`.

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

`AvatarPoint` określa punkt widzenia gracza lub pozycję, z której dochodzi jego głos. Punkt widzenia jest obiektem potomnym kości głowy awatara, więc jego kierunek wynika z obrotu kości i może się różnić od kierunku kamery. Do wyznaczenia kierunku celownika użyj `Camera.main`. Szczegóły znajdziesz w [sekcji AvatarPoint na stronie Funkcje hosta CVR](api/cvr-bindings.md#avatarpoint).

| Składowa | Sygnatura |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` to uchwyt bieżącego świata dostępny tylko w skryptach światów. W obecnej kompilacji gry każda jego składowa zgłasza `NotImplementedException`, więc obsłuż ten wyjątek albo pomiń wywołanie.

| Składowa | Sygnatura |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | właściwość `string` |

Statyczna klasa `WorldSettings` jest dostępna tylko w światach.

| Składowa | Sygnatura |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Statyczna klasa `CVRInput` udostępnia sygnały sterowania gracza w każdym rodzaju zawartości. Zmiany wprowadzane przez `Set*` docierają do gry tylko z maszyny wirtualnej świata i tylko wewnątrz `OnInputReady`. Zobacz [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` i `CVRPortableCamera` nadal istnieją w CCK jako klasy z pustą implementacją. Ta wersja CCK i obecna kompilacja gry nie udostępniają żadnej ich składowej, więc ich nie używaj. Szczegóły znajdziesz na stronie [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions`

| Składowa | Sygnatura |
|---|---|
| `IsDestroyed` (metoda rozszerzająca `object`) | `() → bool` (zwraca prawdę, gdy obiekt pośredniczący `UnityEngine.Object` wskazuje na usunięty zasób) |

To wszystkie powiązania właściwe dla CVR. Jeśli asystent chce użyć czegoś spoza tego zestawienia, powinien sięgać po standardowe API UnityEngine albo opisane wyżej `WasmScripting`. Jeśli nie potrafi wskazać źródła wywołania, powinien je pominąć.

## Adresy stron dla asystenta AI

Wybierz strony, które przydadzą się asystentowi przy pisaniu danego skryptu.

| Strona | Co znajdzie na niej asystent |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Wszystkie funkcje hosta z modułu importu `CVR`, pogrupowane według zastosowania. |
| `/wasm/api/unity-surface/` | Około 280 powiązań API Unity dostępnych dla skryptów. |
| `/wasm/api/not-exposed/` | Ograniczenia środowiska izolowanego. Zajrzyj tu, jeśli zastanawiasz się na przykład, czemu `File.WriteAllText` nie działa. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` i inne atrybuty. |
| `/wasm/events/` | Dokładne nazwy i sygnatury zdarzeń z typu wyliczeniowego `ScriptEvent`. |
| `/wasm/permissions/` | Różnice między linkerami oraz sprawdzanie właściciela i zakresu dostępu. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` i inne uprawnienia. |
| `/wasm/unity-events-rewiring/` | Jak działa `[ExternallyVisible]` i co się dzieje, gdy go brakuje. |
| `/wasm/serialization/` | Jak działa `[WasmSerialized]` i czym stan podczas działania skryptu różni się od stanu zapisywanego. |
| `/wasm/networking/` | Przeciążenia `Networking.SendMessage`, sposoby użycia `BufferWriter` i `BufferReader` oraz tryby wysyłania. |
| `/wasm/api/buffer-reader-writer/` | Dokładna składnia zapisu i odczytu wiadomości. Asystenci AI często wymyślają przeciążenia. |
| `/wasm/errors-and-debugging/` | Każdy identyfikator błędu walidatora wraz ze sposobem naprawy, a także wskazówki, jak czytać log gry, gdy skrypt się kompiluje, ale nie działa. |
| `/wasm/examples/` i `/wasm/examples/ports/` | Działające przykłady, w tym przenoszenie skryptów z UdonSharp na WASM. |

Jeśli twoje narzędzie może pobierać strony (Claude przez WebFetch, Gemini przez korzystanie ze źródeł, ChatGPT przez przeglądanie internetu), poleć mu pobrać te adresy, aby odpowiedź opierała się na dokumentacji.

## Wskazówki dla poszczególnych narzędzi

### Claude

Wklej blok ograniczeń do instrukcji projektu i dodaj w tych samych instrukcjach sekcję z odsyłaczami. Włącz WebFetch i poleć Claude przeczytać stronę powiązań przed odpowiadaniem na pytania o API.

Claude lubi dopisywać wieloakapitowe komentarze dokumentacyjne XML. Poproś więc o komentarze jednowierszowe, bez docstringów i bloków `<summary>`. Zwykle wystarczy pokazać mu po jednym przykładzie użycia `BufferWriter` i `BufferReader`, żeby poprawnie stosował oba wzorce.

### Gemini

Gem z blokiem ograniczeń sprawdza się, ale Gemini szybciej niż Claude wraca do pomysłów w rodzaju „użyję `System.Net.Http`”. Co kilka wiadomości poleć mu ponownie sprawdzić dokumentację. Podanie adresu publicznej dokumentacji sprawdza się jako źródło.

Gemini czasem myli klasę `Player` z CVR z klasą `VRCPlayerApi` z VRChat i miesza ich metody. Warto to wyłapać na początku.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Wklej blok ograniczeń do instrukcji niestandardowych (Custom Instructions) lub do projektu (Project). Modele rozumujące (o1, o3) dobrze radzą sobie z planowaniem tabeli znaczników wiadomości. Poproś je, by rozpisały format przesyłanych danych przed napisaniem kodu. Do skryptu w jednym pliku wystarczy 4o. Przy dłuższych projektach z kilkoma skryptami najpierw poproś o plan.

### Ollama i modele lokalne

Umieść blok ograniczeń w sekcji `SYSTEM` pliku Modelfile. Skróć go, bo modele lokalne szybciej tracą kontekst. Przy skryptach trudniejszych niż zupełnie podstawowe unikaj modeli poniżej około 8 miliardów parametrów.

Większe zadania podziel na etapy. Najpierw zaplanuj, których części API użyjesz, potem napisz kod i na koniec go sprawdź. Każdy etap z osobna wymaga krótszego okna kontekstu niż wszystkie trzy naraz.

## Szablon wiadomości do asystenta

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

Jeśli poprosisz model o wymienienie powiązań i zaczekanie na twoją zgodę przed napisaniem kodu, wyłapiesz większość zmyślonych wywołań API.

## Typowe błędy asystentów AI

Najczęstszą przyczyną cichego błędu jest brak `[ExternallyVisible]` na metodzie przypisanej do przycisku Button. Kod wygląda poprawnie, kompiluje się i daje się przesłać, ale kliknięcia nic nie robią. W kodzie od AI znajdź wszystkie metody przypisane do `Button.onClick` i sprawdź, czy każda ma ten atrybut.

`UnityEngine.Input.GetKey(...)` ma powiązanie tylko w skryptach światów. W rekwizytach i awatarach użyj `CVR.CVRInput.GetButtonDown(CVRButton.X)` albo odczytaj osie `CVRInput.Movement` i `Look`.

`System.IO.File`, `StreamReader` i `Path.Combine` są niedostępne. Do trwałego zapisu danych służy `WasmScripting.FileStorage`. Asystenci czasem wymyślają metodę pomocniczą `FileStorage.WriteAllText`, a do zapisu pliku dostępne jest tylko `WriteFile(name, Span<byte>)` oraz przeciążenie z argumentem `offset`. `HttpClient` i `UnityWebRequest` też nie mają powiązań. CVR udostępnia HTTP pod warunkiem przyznania uprawnienia świata opisanego na stronie `/wasm/world-permissions/`.

Dodawanie wszędzie `async Task` nie przyspieszy skryptu, bo moduł działa w jednym wątku. `async/await` działa bez równoległego wykonywania kodu, a wątki robocze są niedostępne. `UnityEngine.Object.Find` i `GameObject.Find` działają w grze, ale są powolne i lepiej przypisać referencje w panelu Inspector.

Modele uczone na kodzie UdonSharp z VRChat podają na przykład `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` i `SendCustomNetworkEvent`. Żaden z tych elementów nie ma tu zastosowania. Zamienniki opisuje [Przenoszenie skryptów z UdonSharp](/wasm/udonsharp-mapping/). W WASM nie ma też zdarzenia interakcji z VRChat, czyli `override void Interact()`. Podepnij `CVRInteractable` do metody przez UnityEvent i dodaj do metody `[ExternallyVisible]`.

Asystenci zakładają też, że `[WasmSerialized]` przechowuje stan między wywołaniami metod. Ten atrybut służy tylko do zapisu i wczytywania. Stan podczas działania skryptu trzymaj w zwykłych polach.

## Lista kontrolna przed publikacją

1. Sprawdź, czy klasa jest zadeklarowana jako `public partial` i dziedziczy po `WasmScripting.WasmBehaviour`.
2. Sprawdź, czy każda metoda trwale przypisana do UnityEvent jest `public` i ma `[ExternallyVisible]`, a nazwy w przypisaniach w panelu Inspector dokładnie odpowiadają nazwom w skrypcie.
3. Upewnij się, że skrypt nie importuje `System.IO`, `System.Net` ani `System.Reflection.Emit` i nie używa rozbudowanych mechanizmów z `System.Threading.Tasks`.
4. Sprawdź, czy każde wywołanie API Unity lub CVR ma odpowiednik na stronie `/wasm/api/cvr-bindings/` lub `/wasm/api/unity-surface/`. Możesz szybko wyłapać podejrzane miejsca, podając asystentowi skrypt i strony z powiązaniami oraz prosząc o wskazanie wywołań, których nie potrafi tam znaleźć.
5. Sprawdź, czy kod sieciowy używa `BufferWriter` i `BufferReader`, a przy odbiorze weryfikuje `sender` względem oczekiwanego źródła, na przykład gracza o najniższym identyfikatorze sieciowym, gracza, który przywołał rekwizyt, lub wskazanego identyfikatora docelowego.
6. Upewnij się, że `[WasmSerialized]` jest tylko na polach, które trzeba zachować przy zapisie i wczytaniu. Pomiń liczniki i tablice selected[].
7. Sprawdź, czy w kodzie nie ma wpisanych na stałe kluczy ani innych poufnych danych. Model zagrożeń jest taki sam jak w Lua. Każdy bajt twojego skryptu trafia do każdego klienta.

## Co zrobić, gdy asystent utknie

Pokaż mu klasy CCK z pustą implementacją cytowane na stronach powiązań, na przykład `CVR.Player`. Zawierają rzeczywiste sygnatury metod. Jeśli to nie wystarczy, poproś o mały skrypt testowy, który używa tylko dwóch lub trzech powiązań budzących wątpliwości, i go prześlij. Im krótszy skrypt, tym szybciej znajdziesz problem.

Jeśli zdarzenie nie dociera do metody, wklej asystentowi wiersze z `[RewireUnityEvents]` z logu kompilacji. Zwykle znajdziesz tam ślad problemu, gdy przycisk podświetla się po wskazaniu, a kliknięcie nie wywołuje metody.

Jeśli skrypt się kompiluje, ale w grze działa nieprawidłowo, daj asystentowi plik `Player.log` z gry. [Sekcja dla asystentów AI na stronie o błędach kompilatora i debugowaniu](/wasm/errors-and-debugging/#for-ai-assistants) opisuje, jak postępować, gdzie znaleźć log i których wierszy w nim szukać.

Jeśli jedno narzędzie utknie, wypróbuj inne. Claude, Gemini i ChatGPT popełniają różne błędy, więc drugi asystent może zauważyć coś, co umknęło pierwszemu.

## Zobacz też

[Pierwszy skrypt WASM](/wasm/quickstart/) pokazuje, jak napisać skrypt ręcznie, a [Pisanie skryptu WASM](/wasm/authoring/) opisuje cały cykl pracy. [Przepinanie zdarzeń Unity](/wasm/unity-events-rewiring/) wyjaśnia działanie `[ExternallyVisible]`, a [Uprawnienia](/wasm/permissions/) opisują różnice między linkerami oraz sprawdzanie właściciela i zakresu dostępu. [Przenoszenie skryptów z UdonSharp](/wasm/udonsharp-mapping/) pomaga asystentom i twórcom przyzwyczajonym do VRChat, a [Przykłady](/wasm/examples/) zawierają wzorce, które możesz pokazać asystentowi.
