---
title: "Criação de scripts com ajuda de IA"
description: "Oriente Claude, Gemini, ChatGPT ou um modelo local do Ollama a escrever scripts WASM que compilem e rodem no CVR. Use as regras do sandbox, um prompt de sistema pronto para colar e uma lista de verificação."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

Assistentes de IA conseguem escrever scripts WASM para o CVR quando você explica antes o que o sandbox permite. Passe ao assistente o prompt de sistema abaixo e a lista de bindings específicos do CVR. Depois, confira o script com a lista de verificação no fim da página. As falhas mais comuns são a falta de `[ExternallyVisible]`, o uso de convenções do VRChat e chamadas exclusivas de mundos em scripts de props ou avatares.

O NativeAOT compila o C# dos scripts WASM do CVR em um módulo `.wasm`, que roda no [Wasmtime](https://wasmtime.dev) dentro do cliente do CVR. A API exposta pelo host é pequena e tem limites bem definidos. Assistentes de IA presumem que toda a biblioteca padrão do .NET está disponível. Com isso, podem escrever código que compila em um projeto C# comum, mas falha no validador da build do CCK ou fica sem efeito em tempo de execução.

## Passe ao assistente as páginas em Markdown

Ferramentas de busca na web costumam retornar um resumo da página renderizada e omitir os blocos de código. Por isso, aponte o assistente para as cópias em Markdown. Acrescente `.md` ao endereço de qualquer página (por exemplo, https://cvr.wiki/wasm/api/cvr-input.md) ou forneça https://cvr.wiki/wasm/llms-full.txt e https://cvr.wiki/wasm/api/llms-full.txt para consultar seções inteiras, e https://cvr.wiki/llms.txt para o índice de páginas. Para scripts de props, o [Guia de criação de scripts para props](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) é a referência mais curta que cobre o necessário. Ele mostra quais membros de Physics, Camera, Input e das APIs do CVR estão disponíveis e inclui um exemplo de raycast que funciona.

## O que a IA precisa entender antes de escrever código

Cole o bloco abaixo no prompt de sistema. No Claude, use as instruções do projeto. No Gemini, use o contexto de um Gem. No ChatGPT, use as instruções personalizadas. No Ollama, use a linha `SYSTEM` de um Modelfile.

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

## Bindings específicos do CVR (referência por versão)

> Esta lista corresponde ao CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86). Confira os bindings quando sair uma nova versão do CCK. Os tipos do Unity estão em [Bindings disponíveis](/wasm/api/bindings-surface/), com indicação dos tipos exclusivos de mundos.

A maior parte da API vem do Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D e os demais tipos seguem a documentação do Unity, com a ressalva de que membros exclusivos de mundos ficam sem efeito em props e avatares. As classes abaixo foram adicionadas pelo CVR e têm documentação própria. Para os demais tipos, peça à ferramenta de IA que consulte a documentação do Unity.

Cada tabela mostra quais membros existem, quais argumentos aceitam e o que retornam. Passe ao assistente as páginas de referência de cada API antes de pedir um script mais complexo.

### Namespace `WasmScripting`, classe base e serviços do ambiente de execução

`WasmBehaviour` é a classe base da qual seus scripts herdam.

| Membro | Assinatura | Observações |
|---|---|---|
| `[ExternallyVisible]` (atributo em métodos) | nenhuma | Obrigatório em métodos públicos chamados por eventos persistentes do Unity ou por `TriggerScriptEvent`. Sem o atributo, a chamada fica sem efeito. |
| `[WasmSerialized]` (atributo em campos) | nenhuma | Preserva o campo ao salvar e carregar. Para manter o estado em tempo de execução entre callbacks, use campos comuns. |

`Networking` faz a troca de mensagens entre clientes que executam o mesmo conteúdo. A API está disponível em mundos, props e avatares. Como as chamadas dispensam verificação de acesso, elas também funcionam em scripts de avatar.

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

