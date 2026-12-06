---
title: Convenções da API
description: Motivos para o uso de métodos Get e Set nos tipos do CVR e de propriedades nos tipos do Unity, além das mudanças na API WASM.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

As APIs do CVR usam métodos explícitos `Get*()` e `Set*()` para sinalizar o custo de cada chamada, que precisa converter dados entre o host e o módulo. Já as APIs do UnityEngine e das bibliotecas continuam a usar propriedades como de costume. Durante os testes fechados, a API disponível ainda muda e algumas alterações quebram a compatibilidade. Consulte esta página se um membro antes disponível como propriedade passar a ser um método.

## API disponível para criadores no CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### Métodos de acesso nos tipos do CVR [#methods-not-properties-on-cvr-types]

Nos tipos do CVR, toda operação que atravessa o limite da máquina virtual ou retorna um objeto encapsulado do host é exposta como método.

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

Cada chamada exige a conversão de dados entre o host e o módulo. A sintaxe de método torna esse custo mais visível que a sintaxe de acesso a propriedades. Isso ajuda a evitar, por exemplo, leituras repetidas de `player.Username` em um loop intensivo sem levar em conta que cada leitura exige uma ida e volta ao host.

### Propriedades legadas [#legacy-properties-that-remain]

Como a migração dos tipos do CVR ainda está em andamento, `CVR.Portal` continua a expor algumas propriedades.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Entre as propriedades que `CVR.World` ainda expõe estão `Name` e `ContentId`, que podem se tornar métodos `Get*()` em uma futura versão de prévia. Na build public-scripting do jogo de 2026-11-28 (build 27001621), porém, as três funções do host de `World` lançam `NotImplementedException`.

### Propriedades do UnityEngine e do TMPro [#unityengine--tmpro-unchanged]

Os bindings preservam o acesso por propriedades usado no código do Unity.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

A classe que registra os bindings restringe a escrita em propriedades do Unity sujeitas a verificações de escopo. Na maioria dos casos, a operação exige `CVRScriptScopeContext.Self`. Os detalhes estão nas [orientações sobre permissões](permissions.md#rules-of-thumb).

## Tipos estáticos em `WasmScripting` [#static-types-in-wasmscripting]

O CCK fornece os subsistemas auxiliares como classes estáticas com implementações vazias no namespace `WasmScripting` e as compila em `Assembly-CSharp.dll`.

| Tipo | Membros |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (implementação provisória que não retorna um jogador real na build atual do jogo, veja [Rede](networking.md#authority-patterns)), propriedade `Ping`, `GetServerStartTime()`, `GetServerUptime()` e o delegate `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Os métodos auxiliares `CanUseFileStorage` e `RequestUseFileStorage` não existem. Chame `WorldPermissions.Request` diretamente. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` e a propriedade estática `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (o próprio módulo responde, sem importação do host), `GetScopeContext(UnityEngine.Object)` e `GetOwnerContext()` (ambos fazem chamadas ao host). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Empacotamento binário para mensagens de rede. Veja [BufferReader e BufferWriter](api/buffer-reader-writer.md). |

Há também tipos estáticos no namespace `CVR`.

| Tipo | Membros |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Movimento, gravidade, salto, teletransporte e velocidade do jogador local. Chamadas de movimento como `TeleportTo`, `SetPosition` e `SetVelocity` agora ficam aqui. Veja [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Exclusivo de mundos. |
| `CVR.CVRInput` | Valores de entrada e suas substituições. Veja [CVRInput](api/cvr-input.md). |

## Cópias de listas e arrays [#lists-and-arrays-are-copies]

Sempre que uma propriedade ou um método com binding retorna uma lista ou um array, como em `Dropdown.options`, `Mesh.vertices` ou `Renderer.materials`, o script recebe uma nova cópia. Alterar a cópia (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) não tem efeito no jogo, uma diferença que costuma surpreender quem está habituado ao código do Unity. Guarde o valor em uma variável, altere a cópia e atribua o resultado de volta à propriedade (`renderer.materials = mats;`). Outra opção é fazer a alteração pelo método do próprio tipo (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). A cópia da lista ainda pode conter referências aos objetos originais. Um item `Dropdown.OptionData`, por exemplo, é representado por um identificador interno que aponta para o objeto original, por isso é possível editá-lo diretamente.

## APIs removidas ou movidas [#known-removed-surface]

Após a remoção de `BufferReaderWriter`, use `BufferWriter` para escrever e `BufferReader` para ler. Os métodos `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` e outras chamadas de movimento passaram para `LocalPlayer.CharacterController`.

A leitura do nome de usuário dispensa `AccessUserIdentity`, permissão do mundo exigida apenas por `GetUserId()`.

## Identificação de mudanças na API [#how-to-tell-if-a-surface-has-moved]

Se uma chamada que compilava começar a gerar a mensagem `error CS1061: 'Player' does not contain a definition for 'Username'`, siga os passos na ordem indicada.

1. Procure nesta página o nome adotado após a migração (`GetUsername()`).
2. Consulte as implementações vazias do CCK (`CVR.Player`, `WasmScripting.Networking` e as demais classes com implementações vazias em `Assembly-CSharp.dll`), pois elas definem a API disponível para o módulo.
3. Se a dúvida persistir, localize a importação do host nas classes que registram bindings do CVR no jogo (`PlayerBindings`, `PropBindings`, ...). A nomenclatura das importações segue a API do módulo, de modo que `player.GetUsername()` corresponde a `Player_fn_GetUsername_1`.

## Tópicos relacionados [#related]

Os nomes usados nas importações do módulo WASM estão em [Funções do host do CVR](api/cvr-bindings.md). O fluxo geral de trabalho está em [Criação de um script WASM](authoring.md), e os motivos pelos quais a leitura de uma propriedade pode lançar uma exceção estão em [Permissões](permissions.md).
