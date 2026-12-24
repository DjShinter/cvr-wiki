---
title: "KI-gestützte Skripterstellung"
description: "Sandbox-Regeln, eine Systemprompt-Vorlage und eine Checkliste für lauffähige CVR-WASM-Skripte mit Claude, Gemini, ChatGPT oder einem lokalen Ollama-Modell."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

KI-Assistenten können CVR-WASM-Skripte schreiben, sofern vor dem ersten Entwurf klar ist, was die Sandbox zulässt. Als Grundlage dienen der folgende Systemprompt und die Übersicht der CVR-spezifischen API. Das erzeugte Skript lässt sich anschließend anhand der Checkliste am Ende der Seite prüfen. Die meisten Fehler gehen auf ein fehlendes `[ExternallyVisible]`, übernommene Muster aus VRChat oder Aufrufe einer nur in Welten verfügbaren API aus einem Prop- oder Avatarskript zurück.

NativeAOT kompiliert den C#-Code eines CVR-WASM-Skripts zu einem `.wasm`-Modul, das im CVR-Client unter [Wasmtime](https://wasmtime.dev) läuft. Die Host-API hat einen kleinen, klar abgegrenzten Umfang. Geht ein KI-Assistent dennoch davon aus, dass die gesamte .NET-Basisklassenbibliothek verfügbar ist, entsteht Code, der sich in einem gewöhnlichen C#-Projekt kompilieren lässt, beim CCK-Build aber am Validator scheitert oder zur Laufzeit ohne Fehlermeldung wirkungslos bleibt.

## Markdown-Fassungen als Dokumentationsquelle [#give-the-assistant-the-raw-pages]

Beim Abruf gerenderter Webseiten erhält der Assistent häufig nur eine Zusammenfassung ohne Codeblöcke. Deshalb eignen sich die Markdown-Fassungen als Grundlage. Sie sind unter der jeweiligen Seitenadresse mit dem Zusatz `.md` abrufbar (zum Beispiel https://cvr.wiki/wasm/api/cvr-input.md). Für ganze Abschnitte stehen https://cvr.wiki/wasm/llms-full.txt und https://cvr.wiki/wasm/api/llms-full.txt zur Verfügung. Unter https://cvr.wiki/llms.txt steht das Seitenverzeichnis. Für Prop-Skripte bietet der [Leitfaden für Prop-Skripte](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) den kürzesten verlässlichen Einstieg. Er gibt für einzelne API-Elemente von Physics, Camera, Input und den CVR-APIs an, ob sie in Props verfügbar sind, und enthält ein funktionierendes Raycast-Beispiel.

## Systemprompt mit Vorgaben für die Skripterstellung [#what-the-ai-must-understand-before-it-writes-a-line]

Der folgende Block wird als Systemprompt hinterlegt, je nach Anwendung in den Projektanweisungen von Claude, im Kontext eines Gems in Gemini, in den benutzerdefinierten Anweisungen von ChatGPT oder unter `SYSTEM` in einem Ollama-Modelfile.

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

## CVR-spezifische Bindungen im Überblick [#cvr-specific-binding-surface-snapshot]

> Diese Übersicht entspricht dem Stand von CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86) und sollte bei jeder neuen CCK-Version erneut geprüft werden. Die Unity-Typen stehen in der [Bindungsübersicht](/wasm/api/bindings-surface/), in der ausschließlich in Welten verfügbare Typen gekennzeichnet sind.

Der größte Teil der API stammt aus Unity. Für Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D und die übrigen Unity-Typen gilt das in der Unity-Dokumentation beschriebene Verhalten, wobei Aufrufe von API-Elementen, die nur in Welten verfügbar sind, in Props und Avataren ohne Wirkung bleiben. Die folgenden Klassen sind Erweiterungen von CVR und deshalb in der Unity-Dokumentation nicht enthalten. Für alle anderen Typen dient die Unity-Dokumentation dem Assistenten als Referenz.

Die Tabellen geben einen knappen Überblick über die verfügbaren API-Elemente, ihre Parameter und ihre Rückgabewerte. Für komplexere Skripte sollten dem Assistenten vor dem Entwurf die jeweiligen API-Referenzen mit den Einzelheiten vorliegen.

### Basisklasse und Laufzeitdienste im Namensraum `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

