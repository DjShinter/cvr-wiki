---
title: "Écriture de scripts assistée par IA"
description: "Règles du bac à sable, instruction système à copier et vérifications pour obtenir des scripts WASM de CVR qui compilent et fonctionnent en jeu avec Claude, Gemini, ChatGPT ou un modèle Ollama local."
tags: [wasm, ai, authoring]
sourceHash: "db772a7784b9"
---

Les assistants IA peuvent écrire des scripts WASM pour CVR à condition de connaître les possibilités du bac à sable dès le départ. Transmettez à l’assistant l’instruction système et le relevé de l’API propre à CVR qui figurent ci-dessous, puis contrôlez le résultat à l’aide des vérifications en fin de page. La plupart des scripts défectueux présentent les mêmes problèmes : absence de `[ExternallyVisible]`, habitudes héritées de VRChat ou appels réservés aux mondes dans des scripts de props ou d’avatars.

Les scripts WASM de CVR sont écrits en C# et compilés à l’avance en modules WebAssembly que le jeu exécute dans un bac à sable. L’API accessible aux scripts est restreinte et bien définie. Les assistants IA supposent souvent que l’ensemble de la bibliothèque .NET et de l’API de Unity est disponible. Ils produisent alors du code qui compile dans un projet C# classique, mais échoue à la compilation avec le CCK ou reste sans effet en jeu, sans message d’erreur.

## Pages de documentation au format Markdown [#give-the-assistant-the-raw-pages]

Les outils de consultation du Web renvoient souvent un résumé de la page mise en forme et omettent les blocs de code. Fournissez donc à l’assistant les versions Markdown. Ajoutez `.md` à l’adresse de n’importe quelle page (par exemple https://cvr.wiki/wasm/api/cvr-input.md), ou transmettez-lui https://cvr.wiki/wasm/llms-full.txt et https://cvr.wiki/wasm/api/llms-full.txt pour des sections entières, ainsi que https://cvr.wiki/llms.txt pour l’index des pages. Pour un script de prop, le [Guide des scripts de props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) constitue la référence la plus concise et fiable. Il précise la disponibilité de chaque membre de Physics, Camera, Input et des API de CVR, et présente un exemple fonctionnel de lancer de rayon.

## Contraintes à communiquer à l’IA avant l’écriture du code [#what-the-ai-must-understand-before-it-writes-a-line]

Copiez le texte suivant dans l’instruction système, c’est-à-dire les instructions du projet dans Claude, le contexte du Gem dans Gemini, les instructions personnalisées dans ChatGPT ou la directive `SYSTEM` du Modelfile d’Ollama.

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

## Aperçu de l’API propre à CVR [#cvr-specific-binding-surface-snapshot]

> Ce relevé correspond au CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86). Vérifiez-le à chaque nouvelle version du CCK. La page [Liaisons disponibles](/wasm/api/bindings-surface/) recense les types de Unity et signale ceux qui sont réservés aux mondes.

La majeure partie de l’API provient de Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D et les autres types se comportent comme l’indique la documentation de Unity, sauf que les membres réservés aux mondes restent sans effet dans les props et les avatars. Les classes ci-dessous sont propres à CVR, ce qui explique leur absence de la documentation de Unity. Pour le reste, l’assistant IA doit se référer à cette dernière. Chaque tableau indique les membres disponibles, leurs arguments et les valeurs qu’ils renvoient. Les pages consacrées à chaque API les détaillent. Transmettez ces références à l’IA avant de lui demander un script complexe.

### Espace de noms `WasmScripting` : comportement de base et services d’exécution [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` est la classe de base dont héritent les scripts.

