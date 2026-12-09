---
title: "Criação de scripts com assistência de IA"
description: "Regras da sandbox, um prompt de sistema e uma lista de verificação para criar scripts WASM que compilem e funcionem no CVR com Claude, Gemini, ChatGPT ou um modelo local do Ollama."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

Para escrever scripts WASM para o CVR, o assistente de IA precisa conhecer de antemão as restrições da sandbox. Forneça o prompt de sistema e a referência dos bindings específicos do CVR e, quando o código estiver pronto, confira o resultado com a lista de verificação no fim da página. A maioria das falhas decorre da ausência de `[ExternallyVisible]`, de convenções trazidas do VRChat ou de chamadas exclusivas de mundos em scripts de props ou avatares.

O NativeAOT compila os scripts WASM do CVR, escritos em C#, em um módulo `.wasm` que o [Wasmtime](https://wasmtime.dev) executa no cliente do CVR. A API exposta pelo host é pequena e bem delimitada. Quando o assistente presume que toda a biblioteca padrão do .NET está disponível, acaba gerando código que compila em um projeto C# comum, mas não passa no validador da build do CCK ou fica sem efeito em tempo de execução.

## Páginas em Markdown para o assistente [#give-the-assistant-the-raw-pages]

Forneça ao assistente as cópias em Markdown, pois as ferramentas que consultam páginas na web muitas vezes retornam um resumo da versão renderizada e omitem os blocos de código. Acrescente `.md` ao endereço de qualquer página (por exemplo, https://cvr.wiki/wasm/api/cvr-input.md). Os endereços https://cvr.wiki/wasm/llms-full.txt e https://cvr.wiki/wasm/api/llms-full.txt reúnem seções inteiras, e https://cvr.wiki/llms.txt traz o índice de páginas. Para scripts de props, a referência mais concisa que reúne as informações necessárias é o [Guia de criação de scripts para props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md), que indica a disponibilidade de cada membro de Physics, Camera, Input e das APIs do CVR e mostra como fazer um raycast que funcione nesse contexto.

## Restrições para o prompt de sistema [#what-the-ai-must-understand-before-it-writes-a-line]

Cole o bloco abaixo no prompt de sistema da ferramenta. Use as instruções do projeto no Claude, o contexto de um Gem no Gemini, as instruções personalizadas no ChatGPT ou a linha `SYSTEM` de um Modelfile no Ollama.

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

## Bindings específicos do CVR (referência por versão) [#cvr-specific-binding-surface-snapshot]

> Esta referência corresponde ao CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86), por isso confira os bindings a cada nova versão do CCK. A página [Bindings disponíveis](/wasm/api/bindings-surface/) lista os tipos do Unity e identifica os que são exclusivos de mundos.

A maior parte da API vem do Unity. Tipos como Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material e Texture2D funcionam conforme a documentação do Unity, salvo os membros exclusivos de mundos, cujas chamadas ficam sem efeito em props e avatares. As classes acrescentadas pelo CVR estão listadas abaixo e, por serem específicas do jogo, não constam da documentação do Unity. Para as demais classes, oriente o assistente a consultar a documentação do Unity.

As tabelas identificam os membros e resumem os argumentos aceitos e os valores de retorno. Como as páginas de cada API trazem os detalhes, forneça os links correspondentes ao assistente antes de solicitar um script mais complexo.

### Classe base e serviços do ambiente de execução no namespace `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

As classes dos scripts herdam de `WasmBehaviour`.

| Membro | Assinatura | Observações |
|---|---|---|
| `[ExternallyVisible]` (atributo em métodos) | nenhuma | Obrigatório em métodos públicos chamados por eventos persistentes do Unity ou por `TriggerScriptEvent`. Sem o atributo, a chamada fica sem efeito. |
| `[WasmSerialized]` (atributo em campos) | nenhuma | Preserva o campo ao salvar e carregar. Para manter o estado em tempo de execução entre callbacks, use campos comuns. |

