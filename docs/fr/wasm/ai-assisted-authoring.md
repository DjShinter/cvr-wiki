---
title: "Écriture de scripts assistée par IA"
description: "Règles du bac à sable, instruction système à copier et vérifications pour obtenir, avec Claude, Gemini, ChatGPT ou un modèle Ollama local, des scripts WASM de CVR qui compilent et fonctionnent en jeu."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

Un assistant IA peut écrire des scripts WASM pour CVR, à condition de connaître les limites du bac à sable avant de commencer. Fournissez-lui l’instruction système ci-dessous et l’aperçu de l’API propre à CVR, puis passez le script en revue à l’aide de la liste de vérifications en fin de page. La plupart des échecs tiennent aux mêmes erreurs, qu’il s’agisse d’un oubli de `[ExternallyVisible]`, d’habitudes héritées de VRChat ou d’appels réservés aux mondes dans un script de prop ou d’avatar.

Les scripts WASM de CVR sont écrits en C#, puis compilés par NativeAOT en modules `.wasm` que le client CVR exécute dans [Wasmtime](https://wasmtime.dev). L’API hôte a un périmètre restreint et bien défini. Les assistants IA partent pourtant souvent du principe que toute la bibliothèque de base de .NET est accessible, ce qui peut donner du code qui compile dans un projet C# classique, mais que le validateur rejette lors de la compilation avec le CCK ou qui reste sans effet en jeu.

## Pages de documentation au format Markdown [#give-the-assistant-the-raw-pages]

Comme les outils de consultation du Web résument souvent les pages mises en forme en laissant de côté les blocs de code, fournissez à l’assistant les versions Markdown. Ajoutez `.md` à l’adresse de n’importe quelle page (par exemple https://cvr.wiki/wasm/api/cvr-input.md). Pour transmettre une section entière, utilisez les fichiers qui regroupent les pages au format Markdown (https://cvr.wiki/wasm/llms-full.txt et https://cvr.wiki/wasm/api/llms-full.txt). L’index des pages figure dans un fichier distinct (https://cvr.wiki/llms.txt). Pour écrire un script de prop, le [Guide des scripts de props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) est la référence la plus concise. Il précise quels membres de Physics, Camera, Input et des API de CVR fonctionnent dans les props et montre comment y effectuer un lancer de rayon.

## Instruction système et contraintes à respecter [#what-the-ai-must-understand-before-it-writes-a-line]

Copiez le bloc ci-dessous dans les instructions du projet pour Claude, dans le contexte d’un Gem pour Gemini, dans les instructions personnalisées pour ChatGPT ou sous `SYSTEM` dans le Modelfile pour Ollama.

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

## Aperçu des liaisons propres à CVR [#cvr-specific-binding-surface-snapshot]

> Cet aperçu vaut pour le CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86). Vérifiez que les liaisons répertoriées sont toujours valables à chaque nouvelle version du CCK. La page [Liaisons disponibles](/wasm/api/bindings-surface/) recense les liaisons de Unity en signalant les types réservés aux mondes.

L’API reprend en grande partie celle de Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D et les autres types fonctionnent comme l’indique la documentation de Unity, à ceci près que les membres réservés aux mondes restent sans effet dans les props et les avatars. Les classes présentées ci-dessous ont été ajoutées par CVR et ne figurent donc pas dans la documentation de Unity. Pour les autres classes, demandez à l’assistant de s’appuyer sur cette documentation.

Les tableaux permettent de vérifier l’existence d’un membre et de connaître ses paramètres et sa valeur de retour. Avant de demander un script complexe, transmettez à l’assistant les pages de référence des API concernées, où chaque membre est décrit plus en détail.

### Classe de base et services d’exécution de l’espace de noms `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` sert de classe de base aux scripts WASM.

| Membre | Signature | Notes |
|---|---|---|
| `[ExternallyVisible]` (attribut de méthode) | aucune | Obligatoire sur toute méthode publique appelée depuis un événement persistant de Unity ou via `TriggerScriptEvent`. Sans cet attribut, l’appel reste sans effet. |
| `[WasmSerialized]` (attribut de champ) | aucune | Conserve la valeur du champ lors d’une sauvegarde suivie d’un chargement. Pour l’état entre deux rappels, utilisez des champs ordinaires. |

`Networking` sert de bus de messages entre les clients qui exécutent le même contenu. Disponible dans les mondes, les props et les avatars, il fonctionne aussi dans les scripts d’avatar puisque ses appels ne sont soumis à aucun contrôle d’accès.

