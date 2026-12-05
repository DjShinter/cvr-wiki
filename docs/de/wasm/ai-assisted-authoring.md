---
title: "Skripte mit KI-Unterstützung schreiben"
description: "So bringst du Claude, Gemini, ChatGPT oder ein lokales Ollama-Modell dazu, lauffähige CVR-WASM-Skripte zu schreiben. Mit Sandbox-Regeln, einem Systemprompt zum Einfügen und einer Checkliste für das Ergebnis."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

KI-Assistenten können CVR-WASM-Skripte schreiben, wenn du ihnen vorher sagst, was die Sandbox erlaubt. Gib dem Assistenten den Systemprompt unten und die Übersicht der CVR-spezifischen API. Prüfe das fertige Skript mit der Checkliste am Ende. Die meisten fehlerhaften KI-Skripte scheitern an denselben Dingen: `[ExternallyVisible]` fehlt, der Code übernimmt Muster aus VRChat oder ein Prop- oder Avatarskript macht Aufrufe, die nur in Welten funktionieren.

CVR-WASM-Skripte sind in C# geschrieben. NativeAOT kompiliert sie zu einem `.wasm`-Modul, das im CVR-Client in [Wasmtime](https://wasmtime.dev) läuft. Der Umfang der Host-API ist klein und klar festgelegt. KI-Assistenten gehen oft davon aus, dass die gesamte .NET-Basisklassenbibliothek verfügbar ist. So entsteht Code, der in einem normalen C#-Projekt kompiliert, beim CCK-Build am Validator scheitert oder zur Laufzeit ohne Fehlermeldung wirkungslos bleibt.

## Gib dem Assistenten die Markdown-Seiten

Werkzeuge zum Abrufen von Webseiten liefern oft nur eine Zusammenfassung der gerenderten Seite und lassen die Codeblöcke aus. Gib dem Assistenten deshalb die Markdown-Fassungen. Häng `.md` an die Seitenadresse an (zum Beispiel https://cvr.wiki/wasm/api/cvr-input.md). Für ganze Abschnitte kannst du https://cvr.wiki/wasm/llms-full.txt und https://cvr.wiki/wasm/api/llms-full.txt angeben, für das Seitenverzeichnis https://cvr.wiki/llms.txt. Für ein Prop-Skript ist der [Leitfaden für Prop-Skripte](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) die kürzeste verlässliche Einführung. Er zeigt für einzelne Member von Physics, Camera, Input und den CVR-APIs, was in Props verfügbar ist, und enthält ein funktionierendes Raycast-Beispiel.

## Was die KI vor dem ersten Entwurf wissen muss

Füge den folgenden Block als Systemprompt ein. Verwende dafür die Projektanweisungen in Claude, den Kontext eines Gems in Gemini, die benutzerdefinierten Anweisungen in ChatGPT oder `SYSTEM` in einem Ollama Modelfile.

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

## Übersicht der CVR-spezifischen Bindungen

> Diese Übersicht gilt für CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86). Prüfe sie bei jeder neuen CCK-Version erneut. Die [Bindungsübersicht](/wasm/api/bindings-surface/) führt die Unity-Typen auf und kennzeichnet, welche nur in Welten verfügbar sind.

Der größte Teil der API stammt aus Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D und die übrigen Unity-Typen verhalten sich wie in der Unity-Dokumentation beschrieben. Member, die Welten vorbehalten sind, bleiben in Props und Avataren wirkungslos. Die Klassen unten stammen von CVR und stehen deshalb nicht in der Unity-Dokumentation. Für die übrigen Typen soll sich der Assistent an die Unity-Dokumentation halten.

Die Tabellen zeigen, welche Member es gibt, welche Parameter sie erwarten und was sie zurückgeben. Die einzelnen API-Seiten erklären die Details. Gib dem Assistenten die passenden Links, bevor er ein komplexeres Skript schreibt.

### Basisklasse und Laufzeitdienste im Namensraum `WasmScripting`

`WasmBehaviour` ist die Basisklasse, von der deine Skripte erben.

| Member | Signatur | Hinweise |
|---|---|---|
| `[ExternallyVisible]` (Attribut für Methoden) | keine | Jede öffentliche Methode, die als Ziel eines persistenten Unity-Events oder von `TriggerScriptEvent` dient, braucht das Attribut. Fehlt es, bleibt der Aufruf wirkungslos. |
| `[WasmSerialized]` (Attribut für Felder) | keine | Erhält den Feldwert beim Speichern und Laden. Den Laufzeitzustand zwischen Rückrufen speicherst du in gewöhnlichen Feldern. |

