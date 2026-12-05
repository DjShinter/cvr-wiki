---
title: "Écriture de scripts assistée par IA"
description: "Faites écrire à Claude, Gemini, ChatGPT ou à un modèle Ollama local des scripts WASM de CVR qui compilent et fonctionnent en jeu. La page fournit les règles du bac à sable, une instruction système à copier et une liste de vérifications."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

Un assistant IA peut écrire des scripts WASM pour CVR si vous lui expliquez d’abord ce que le bac à sable autorise. Donnez-lui l’instruction système ci-dessous et l’aperçu de l’API propre à CVR, puis vérifiez le résultat à l’aide de la liste en fin de page. Les mêmes erreurs reviennent souvent. L’assistant oublie `[ExternallyVisible]`, reprend des habitudes de VRChat ou utilise des appels réservés aux mondes dans les scripts de prop ou d’avatar.

NativeAOT compile les scripts C# de CVR en modules `.wasm` que le client CVR exécute dans [Wasmtime](https://wasmtime.dev). L’API hôte est limitée et clairement définie. Les assistants IA supposent souvent que toute la bibliothèque de base de .NET est disponible. Ils peuvent ainsi écrire du code qui compile dans un projet C# classique, mais échoue au contrôle du validateur à la compilation avec le CCK ou ne produit aucun effet en jeu.

## Donnez à l’assistant les pages en Markdown

Les outils de consultation du Web renvoient souvent un résumé de la page mise en forme et omettent les blocs de code. Donnez à l’assistant les versions Markdown. Ajoutez `.md` à l’adresse de la page (par exemple https://cvr.wiki/wasm/api/cvr-input.md). Utilisez https://cvr.wiki/wasm/llms-full.txt et https://cvr.wiki/wasm/api/llms-full.txt pour les sections entières, et https://cvr.wiki/llms.txt pour l’index des pages. Pour un script de prop, le [Guide des scripts de props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) est la référence la plus concise. Il indique quels membres de Physics, Camera, Input et des API de CVR sont disponibles et fournit un exemple fonctionnel de lancer de rayon.

## Ce que l’IA doit comprendre avant d’écrire du code

Collez le bloc suivant dans les instructions de projet de Claude, le contexte du Gem de Gemini, les instructions personnalisées de ChatGPT ou sous `SYSTEM` dans le Modelfile d’Ollama.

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

## Aperçu des liaisons propres à CVR

> Cet aperçu correspond au CCK 4.0.3-Preview.2-WASM (module WASM 0.0.86). Vérifiez-le à chaque nouvelle version du CCK. La page [Liaisons disponibles](/wasm/api/bindings-surface/) recense les liaisons de Unity et indique les types réservés aux mondes.

La majeure partie de l’API vient de Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D et les autres types se comportent comme décrit dans la documentation de Unity, avec une exception. Les membres réservés aux mondes restent sans effet dans les props et les avatars. Les classes ci-dessous sont propres à CVR. Pour les autres classes, indiquez à l’assistant de suivre la documentation de Unity.

Chaque tableau permet de vérifier qu’un membre existe, quels paramètres il accepte et ce qu’il renvoie. Donnez à l’assistant les pages de référence des API concernées avant de lui faire écrire un script complexe.

### Espace de noms `WasmScripting`, classe de base et services d’exécution

`WasmBehaviour` est la classe de base dont héritent vos scripts.

| Membre | Signature | Notes |
|---|---|---|
| `[ExternallyVisible]` (attribut de méthode) | aucune | Obligatoire sur toute méthode publique appelée depuis un événement persistant de Unity ou via `TriggerScriptEvent`. Sans cet attribut, l’appel reste sans effet. |
| `[WasmSerialized]` (attribut de champ) | aucune | Conserve la valeur du champ lors d’une sauvegarde suivie d’un chargement. Pour l’état entre deux rappels, utilisez des champs ordinaires. |

`Networking` achemine les messages entre les clients qui exécutent le même contenu. Il fonctionne dans les mondes, les props et les avatars, car aucun de ses appels n’effectue de contrôle d’accès.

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

`BufferWriter` (une classe qui implémente `IDisposable`) et `BufferReader` (un `ref struct`) encodent et décodent les octets des messages. Consultez la référence [BufferReader et BufferWriter](/wasm/api/buffer-reader-writer/).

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

`FileStorage` est une API réservée aux mondes qui fonctionne comme un stockage clé-valeur, soumis à l’autorisation `WorldPermissions.FileStorageApiAllowed`. Les fichiers se trouvent sous `ChilloutVR/WorldData/<worldId>/LocalStorage/` dans le dossier local des données d’application. Dans la version actuelle du jeu, la création d’un fichier exige aussi `FileStorageReadRawFiles`. Un appel à `ReadFile` avec un nom de fichier inexistant lève une exception, et `WriteFile` avec un décalage supérieur à 0 ajoute les données à la fin du fichier. Consultez la page [Stockage de fichiers](/wasm/file-storage/) pour les détails.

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

`WorldPermissions` demande des autorisations à l’utilisateur en jeu.

| Membre | Signature |
|---|---|
| `CurrentPermissions` | `WorldPermissions` statique (autorisations accordées à cet instant) |
| `Request` | `static (WorldPermissions permissions) → void` (une fois par session) |
| Champs : `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (4 Mo par défaut) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` indique le contexte dans lequel le script s’exécute. La page `/wasm/permissions/` décrit chaque contexte.

| Membre | Signature |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, fixé à la compilation par la directive `CVR_SCRIPTING_CONTEXT_*`, sans appel à l’hôte) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (mondes : `Any`, props : `Self` pour le joueur qui a fait apparaître le prop et `Other` pour les autres, avatars : `None` dans la version actuelle du jeu) |

