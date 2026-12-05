---
title: Convenções da API
description: Por que os tipos do CVR usam métodos Get e Set, por que os tipos do Unity mantêm as propriedades e quais partes da API WASM mudaram.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

As APIs do CVR usam métodos explícitos `Get*()` e `Set*()` para indicar que cada chamada tem um custo de conversão de dados entre ambientes. As APIs do UnityEngine e das bibliotecas mantêm o acesso habitual por propriedades. A API exposta ainda muda durante os testes fechados e, de vez em quando, essas mudanças quebram a compatibilidade. Se uma propriedade que você usava passou a ser um método, consulte esta página.

## API disponível para criadores no CCK 4.0.3-Preview.2-WASM

### Métodos nos tipos do CVR

O CVR usa métodos para retornar objetos expostos pelo host ou executar operações que atravessam o limite da máquina virtual.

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

Cada chamada converte dados na passagem entre o host e o módulo. Uma chamada de método deixa esse trabalho mais evidente do que a leitura de uma propriedade. Assim, você tem menos chance de ler algo como `player.Username` em um loop apertado sem perceber que cada leitura faz uma ida e volta ao host.

### Propriedades legadas que ainda existem

A migração dos tipos do CVR ainda está em andamento. `CVR.Portal` mantém algumas propriedades.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

`CVR.World` também mantém `Name` e `ContentId` como propriedades, que podem virar métodos `Get*()` em uma versão de prévia futura. Na build public-scripting do jogo de 2026-11-28 (build 27001621), as três funções do host de `World` lançam `NotImplementedException`.

### Propriedades do UnityEngine e do TMPro

O código do Unity usa propriedades, e os bindings as mantêm como são.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

A classe que registra os bindings restringe a escrita nas propriedades do Unity que dependem de escopo. Em geral, gravar um valor exige `CVRScriptScopeContext.Self`. As [regras práticas em Permissões](permissions.md#rules-of-thumb) explicam os detalhes.

## Tipos estáticos em `WasmScripting`

Os subsistemas auxiliares são classes estáticas no namespace `WasmScripting`. São implementações vazias do CCK e são compiladas em `Assembly-CSharp.dll`.

| Tipo | Membros |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (implementação provisória que não retorna um jogador real na build atual do jogo, veja [Rede](networking.md#authority-patterns)), propriedade `Ping`, `GetServerStartTime()`, `GetServerUptime()` e o delegate `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Os métodos auxiliares `CanUseFileStorage` e `RequestUseFileStorage` não existem. Chame `WorldPermissions.Request` diretamente. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` e a propriedade estática `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (o próprio módulo responde, sem importação do host), `GetScopeContext(UnityEngine.Object)` e `GetOwnerContext()` (ambos fazem chamadas ao host). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Empacotamento binário para mensagens de rede. Veja [BufferReader e BufferWriter](api/buffer-reader-writer.md). |

O namespace `CVR` tem seus próprios tipos estáticos.

| Tipo | Membros |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Movimento, gravidade, salto, teletransporte e velocidade do jogador local. Chamadas de movimento como `TeleportTo`, `SetPosition` e `SetVelocity` agora ficam aqui. Veja [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Exclusivo de mundos. |
| `CVR.CVRInput` | Valores de entrada e suas substituições. Veja [CVRInput](api/cvr-input.md). |

## Listas e arrays são cópias

Uma propriedade ou um método com binding que retorna uma lista ou um array, como `Dropdown.options`, `Mesh.vertices` ou `Renderer.materials`, entrega uma cópia nova ao seu script a cada chamada. Alterar essa cópia (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) não muda nada no jogo. Isso costuma pegar de surpresa quem vem do código comum do Unity. Leia o valor em uma variável, altere a cópia e atribua o valor de volta (`renderer.materials = mats;`), ou use o método do próprio tipo para fazer a alteração (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Já os objetos dentro da lista podem continuar vinculados ao original. Um item `Dropdown.OptionData` é um identificador interno que aponta para o objeto ativo. Por isso, você pode editar o objeto diretamente.

## APIs removidas ou movidas

`BufferReaderWriter` foi removido. Use `BufferWriter` para escrever e `BufferReader` para ler. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` e outras chamadas de movimento foram movidas para `LocalPlayer.CharacterController`.

O nome de usuário está disponível sem `AccessUserIdentity`. Apenas `GetUserId()` exige essa permissão do mundo.

## Como descobrir se uma API mudou de lugar

Se uma chamada que antes compilava passar a falhar com `error CS1061: 'Player' does not contain a definition for 'Username'`, siga estes passos na ordem.

1. Consulte esta página para encontrar o novo nome (`GetUsername()`).
2. Consulte as implementações vazias do CCK (`CVR.Player`, `WasmScripting.Networking` e as outras classes em `Assembly-CSharp.dll`). Elas definem a API que o módulo enxerga.
3. Se ainda houver dúvida, procure a importação do host nas classes que registram os bindings do CVR no jogo (`PlayerBindings`, `PropBindings`, ...). Os nomes das importações seguem a API do módulo, então `player.GetUsername()` corresponde a `Player_fn_GetUsername_1`.

## Veja também

[Funções do host do CVR](api/cvr-bindings.md) lista os nomes exatos dos bindings que o módulo WASM importa, [Criação de um script WASM](authoring.md) mostra o fluxo de trabalho e [Permissões](permissions.md) explica por que ler uma propriedade pode lançar uma exceção.