`Networking` fornece o barramento de mensagens entre clientes que executam o mesmo conteúdo e está disponível em mundos, props e avatares. Como nenhuma chamada da API faz verificação de acesso, todas funcionam também em scripts de avatar.

| Membro | Assinatura |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (evento que aceita atribuição) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (reservado para implementação futura na build atual do jogo. Como a chamada não retorna um jogador real, siga o [padrão do menor ID de rede](/wasm/networking/#authority-patterns)) |
| `Ping` | propriedade `int` |
| `GetServerStartTime` | `() → long` (tempo Unix em ms) |
| `GetServerUptime` | `() → long` (ms) |
| `SendType` | enum com `Unreliable`, `UnreliableSequenced` e `Reliable` (os dois primeiros usam envio sem garantia de entrega) |

Os bytes da mensagem são empacotados por `BufferWriter`, uma classe que implementa `IDisposable`, e desempacotados por `BufferReader`, uma `ref struct`. Consulte a referência completa em [BufferReader e BufferWriter](/wasm/api/buffer-reader-writer/).

| Membro | Assinatura |
|---|---|
| Construtor de `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)`, com `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Construtor de `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

Exclusiva de mundos, a API `FileStorage` funciona de modo semelhante a um armazenamento de chave e valor e exige a permissão `WorldPermissions.FileStorageApiAllowed`. Os arquivos ficam em `ChilloutVR/WorldData/<worldId>/LocalStorage/`, na pasta de dados locais do aplicativo. Na build atual do jogo, a criação de arquivos também exige `FileStorageReadRawFiles`, a chamada a `ReadFile` lança uma exceção se o nome não corresponder a um arquivo existente, e `WriteFile` acrescenta os dados ao fim do arquivo quando o deslocamento é maior que 0. Os detalhes estão em [Armazenamento de arquivos](/wasm/file-storage/).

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

Em tempo de execução, `WorldPermissions` solicita ao usuário autorização para usar determinados recursos.

| Membro | Assinatura |
|---|---|
| `CurrentPermissions` | `WorldPermissions` estático (permissões concedidas no momento) |
| `Request` | `static (WorldPermissions permissions) → void` (uma vez por sessão) |
| Campos (`AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (4 MB por padrão) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]`) |

`WasmUtils` informa em que contexto o script está sendo executado. O significado de cada contexto está descrito em `/wasm/permissions/`.

| Membro | Assinatura |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, definido na compilação pelo símbolo de compilação `CVR_SCRIPTING_CONTEXT_*`, sem chamada ao host) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (em mundos, `Any`. Em props, `Self` para quem colocou o prop na cena e `Other` nos demais clientes. Em avatares, `None` na build atual do jogo) |

### API do jogo no namespace `CVR` [#cvr-namespace-game-side-surface]

O tipo estático `LocalPlayer` representa o jogador que usa o cliente e está disponível em mundos e props. Em avatares, o acesso se restringe aos membros que dispensam a verificação (`PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` e os métodos de leitura de `CharacterController`).

| Membro | Assinatura |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (a câmera precisa estar no seu conteúdo) |
| `Respawn` | `() → void` |

O tipo estático `LocalPlayer.CharacterController` controla o movimento e a física do jogador local. A referência de [LocalPlayer.CharacterController](/wasm/api/character-controller/) lista todos os seus cerca de 140 membros.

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
| Leitura e escrita das configurações de caminhada, voo, nado, salto, gravidade e contato com o chão | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)`, ... |

`Player` é um identificador que aponta para o jogador local ou para um jogador remoto.

| Membro | Assinatura |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (exige `AccessUserIdentity`) |
| `GetUsername` | `() → string` (sem restrição de acesso) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (lançam `NotImplementedException` nesta build) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`, `Prop` e `Portal` são identificadores que apontam para conteúdo dos usuários, com métodos de consulta que seguem a convenção de nomes `Get*()`.