### Espace de noms `CVR`, API du jeu

`LocalPlayer` est une classe statique qui représente la personne qui utilise ce client. Elle est disponible dans les mondes et les props. Dans les avatars, seuls les membres sans contrôle d’accès fonctionnent. Il s’agit de `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` et des accesseurs en lecture de `CharacterController`.

| Membre | Signature |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (la caméra doit faire partie de votre contenu) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` est une classe statique qui gère les déplacements et la simulation physique du joueur local. Elle compte environ 140 membres, tous répertoriés sur la page [LocalPlayer.CharacterController](/wasm/api/character-controller/).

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

`Player` est une référence au joueur local ou à un joueur distant.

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

`Avatar`, `Prop` et `Portal` sont des références à du contenu utilisateur. Leurs accesseurs suivent la convention `Get*()`.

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

`AvatarPoint` indique la position du point de vue d’un joueur ou le point d’où vient sa voix. Le point de vue est rattaché à l’os de la tête de l’avatar. Son axe avant suit donc cet os et peut s’écarter de celui de la caméra. Pour viser avec le réticule, utilisez `Camera.main`. Consultez la [section AvatarPoint des fonctions hôtes de CVR](api/cvr-bindings.md#avatarpoint) pour les détails.

| Membre | Signature |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` est une référence au monde actuel, accessible uniquement dans les scripts de monde. Dans la version actuelle du jeu, chaque membre lève `NotImplementedException`. Interceptez cette exception si vous appelez un de ces membres.

| Membre | Signature |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | propriété `string` |

`WorldSettings` est une classe statique réservée aux mondes.

| Membre | Signature |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