| Membre | Signature | Remarques |
|---|---|---|
| `[ExternallyVisible]` (attribut de méthode) | aucune | Obligatoire sur toute méthode publique ciblée par un événement Unity persistant ou par `TriggerScriptEvent`. Sans cet attribut, l’appel reste sans effet. |
| `[WasmSerialized]` (attribut de champ) | aucune | Transmet au build la valeur d’un champ privé dans l’éditeur sans afficher ce champ dans l’Inspector. Utilisez `[SerializeField]` pour les champs à renseigner dans l’Inspector. Cet attribut ne sert ni à sauvegarder des données ni à conserver l’état en cours d’exécution. |

`BufferWriter` (classe, `IDisposable`) et `BufferReader` (une `ref struct`) encodent et décodent les octets des messages. La référence complète figure sur la page [BufferReader et BufferWriter](/wasm/api/buffer-reader-writer/).

| Membre | Signature |
|---|---|
| `BufferWriter` (constructeur) | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` où `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` (constructeur) | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` est une API réservée aux mondes, dont le fonctionnement se rapproche d’un stockage clé-valeur et dont l’accès dépend de `WorldPermissions.FileStorageApiAllowed`. Les fichiers se trouvent dans le dossier `ChilloutVR/WorldData/<worldId>/LocalStorage/` des données d’application locales. Dans la version actuelle du jeu, la création d’un fichier nécessite également `FileStorageReadRawFiles`. Un appel à `ReadFile` avec un nom de fichier inexistant déclenche une exception, et `WriteFile` avec un décalage supérieur à 0 ajoute les données à la fin du fichier entier. La page [Stockage de fichiers](/wasm/file-storage/) précise ces comportements.

| Membre | Signature |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

`WorldPermissions` permet de demander au joueur des autorisations en jeu.

