---
title: "Criação de scripts com auxílio de IA"
description: "Scripts CVR WASM que compilam e funcionam com Claude, Gemini, ChatGPT ou modelos locais: regras da sandbox, prompt de sistema e lista de verificação."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

Assistentes de IA conseguem escrever scripts WASM do CVR desde que recebam, antes de começar, as regras da sandbox. Forneça ao assistente o prompt de sistema abaixo e a relação atual da API específica do CVR. Depois, confira o código gerado com a lista de verificação perto do final da página. A maioria dos scripts gerados por IA que falham apresenta os mesmos problemas, como a ausência de `[ExternallyVisible]`, o uso de padrões do VRChat e chamadas exclusivas de mundos em scripts de props ou avatares.

Os scripts WASM do CVR são escritos em C# e compilados antecipadamente em um módulo WebAssembly, que o jogo executa em uma sandbox. O conjunto de APIs disponíveis para o script é pequeno e bem definido. Os assistentes de IA presumem que toda a biblioteca .NET e toda a API do Unity estão disponíveis. Por isso, geram código que compila em um projeto C# comum, mas falha na build do CCK ou simplesmente não tem efeito em tempo de execução.

## Páginas em Markdown para o assistente [#give-the-assistant-the-raw-pages]

As ferramentas de consulta à web costumam retornar um resumo da página renderizada e omitir os blocos de código. Indique ao assistente as versões em Markdown. Acrescente `.md` ao endereço de qualquer página (por exemplo, https://cvr.wiki/wasm/api/cvr-input.md), ou forneça https://cvr.wiki/wasm/llms-full.txt e https://cvr.wiki/wasm/api/llms-full.txt para consultar seções inteiras e https://cvr.wiki/llms.txt para o índice de páginas. Para um script de prop, o [Guia de criação de scripts para props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) é a referência mais breve e precisa. O guia indica quais membros de Physics, Camera, Input e das APIs do CVR estão disponíveis e inclui um padrão de raycast que funciona.

## Restrições que a IA precisa conhecer antes de escrever código [#what-the-ai-must-understand-before-it-writes-a-line]

Cole o texto a seguir no prompt de sistema, nas instruções do projeto do Claude, no contexto do Gem do Gemini, nas instruções personalizadas do ChatGPT ou em `SYSTEM` no Modelfile do Ollama.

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

## API específica do CVR (referência da versão atual) [#cvr-specific-binding-surface-snapshot]

> Esta referência corresponde ao CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86). Confira novamente a API a cada nova versão do CCK. Os membros do Unity estão listados em [Bindings disponíveis](/wasm/api/bindings-surface/), com indicação dos tipos exclusivos de mundos.

A maior parte da API vem do Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D e os demais tipos se comportam conforme a documentação do Unity, exceto pelos membros exclusivos de mundos, que não têm efeito em props e avatares. As classes abaixo foram acrescentadas pelo CVR e, por isso, não constam na documentação do Unity. Para as demais, o assistente de IA deve seguir a documentação do Unity. As tabelas permitem identificar os membros disponíveis, os argumentos que recebem e o que retornam. As páginas de cada API explicam o funcionamento em detalhes. Forneça essas referências à IA antes de pedir código mais elaborado.

### Namespace `WasmScripting`: comportamento base e serviços do ambiente de execução [#wasmscripting-namespace-base-behaviour-and-runtime-services]

`WasmBehaviour` é a classe base da qual os scripts herdam.

| Membro | Assinatura | Observações |
|---|---|---|
| `[ExternallyVisible]` (atributo de método) | nenhuma | Obrigatório em todo método público chamado por eventos persistentes do Unity ou por `TriggerScriptEvent`. Sem o atributo, a chamada não tem efeito. |
| `[WasmSerialized]` (atributo de campo) | nenhuma | Inclui na build o valor de um campo privado no editor sem exibi-lo no Inspector. Use `[SerializeField]` para campos configurados no Inspector. O atributo não serve para salvar dados entre visitas nem para manter estado em tempo de execução. |

`BufferWriter` (uma classe, `IDisposable`) e `BufferReader` (uma `ref struct`) empacotam e desempacotam os bytes das mensagens. Consulte a referência completa de [BufferReader e BufferWriter](/wasm/api/buffer-reader-writer/).