La classe statique `CVRInput` donne accès aux commandes du joueur dans tous les types de contenu. Les commandes modifiées via `Set*` ne parviennent au jeu que depuis la machine virtuelle du monde, dans `OnInputReady`. Consultez la page [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` et `CVRPortableCamera` sont toujours déclarées dans le CCK. Évitez de les utiliser car les versions actuelles du CCK et du jeu n’exposent aucun de leurs membres. Consultez la page [CVRCamera](/wasm/api/cvr-camera/) pour les détails.

### `WasmScripting.ProxyExtensions`

| Membre | Signature |
|---|---|
| `IsDestroyed` (extension de `object`) | `() → bool` (renvoie true quand le proxy d’un `UnityEngine.Object` pointe vers une ressource détruite) |

Cet aperçu couvre toute l’API propre à CVR. Pour tout autre appel, l’assistant doit vérifier qu’il relève bien de UnityEngine ou de l’API standard `WasmScripting` décrite plus haut. Demandez-lui d’écarter les appels qu’il ne peut pas vérifier.

## Pages à fournir à l’IA

Choisissez dans ce tableau les pages qui correspondent au script à écrire.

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

Si votre outil peut consulter le Web (Claude avec WebFetch, Gemini avec l’ancrage dans les sources ou ChatGPT avec la navigation), demandez-lui d’ouvrir ces pages pour vérifier ses réponses.

## Particularités de chaque outil

### Claude

Placez les contraintes dans les instructions du projet et ajoutez les URL dans une section « Références » du même bloc. Activez WebFetch et demandez à Claude de lire la page des liaisons avant de répondre aux questions sur l’API.

Claude a tendance à ajouter des commentaires XML longs de plusieurs paragraphes. Demandez-lui des commentaires d’une seule ligne, sans chaînes de documentation ni blocs `<summary>`. Un exemple qui utilise `BufferWriter` et `BufferReader` lui suffit généralement pour reproduire ces usages.

### Gemini

Ajoutez le bloc de contraintes à un Gem. Gemini revient plus vite que Claude à des appels comme `System.Net.Http`. Demandez-lui de revérifier la documentation au bout de quelques échanges. Lui fournir l’URL de la documentation publique fonctionne bien.

Gemini confond parfois la classe `Player` de CVR et `VRCPlayerApi` de VRChat, puis mélange leurs méthodes. Vérifiez ce point dès les premiers échanges.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Placez le bloc de contraintes dans Custom Instructions ou dans un Project. Les modèles de raisonnement (o1, o3) savent préparer la table des identifiants de message. Demandez-leur de détailler le format des données échangées avant d’écrire le code. 4o convient aux scripts qui tiennent dans un fichier. Pour un projet qui comporte plusieurs comportements, commencez par lui faire préparer un plan.

### Ollama / modèles locaux

Placez une version courte du bloc de contraintes sous `SYSTEM` dans le Modelfile, car les modèles locaux perdent plus vite le fil de la conversation. Pour un script qui dépasse quelques opérations simples, évitez les modèles de moins d’environ 8 milliards de paramètres.

Pour un travail plus important, demandez au modèle de déterminer les API à utiliser, puis d’écrire le script et enfin de le relire. Chaque étape demande moins de contexte que les trois à la fois.

## Modèle de message à envoyer à l’assistant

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

Demandez au modèle de lister les liaisons qu’il compte utiliser et d’attendre votre confirmation avant d’écrire le script. Vous repérerez ainsi la plupart des API inventées.

## Erreurs fréquentes des assistants IA

La panne silencieuse la plus courante survient quand une méthode appelée par un Button n’a pas l’attribut `[ExternallyVisible]`. Le script paraît correct, compile et peut être envoyé en jeu, mais les clics restent sans effet. Repérez chaque méthode ciblée par `Button.onClick` dans le résultat de l’assistant et vérifiez qu’elle porte cet attribut.

Seuls les scripts de monde disposent de `UnityEngine.Input.GetKey(...)`. Dans les props et les avatars, utilisez `CVR.CVRInput.GetButtonDown(CVRButton.X)` ou lisez les axes `CVRInput.Movement` et `Look`.

`System.IO.File`, `StreamReader` et `Path.Combine` sont indisponibles. Pour le stockage persistant, passez par `WasmScripting.FileStorage`. Certains assistants inventent une fonction utilitaire `FileStorage.WriteAllText`. L’API fournit uniquement `WriteFile(name, Span<byte>)` et une surcharge avec un paramètre `offset`. Les classes de liaison n’exposent ni `HttpClient` ni `UnityWebRequest`. CVR fournit son propre accès HTTP, soumis à une autorisation de monde décrite sur `/wasm/world-permissions/`.

Multiplier les `async Task` ne sert à rien, car le module invité s’exécute sur un seul thread. `async/await` fonctionne, mais vous ne pouvez ni exécuter du code en parallèle ni lancer de thread de travail. Les liaisons permettent d’appeler `UnityEngine.Object.Find` et `GameObject.Find` en jeu. Ces recherches sont lentes. Préférez les références configurées dans l’Inspector.

Les outils d’IA entraînés sur UdonSharp pour VRChat proposent parfois des appels comme `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` et `SendCustomNetworkEvent`, qui n’existent pas ici. La page [Correspondances avec UdonSharp](/wasm/udonsharp-mapping/) sert de référence pour les portages. L’événement d’interaction de VRChat `override void Interact()` n’existe pas non plus en WASM. Reliez un `CVRInteractable` à la méthode via un UnityEvent et ajoutez `[ExternallyVisible]` à cette méthode.

Les assistants supposent aussi que `[WasmSerialized]` conserve l’état entre deux appels de méthode. Cet attribut sert uniquement à la sauvegarde et au chargement. Gardez l’état en cours d’exécution dans des champs ordinaires.

## Vérifications avant l’envoi

1. Vérifiez que la classe est `public partial` et hérite de `WasmScripting.WasmBehaviour`.
2. Vérifiez que chaque méthode ciblée par un gestionnaire persistant de UnityEvent est `public` et porte `[ExternallyVisible]`. Les noms configurés dans l’Inspector doivent correspondre exactement à ceux du script.
3. Vérifiez l’absence d’importations de `System.IO`, `System.Net` et `System.Reflection.Emit` et d’usages complexes de `System.Threading.Tasks`.
4. Vérifiez que chaque appel aux API de Unity ou de CVR est répertorié dans `/wasm/api/cvr-bindings/` ou `/wasm/api/unity-surface/`. Pour faire une vérification rapide, donnez à l’IA le script et les pages des liaisons, puis demandez-lui de signaler les appels qu’elle ne peut pas y retrouver.
5. Vérifiez que le code réseau utilise `BufferWriter` et `BufferReader` et qu’à la réception il compare `sender` à la source attendue (le joueur qui fait autorité parce qu’il a l’identifiant réseau le plus bas, celui qui a fait apparaître le prop, un identifiant cible, etc.).
6. Réservez `[WasmSerialized]` aux champs qui doivent conserver leur valeur après une sauvegarde et un chargement. Les compteurs et les tableaux selected[] peuvent rester des champs ordinaires.
7. Vérifiez qu’aucun secret n’est inscrit en dur. Comme pour Lua, le modèle de menace part du principe que chaque client reçoit l’intégralité du script.

## Quand l’IA bloque

Montrez-lui les déclarations du CCK citées sur chaque page de liaison, comme `CVR.Player`. Elles donnent les signatures exactes des méthodes. Si le problème persiste, demandez un programme de test qui n’utilise que les deux ou trois liaisons à vérifier, puis envoyez-le en jeu. Un script court permet d’isoler le problème plus vite.

Si un appel n’atteint pas la méthode prévue, collez les lignes `[RewireUnityEvents]` du journal de compilation dans la conversation. Vous y trouverez souvent la cause quand un bouton se met en surbrillance au survol mais ne réagit pas au clic.

Si le script compile mais se comporte mal en jeu, donnez le fichier `Player.log` à l’IA. La [section pour les assistants IA de la page sur les erreurs de compilation et le débogage](/wasm/errors-and-debugging/#for-ai-assistants) explique la démarche, où trouver le journal et quelles lignes rechercher.

Si un outil reste bloqué, essayez-en un autre. Claude, Gemini et ChatGPT ne butent pas toujours sur les mêmes points. Un deuxième avis peut suffire à débloquer la situation.

## Voir aussi

Le [Guide de démarrage](/wasm/quickstart/) montre comment écrire un script à la main, et la page [Écriture de scripts](/wasm/authoring/) couvre tout le cycle de création. La page [Redirection des événements Unity](/wasm/unity-events-rewiring/) détaille `[ExternallyVisible]`. La page [Autorisations](/wasm/permissions/) présente les différences entre les éditeurs de liens et les contrôles de propriétaire et de portée. Les [Correspondances avec UdonSharp](/wasm/udonsharp-mapping/) aident les assistants et les créateurs qui connaissent VRChat. La page [Exemples](/wasm/examples/) fournit des scripts dont l’IA peut s’inspirer.