| Membro | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (estáticos) | `() → Avatar[]` | `() → Prop[]` | não se aplica |
| `GetCurrentAvatar` / `GetCurrentProp` (estáticos) | `() → Avatar` | `() → Prop` | não se aplica |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | propriedade `Spawner → Player` |
| `GetName` / `GetContentId` | ambos `() → string` | ambos `() → string` | não se aplica |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | mesmas assinaturas | propriedades `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | não se aplica | não se aplica | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | não se aplica | não se aplica | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | não se aplica | não se aplica | `() → bool` |
| `Destroy` | não se aplica | `() → void` | não se aplica |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | não se aplica |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | ambos | ambos | não se aplica |

`AvatarPoint` representa o ponto de vista ou o ponto de voz do jogador. Como o ponto de vista é filho do osso da cabeça do avatar, ele aponta na direção desse osso, que nem sempre coincide com a direção da câmera. Para mirar pela retícula, use `Camera.main`. Os detalhes estão na [seção AvatarPoint da referência de funções do host do CVR](api/cvr-bindings.md#avatarpoint).

| Membro | Assinatura |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` é um identificador que aponta para o mundo atual e está disponível apenas em scripts de mundo. Como todos os membros lançam `NotImplementedException` na build atual do jogo, evite chamá-los ou trate a exceção.

| Membro | Assinatura |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | propriedade `string` |

O tipo estático `WorldSettings` está disponível apenas em mundos.

| Membro | Assinatura |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