| Membro | Assinatura |
|---|---|
| `BufferWriter` construtor | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` com `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` construtor | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` é uma API exclusiva de mundos que funciona de maneira semelhante a um armazenamento de chave e valor e depende da permissão `WorldPermissions.FileStorageApiAllowed`. Os arquivos ficam em `ChilloutVR/WorldData/<worldId>/LocalStorage/`, na pasta de dados locais do aplicativo. Na build atual do jogo, a criação de arquivos também exige `FileStorageReadRawFiles`, `ReadFile` lança uma exceção se o arquivo com o nome informado não existir e `WriteFile`, com um deslocamento maior que 0, acrescenta dados ao final do arquivo inteiro. Consulte [Armazenamento de arquivos](/wasm/file-storage/) para mais detalhes.

| Membro | Assinatura |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

`WorldPermissions` solicita permissões ao jogador em tempo de execução.

| Membro | Assinatura |
|---|---|
| `CurrentPermissions` | `WorldPermissions` estático (permissões concedidas no momento) |
| `Request` | `static (WorldPermissions permissions) → void` (no máximo uma solicitação exibida a cada carregamento do mundo, consulte [Permissões de mundo](/wasm/world-permissions/)) |
| Campos: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (4 MB por padrão) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` informa ao script em qual contexto ele é executado. A página `/wasm/permissions/` explica cada contexto. As exceções lançadas pelo jogo chegam a uma build Release como `WasmRemoteException` e, em uma build Debug, ficam encapsuladas em outra exceção. Capture `Exception` e leia `GetBaseException()` ([Exceções no script](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| Membro | Assinatura |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, fixado durante a build pelo símbolo do pré-processador `CVR_SCRIPTING_CONTEXT_*`, sem chamada ao jogo) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (mundos: `Any`, props: `Self` no cliente de quem colocou o prop na cena e `Other` nos demais, avatares: `None` na build atual do jogo) |

### Namespace `CVR`: API do jogo [#cvr-namespace-game-side-surface]

`Networking` é o canal de troca de mensagens entre clientes que executam o mesmo conteúdo. No jogo, tanto esse tipo quanto `SendType` pertencem ao namespace `CVR`, mas a versão da API do CCK usada pelo Unity os mantém em `WasmScripting`. Por isso, inclua as duas diretivas `using`. A API funciona em mundos, props e avatares, inclusive em scripts de avatar, embora a cópia do avatar no cliente de quem o usa não consiga enviar mensagens às outras cópias ([Rede](/wasm/networking/#avatar-scripts)).

| Membro | Assinatura |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (evento ao qual é possível atribuir um delegate) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (recurso reservado para implementação futura na build atual do jogo, não retorna um jogador real, por isso use o [padrão de menor ID de rede](/wasm/networking/#authority-patterns)) |
| `Ping` | propriedade `int` |
| `GetServerStartTime` | `() → long` (retorna 0 na build atual do jogo) |
| `GetServerUptime` | `() → long` (na build atual do jogo, retorna o tempo Unix atual em ms segundo o relógio do próprio jogador) |
| `SendType` | enum: `Unreliable`, `UnreliableSequenced`, `Reliable` (os dois primeiros usam entrega sem garantia) |

`LocalPlayer` (estático) representa o jogador que executa o cliente local. Está disponível em mundos e props. Em avatares, apenas os membros `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` e os métodos de consulta de `CharacterController` funcionam.

| Membro | Assinatura |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (a câmera precisa pertencer ao próprio conteúdo do script) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (estático) controla o movimento e a física do jogador local. Tem cerca de 140 membros, todos listados em [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Membro | Assinatura |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` e uma sobrecarga sem rotação |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | consulte a página |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Consulta e alteração das configurações de caminhada, voo, natação, salto, gravidade e chão | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` é um identificador que aponta para o jogador local ou um jogador remoto.

| Membro | Assinatura |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (depende de `AccessUserIdentity`) |
| `GetUsername` | `() → string` (sem exigência de permissão) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (lançam exceções nesta build, capture `Exception` em vez de `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` e `Portal` são identificadores que apontam para conteúdos dos jogadores, e os nomes dos métodos seguem a convenção `Get*()`.

| Membro | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (estáticos) | `() → Avatar[]` | `() → Prop[]` | n/a |
| `GetCurrentAvatar` / `GetCurrentProp` (estáticos) | `() → Avatar` | `() → Prop` | n/a |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | propriedade `Spawner → Player` |
| `GetName` / `GetContentId` | ambos `() → string` | ambos `() → string` | n/a |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | igual ao avatar | propriedades `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | n/a | n/a | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | n/a | n/a | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | n/a | n/a | `() → bool` |
| `Destroy` | n/a | `() → void` | n/a |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | n/a |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | ambos | ambos | n/a |