| Membre | Signature |
|---|---|
| `CurrentPermissions` | `WorldPermissions` statique (autorisations actuellement accordées) |
| `Request` | `static (WorldPermissions permissions) → void` (au plus une demande affichée par chargement du monde, voir [Autorisations des mondes](/wasm/world-permissions/)) |
| Champs : `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (4 Mo par défaut) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` permet au script de connaître son contexte d’exécution. La page `/wasm/permissions/` explique la signification de chaque contexte. Les exceptions déclenchées par le jeu parviennent aux scripts compilés en Release sous la forme de `WasmRemoteException` et sont encapsulées dans les builds Debug. Interceptez donc `Exception` et consultez `GetBaseException()` ([Exceptions dans le script](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| Membre | Signature |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, déterminé à la compilation par le symbole `CVR_SCRIPTING_CONTEXT_*`, sans appel au jeu) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (mondes : `Any`, props : `Self` chez le joueur qui a fait apparaître le prop et `Other` ailleurs, avatars : `None` dans la version actuelle du jeu) |

### Espace de noms `CVR` : API du jeu [#cvr-namespace-game-side-surface]

`Networking` assure l’échange de messages entre les clients qui exécutent le même contenu. Dans le jeu, ce type et `SendType` se trouvent dans l’espace de noms `CVR`, mais dans la version de l’API du CCK utilisée par Unity pour la compilation, ils se trouvent dans `WasmScripting`. Utilisez donc les deux directives `using`. Cette API fonctionne dans les mondes, les props et les avatars, y compris dans les scripts d’avatar, bien que la copie de l’avatar sur le client du joueur qui le porte ne puisse pas communiquer avec les autres copies ([Échanges réseau](/wasm/networking/#avatar-scripts)).

| Membre | Signature |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (événement auquel un gestionnaire peut être affecté) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (provisoire dans la version actuelle du jeu : ne renvoie aucun joueur réel. Utilisez la [méthode fondée sur le plus petit identifiant réseau](/wasm/networking/#authority-patterns)) |
| `Ping` | propriété `int` |
| `GetServerStartTime` | `() → long` (renvoie 0 dans la version actuelle du jeu) |
| `GetServerUptime` | `() → long` (heure Unix actuelle en ms selon l’horloge propre au joueur dans la version actuelle du jeu) |
| `SendType` | énumération : `Unreliable`, `UnreliableSequenced`, `Reliable` (les deux premiers modes utilisent des envois non fiables) |

`LocalPlayer` (statique) représente le joueur qui utilise ce client. Il est disponible dans les mondes et les props. Dans les avatars, seuls les membres suivants fonctionnent : `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` et les méthodes de lecture de `CharacterController`.

| Membre | Signature |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (la caméra doit appartenir au contenu du script) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (statique) gère les déplacements et la physique du joueur local. Ses quelque 140 membres sont recensés sur la page [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Membre | Signature |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` et une surcharge sans rotation |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | voir la page de référence |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Lecture et modification des paramètres de marche, de vol, de nage, de saut, de gravité et de contact avec le sol | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` constitue une référence à un joueur distant ou au joueur local.

| Membre | Signature |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (soumis à l’autorisation `AccessUserIdentity`) |
| `GetUsername` | `() → string` (sans autorisation requise) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (déclenchent une exception dans cette version, interceptez `Exception` plutôt que `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` et `Portal` sont des références à du contenu utilisateur dont les méthodes suivent la convention de nommage `Get*()`.

| Membre | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statiques) | `() → Avatar[]` | `() → Prop[]` | sans objet |
| `GetCurrentAvatar` / `GetCurrentProp` (statiques) | `() → Avatar` | `() → Prop` | sans objet |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | propriété `Spawner → Player` |
| `GetName` / `GetContentId` | les deux : `() → string` | les deux : `() → string` | sans objet |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | idem | propriétés `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | sans objet | sans objet | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | sans objet | sans objet | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | sans objet | sans objet | `() → bool` |
| `Destroy` | sans objet | `() → void` | sans objet |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | sans objet |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | les deux | les deux | sans objet |

`AvatarPoint` représente la position du point de vue ou celle de la voix du joueur. Le point de vue est rattaché à l’os de la tête de l’avatar et sa direction vers l’avant suit donc celle de cet os, sans coïncider exactement avec celle de la caméra. Pour viser avec le réticule, utilisez `Camera.main`. La [rubrique AvatarPoint de la page de l’API CVR](api/cvr-bindings.md#avatarpoint) apporte davantage de précisions.

| Membre | Signature |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` représente le monde actuel et est réservé aux scripts de monde. Dans la version actuelle du jeu, chaque membre déclenche une exception dans ces scripts (le journal indique `NotImplementedException`, mais le script reçoit une `WasmRemoteException`, encapsulée dans un build Debug). Interceptez `Exception` ou évitez d’utiliser cette API.

| Membre | Signature |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | propriété `string` |

`WorldSettings` est statique et réservé aux mondes.

| Membre | Signature |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (statique) donne accès aux commandes du joueur dans tous les types de contenu. Seuls les appels `Set*` issus d’un script de monde et effectués dans `OnInputReady` modifient les commandes en jeu. Voir [CVRInput](/wasm/api/cvr-input/).

| Membre | Signature |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (et variantes `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` chacun |
| énumération `CVRButton` (indicateurs binaires, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` et `CVRPortableCamera` existent uniquement dans la version de l’API du CCK utilisée par Unity pour compiler. Aucun de ces types ne figure dans l’API de compilation WASM. Un script qui les référence compile donc dans Unity, puis échoue à la compilation avec le CCK (`CS0246` ou `CS0103`, ou `CS0234` si le type est écrit sous la forme `CVR.CVRCamera`). Utilisez plutôt `Camera.main` et les caméras du contenu (voir [Caméras de CVR](/wasm/api/cvr-camera/)). `CVRUtils.CrashVM()` permet d’arrêter volontairement les scripts du contenu. Cette méthode existe uniquement dans le build WASM. Placez-la donc dans un bloc `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Membre | Signature |
|---|---|
| `IsDestroyed` (extension de `object`) | `() → bool` (renvoie true lorsque l’objet désigné par une référence a été détruit. `obj == null` effectue la même vérification) |

Ces tableaux couvrent l’ensemble de l’API propre à CVR. Pour tout autre appel, l’assistant IA doit s’appuyer sur les API standard de UnityEngine ou de `WasmScripting` (voir ci-dessus) et refuser de produire des appels inventés.

## Pages de référence à fournir à l’IA [#urls-to-feed-the-ai-or-have-it-fetch]

Les pages suivantes méritent d’occuper une partie du contexte de l’assistant.

| Page | Informations fournies à l’IA |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Tous les membres de l’API de CVR, classés par catégorie. |
| `/wasm/api/unity-surface/` | Comportement de l’API Unity dans les scripts : objets que le script peut modifier selon leur propriétaire, types et membres réservés aux mondes, limites de sécurité et noms de Unity 2022 à utiliser. |
| `/wasm/api/types/` | Une page par type, avec tous les membres exposés et les types de contenu dans lesquels ils fonctionnent, par exemple `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | Restrictions du bac à sable. Évite de nombreux échanges pour comprendre pourquoi un appel comme `File.WriteAllText` ne fonctionne pas. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` et les autres attributs. |
| `/wasm/events/` | Noms et signatures exacts des événements. |
| `/wasm/permissions/` | Appels et objets accessibles dans les mondes, les props et les avatars. |
| `/wasm/world-permissions/` | Demande au joueur des autorisations `AccessUserIdentity`, `FileStorageApiAllowed` et du quota de stockage, et gestion des réponses partielles. |
| `/wasm/unity-events-rewiring/` | Fonctionnement de `[ExternallyVisible]` et conséquences de son absence. |
| `/wasm/serialization/` | Fonctionnement de `[WasmSerialized]` et valeurs de l’Inspector transmises au script. |
| `/wasm/networking/` | Surcharges de `Networking.SendMessage`, exemples d’utilisation de `BufferWriter` et `BufferReader` et modes d’envoi. |
| `/wasm/api/buffer-reader-writer/` | Syntaxe exacte d’encodage et de décodage des messages (les outils d’IA ont tendance à inventer des surcharges). |
| `/wasm/errors-and-debugging/` | Tous les identifiants du validateur et les corrections correspondantes, ainsi que la lecture du journal du jeu lorsqu’un script compile mais échoue en jeu. |
| `/wasm/examples/` et `/wasm/examples/ports/` | Exemples fonctionnels, notamment des conversions d’UdonSharp vers WASM. |

Si l’outil peut consulter le Web (Claude avec WebFetch, Gemini avec l’ancrage dans des sources ou ChatGPT avec la navigation), demandez-lui de consulter ces URL pour étayer ses réponses sans se fier uniquement à ses données d’entraînement.

## Particularités des outils d’IA [#tool-specific-notes]

| Outil | Emplacement du bloc de contraintes | Points de vigilance |
| --- | --- | --- |
| Claude | Instructions du projet, avec les URL dans une rubrique « Références » du même bloc. Activez WebFetch et demandez-lui de lire la page des liaisons avant de répondre aux questions sur l’API. | Il produit de longs commentaires de documentation XML. Demandez-lui de limiter les commentaires à une ligne, sans blocs `<summary>`. Un seul exemple avec `BufferWriter` et `BufferReader` lui suffit généralement pour reproduire la démarche. |
| Gemini | Un Gem. L’ancrage des réponses sur l’URL de la documentation publique est fiable. | Il revient plus rapidement à des solutions du type « Il suffit d’utiliser `System.Net.Http` ». Demandez-lui de consulter à nouveau les sources au bout de quelques échanges. Il confond également le type `Player` de CVR avec `VRCPlayerApi` de VRChat. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Instructions personnalisées ou projet. | Les modèles de raisonnement savent organiser les marqueurs de message dans un tableau. Demandez-leur donc de définir le format de données réseau avant le code. 4o convient aux scripts constitués d’un seul fichier. Pour les projets plus importants, une étape de conception préalable donne de meilleurs résultats. |
| Ollama et modèles locaux | Directive `SYSTEM` du Modelfile. Gardez le texte concis, car les modèles locaux perdent plus vite le contexte. | Évitez les modèles de moins d’environ 8 milliards de paramètres pour les scripts qui dépassent quelques opérations simples. Divisez les tâches plus importantes en plusieurs étapes (choix des API, écriture, relecture) qui nécessitent chacune moins de contexte. |

## Modèle de requête pour l’assistant [#a-user-message-prompt-template]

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

Demandez au modèle de dresser la liste des liaisons et d’attendre une confirmation avant d’écrire le code. Cette précaution permet de repérer la plupart des API inventées.

## Erreurs courantes dans les scripts générés par IA [#common-pitfalls-ai-assistants-fall-into]

L’erreur silencieuse la plus fréquente est l’absence de `[ExternallyVisible]` sur une méthode ciblée par un composant Button. Le code semble correct, la compilation et l’envoi aboutissent, mais les clics restent sans effet. Recherchez chaque méthode ciblée par `Button.onClick` dans le code généré et vérifiez qu’elle porte cet attribut.

`UnityEngine.Input.GetKey(...)` est accessible uniquement aux scripts de monde. Dans les props et les avatars, utilisez `CVR.CVRInput.GetButtonDown(CVRButton.X)` ou lisez les axes `CVRInput.Movement` et `Look`.

`System.IO.File`, `StreamReader` et `Path.Combine` sont indisponibles. La persistance des données passe par `WasmScripting.FileStorage`, uniquement dans les scripts de monde. Certains assistants inventent une méthode utilitaire `FileStorage.WriteAllText`, alors que seule `WriteFile(name, Span<byte>)` existe, avec une surcharge qui accepte un argument `offset`. `HttpClient` et `UnityWebRequest` sont également indisponibles. La version actuelle du jeu ne propose aucune API HTTP aux scripts : l’autorisation HTTP du monde est simplement enregistrée.

Multiplier les `async Task` ne présente aucun intérêt, car les scripts s’exécutent sur un seul thread. La syntaxe `async/await` fonctionne, mais ne permet aucune exécution parallèle et les threads de travail sont indisponibles. `GameObject.Find` et `Transform.Find` sont exposées (contrairement à la famille de méthodes `FindObjectOfType`). Les recherches restent toutefois lentes et les références configurées dans l’Inspector donnent de meilleurs résultats.

Les outils d’IA entraînés sur UdonSharp pour VRChat proposent parfois des appels ou des attributs comme `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` et `SendCustomNetworkEvent`, qui ne sont pas utilisables ici. La page [Correspondances avec UdonSharp](/wasm/udonsharp-mapping/) sert de référence pour la conversion. Il en va de même pour `override void Interact()`, l’événement d’interaction de VRChat, qui n’existe pas en WASM. Reliez plutôt un composant `CVRInteractable` à la méthode par un UnityEvent et l’attribut `[ExternallyVisible]`.

Les assistants supposent aussi que `[WasmSerialized]` conserve l’état entre deux appels de méthode ou sauvegarde les données entre deux visites. Cet attribut transmet uniquement la valeur qu’un champ privé contient dans l’éditeur au build. Utilisez des champs ordinaires pour l’état en cours d’exécution et `FileStorage` pour les données à conserver d’une visite à l’autre.

## Vérifications avant publication [#verification-checklist-before-you-ship]

1. Vérifiez que la classe est déclarée `public partial` et hérite de `WasmScripting.WasmBehaviour`.
2. Vérifiez que chaque méthode ciblée par un gestionnaire persistant de UnityEvent est déclarée `public` et porte `[ExternallyVisible]`. Les noms configurés dans l’Inspector doivent correspondre exactement à ceux du script.
3. Assurez-vous que le script n’importe ni `System.IO`, ni `System.Net`, ni `System.Reflection.Emit` et qu’il n’utilise pas de constructions complexes reposant sur `System.Threading.Tasks`.
4. Retrouvez chaque appel aux API Unity et CVR dans la page du type correspondant sous `/wasm/api/types/` ou sur `/wasm/api/cvr-bindings/`. Pour un contrôle rapide, transmettez à l’IA le script et ces pages de référence, puis demandez-lui de signaler chaque appel qu’elle ne retrouve pas.
5. Vérifiez que le code réseau utilise `BufferWriter` et `BufferReader`. À la réception, il doit vérifier que `sender` correspond à la source attendue (le joueur qui fait autorité avec le plus petit identifiant réseau, le joueur qui a fait apparaître le prop, un identifiant cible, etc.) et contrôler la longueur du message avant de le lire.
6. Assurez-vous que les champs privés renseignés dans l’Inspector portent `[SerializeField]` et que `[WasmSerialized]` ne figure pas sur les compteurs ni sur les tableaux selected[].
7. Vérifiez l’absence de secrets codés en dur. Le modèle de menace est le même qu’en Lua : chaque octet du script est transmis à chaque client.
8. Vérifiez qu’aucun script n’ajoute une classe personnalisée dérivée de `WasmBehaviour` avec `AddComponent<T>()`, qui déclenche une exception dans la version actuelle du jeu. Placez le script sur son objet dans Unity, décochez-le s’il doit être désactivé au départ, puis activez-le depuis le code avec `enabled = true`.
9. Effectuez les tests en jeu, en complément du Play Mode de Unity. Pour un monde, utilisez Build & Test. Pour un prop, envoyez-le et faites-le apparaître en jeu (Build & Test ne fait pas apparaître les props dans la version actuelle du jeu). Testez les fonctionnalités réseau ou réservées au propriétaire avec le contenu envoyé et un second client.

## Que faire si l’assistant ne parvient pas à résoudre le problème ? [#what-to-do-when-the-ai-is-stuck]

Fournissez-lui la page de référence de l’API CVR pour les types propres à CVR (par exemple `CVR.Player`), qui donne les signatures exactes, et la page du type concerné pour tout membre Unity, qui précise si le membre est exposé et renvoie à la documentation de Unity. Si ces informations ne suffisent pas, demandez-lui un petit programme de test limité aux deux ou trois liaisons en question, puis envoyez ce programme en jeu. Plus le script est court, plus le problème est rapide à isoler.

En cas de problème de déclenchement d’une méthode, transmettez à l’IA les lignes `[RewireUnityEvents]` du journal de compilation. Ces lignes permettent généralement de repérer le problème lorsqu’un bouton se met en surbrillance au survol mais ne réagit jamais au clic.

Lorsqu’un script compile mais fonctionne mal en jeu, fournissez à l’IA le journal du jeu `Player.log`. La [rubrique consacrée aux assistants IA sur la page Erreurs de compilation et débogage](/wasm/errors-and-debugging/#for-ai-assistants) décrit la marche à suivre, l’emplacement du journal et les lignes à rechercher.

Si un outil reste bloqué, essayez-en un autre. Claude, Gemini et ChatGPT ont chacun leurs points faibles et un second avis permet souvent de reprendre la recherche.

## Références complémentaires [#see-also]

Le [Guide de démarrage](/wasm/quickstart/) accompagne l’écriture manuelle d’un script et la page [Écriture de scripts](/wasm/authoring/) décrit toutes les étapes de création. La page [Redirection des événements Unity](/wasm/unity-events-rewiring/) explique en détail le fonctionnement de `[ExternallyVisible]`. La page [Autorisations](/wasm/permissions/) précise les appels et les objets accessibles à chaque type de contenu. Les [Correspondances avec UdonSharp](/wasm/udonsharp-mapping/) aident les assistants IA et les personnes qui viennent de VRChat, et la page [Exemples](/wasm/examples/) fournit des modèles que l’IA peut reproduire.