O tipo estático `CVRInput` dá acesso aos comandos do jogador em qualquer tipo de conteúdo, mas o jogo só recebe as substituições feitas com `Set*` se elas partirem da máquina virtual do mundo durante `OnInputReady`. Consulte a referência de [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` e `CVRPortableCamera` ainda existem no CCK como classes com implementação vazia. Evite usar essas classes, pois nenhum de seus membros tem binding nesta versão do CCK e do jogo. A referência de [CVRCamera](/wasm/api/cvr-camera/) descreve a limitação.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Membro | Assinatura |
|---|---|
| `IsDestroyed` (extensão de `object`) | `() → bool` (retorna verdadeiro quando um proxy de `UnityEngine.Object` aponta para um recurso destruído) |

A lista acima reúne toda a API específica do CVR. Qualquer outra chamada sugerida pelo assistente precisa corresponder à API padrão do UnityEngine ou à API de `WasmScripting` descrita acima. O assistente deve recusar chamadas que não correspondam a nenhuma delas.

## Páginas para fornecer à IA [#urls-to-feed-the-ai-or-have-it-fetch]

Forneça estas páginas ao assistente como material de referência.

| Página | O que o assistente encontra |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Todas as funções do host no módulo de importação `CVR`, organizadas por categoria. |
| `/wasm/api/unity-surface/` | O subconjunto da API do Unity disponível para scripts, com cerca de 280 bindings. |
| `/wasm/api/not-exposed/` | O que o sandbox bloqueia. Ajuda a evitar idas e vindas para descobrir por que `File.WriteAllText` não funciona. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` e outros atributos. |
| `/wasm/events/` | Os nomes e as assinaturas exatas dos eventos do enum `ScriptEvent`. |
| `/wasm/permissions/` | A divisão entre os linkers e as verificações de proprietário e escopo. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` e outras permissões. |
| `/wasm/unity-events-rewiring/` | Como `[ExternallyVisible]` funciona e o que acontece sem o atributo. |
| `/wasm/serialization/` | Como `[WasmSerialized]` funciona e quais dados são de execução ou persistentes. |
| `/wasm/networking/` | Sobrecargas de `Networking.SendMessage`, padrões de uso de `BufferWriter` e `BufferReader` e modos de envio. |
| `/wasm/api/buffer-reader-writer/` | A sintaxe exata para empacotar e desempacotar dados. É comum a IA inventar sobrecargas. |
| `/wasm/errors-and-debugging/` | Os IDs dos erros do validador e suas correções, além de como ler o log do jogo quando o script compila, mas falha. |
| `/wasm/examples/` e `/wasm/examples/ports/` | Exemplos completos, incluindo conversões de UdonSharp para WASM. |

Se a sua ferramenta tiver acesso à web, como o Claude com WebFetch, o Gemini com consulta a fontes ou o ChatGPT com navegação, peça que consulte a documentação nesses endereços em vez de se basear nos dados de treinamento.

## Configuração por ferramenta [#tool-specific-notes]

### Claude [#claude]

As instruções do projeto são adequadas para o bloco de restrições. Cole o bloco ali e reúna os endereços na seção «Referências» do próprio bloco. Ative o WebFetch e peça ao Claude que consulte a página de bindings antes de responder a perguntas sobre a API.

Como o Claude tende a escrever comentários de documentação XML com vários parágrafos, peça comentários de uma única linha, sem docstrings nem blocos `<summary>`. Depois de consultar um exemplo com `BufferWriter` e `BufferReader`, o Claude costuma reproduzir bem esses padrões.

### Gemini [#gemini]

Um Gem com o bloco de restrições funciona, embora o Gemini volte a sugerir `System.Net.Http` mais cedo que o Claude. Por isso, depois de algumas interações, peça que o Gemini volte a consultar as fontes e repita a orientação periodicamente. O endereço da documentação pública é uma referência confiável para essas consultas.

Confira desde o início se o Gemini usa os métodos da classe `Player` do CVR, pois às vezes ele os confunde com os de `VRCPlayerApi` do VRChat.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

Inclua o bloco de restrições nas instruções personalizadas ou em um projeto. Como os modelos de raciocínio (o1, o3) costumam elaborar bem a tabela de marcadores de mensagem, peça que especifiquem o formato binário antes de escrever o código. O 4o funciona bem para scripts de um único arquivo, enquanto projetos mais longos, com vários comportamentos, se beneficiam de uma etapa prévia de planejamento.

### Ollama e modelos locais [#ollama--local-models]

Mantenha o bloco de restrições conciso ao incluí-lo na linha `SYSTEM` do Modelfile, pois os modelos locais perdem o contexto mais cedo. Para scripts mais elaborados, evite modelos com menos de aproximadamente 8 bilhões de parâmetros.

Em tarefas maiores, separe o trabalho em três etapas sucessivas, da seleção das APIs à escrita do código e à revisão. Cada etapa exige uma janela de contexto menor do que uma solicitação que reúna as três.

## Modelo de solicitação [#a-user-message-prompt-template]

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

Peça ao modelo que liste os bindings e só comece a escrever após a confirmação, pois essa conferência permite detectar a maioria das APIs inventadas.

## Falhas comuns em scripts gerados por IA [#common-pitfalls-ai-assistants-fall-into]

A falha silenciosa mais comum ocorre quando o método associado a um Button não tem `[ExternallyVisible]`. Mesmo que o código pareça correto, compile e seja enviado, clicar no botão não produz efeito. No código gerado pela IA, localize todos os métodos chamados por `Button.onClick` e confirme se cada um tem o atributo.

Como `UnityEngine.Input.GetKey(...)` só tem binding para scripts de mundo, use `CVR.CVRInput.GetButtonDown(CVRButton.X)` ou leia os eixos `CVRInput.Movement` e `Look` em props e avatares.

Como `System.IO.File`, `StreamReader` e `Path.Combine` estão indisponíveis, use `WasmScripting.FileStorage` para persistir dados. Alguns assistentes inventam a função `FileStorage.WriteAllText`, embora a API só ofereça `WriteFile(name, Span<byte>)` e uma sobrecarga com `offset`. `HttpClient` e `UnityWebRequest` também não têm binding, e o acesso a HTTP no CVR depende da permissão de mundo descrita em `/wasm/world-permissions/`.

Usar `async Task` em todo o script não traz benefício, pois o módulo é executado em uma única thread. `async/await` funciona, mas sem paralelismo, já que o módulo não dispõe de threads de trabalho. Embora `UnityEngine.Object.Find` e `GameObject.Find` possam ser chamados em tempo de execução por meio dos bindings, essas buscas são lentas. Evite usá-las e configure as referências no Inspector.

Assistentes treinados com código em UdonSharp do VRChat podem gerar construções como `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` e `SendCustomNetworkEvent`, que não se aplicam a scripts WASM do CVR. Consulte [Equivalências do UdonSharp](/wasm/udonsharp-mapping/) para adaptar o código. O evento de interação do VRChat, `override void Interact()`, também não existe em WASM. Para obter o mesmo efeito, vincule um `CVRInteractable` ao método por meio de um UnityEvent e marque o método com `[ExternallyVisible]`.

Outra suposição comum é que `[WasmSerialized]` mantém o estado entre chamadas de método. Reserve o atributo para os dados que precisam ser salvos e carregados e mantenha o estado em tempo de execução em campos comuns.

## Lista de verificação antes da publicação [#verification-checklist-before-you-ship]

1. A declaração da classe inclui `public partial` e indica `WasmScripting.WasmBehaviour` como classe base.
2. Cada método associado a um listener persistente de UnityEvent é `public` e tem `[ExternallyVisible]`, e o nome configurado no Inspector corresponde exatamente ao do script.
3. O script não importa `System.IO`, `System.Net` ou `System.Reflection.Emit` nem faz uso intensivo de `System.Threading.Tasks`.
4. Toda chamada às APIs do Unity e do CVR tem uma entrada correspondente em `/wasm/api/cvr-bindings/` ou `/wasm/api/unity-surface/`. Para conferir rapidamente, passe o script e as páginas de bindings ao assistente e peça que sinalize qualquer chamada que não consiga localizar na referência.
5. O código de rede usa `BufferWriter` e `BufferReader` e, ao receber uma mensagem, verifica se `sender` corresponde à origem esperada, como o jogador com o menor ID de rede quando ele tem autoridade, quem colocou o prop na cena ou um ID de destino.
6. `[WasmSerialized]` marca somente os campos cujos valores precisam ser recuperados após salvar e carregar o conteúdo. Contadores e arrays selected[] não recebem o atributo.
7. O script não contém segredos fixados no código. Assim como em Lua, o modelo de ameaças considera que todos os clientes recebem cada byte do script.

## Como prosseguir quando o assistente de IA não consegue resolver o problema? [#what-to-do-when-the-ai-is-stuck]

Mostre ao assistente as classes do CCK com implementação vazia citadas nas páginas de bindings (por exemplo, `CVR.Player`), pois elas contêm as assinaturas reais dos métodos. Se a dúvida persistir, peça um script de teste que use apenas os dois ou três bindings em questão e envie o script para o jogo. Um teste menor agiliza a localização do problema.

Se houver falha no disparo de eventos, cole as linhas `[RewireUnityEvents]` do log da build para o assistente analisá-las. Nessas linhas costuma aparecer o registro de um botão que fica em destaque quando o cursor passa sobre ele, mas nunca dispara o evento.

Se o script compilar, mas apresentar um comportamento inesperado no jogo, forneça ao assistente o `Player.log` do jogo. A [seção sobre assistentes de IA em Erros de compilação e depuração](/wasm/errors-and-debugging/#for-ai-assistants) descreve o procedimento e indica onde encontrar o log e quais linhas procurar.

Se uma ferramenta continuar sem resolver o problema, tente outra. Claude, Gemini e ChatGPT têm dificuldades diferentes, por isso uma análise por outro assistente muitas vezes ajuda a avançar.

## Tópicos relacionados [#see-also]

[Início rápido](/wasm/quickstart/) mostra como escrever um script à mão, enquanto [Criação de scripts](/wasm/authoring/) detalha todo o ciclo de vida. [Redirecionamento de eventos do Unity](/wasm/unity-events-rewiring/) descreve o funcionamento de `[ExternallyVisible]` em todas as etapas, e [Permissões](/wasm/permissions/) explica a divisão entre os linkers e as verificações de proprietário e escopo. [Equivalências do UdonSharp](/wasm/udonsharp-mapping/) orienta tanto quem já trabalha com o VRChat quanto os assistentes de IA, que também podem seguir os padrões reunidos em [Exemplos](/wasm/examples/).