`AvatarPoint` representa o ponto de vista ou de voz de um jogador. O ponto de vista é filho do osso da cabeça do avatar, por isso a direção frontal acompanha o osso da cabeça e não corresponde exatamente à direção da câmera. Para mirar pela retícula, use `Camera.main`. A [seção AvatarPoint da página da API do CVR](api/cvr-bindings.md#avatarpoint) contém os detalhes.

| Membro | Assinatura |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` é um identificador que aponta para o mundo atual e está disponível apenas em mundos. Na build atual do jogo, a chamada a qualquer membro lança uma exceção em scripts de mundo (o log indica `NotImplementedException`, mas o script recebe `WasmRemoteException`, encapsulada em outra exceção em uma build Debug). Capture `Exception` ou evite usar essa API.

| Membro | Assinatura |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | propriedade `string` |

`WorldSettings` é um tipo estático exclusivo de mundos.

| Membro | Assinatura |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (estático) dá acesso aos comandos do jogador em qualquer tipo de conteúdo. Os valores substituídos com `Set*` só chegam ao jogo quando a chamada parte de um script de mundo durante `OnInputReady`. Consulte [CVRInput](/wasm/api/cvr-input/).

| Membro | Assinatura |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (e variantes `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` em todos |
| enum `CVRButton` (sinalizadores, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

`CVRCamera`, `CVRPlayerCamera` e `CVRPortableCamera` existem apenas na versão da API do CCK usada pelo Unity. A API usada para compilar o script WASM não contém nenhum desses tipos, por isso um script que os menciona compila no Unity, mas falha na build do CCK (`CS0246` ou `CS0103`, ou `CS0234` quando o nome é escrito como `CVR.CVRCamera`). Use `Camera.main` e câmeras do próprio conteúdo (consulte [Câmeras do CVR](/wasm/api/cvr-camera/) para mais detalhes). `CVRUtils.CrashVM()` interrompe de propósito os scripts do conteúdo e só existe na build WASM. Mantenha a chamada dentro de `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Membro | Assinatura |
|---|---|
| `IsDestroyed` (extensão de `object`) | `() → bool` (retorna verdadeiro quando o objeto apontado por uma referência foi destruído. A verificação `obj == null` faz o mesmo) |

Essa é toda a API específica do CVR. Qualquer outra chamada que a IA sugerir precisa pertencer à API padrão do UnityEngine ou à API de `WasmScripting` descrita acima. O assistente deve se recusar a inventar chamadas que não existam nessas APIs.

## Páginas para fornecer à IA [#urls-to-feed-the-ai-or-have-it-fetch]

Vale a pena reservar parte da janela de contexto para estas páginas.

| Página | Conteúdo para o assistente |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Todos os membros da API do CVR, organizados por categoria. |
| `/wasm/api/unity-surface/` | Comportamento da API do Unity em scripts, quais objetos cada script pode alterar, tipos e membros exclusivos de mundos, limites de segurança e nomes do Unity 2022 a usar no código. |
| `/wasm/api/types/` | Uma página por tipo, com todos os membros que têm binding e os contextos em que funcionam, por exemplo `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | O que a sandbox bloqueia. Evita várias tentativas de descobrir por que `File.WriteAllText` não funciona. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` e outros. |
| `/wasm/events/` | Nomes e assinaturas exatas dos eventos. |
| `/wasm/permissions/` | Chamadas e objetos que scripts de mundos, props e avatares podem acessar. |
| `/wasm/world-permissions/` | Como solicitar ao jogador `AccessUserIdentity`, `FileStorageApiAllowed` e a cota de armazenamento e tratar respostas parciais. |
| `/wasm/unity-events-rewiring/` | Funcionamento de `[ExternallyVisible]` em todas as etapas e o que acontece sem o atributo. |
| `/wasm/serialization/` | Como `[WasmSerialized]` funciona e quais valores do Inspector chegam ao script. |
| `/wasm/networking/` | Sobrecargas de `Networking.SendMessage`, padrões de uso de `BufferWriter` e `BufferReader` e tipos de envio. |
| `/wasm/api/buffer-reader-writer/` | Sintaxe exata para empacotar e desempacotar dados (as ferramentas de IA costumam inventar sobrecargas). |
| `/wasm/errors-and-debugging/` | Todos os IDs de erros do validador com as respectivas correções e como ler o log do jogo quando um script compila, mas falha. |
| `/wasm/examples/` e `/wasm/examples/ports/` | Exemplos completos, com padrões de código e conversões de UdonSharp para WASM. |

Se a ferramenta tiver acesso à web (Claude com WebFetch, Gemini com consulta a fontes ou ChatGPT com navegação), peça que consulte esses endereços em vez de depender dos dados de treinamento.

## Configuração por ferramenta [#tool-specific-notes]

| Ferramenta | Onde inserir o bloco de restrições | Pontos de atenção |
| --- | --- | --- |
| Claude | Nas instruções do projeto, com os endereços em uma seção «Referências» no mesmo bloco. Ative o WebFetch e peça que o Claude leia a página de bindings antes de responder a perguntas sobre a API. | O Claude escreve comentários de documentação XML extensos. Peça comentários de uma só linha, sem blocos `<summary>`. Depois de consultar um exemplo com `BufferWriter` e `BufferReader`, costuma aplicar bem esses padrões. |
| Gemini | Em um Gem. A consulta à documentação pública pelo endereço fornecido é confiável. | O Gemini volta a sugerir «vou usar `System.Net.Http`» mais cedo. Peça que consulte as fontes novamente depois de algumas interações. Ele também confunde o tipo `Player` do CVR com `VRCPlayerApi` do VRChat. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Nas instruções personalizadas ou em um projeto. | Os modelos de raciocínio planejam bem tabelas de marcadores de mensagem. Peça que definam o formato binário antes do código. O 4o funciona bem para scripts de um arquivo só, e projetos maiores se beneficiam de uma etapa prévia de planejamento. |
| Ollama e modelos locais | Em `SYSTEM` no Modelfile. Mantenha o bloco curto, pois os modelos locais perdem o contexto mais cedo. | Evite modelos com menos de cerca de 8 bilhões de parâmetros para scripts que vão além do básico. Divida tarefas maiores em etapas de seleção das APIs, escrita e revisão, cada uma adequada a uma janela de contexto menor. |

## Modelo de solicitação ao assistente [#a-user-message-prompt-template]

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

Pedir que o modelo liste os bindings e aguarde a confirmação antes de escrever o código ajuda a detectar a maioria das APIs inventadas.

## Falhas comuns em scripts gerados por IA [#common-pitfalls-ai-assistants-fall-into]

A falha silenciosa mais comum ocorre quando o método associado a um Button não tem `[ExternallyVisible]`. O código parece correto, compila e é enviado, mas clicar no botão não produz efeito. Localize no código gerado pela IA todos os métodos associados a `Button.onClick` e confirme se têm o atributo.

`UnityEngine.Input.GetKey(...)` só tem binding em scripts de mundo. Em props e avatares, use `CVR.CVRInput.GetButtonDown(CVRButton.X)` ou leia os eixos `CVRInput.Movement` e `Look`.

Como `System.IO.File`, `StreamReader` e `Path.Combine` estão indisponíveis, a persistência de dados é feita por meio de `WasmScripting.FileStorage`, apenas em scripts de mundo. Alguns assistentes inventam a função auxiliar `FileStorage.WriteAllText`, mas só existe `WriteFile(name, Span<byte>)` (além de uma sobrecarga com `offset`). `HttpClient` e `UnityWebRequest` também estão indisponíveis. Na build atual do jogo, os scripts não têm uma API HTTP e a permissão de HTTP do mundo é apenas armazenada.

Usar `async Task` em todo o código não traz benefício, pois os scripts são executados em uma única thread. `async/await` funciona, mas sem paralelismo, e não há threads de trabalho. `GameObject.Find` e `Transform.Find` têm binding (a família `FindObjectOfType` não tem), mas as buscas são lentas. É preferível configurar as referências no Inspector.

As ferramentas de IA treinadas com código UdonSharp do VRChat geram construções como `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` e `SendCustomNetworkEvent`, que não se aplicam aqui. Consulte [Equivalências do UdonSharp](/wasm/udonsharp-mapping/) como referência para a conversão. O mesmo vale para `override void Interact()`, evento de interação do VRChat que não existe em WASM. Associe um `CVRInteractable` ao método por meio de um UnityEvent e use `[ExternallyVisible]`.

Os assistentes também presumem que `[WasmSerialized]` mantém o estado em tempo de execução entre chamadas de método ou salva os dados entre visitas. O atributo apenas inclui na build o valor de um campo privado no editor. Mantenha o estado em tempo de execução em campos comuns e use `FileStorage` para os dados que precisam persistir após a visita.

## Lista de verificação antes da publicação [#verification-checklist-before-you-ship]

1. A classe é declarada como `public partial` e herda de `WasmScripting.WasmBehaviour`.
2. Todo método associado a um listener persistente de UnityEvent é `public` e tem `[ExternallyVisible]`. Os nomes configurados no Inspector correspondem exatamente aos do script.
3. O script não importa `System.IO`, `System.Net` ou `System.Reflection.Emit` nem usa padrões que dependem intensivamente de `System.Threading.Tasks`.
4. Toda chamada à API do Unity ou do CVR tem um membro correspondente em uma página de `/wasm/api/types/` ou em `/wasm/api/cvr-bindings/`. Para uma conferência rápida, passe o script e essas páginas ao assistente e peça que sinalize qualquer chamada que não consiga localizar nas referências.
5. O código de rede usa `BufferWriter` e `BufferReader` e, ao receber uma mensagem, verifica se `sender` corresponde à origem esperada (o jogador com autoridade por ter o menor ID de rede, quem colocou o prop na cena, um ID de destino etc.) e confere o comprimento da mensagem antes de ler.
6. Os campos privados configurados no Inspector têm `[SerializeField]`, e contadores ou arrays selected[] não têm `[WasmSerialized]`.
7. Não há segredos fixados no código. O modelo de ameaças é o mesmo de Lua, pois cada byte do script é enviado a todos os clientes.
8. Nenhum script adiciona uma classe personalizada de `WasmBehaviour` com `AddComponent<T>()`, que lança uma exceção na build atual do jogo. O script fica associado ao objeto no Unity, com a caixa de ativação desmarcada se precisar começar desativado, e o código o ativa com `enabled = true`.
9. O conteúdo foi testado no jogo, pois o Play Mode do Unity sozinho não basta. Para um mundo, use Build & Test. Para um prop, envie-o e coloque-o na cena (Build & Test não coloca props na cena na build atual do jogo). Para qualquer código de rede ou restrito ao proprietário, teste o conteúdo enviado com um segundo cliente.

## Solução de problemas com o auxílio da IA [#what-to-do-when-the-ai-is-stuck]

Mostre ao assistente a página da API do CVR referente aos tipos do CVR (por exemplo, `CVR.Player`), que contém as assinaturas exatas. Para um membro do Unity, forneça a página do tipo, que indica se o membro tem binding e inclui links para a documentação do Unity. Se isso não bastar, peça um programa de teste pequeno, que use apenas os dois ou três bindings em questão, e envie-o ao jogo. Quanto menor o script, mais rápido fica localizar o problema.

Se houver falha no encaminhamento de eventos, cole as linhas `[RewireUnityEvents]` do log da build para o assistente analisar. O problema de um botão que fica realçado quando o cursor passa sobre ele, mas nunca dispara o evento, costuma aparecer nessas linhas.

Quando um script compilar, mas apresentar comportamento inesperado no jogo, forneça o `Player.log` do jogo à IA. A [seção sobre assistentes de IA em Erros de compilação e depuração](/wasm/errors-and-debugging/#for-ai-assistants) descreve o procedimento, indica onde encontrar o log e quais linhas procurar.

Se uma ferramenta continuar sem resolver o problema, tente outra. Claude, Gemini e ChatGPT têm dificuldades diferentes, e uma segunda análise muitas vezes ajuda a avançar.

## Tópicos relacionados [#see-also]

O [Guia rápido de WASM](/wasm/quickstart/) mostra como escrever um script à mão, e [Criação de um script WASM](/wasm/authoring/) detalha todo o ciclo de vida. [Redirecionamento de eventos do Unity](/wasm/unity-events-rewiring/) explica `[ExternallyVisible]` em todas as etapas, e [Permissões e controle de acesso](/wasm/permissions/) descreve as chamadas e os objetos que cada tipo de conteúdo pode acessar. [Equivalências do UdonSharp](/wasm/udonsharp-mapping/) orienta tanto as pessoas quanto os assistentes de IA familiarizados com o VRChat. [Exemplos](/wasm/examples/) reúne padrões de código que a IA pode seguir.