| Membre | Signature |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (événement assignable) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (reste à implémenter dans la version actuelle du jeu et ne renvoie aucun joueur réel. Utilisez la méthode fondée sur [l’identifiant réseau le plus bas](/wasm/networking/#authority-patterns).) |
| `Ping` | propriété `int` |
| `GetServerStartTime` | `() → long` (temps Unix en ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | énumération avec `Unreliable`, `UnreliableSequenced` et `Reliable` (les deux premiers utilisent un envoi non fiable) |

`BufferWriter`, une classe qui implémente `IDisposable`, encode les messages sous forme d’octets, tandis que `BufferReader`, un `ref struct`, les décode. La page [BufferReader et BufferWriter](/wasm/api/buffer-reader-writer/) décrit leurs membres en détail.

| Membre | Signature |
|---|---|
| constructeur de `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` avec `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| constructeur de `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` fournit aux mondes une API comparable à un stockage clé-valeur, dont l’accès dépend de l’autorisation `WorldPermissions.FileStorageApiAllowed`. Le jeu place les fichiers dans `ChilloutVR/WorldData/<worldId>/LocalStorage/`, sous le dossier local des données d’application. Dans la version actuelle du jeu, la création d’un fichier nécessite aussi `FileStorageReadRawFiles`. La méthode `ReadFile` lève une exception si le fichier demandé n’existe pas, tandis que `WriteFile` ajoute les données à la fin du fichier dès que le décalage spécifié est supérieur à zéro. La page [Stockage de fichiers](/wasm/file-storage/) détaille ces comportements.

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

Grâce à `WorldPermissions`, le script peut demander au joueur les autorisations dont il a besoin en jeu.

| Membre | Signature |
|---|---|
| `CurrentPermissions` | `WorldPermissions` statique (autorisations accordées à cet instant) |
| `Request` | `static (WorldPermissions permissions) → void` (une fois par session) |
| Champs : `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (4 Mo par défaut) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Le script peut déterminer son contexte d’exécution grâce à `WasmUtils`. Les différents contextes sont décrits dans la page `/wasm/permissions/`.

| Membre | Signature |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, fixé à la compilation par la directive `CVR_SCRIPTING_CONTEXT_*`, sans appel à l’hôte) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (mondes : `Any`, props : `Self` pour le joueur qui a fait apparaître le prop et `Other` pour les autres, avatars : `None` dans la version actuelle du jeu) |

### API du jeu dans l’espace de noms `CVR` [#cvr-namespace-game-side-surface]

La classe statique `LocalPlayer` représente le joueur qui utilise le client sur lequel s’exécute le script. Accessible dans les mondes et les props, elle ne donne accès dans les avatars qu’aux membres sans contrôle d’accès, à savoir `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` et les accesseurs en lecture de `CharacterController`.

| Membre | Signature |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (la caméra doit faire partie de votre contenu) |
| `Respawn` | `() → void` |

La classe statique `LocalPlayer.CharacterController` gère les déplacements du joueur local et sa simulation physique. La page [LocalPlayer.CharacterController](/wasm/api/character-controller/) en répertorie les quelque 140 membres.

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
| Lecture et écriture des paramètres de marche, de vol, de nage, de saut, de gravité et de contact avec le sol | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, etc. |

Une référence `Player` désigne le joueur local ou un joueur distant.

| Membre | Signature |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (soumis à l’autorisation `AccessUserIdentity`) |
| `GetUsername` | `() → string` (sans autorisation particulière) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (lèvent `NotImplementedException` dans cette version) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

Les références `Avatar`, `Prop` et `Portal` désignent des contenus créés par les utilisateurs. Le nom de leurs méthodes d’accès suit la convention `Get*()`.

| Membre | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (statiques) | `() → Avatar[]` | `() → Prop[]` | sans objet |
| `GetCurrentAvatar` / `GetCurrentProp` (statiques) | `() → Avatar` | `() → Prop` | sans objet |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | propriété `Spawner → Player` |
| `GetName` / `GetContentId` | `() → string` dans les deux cas | `() → string` dans les deux cas | sans objet |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | idem | propriétés `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | sans objet | sans objet | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | sans objet | sans objet | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | sans objet | sans objet | `() → bool` |
| `Destroy` | sans objet | `() → void` | sans objet |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | sans objet |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | les deux | les deux | sans objet |

`AvatarPoint` indique la position du point de vue ou du point vocal d’un joueur. Comme le point de vue est rattaché à l’os de la tête de l’avatar, son axe avant suit cet os et peut donc différer de celui de la caméra. Pour déterminer la direction de visée du réticule, utilisez `Camera.main`. La [section AvatarPoint de la référence des fonctions hôtes de CVR](api/cvr-bindings.md#avatarpoint) détaille ce fonctionnement.

| Membre | Signature |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

La référence `World` désigne le monde actuel et n’est accessible que dans les scripts de monde. Dans la version actuelle du jeu, tous ses membres lèvent `NotImplementedException`. Interceptez cette exception ou évitez d’appeler ces membres.

| Membre | Signature |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | propriété `string` |

La classe statique `WorldSettings` est accessible uniquement dans les mondes.

| Membre | Signature |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

La classe statique `CVRInput` donne accès aux commandes du joueur quel que soit le type de contenu. Pour modifier les commandes avec `Set*`, l’appel doit provenir de la machine virtuelle du monde et avoir lieu dans `OnInputReady`, faute de quoi le jeu ne reçoit pas la modification. La page [CVRInput](/wasm/api/cvr-input/) décrit ces méthodes.

| Membre | Signature |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (et leurs variantes `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` dans les deux cas |
| Énumération `CVRButton` (indicateurs, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

Le CCK contient toujours les déclarations de `CVRCamera`, `CVRPlayerCamera` et `CVRPortableCamera`, mais ni le CCK ni le jeu ne fournissent de liaison pour leurs membres dans les versions actuelles. Évitez donc d’utiliser ces classes. La page [CVRCamera](/wasm/api/cvr-camera/) en précise la disponibilité.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Membre | Signature |
|---|---|
| `IsDestroyed` (extension de `object`) | `() → bool` (renvoie true quand le proxy d’un `UnityEngine.Object` pointe vers une ressource détruite) |

Les tableaux couvrent l’intégralité de l’API propre à CVR. Pour les autres appels, l’assistant doit s’en tenir à l’API standard de UnityEngine ou aux services de `WasmScripting` décrits plus haut. Demandez-lui d’écarter tout appel inventé.

## Pages de référence à fournir à l’IA [#urls-to-feed-the-ai-or-have-it-fetch]

Ces pages de référence méritent une place dans le contexte de l’assistant. Sélectionnez dans le tableau celles qui concernent le script à écrire.

| Page | Contenu à fournir à l’IA |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Les fonctions hôtes du module d’importation `CVR`, classées par catégorie. |
| `/wasm/api/unity-surface/` | Les quelque 280 liaisons de l’API Unity accessibles aux scripts. |
| `/wasm/api/not-exposed/` | Ce que le bac à sable refuse. Utile pour comprendre d’emblée pourquoi un appel comme `File.WriteAllText` échoue. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` et les autres attributs disponibles. |
| `/wasm/events/` | Les noms et signatures exacts des événements de l’énumération `ScriptEvent`. |
| `/wasm/permissions/` | Les différences entre les éditeurs de liens et les contrôles de propriétaire et de portée. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` et les autres autorisations. |
| `/wasm/unity-events-rewiring/` | Le rôle de `[ExternallyVisible]` et ce qui se passe quand l’attribut manque. |
| `/wasm/serialization/` | Le fonctionnement de `[WasmSerialized]` et la différence entre l’état en cours d’exécution et les données sauvegardées. |
| `/wasm/networking/` | Les surcharges de `Networking.SendMessage`, des exemples d’utilisation de `BufferWriter` et de `BufferReader`, et les modes d’envoi. |
| `/wasm/api/buffer-reader-writer/` | La syntaxe exacte pour encoder et décoder les messages. Les assistants IA inventent facilement des surcharges. |
| `/wasm/errors-and-debugging/` | Les identifiants du validateur et la correction associée à chacun, ainsi que la lecture du journal du jeu si le script compile mais échoue en jeu. |
| `/wasm/examples/` et `/wasm/examples/ports/` | Des exemples complets, dont des portages d’UdonSharp vers WASM. |

Si l’outil a accès au Web (Claude avec WebFetch, Gemini avec l’ancrage dans les sources ou ChatGPT avec la navigation), demandez-lui de consulter ces adresses pour étayer ses réponses sans se fier à ses seules données d’entraînement.

## Réglages et usages propres à chaque outil [#tool-specific-notes]

### Claude [#claude]

Les instructions du projet conviennent bien au bloc de contraintes. Ajoutez les URL dans une section « Références » du même bloc, puis activez WebFetch et demandez à Claude de consulter la page des liaisons avant de répondre aux questions sur l’API.

Comme Claude a tendance à produire des commentaires de documentation XML qui s’étendent sur plusieurs paragraphes, demandez-lui de limiter les commentaires à une ligne et d’omettre les chaînes de documentation et les blocs `<summary>`. Pour `BufferWriter` et `BufferReader`, un seul exemple d’utilisation lui suffit généralement pour reproduire la démarche.

### Gemini [#gemini]

Le bloc de contraintes fonctionne dans un Gem, mais Gemini a tendance à revenir plus vite que Claude à des appels comme `System.Net.Http`. Demandez-lui de consulter de nouveau les sources au bout de quelques échanges, puis renouvelez régulièrement la consigne. L’URL de la documentation publique lui fournit une référence fiable.

Gemini confond parfois la classe `Player` de CVR avec `VRCPlayerApi` de VRChat, au point d’attribuer à l’une les méthodes de l’autre. Vérifiez ces appels dès les premiers échanges.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

Placez le bloc de contraintes dans les instructions personnalisées ou dans un projet. Les modèles de raisonnement (o1, o3) savent organiser les marqueurs de message dans un tableau. Demandez-leur donc de préciser le format de données réseau avant de passer au code. 4o convient aux scripts qui tiennent dans un seul fichier, tandis que les projets plus longs qui comportent plusieurs comportements gagnent à être planifiés en amont.

### Ollama / modèles locaux [#ollama--local-models]

Dans le Modelfile, placez le bloc de contraintes sous `SYSTEM` et limitez sa longueur, car les modèles locaux perdent plus vite le contexte. Dès que le script dépasse quelques opérations simples, évitez les modèles de moins d’environ 8 milliards de paramètres.

Pour les travaux plus importants, demandez au modèle de choisir les liaisons à utiliser, puis de rédiger le script et enfin de le relire. Chaque étape tient dans une fenêtre de contexte plus petite que celle qu’exigerait une demande regroupant les trois.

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

Pour repérer la plupart des API inventées avant que le modèle n’écrive le script, demandez-lui d’indiquer les liaisons qu’il prévoit d’utiliser, puis d’attendre la validation de cette liste.

## Erreurs courantes dans les scripts générés par IA [#common-pitfalls-ai-assistants-fall-into]

L’erreur silencieuse la plus fréquente tient à l’absence de `[ExternallyVisible]` sur une méthode appelée par un composant Button. Le code paraît correct, la compilation et l’envoi aboutissent, mais les clics restent sans effet. Dans le code généré, vérifiez que chaque méthode ciblée par `Button.onClick` porte bien cet attribut.

La liaison `UnityEngine.Input.GetKey(...)` est réservée aux scripts de monde. Pour lire les commandes dans un prop ou un avatar, appelez `CVR.CVRInput.GetButtonDown(CVRButton.X)` ou lisez les axes `CVRInput.Movement` et `Look`.

Comme `System.IO.File`, `StreamReader` et `Path.Combine` sont indisponibles, le stockage persistant passe par `WasmScripting.FileStorage`. Certains assistants proposent une fonction utilitaire fictive, `FileStorage.WriteAllText`, alors que l’API ne fournit pour l’écriture que `WriteFile(name, Span<byte>)` et une surcharge avec un paramètre `offset`. Les liaisons ne donnent accès ni à `HttpClient` ni à `UnityWebRequest`. L’accès HTTP fourni par CVR dépend d’une autorisation de monde décrite dans `/wasm/world-permissions/`.

Le module invité s’exécute sur un seul thread, d’où l’inutilité de multiplier les `async Task`. La syntaxe `async/await` fonctionne, mais elle ne permet aucune exécution en parallèle et le module ne peut pas lancer de threads de travail. Les méthodes `UnityEngine.Object.Find` et `GameObject.Find` sont accessibles en jeu, mais leurs recherches sont lentes. Préférez les références configurées dans l’Inspector.

Les outils d’IA entraînés sur UdonSharp pour VRChat reprennent parfois des appels ou des attributs tels que `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` et `SendCustomNetworkEvent`, qui ne s’appliquent pas à CVR. La page [Correspondances avec UdonSharp](/wasm/udonsharp-mapping/) sert de référence pour le portage. L’événement d’interaction de VRChat, `override void Interact()`, est lui aussi absent de WASM. Reliez plutôt un composant `CVRInteractable` à la méthode à l’aide d’un UnityEvent et marquez cette méthode avec `[ExternallyVisible]`.

Les assistants prêtent aussi à `[WasmSerialized]` le rôle de conserver l’état entre deux appels de méthode, alors que cet attribut intervient uniquement lors de la sauvegarde et du chargement. Pour conserver l’état en cours d’exécution, utilisez des champs ordinaires.

## Vérifications avant la publication [#verification-checklist-before-you-ship]

1. Assurez-vous que la classe est déclarée `public partial` et qu’elle hérite de `WasmScripting.WasmBehaviour`.
2. Vérifiez que toute méthode ciblée par un gestionnaire persistant de UnityEvent est déclarée `public` et porte l’attribut `[ExternallyVisible]`. Contrôlez aussi que les noms configurés dans l’Inspector correspondent exactement à ceux du script.
3. Assurez-vous que le script n’importe ni `System.IO`, ni `System.Net`, ni `System.Reflection.Emit`, et qu’il n’a pas recours à des constructions complexes faisant intervenir `System.Threading.Tasks`.
4. Retrouvez chaque appel aux API de Unity et de CVR dans `/wasm/api/cvr-bindings/` ou `/wasm/api/unity-surface/`. Pour un contrôle rapide, transmettez le script et les pages de référence à l’assistant et demandez-lui de signaler les appels qu’il ne retrouve pas dans ces pages.
5. Assurez-vous que le code réseau utilise `BufferWriter` et `BufferReader` et qu’à la réception, il vérifie que `sender` correspond à la source attendue. Selon le cas, il peut s’agir du joueur qui fait autorité parce qu’il a l’identifiant réseau le plus bas, du joueur qui a fait apparaître le prop ou d’un identifiant cible.
6. Employez `[WasmSerialized]` uniquement pour les champs dont la valeur doit être restaurée au chargement après une sauvegarde. Laissez les compteurs et les tableaux selected[] dans des champs ordinaires.
7. Vérifiez que le code ne contient aucun secret saisi en dur. Le modèle de menace est le même qu’en Lua, puisque chaque client reçoit le script dans son intégralité.

## Que faire si l’assistant ne parvient pas à résoudre le problème ? [#what-to-do-when-the-ai-is-stuck]

Fournissez à l’assistant les déclarations du CCK citées dans les pages de référence des liaisons, par exemple celle de `CVR.Player`, car elles donnent les signatures exactes des méthodes. Si cela ne suffit pas, demandez-lui un programme de test qui se limite aux deux ou trois liaisons en question, puis envoyez ce programme en jeu. Plus le script est court, plus le problème est rapide à isoler.

Lorsqu’un appel n’atteint pas la méthode attendue, collez les lignes `[RewireUnityEvents]` du journal de compilation dans la conversation pour que l’assistant les examine. Ces lignes signalent généralement le problème lorsqu’un bouton se met en surbrillance au survol sans réagir au clic.

Lorsqu’un script compile mais fonctionne mal en jeu, transmettez à l’assistant le journal du jeu, `Player.log`. La [section consacrée aux assistants IA dans la page sur les erreurs de compilation et le débogage](/wasm/errors-and-debugging/#for-ai-assistants) indique la marche à suivre, l’emplacement du journal et les lignes à rechercher.

Si un outil ne parvient pas à résoudre le problème, essayez-en un autre. Claude, Gemini et ChatGPT rencontrent des difficultés différentes, si bien qu’un deuxième avis suffit souvent à relancer la recherche.

## Références complémentaires [#see-also]

Le [Guide de démarrage](/wasm/quickstart/) accompagne l’écriture manuelle d’un premier script, tandis que la page [Écriture de scripts](/wasm/authoring/) décrit l’ensemble du cycle de création. La page [Redirection des événements Unity](/wasm/unity-events-rewiring/) explique en détail le rôle de `[ExternallyVisible]`, et la page [Autorisations](/wasm/permissions/) décrit la répartition des liaisons entre les éditeurs de liens ainsi que les contrôles de propriétaire et de portée. Les [Correspondances avec UdonSharp](/wasm/udonsharp-mapping/) servent de référence aux assistants et aux créateurs qui viennent de VRChat. Les scripts de la page [Exemples](/wasm/examples/) donnent à l’assistant des modèles à suivre.