`BufferWriter` (uma classe que implementa `IDisposable`) empacota os bytes da mensagem, e `BufferReader` (uma `ref struct`) os desempacota. A referência completa está em [BufferReader e BufferWriter](/wasm/api/buffer-reader-writer/).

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

`FileStorage` é uma API exclusiva de mundos que funciona de forma parecida com um armazenamento de chave e valor. O acesso depende de `WorldPermissions.FileStorageApiAllowed`. Os arquivos ficam em `ChilloutVR/WorldData/<worldId>/LocalStorage/`, dentro da pasta de dados locais do aplicativo. Na build atual do jogo, criar um arquivo também exige `FileStorageReadRawFiles`. `ReadFile` lança uma exceção se o arquivo não existir, e `WriteFile` com deslocamento maior que 0 acrescenta os dados ao fim do arquivo. Veja os detalhes em [Armazenamento de arquivos](/wasm/file-storage/).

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

`WorldPermissions` solicita permissões ao usuário em tempo de execução.

| Membro | Assinatura |
|---|---|
| `CurrentPermissions` | `WorldPermissions` estático (permissões concedidas no momento) |
| `Request` | `static (WorldPermissions permissions) → void` (uma vez por sessão) |
| Campos (`AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (4 MB por padrão) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]`) |

`WasmUtils` informa o contexto em que o script roda. A página `/wasm/permissions/` explica o que cada contexto significa.

| Membro | Assinatura |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, definido na compilação pelo símbolo de compilação `CVR_SCRIPTING_CONTEXT_*`, sem chamada ao host) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (em mundos, `Any`. Em props, `Self` para quem colocou o prop na cena e `Other` nos demais clientes. Em avatares, `None` na build atual do jogo) |

### Namespace `CVR`, API do jogo

`LocalPlayer` (estático) representa o jogador local e está disponível em mundos e props. Em avatares, só funcionam os membros sem verificação de acesso (`PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` e os métodos de leitura de `CharacterController`).

| Membro | Assinatura |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (a câmera precisa estar no seu conteúdo) |
| `Respawn` | `() → void` |

`LocalPlayer.CharacterController` (estático) controla o movimento e a física do jogador local. São cerca de 140 membros, todos listados em [LocalPlayer.CharacterController](/wasm/api/character-controller/).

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

`Player` é um identificador que aponta para um jogador local ou remoto.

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

`Avatar`, `Prop` e `Portal` são identificadores que apontam para conteúdo de usuários. Os nomes dos métodos seguem a convenção `Get*()`.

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