`Networking` überträgt Nachrichten zwischen Clients, auf denen derselbe Inhalt läuft. Es ist in Welten, Props und Avataren verfügbar. Die Aufrufe kommen ohne Zugriffsprüfung aus und funktionieren deshalb auch in Avatarskripten.

| Member | Signatur |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (Ereignis mit zuweisbarem Delegate) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (Platzhalter im aktuellen Spielbuild, liefert keinen echten Spieler. Verwende das [Muster mit der niedrigsten Netzwerk-ID](/wasm/networking/#authority-patterns).) |
| `Ping` | Eigenschaft vom Typ `int` |
| `GetServerStartTime` | `() → long` (Unix-Zeit in ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | Enum mit `Unreliable`, `UnreliableSequenced`, `Reliable` (bei den ersten beiden ist die Zustellung unzuverlässig) |

`BufferWriter` (eine Klasse, `IDisposable`) und `BufferReader` (ein `ref struct`) schreiben und lesen die Bytes einer Nachricht. Die vollständige Referenz findest du unter [BufferReader und BufferWriter](/wasm/api/buffer-reader-writer/).

| Member | Signatur |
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

`FileStorage` ist eine API nur für Welten, die ähnlich wie ein Schlüssel-Wert-Speicher funktioniert. Sie setzt `WorldPermissions.FileStorageApiAllowed` voraus. Die Dateien liegen im Ordner `ChilloutVR/WorldData/<worldId>/LocalStorage/` unterhalb des lokalen Anwendungsdatenordners. Im aktuellen Spielbuild brauchst du zum Anlegen einer Datei zusätzlich `FileStorageReadRawFiles`. `ReadFile` löst bei einem nicht vorhandenen Dateinamen eine Ausnahme aus. `WriteFile` mit einem Offset größer als 0 hängt die Daten ans Dateiende an. Mehr dazu findest du unter [Dateispeicher](/wasm/file-storage/).

| Member | Signatur |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

Mit `WorldPermissions` bittest du den Benutzer zur Laufzeit um Berechtigungen.

| Member | Signatur |
|---|---|
| `CurrentPermissions` | statisch, Typ `WorldPermissions` (aktuell erteilte Berechtigungen) |
| `Request` | `static (WorldPermissions permissions) → void` (einmal pro Sitzung) |
| Felder · `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (Standardwert 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` gibt dem Skript Auskunft darüber, in welchem Kontext es läuft. Unter `/wasm/permissions/` steht, was die einzelnen Kontexte bedeuten.

| Member | Signatur |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, beim Build durch das Symbol `CVR_SCRIPTING_CONTEXT_*` festgelegt, ohne Hostaufruf) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (Welten `Any`, Props beim Spieler, der das Prop gespawnt hat, `Self`, sonst `Other`, Avatare im aktuellen Spielbuild `None`) |

### Spiel-API im Namensraum `CVR`

Die statische Klasse `LocalPlayer` steht für den Spieler auf diesem Client. Sie ist in Welten und Props verfügbar. In Avataren funktionieren nur die Member ohne Zugriffsprüfung. Das sind `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` und die Getter von `CharacterController`.

| Member | Signatur |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (die Kamera muss zu deinem Inhalt gehören) |
| `Respawn` | `() → void` |

Die statische Klasse `LocalPlayer.CharacterController` steuert die Bewegung und Physik des lokalen Spielers. Alle rund 140 Member findest du unter [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Member | Signatur |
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
| Get/Set für Einstellungen zu Laufen, Fliegen, Schwimmen, Springen, Schwerkraft und Bodenkontakt | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` ist ein Handle auf den lokalen oder einen anderen Spieler.

| Member | Signatur |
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

`Avatar`, `Prop` und `Portal` sind Handles auf Inhalte von Benutzern. Ihre Methoden folgen dem Namensmuster `Get*()`.

| Member | Avatar | Prop | Portal |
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

`AvatarPoint` steht für die Blick- oder Sprachposition eines Spielers. Die Blickposition hängt am Kopfknochen des Avatars. Ihre Vorwärtsrichtung folgt daher dem Kopfknochen und kann von der Kamerarichtung abweichen. Zum Zielen mit dem Fadenkreuz verwendest du `Camera.main`. Einzelheiten stehen im [Abschnitt zu AvatarPoint unter CVR-Hostfunktionen](api/cvr-bindings.md#avatarpoint).

| Member | Signatur |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` ist ein Handle auf die aktuelle Welt und nur in Welten verfügbar. Im aktuellen Spielbuild löst jeder Member `NotImplementedException` aus. Fang die Ausnahme ab oder lass den Aufruf weg.

| Member | Signatur |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | Eigenschaften vom Typ `string` |

`WorldSettings` ist statisch und nur in Welten verfügbar.

| Member | Signatur |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Die statische Klasse `CVRInput` stellt Spielereingaben für alle Inhaltstypen bereit. Änderungen über `Set*` erreichen das Spiel nur aus der Welt-VM innerhalb von `OnInputReady`. Mehr dazu findest du unter [CVRInput](/wasm/api/cvr-input/).

| Member | Signatur |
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

`CVRCamera`, `CVRPlayerCamera` und `CVRPortableCamera` gibt es weiterhin als CCK-Stubs. In diesen CCK- und Spielbuilds ist keiner ihrer Member gebunden. Lass sie deshalb weg. Mehr dazu findest du unter [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions`

| Member | Signatur |
|---|---|
| `IsDestroyed` (Erweiterungsmethode für `object`) | `() → bool` (liefert wahr, wenn ein Proxy vom Typ `UnityEngine.Object` auf ein zerstörtes Asset zeigt) |

Damit sind die CVR-spezifischen Bindungen abgedeckt. Jeden weiteren Aufruf sollte der Assistent in der regulären UnityEngine-API oder in `WasmScripting` wie oben nachschlagen. Findet er den Aufruf dort nicht, soll er ihn weglassen.

## URLs für den Assistenten

Diese Seiten liefern dem Assistenten die Referenz für seine Aufrufe.

| Seite | Was der Assistent dort findet |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Alle Hostfunktionen im Importmodul `CVR`, nach Kategorien geordnet. |
| `/wasm/api/unity-surface/` | Den verfügbaren Teil der Unity-API mit rund 280 Bindungen. |
| `/wasm/api/not-exposed/` | Was die Sandbox sperrt. Das erspart Rückfragen dazu, warum etwa `File.WriteAllText` nicht funktioniert. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` und weitere Attribute. |
| `/wasm/events/` | Die genauen Namen und Signaturen der Ereignisse aus dem Enum `ScriptEvent`. |
| `/wasm/permissions/` | Die Aufteilung zwischen den Linkern und die Prüfungen von Besitzer und Geltungsbereich. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` und weitere Berechtigungen. |
| `/wasm/unity-events-rewiring/` | Wie `[ExternallyVisible]` funktioniert und was ohne das Attribut passiert. |
| `/wasm/serialization/` | Wie `[WasmSerialized]` funktioniert und welche Werte zum Laufzeitzustand oder zum gespeicherten Zustand gehören. |
| `/wasm/networking/` | Überladungen von `Networking.SendMessage`, Beispiele für `BufferWriter` und `BufferReader` sowie Sendetypen. |
| `/wasm/api/buffer-reader-writer/` | Die genaue Syntax zum Schreiben und Lesen von Nachrichten. KI-Tools erfinden hier gerne Überladungen. |
| `/wasm/errors-and-debugging/` | Jede Validator-ID mit der passenden Lösung. Die Seite erklärt auch, wie du das Spiellog liest, wenn ein Skript kompiliert, aber im Spiel Probleme macht. |
| `/wasm/examples/` und `/wasm/examples/ports/` | Ausgearbeitete Beispiele, darunter Portierungen von UdonSharp nach WASM. |

Wenn dein Tool Webseiten abrufen kann (Claude mit WebFetch, Gemini mit Grounding, ChatGPT mit Websuche), lass es diese URLs abrufen. So kann es seine Antworten auf die Dokumentation stützen.

## Hinweise zu den einzelnen Tools

### Claude

Hinterleg den Block mit den Regeln in den Projektanweisungen. Ergänze im selben Block einen Abschnitt „Referenzen“ mit den URLs. Aktiviere WebFetch und sag Claude, dass es die Bindungsübersicht lesen soll, bevor es API-Fragen beantwortet.

Claude schreibt gerne XML-Dokumentationskommentare, die mehrere Absätze lang sind. Sag ihm, dass Kommentare nur eine Zeile lang sein dürfen und es auf Docstrings und `<summary>`-Blöcke verzichten soll. Mit je einem Beispiel für `BufferWriter` und `BufferReader` kommt es mit diesen Mustern gut zurecht.

### Gemini

Ein Gem mit dem Regelblock funktioniert, doch Gemini greift schneller als Claude wieder zu `System.Net.Http`. Lass Gemini deshalb nach ein paar Nachrichten erneut in der Dokumentation nachsehen. Grounding über die öffentliche Dokumentations-URL funktioniert zuverlässig.

Gemini verwechselt gelegentlich die CVR-Klasse `Player` mit `VRCPlayerApi` aus VRChat und bringt ihre Methoden durcheinander. Prüfe das früh im Entwurf.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Hinterleg den Regelblock in den benutzerdefinierten Anweisungen oder in einem Projekt. Die Reasoning-Modelle o1 und o3 eignen sich gut für den Entwurf der Tabelle mit den Nachrichtentags. Lass sie das genaue Übertragungsformat beschreiben, bevor sie Code schreiben. Für Skripte in einer einzelnen Datei reicht 4o. Bei größeren Entwürfen mit mehreren Behaviours hilft eine eigene Planungsrunde.

### Ollama und lokale Modelle

Hinterleg den Regelblock im Modelfile unter `SYSTEM` und halte ihn kurz, da lokale Modelle den Kontext schneller aus dem Blick verlieren. Für alles, was über ein sehr einfaches Skript hinausgeht, solltest du Modelle mit weniger als etwa acht Milliarden Parametern meiden.

Teil größere Aufgaben in einzelne Durchgänge auf. Plane zuerst, welche APIs du brauchst, schreib dann das Skript und prüf es zum Schluss. Jeder Durchgang braucht ein kleineres Kontextfenster als alle drei zusammen.

## Prompt-Vorlage für deine Anfrage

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

Wenn das Modell zuerst die Bindungen auflistet und auf deine Bestätigung wartet, erkennst du die meisten erfundenen APIs schon vor dem ersten Entwurf.

## Typische Fehler von KI-Assistenten

Am häufigsten bleibt ein Button ohne Fehlermeldung wirkungslos, weil an seiner Zielmethode `[ExternallyVisible]` fehlt. Der Code sieht richtig aus, kompiliert und lässt sich hochladen, doch beim Klicken passiert nichts. Such in der Ausgabe der KI nach allen Zielmethoden für `Button.onClick` und prüfe, ob sie das Attribut tragen.

`UnityEngine.Input.GetKey(...)` ist nur für Weltskripte gebunden. Verwende in Props und Avataren `CVR.CVRInput.GetButtonDown(CVRButton.X)` oder lies die Achsen `CVRInput.Movement` und `Look` aus.

`System.IO.File`, `StreamReader` und `Path.Combine` sind nicht verfügbar. Wenn du Daten dauerhaft speichern willst, nutze `WasmScripting.FileStorage`. Manche KI-Assistenten erfinden eine Hilfsmethode namens `FileStorage.WriteAllText`. Es gibt nur `WriteFile(name, Span<byte>)` und eine Überladung mit `offset`. Auch `HttpClient` und `UnityWebRequest` haben keine Bindungen. Für HTTP in CVR brauchst du eine Weltberechtigung, die unter `/wasm/world-permissions/` beschrieben ist.

Viele `async Task`-Methoden bringen keinen Vorteil, weil der Gast nur einen Thread hat. `async/await` funktioniert, erlaubt aber keine parallele Ausführung. Worker-Threads stehen nicht zur Verfügung. `UnityEngine.Object.Find` und `GameObject.Find` sind zwar zur Laufzeit gebunden, doch die Suche ist langsam. Weise Referenzen möglichst im Inspector zu.

KI-Tools, die mit UdonSharp-Code aus VRChat trainiert wurden, erzeugen Aufrufe und Attribute wie `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` und `SendCustomNetworkEvent`. In CVR-WASM-Skripten funktionieren sie nicht. Die [UdonSharp-Zuordnung](/wasm/udonsharp-mapping/) zeigt dir die Entsprechungen. Das Interaktionsereignis `override void Interact()` aus VRChat gibt es in WASM ebenfalls nicht. Verknüpfe ein `CVRInteractable` per UnityEvent mit einer Methode, die `[ExternallyVisible]` trägt.

Assistenten gehen auch davon aus, dass `[WasmSerialized]` den Laufzeitzustand zwischen Methodenaufrufen erhält. Das Attribut ist fürs Speichern und Laden gedacht. Für den Laufzeitzustand verwendest du gewöhnliche Felder.

## Checkliste vor der Veröffentlichung

1. Die Klasse ist `public partial` und erbt von `WasmScripting.WasmBehaviour`.
2. Jede Zielmethode eines persistenten UnityEvent-Listeners ist `public` und trägt `[ExternallyVisible]`. Die Zuweisungen im Inspector stimmen genau mit den Methodennamen im Skript überein.
3. Das Skript importiert weder `System.IO` noch `System.Net` oder `System.Reflection.Emit` und verwendet keine aufwendigen Konstruktionen mit `System.Threading.Tasks`.
4. Jeder Unity- und CVR-API-Aufruf hat einen passenden Eintrag in `/wasm/api/cvr-bindings/` oder `/wasm/api/unity-surface/`. Gib der KI für eine schnelle Stichprobe das Skript zusammen mit den Bindungsseiten und lass sie alle Aufrufe markieren, die sie dort nicht findet.
5. Netzwerkcode nutzt `BufferWriter` und `BufferReader` und prüft beim Empfang, ob `sender` die erwartete Quelle ist. Das kann der zuständige Spieler mit der niedrigsten Netzwerk-ID, der Spieler, der das Prop gespawnt hat, oder der Spieler mit einer bestimmten Ziel-ID sein.
6. `[WasmSerialized]` steht nur an Feldern, deren Wert beim Speichern und Laden erhalten bleiben muss. Zähler oder selected[]-Arrays bleiben gewöhnliche Felder.
7. Im Skript stehen keine fest eingebauten Geheimnisse. Es gilt dasselbe Bedrohungsmodell wie bei Lua. Jedes Byte deines Skripts landet auf jedem Client.

## Wenn die KI nicht weiterkommt

Zeig ihr die CCK-Stubs, die auf der jeweiligen Bindungsseite genannt werden (zum Beispiel `CVR.Player`). Dort stehen die tatsächlichen Methodensignaturen. Falls das nicht reicht, lass dir ein kleines Testprogramm schreiben, das nur die zwei oder drei fraglichen Bindungen nutzt, und lade es hoch. Je kleiner das Skript, desto schneller findest du den Fehler.

Wenn Ereignisaufrufe nicht ankommen, gib der KI die `[RewireUnityEvents]`-Zeilen aus dem Build-Log. Wenn ein Button beim Darüberfahren aufleuchtet, aber keinen Aufruf auslöst, findest du dort meist einen Hinweis.

Kompiliert ein Skript, verhält sich aber im Spiel falsch, gib der KI die `Player.log` des Spiels. Im [Abschnitt für KI-Assistenten unter Compilerfehler und Debugging](/wasm/errors-and-debugging/#for-ai-assistants) steht, wie du vorgehst, wo du das Log findest und nach welchen Zeilen du suchst.

Wenn ein Tool hängen bleibt, probier ein anderes aus. Claude, Gemini und ChatGPT übersehen unterschiedliche Dinge. Eine zweite Einschätzung hilft oft weiter.

## Siehe auch

Der [Schnelleinstieg](/wasm/quickstart/) zeigt, wie du ein Skript von Hand schreibst. [Skripte schreiben](/wasm/authoring/) behandelt den gesamten Lebenszyklus. [Umverdrahtung von Unity-Events](/wasm/unity-events-rewiring/) erklärt, wie `[ExternallyVisible]` funktioniert. Unter [Berechtigungen](/wasm/permissions/) findest du die Aufteilung zwischen den Linkern und die Prüfungen von Besitzer und Geltungsbereich. Die [UdonSharp-Zuordnung](/wasm/udonsharp-mapping/) hilft beim Umstieg von VRChat, sowohl dir als auch dem Assistenten. Unter [Beispiele](/wasm/examples/) findest du Muster, an denen sich die KI orientieren kann.