WASM-Skripte erben von der Basisklasse `WasmBehaviour`.

| API-Element | Signatur | Hinweise |
|---|---|---|
| `[ExternallyVisible]` (Attribut für Methoden) | keine | Erforderlich für öffentliche Methoden, die Ziel eines persistenten UnityEvent-Aufrufs oder eines Aufrufs durch `TriggerScriptEvent` sind. Ohne das Attribut bleibt der Aufruf wirkungslos. |
| `[WasmSerialized]` (Attribut für Felder) | keine | Erhält den Feldwert über das Speichern und erneute Laden hinweg. Für den Laufzeitzustand zwischen Callbacks genügen gewöhnliche Felder. |

`Networking` dient als Nachrichtenkanal zwischen Clients, auf denen derselbe Inhalt ausgeführt wird. Die API steht in Welten, Props und Avataren zur Verfügung und funktioniert auch in Avatarskripten, weil ihre Aufrufe keiner Zugriffsprüfung unterliegen.

| API-Element | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (Ereignis, dem ein Delegate zugewiesen werden kann) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (Platzhalter im aktuellen Spiel-Build ohne gültigen Spieler als Rückgabewert. Die Zuständigkeit lässt sich anhand der [niedrigsten Netzwerk-ID](/wasm/networking/#authority-patterns) bestimmen.) |
| `Ping` | Eigenschaft vom Typ `int` |
| `GetServerStartTime` | `() → long` (Unix-Zeit in ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | Enum mit `Unreliable`, `UnreliableSequenced`, `Reliable` (die ersten beiden Varianten garantieren keine Zustellung) |

`BufferWriter` (eine Klasse mit `IDisposable`) schreibt Nachrichtendaten als Bytes, die sich mit `BufferReader` (einem `ref struct`) wieder auslesen lassen. Die vollständige API ist unter [BufferReader und BufferWriter](/wasm/api/buffer-reader-writer/) dokumentiert.

| API-Element | Signatur |
|---|---|
| Konstruktor von `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` mit `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Konstruktor von `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` funktioniert ähnlich wie ein Schlüssel-Wert-Speicher und ist nur in Welten mit der Berechtigung `WorldPermissions.FileStorageApiAllowed` verfügbar. Die Dateien liegen im Unterordner `ChilloutVR/WorldData/<worldId>/LocalStorage/` des lokalen Anwendungsdatenordners. Im aktuellen Spiel-Build ist zum Anlegen einer Datei zusätzlich `FileStorageReadRawFiles` erforderlich. Fehlt die angeforderte Datei, löst `ReadFile` eine Ausnahme aus. Bei einem Offset größer als 0 hängt `WriteFile` die Daten an das Ende der gesamten Datei an. Einzelheiten dazu stehen unter [Dateispeicher](/wasm/file-storage/).

| API-Element | Signatur |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

Über `WorldPermissions` lassen sich zur Laufzeit Berechtigungen beim Benutzer anfordern.

| API-Element | Signatur |
|---|---|
| `CurrentPermissions` | statisch, Typ `WorldPermissions` (aktuell erteilte Berechtigungen) |
| `Request` | `static (WorldPermissions permissions) → void` (einmal pro Sitzung) |
| Felder · `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (Standardwert 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Mit `WasmUtils` lässt sich der Kontext abfragen, in dem das Skript ausgeführt wird. Die Bedeutung der einzelnen Kontexte ist unter `/wasm/permissions/` beschrieben.

| API-Element | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, beim Build durch das Symbol `CVR_SCRIPTING_CONTEXT_*` festgelegt, ohne Hostaufruf) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (in Welten `Any`, bei Props auf dem Client des Spielers, der das Prop gespawnt hat, `Self`, auf anderen Clients `Other`, bei Avataren im aktuellen Spiel-Build `None`) |

### Spiel-API im Namensraum `CVR` [#cvr-namespace-game-side-surface]

Die statische Klasse `LocalPlayer` repräsentiert den Spieler, der den jeweiligen Client ausführt, und ist in Welten und Props verfügbar. In Avataren lassen sich nur die API-Elemente ohne Zugriffsprüfung nutzen, also `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` und die Lesemethoden von `CharacterController`.

| API-Element | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (die Kamera muss zum Inhalt des Skripts gehören) |
| `Respawn` | `() → void` |

Die statische Klasse `LocalPlayer.CharacterController` ist für Bewegung und Physik des lokalen Spielers zuständig. Die Referenz zu [LocalPlayer.CharacterController](/wasm/api/character-controller/) führt alle rund 140 API-Elemente auf.

| API-Element | Signatur |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` und eine Überladung ohne Rotation |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | siehe Referenzseite |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Lese- und Schreibzugriffe auf Einstellungen für Gehen, Fliegen, Schwimmen, Springen, Schwerkraft und Bodenkontakt | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` ist der Handle-Typ für den lokalen Spieler und für andere Spieler.

| API-Element | Signatur |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (setzt `AccessUserIdentity` voraus) |
| `GetUsername` | `() → string` (ohne zusätzliche Berechtigung) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (lösen in diesem Build `NotImplementedException` aus) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

Die Typen `Avatar`, `Prop` und `Portal` dienen als Handles auf Benutzerinhalte und folgen bei der Benennung ihrer Abfragen dem Muster `Get*()`.

| API-Element | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statisch) | `() → Avatar[]` | `() → Prop[]` | entfällt |
| `GetCurrentAvatar` / `GetCurrentProp` (statisch) | `() → Avatar` | `() → Prop` | entfällt |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | Eigenschaft `Spawner → Player` |
| `GetName` / `GetContentId` | beide `() → string` | beide `() → string` | entfällt |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | wie bei Avatar | Eigenschaften `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | entfällt | entfällt | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | entfällt | entfällt | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | entfällt | entfällt | `() → bool` |
| `Destroy` | entfällt | `() → void` | entfällt |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | entfällt |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | beide | beide | entfällt |

`AvatarPoint` bezeichnet die Blick- oder Sprachposition eines Spielers. Weil die Blickposition dem Kopfknochen des Avatars untergeordnet ist, richtet sie sich nach dessen Vorwärtsrichtung und kann von der Kamerarichtung abweichen. Für das Zielen mit dem Fadenkreuz eignet sich daher `Camera.main`. Weitere Einzelheiten enthält der [Abschnitt zu AvatarPoint in der Referenz der CVR-Hostfunktionen](api/cvr-bindings.md#avatarpoint).

| API-Element | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

Das Handle `World` verweist auf die aktuelle Welt und ist nur in Welten verfügbar. Da im aktuellen Spiel-Build jeder Zugriff auf ein API-Element dieses Typs `NotImplementedException` auslöst, muss die Ausnahme abgefangen oder der Aufruf weggelassen werden.

| API-Element | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | Eigenschaften vom Typ `string` |

Die statische Klasse `WorldSettings` lässt sich ausschließlich in Weltskripten verwenden.

| API-Element | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Die statische Klasse `CVRInput` macht Spielereingaben in allen Inhaltstypen zugänglich. Mit `Set*` lassen sich Eingaben nur dann im Spiel überschreiben, wenn der Aufruf aus der Welt-VM innerhalb von `OnInputReady` erfolgt. Einzelheiten stehen in der Referenz zu [CVRInput](/wasm/api/cvr-input/).

| API-Element | Signatur |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (und die Varianten `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | jeweils `(float) → void` |
| Enum `CVRButton` (Flags, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` und `CVRPortableCamera` sind weiterhin als CCK-Stubs vorhanden. Da im beschriebenen Stand von CCK und Spiel keines ihrer API-Elemente gebunden ist, sollten diese Typen in Skripten unberücksichtigt bleiben. Einzelheiten stehen unter [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| API-Element | Signatur |
|---|---|
| `IsDestroyed` (Erweiterungsmethode für `object`) | `() → bool` (gibt den Wahrheitswert wahr zurück, wenn ein Proxy vom Typ `UnityEngine.Object` auf ein zerstörtes Asset verweist) |

Die Übersicht umfasst alle CVR-spezifischen Bindungen. Jeder weitere Aufruf, den der Assistent vorschlägt, muss aus der regulären UnityEngine-API oder aus dem oben beschriebenen Namensraum `WasmScripting` stammen. Gibt es das API-Element in keiner der beiden Referenzen, soll der Assistent keinen solchen Aufruf erzeugen.

## Dokumentationslinks für den KI-Assistenten [#urls-to-feed-the-ai-or-have-it-fetch]

Die folgenden Seiten liefern genug Details zu API-Aufrufen, um den Platz im Kontext des Assistenten zu rechtfertigen.

| Seite | Inhalt |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Vollständige Referenz der Hostfunktionen im Importmodul `CVR`, nach Kategorien gegliedert. |
| `/wasm/api/unity-surface/` | Die rund 280 verfügbaren Bindungen der Unity-API. |
| `/wasm/api/not-exposed/` | Die von der Sandbox gesperrten APIs. Damit lassen sich wiederholte Rückfragen vermeiden, etwa dazu, warum `File.WriteAllText` nicht funktioniert. |
| `/wasm/api/available-attributes/` | Referenz zu `[WasmSerialized]`, `[ExternallyVisible]` und weiteren Attributen. |
| `/wasm/events/` | Genaue Namen und Signaturen der Ereignisse des Enums `ScriptEvent`. |
| `/wasm/permissions/` | Aufteilung der Bindungen auf die Linker sowie Zugriffsprüfungen nach Besitzer und Geltungsbereich. |
| `/wasm/world-permissions/` | Übersicht über Berechtigungen wie `FileStorageApiAllowed` und `AccessUserIdentity`. |
| `/wasm/unity-events-rewiring/` | Der vollständige Ablauf eines Aufrufs mit `[ExternallyVisible]` und das Verhalten bei fehlendem Attribut. |
| `/wasm/serialization/` | Funktionsweise von `[WasmSerialized]` und Abgrenzung zwischen Laufzeitzustand und gespeichertem Zustand. |
| `/wasm/networking/` | Überladungen von `Networking.SendMessage`, Beispiele für den Einsatz von `BufferWriter` und `BufferReader` sowie die verfügbaren Sendetypen. |
| `/wasm/api/buffer-reader-writer/` | Genaue Syntax zum Schreiben und Lesen von Nachrichten, für die KI-Assistenten häufig nicht vorhandene Überladungen vorschlagen. |
| `/wasm/errors-and-debugging/` | Alle Validator-IDs mit den zugehörigen Lösungen und Hinweise zur Auswertung des Spiellogs, wenn sich ein Skript kompilieren lässt, im Spiel aber fehlschlägt. |
| `/wasm/examples/` und `/wasm/examples/ports/` | Ausgearbeitete Muster, darunter Portierungen von UdonSharp nach WASM. |

Unterstützt der Assistent den Abruf von Webseiten (Claude mit WebFetch, Gemini mit Grounding, ChatGPT mit Websuche), sollte er diese URLs abrufen. So kann er seine Antworten auf die Dokumentation stützen, ohne auf seine Trainingsdaten angewiesen zu sein.

## Einrichtung nach KI-Assistent [#tool-specific-notes]

### Claude [#claude]

Die Projektanweisungen eignen sich für den Block mit den Vorgaben. Die URLs lassen sich dort im selben Block unter „Referenzen“ ergänzen. Damit Claude die Bindungsübersicht vor Antworten auf API-Fragen liest, muss WebFetch aktiviert und die entsprechende Anweisung hinterlegt sein.

Claude neigt zu XML-Dokumentationskommentaren, die sich über mehrere Absätze erstrecken. Die Anweisungen sollten Kommentare deshalb auf jeweils eine Zeile begrenzen und Docstrings sowie `<summary>`-Blöcke ausschließen. Sobald Claude je ein Beispiel für `BufferWriter` und `BufferReader` vorliegt, setzt der Assistent diese Muster gut um.

### Gemini [#gemini]

Der Block mit den Vorgaben lässt sich in einem Gem hinterlegen. Da Gemini früher als Claude wieder Aufrufe aus `System.Net.Http` vorschlägt, sollte die Dokumentation nach jeweils einigen Nachrichten erneut als Grundlage herangezogen werden. Das Grounding über die öffentliche URL der Dokumentation funktioniert zuverlässig.

Schon im ersten Entwurf lohnt sich ein Abgleich der Methoden, weil Gemini die CVR-Klasse `Player` gelegentlich mit `VRCPlayerApi` aus VRChat verwechselt und Methoden der jeweils anderen Klasse verwendet.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

Der Block mit den Vorgaben kann in den benutzerdefinierten Anweisungen oder in einem Projekt hinterlegt werden. Die Reasoning-Modelle o1 und o3 eignen sich gut für den Entwurf der Tabelle mit den Nachrichtentags und sollten das Übertragungsformat genau beschreiben, bevor sie Code erzeugen. Für Skripte in einer einzelnen Datei genügt 4o, während Entwürfe mit mehreren Behaviours von einer eigenen Planungsphase profitieren.

### Ollama und lokale Modelle [#ollama--local-models]

Im Modelfile wird der Block mit den Vorgaben unter `SYSTEM` hinterlegt. Eine knappe Fassung ist sinnvoll, weil lokale Modelle den Zusammenhang bei längerem Kontext schneller verlieren. Für Aufgaben, die über ein sehr einfaches Skript hinausgehen, sind Modelle mit mindestens etwa acht Milliarden Parametern zu bevorzugen.

Bei größeren Aufgaben lassen sich die Auswahl der benötigten APIs, das Schreiben des Skripts und die abschließende Prüfung auf getrennte Durchgänge verteilen. Pro Durchgang genügt so ein kleineres Kontextfenster als bei gemeinsamer Bearbeitung aller drei Aufgaben.

## Prompt-Vorlage für eine Skriptanfrage [#a-user-message-prompt-template]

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

Wenn das Modell die vorgesehenen Bindungen zuerst auflistet und eine Bestätigung abwartet, fallen die meisten erfundenen API-Aufrufe bereits vor dem ersten Entwurf auf.

## Typische Fehler in KI-generierten Skripten [#common-pitfalls-ai-assistants-fall-into]

Am häufigsten bleibt ein Klick ohne Fehlermeldung wirkungslos, weil an der Zielmethode der Schaltfläche `[ExternallyVisible]` fehlt. Der Code wirkt korrekt und lässt sich kompilieren und hochladen. Erst beim Betätigen der Schaltfläche zeigt sich, dass der Aufruf ausbleibt. Deshalb sollten alle von der KI erzeugten Zielmethoden für `Button.onClick` auf das Attribut geprüft werden.

`UnityEngine.Input.GetKey(...)` ist ausschließlich für Weltskripte gebunden. In Props und Avataren lassen sich Eingaben mit `CVR.CVRInput.GetButtonDown(CVRButton.X)` oder über die Achsen `CVRInput.Movement` und `Look` abfragen.

`System.IO.File`, `StreamReader` und `Path.Combine` sind nicht verfügbar. Für die dauerhafte Speicherung ist `WasmScripting.FileStorage` vorgesehen. Manche KI-Assistenten schlagen die nicht vorhandene Hilfsmethode `FileStorage.WriteAllText` vor, obwohl es zum Schreiben nur `WriteFile(name, Span<byte>)` und eine Überladung mit `offset` gibt. Auch für `HttpClient` und `UnityWebRequest` fehlen die Bindungen. Die HTTP-API von CVR setzt die unter `/wasm/world-permissions/` beschriebene Weltberechtigung voraus.

Ein durchgängiger Einsatz von `async Task` bringt keinen Vorteil, weil der Gast nur einen Thread nutzt. `async/await` wird unterstützt, ermöglicht jedoch keine parallele Ausführung, und Worker-Threads sind nicht verfügbar. Von `UnityEngine.Object.Find` und `GameObject.Find` ist trotz vorhandener Bindungen abzuraten, da diese Suchen zur Laufzeit langsam sind. Referenzen lassen sich besser im Inspector zuweisen.

Mit UdonSharp-Code aus VRChat trainierte Assistenten erzeugen Aufrufe und Attribute wie `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` und `SendCustomNetworkEvent`, die in CVR-WASM-Skripten nicht funktionieren. Entsprechungen für die Portierung sind in der [UdonSharp-Zuordnung](/wasm/udonsharp-mapping/) dokumentiert. Auch das VRChat-Interaktionsereignis `override void Interact()` gibt es in WASM nicht. Für die entsprechende Interaktion wird ein `CVRInteractable` über ein UnityEvent mit einer Methode verknüpft, die `[ExternallyVisible]` trägt.

KI-Assistenten setzen `[WasmSerialized]` mitunter in der Annahme ein, das Attribut erhalte den Laufzeitzustand zwischen Methodenaufrufen. Es dient ausschließlich zum Speichern und Laden. Für den Laufzeitzustand genügen gewöhnliche Felder.

## Checkliste vor der Veröffentlichung [#verification-checklist-before-you-ship]

1. Prüfen, ob die Klasse als `public partial` deklariert ist und von `WasmScripting.WasmBehaviour` erbt.
2. Sicherstellen, dass jede Zielmethode eines persistenten UnityEvent-Listeners als `public` deklariert ist und `[ExternallyVisible]` trägt. Die Zuweisungen im Inspector mit den genauen Methodennamen im Skript abgleichen.
3. Sicherstellen, dass das Skript `System.IO`, `System.Net` und `System.Reflection.Emit` nicht importiert und keine aufwendigen Konstruktionen mit `System.Threading.Tasks` verwendet.
4. Jeden Aufruf einer Unity- oder CVR-API mit dem passenden Eintrag in `/wasm/api/cvr-bindings/` oder `/wasm/api/unity-surface/` abgleichen. Für eine schnelle Stichprobe das Skript zusammen mit den Bindungsseiten an den Assistenten übergeben und alle Aufrufe ohne belegte Bindung markieren lassen.
5. Im Netzwerkcode `BufferWriter` und `BufferReader` verwenden und beim Empfang sicherstellen, dass `sender` der erwarteten Quelle entspricht. Das kann etwa der zuständige Spieler mit der niedrigsten Netzwerk-ID, der Spieler, der das Prop gespawnt hat, oder der Spieler mit einer bestimmten Ziel-ID sein.
6. `[WasmSerialized]` auf Felder beschränken, deren Werte beim Speichern und Laden erhalten bleiben müssen. Zähler und selected[]-Arrays als gewöhnliche Felder belassen.
7. Sicherstellen, dass im Skript keine Geheimnisse fest hinterlegt sind. Es gilt dasselbe Bedrohungsmodell wie bei Lua, weil jedes Byte des Skripts an jeden Client übermittelt wird.

## Fehlerbehebung mit KI-Assistenten [#what-to-do-when-the-ai-is-stuck]

Die auf den Bindungsseiten genannten CCK-Stubs (zum Beispiel `CVR.Player`) enthalten die tatsächlichen Methodensignaturen und können dem Assistenten als Referenz dienen. Falls das nicht ausreicht, kann ein kleines, vom Assistenten erstelltes Testprogramm hochgeladen werden, das nur die zwei oder drei fraglichen Bindungen verwendet. Je kleiner das Skript ist, desto schneller lässt sich das Problem eingrenzen.

Werden Ereignisse nicht an die Zielmethode weitergeleitet, lassen sich die `[RewireUnityEvents]`-Zeilen aus dem Build-Log vom Assistenten auswerten. Wird eine Schaltfläche beim Zeigen hervorgehoben, ohne beim Betätigen einen Aufruf auszulösen, findet sich im Log meist ein Hinweis auf die Ursache.

Lässt sich ein Skript kompilieren, zeigt im Spiel aber ein fehlerhaftes Verhalten, kann der Assistent die Datei `Player.log` des Spiels auswerten. Der [Abschnitt für KI-Assistenten zu Compilerfehlern und Debugging](/wasm/errors-and-debugging/#for-ai-assistants) beschreibt den Ablauf, den Speicherort des Logs und die relevanten Zeilen.

Wenn ein Assistent das Problem nicht lösen kann, hilft oft die unabhängige Einschätzung eines anderen, da Claude, Gemini und ChatGPT unterschiedliche Fehler übersehen.

## Verwandte Themen [#see-also]

Der [Schnellstart](/wasm/quickstart/) führt durch das manuelle Schreiben eines Skripts, während der Leitfaden zur [Skripterstellung](/wasm/authoring/) dessen gesamten Lebenszyklus behandelt. Die [Umleitung von Unity-Ereignissen](/wasm/unity-events-rewiring/) erläutert die Funktion von `[ExternallyVisible]` über den gesamten Aufruf hinweg. Die Seite zu [Berechtigungen](/wasm/permissions/) erklärt, wie die Bindungen auf die Linker verteilt sind und welche Zugriffsprüfungen nach Besitzer und Geltungsbereich gelten. Die [UdonSharp-Zuordnung](/wasm/udonsharp-mapping/) unterstützt Entwickler und KI-Assistenten beim Umstieg von VRChat. Die [Beispiele](/wasm/examples/) liefern Muster, an denen sich der Assistent orientieren kann.