`AvatarPoint` representa o ponto de vista ou o ponto de voz de um jogador. O ponto de vista é filho do osso da cabeça do avatar e acompanha a direção desse osso, que pode diferir da direção da câmera. Para alinhar a mira à retícula, use `Camera.main`. Veja os detalhes na [seção AvatarPoint de Funções do host do CVR](api/cvr-bindings.md#avatarpoint).

| Membro | Assinatura |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` é um identificador que aponta para o mundo atual e só está disponível em scripts de mundo. Na build atual do jogo, todos os membros lançam `NotImplementedException`. Se você chamar algum, trate a exceção.

| Membro | Assinatura |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | propriedade `string` |

`WorldSettings` é estático e exclusivo de mundos.

| Membro | Assinatura |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

`CVRInput` (estático) dá acesso à entrada do jogador em todos os tipos de conteúdo. As alterações feitas com `Set*` só chegam ao jogo quando partem da máquina virtual do mundo, dentro de `OnInputReady`. Veja [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` e `CVRPortableCamera` ainda existem como implementações vazias no CCK. Nesta versão do CCK e do jogo, nenhum de seus membros tem binding. Evite usar essas classes. Veja [CVRCamera](/wasm/api/cvr-camera/) para mais detalhes.

### `WasmScripting.ProxyExtensions`

| Membro | Assinatura |
|---|---|
| `IsDestroyed` (extensão de `object`) | `() → bool` (retorna verdadeiro quando um proxy de `UnityEngine.Object` aponta para um recurso destruído) |

A lista acima cobre toda a API específica do CVR. Para qualquer outra chamada, confira se o método faz parte do UnityEngine padrão ou da API de `WasmScripting` descrita acima. Se a IA inventar uma chamada, peça que remova do script.

## Páginas para fornecer à IA

Inclua estas páginas no contexto do assistente.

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

Se a sua ferramenta tiver acesso à web, como o Claude com WebFetch, o Gemini com consulta a fontes ou o ChatGPT com navegação, peça que abra esses endereços e use a documentação como referência.

## Configuração por ferramenta

### Claude

Cole o bloco de restrições nas instruções do projeto e inclua os endereços em uma seção «Referências» no mesmo bloco. Ative o WebFetch e diga ao Claude para ler a página de bindings antes de responder a perguntas sobre a API.

O Claude tende a escrever comentários de documentação XML de vários parágrafos. Peça comentários de uma linha, sem docstrings nem blocos `<summary>`. Um exemplo com `BufferWriter` e `BufferReader` costuma bastar para que ele siga o padrão.

### Gemini

Você pode usar um Gem com o bloco de restrições, mas o Gemini tende a recorrer a `System.Net.Http` mais cedo que o Claude. Retome as referências a cada poucas interações. A documentação pública funciona bem como fonte.

Confira logo no começo se o Gemini confundiu a classe `Player` do CVR com `VRCPlayerApi` do VRChat. Ele às vezes mistura os métodos das duas classes.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Cole o bloco de restrições nas instruções personalizadas ou em um projeto. Os modelos de raciocínio (o1 e o3) ajudam a montar a tabela de marcadores de mensagem. Peça que descrevam o formato dos dados transmitidos antes de escrever código. O 4o dá conta de scripts de um arquivo. Em projetos maiores, com vários comportamentos, faça primeiro uma etapa de planejamento.

### Ollama e modelos locais

Cole o bloco de restrições na linha `SYSTEM` do Modelfile e mantenha as instruções curtas, pois modelos locais perdem o contexto mais cedo. Para scripts que vão além do básico, evite modelos com menos de cerca de 8 bilhões de parâmetros.

Em tarefas maiores, divida o trabalho em etapas. Primeiro planeje quais partes da API usar, depois escreva o código e por fim revise. Cada etapa cabe em uma janela de contexto menor do que um pedido para fazer as três de uma vez.

## Modelo de solicitação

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

Peça ao modelo que liste os bindings e espere sua confirmação antes de escrever. Assim você identifica a maioria das chamadas inventadas.

## Erros comuns de assistentes de IA

A falha silenciosa mais comum é a falta de `[ExternallyVisible]` no método chamado por um Button. O código parece certo, compila e é enviado, mas o clique fica sem efeito. Procure cada método chamado por `Button.onClick` na resposta da IA e confira se ele tem o atributo.

`UnityEngine.Input.GetKey(...)` só tem binding para scripts de mundo. Em props e avatares, use `CVR.CVRInput.GetButtonDown(CVRButton.X)` ou leia os eixos `CVRInput.Movement` e `Look`.

`System.IO.File`, `StreamReader` e `Path.Combine` estão indisponíveis. Para persistir dados, use `WasmScripting.FileStorage`. Algumas IAs inventam a função `FileStorage.WriteAllText`, mas a API oferece apenas `WriteFile(name, Span<byte>)` e uma sobrecarga com `offset`. `HttpClient` e `UnityWebRequest` também ficam fora dos bindings. O HTTP do CVR exige a permissão de mundo descrita em `/wasm/world-permissions/`.

Espalhar `async Task` pelo script não ajuda, pois o módulo roda em uma única thread. `async/await` funciona sem paralelismo, e threads de trabalho estão indisponíveis. `UnityEngine.Object.Find` e `GameObject.Find` têm bindings e funcionam em tempo de execução, mas são lentos. Prefira configurar as referências no Inspector.

Ferramentas de IA treinadas com UdonSharp do VRChat geram chamadas como `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` e `SendCustomNetworkEvent`. Esses recursos não se aplicam aqui. Consulte [Equivalências do UdonSharp](/wasm/udonsharp-mapping/) para fazer a conversão. Para substituir `override void Interact()`, o evento de interação do VRChat que não existe em WASM, conecte um `CVRInteractable` ao método com um UnityEvent e `[ExternallyVisible]`.

Assistentes também presumem que `[WasmSerialized]` preserva o estado de execução entre chamadas de método. Use o atributo para salvar e carregar dados. Para o estado em tempo de execução, use campos comuns.

## Lista de verificação antes de publicar

1. A classe é `public partial` e herda de `WasmScripting.WasmBehaviour`.
2. Todo método chamado por um listener persistente de UnityEvent é `public` e tem `[ExternallyVisible]`. Os nomes configurados no Inspector correspondem exatamente aos do script.
3. O script dispensa importações de `System.IO`, `System.Net` e `System.Reflection.Emit` e evita usos pesados de `System.Threading.Tasks`.
4. Cada chamada à API do Unity ou do CVR tem uma entrada correspondente em `/wasm/api/cvr-bindings/` ou `/wasm/api/unity-surface/`. Para uma conferência rápida, forneça o script e as páginas de bindings à IA e peça que aponte as chamadas que não conseguiu localizar.
5. O código de rede usa `BufferWriter` e `BufferReader`. Ao receber a mensagem, confere `sender` com a origem esperada, como o jogador com o menor ID de rede quando ele for a autoridade, quem colocou o prop na cena ou um ID de destino.
6. `[WasmSerialized]` aparece apenas em campos que precisam sobreviver ao salvamento e carregamento. Contadores e arrays selected[] ficam de fora.
7. O código não contém segredos escritos diretamente nele. O modelo de ameaças é o mesmo do Lua. Todos os clientes recebem cada byte do seu script.

## O que fazer quando a IA não consegue avançar

Mostre ao assistente as implementações vazias do CCK citadas nas páginas de bindings (por exemplo, `CVR.Player`). Elas têm as assinaturas reais dos métodos. Se isso não bastar, peça um script de teste pequeno que use só os dois ou três bindings sobre os quais você tem dúvida e envie esse script ao jogo. Quanto menor o teste, mais rápido você localiza o problema.

Para problemas no disparo de eventos, cole as linhas `[RewireUnityEvents]` do log da build e deixe a IA analisá-las. Um botão que ganha destaque quando você aponta para ele, mas nunca dispara o evento, costuma aparecer nessas linhas.

Quando o script compilar, mas se comportar de forma inesperada no jogo, passe à IA o `Player.log` do jogo. A [seção sobre assistentes de IA em Erros de compilação e depuração](/wasm/errors-and-debugging/#for-ai-assistants) explica o procedimento, onde encontrar o log e quais linhas procurar.

Se uma ferramenta empacar, tente outra. Claude, Gemini e ChatGPT cometem erros diferentes, e uma segunda leitura muitas vezes ajuda a avançar.

## Veja também

[Início rápido](/wasm/quickstart/) mostra como escrever um script à mão, e [Criação de scripts](/wasm/authoring/) cobre o ciclo de vida completo. [Redirecionamento de eventos do Unity](/wasm/unity-events-rewiring/) explica como `[ExternallyVisible]` funciona. [Permissões](/wasm/permissions/) descreve a divisão entre os linkers e as verificações de proprietário e escopo. [Equivalências do UdonSharp](/wasm/udonsharp-mapping/) ajuda quem vem do VRChat, incluindo assistentes de IA. [Exemplos](/wasm/examples/) reúne padrões que a IA pode seguir.
