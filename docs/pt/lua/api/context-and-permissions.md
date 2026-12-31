---
title: "Contexto e permissões"
description: "Quais jogadores executam um script Lua no ChilloutVR, o que ele pode ler e alterar em avatares, props e mundos e quais erros ocorrem quando uma chamada é proibida."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Todo script Lua é executado dentro do conteúdo com o qual foi enviado. A cada chamada, o jogo verifica três condições: o tipo de conteúdo em que o script está (avatar, prop ou mundo), se o jogador local é o proprietário desse conteúdo e se o objeto acessado pertence ao conteúdo do script. A leitura é permitida em quase todos os casos. As alterações, em geral, ficam restritas ao próprio conteúdo do script, e algumas chamadas exigem que o jogador local seja o proprietário. Uma chamada proibida gera um erro que interrompe o script, por isso esta página explica principalmente como evitar esses erros.

## Jogadores que executam o script [#which-players-run-your-script]

Lua não oferece recursos de rede, então cada jogador que executa um script executa uma cópia no próprio computador. Quais jogadores chegam a executar o script depende do tipo de conteúdo e de uma opção do componente `CVR Lua ClientBehaviour`.

| Conteúdo | Opção ativada (padrão) | Opção desativada |
| --- | --- | --- |
| Avatar ("Run only for Avatar's Wearer") | Apenas o cliente de quem usa o avatar executa o script. Nos clientes dos demais jogadores, o script nem chega a iniciar. | Cada cliente que carrega o avatar executa uma cópia. `IsWornByMe` vale `true` apenas no cliente de quem usa o avatar. |
| Prop ("Run only for Prop's Spawner") | Apenas o cliente de quem colocou o prop na cena executa o script. Nos outros clientes, o jogo remove o componente ao carregar o prop. | Cada cliente que carrega o prop executa uma cópia. `IsSpawnedByMe` vale `true` apenas no cliente de quem colocou o prop na cena. |

Os scripts de mundo não têm essa opção. Cada jogador presente no mundo executa uma cópia.

Mantenha a opção ativada, a menos que todos os jogadores que visualizam o conteúdo realmente precisem executar o código, por exemplo para animar localmente algo que o Animator do avatar não consegue animar. O CCK exibe um aviso quando a opção é desativada em um avatar.

Os jogadores também podem bloquear scripts. O filtro de conteúdo nas configurações do jogo inclui um filtro Scripts para avatares e outro para props. Por padrão, ambos permitem apenas scripts em avatares usados ou props colocados na cena por amigos, e tratam o avatar e os props do próprio jogador da mesma forma que os de amigos. Quando o jogador força a exibição de um avatar pela moderação pessoal (Force Show em Avatar Visibility na lista de jogadores do Quick Menu), os scripts desse avatar são executados mesmo que o filtro os bloqueie. Forçar a exibição de um prop não libera os scripts. Os filtros não afetam scripts de mundo. A página [Filtragem de conteúdo](/cck/content-filtering#filter-settings) lista os valores dos filtros.

Quando um script é bloqueado, o jogador não recebe nenhuma indicação nem mensagem. O script simplesmente não inicia. Os scripts também só funcionam nas branches opcionais public-scripting e public-nightly do Steam, pois a branch padrão public remove os componentes Lua de todo tipo de conteúdo. Prepare o avatar ou prop para manter uma aparência e um funcionamento aceitáveis mesmo quando o script não é executado.

Lua não consegue enviar mensagens entre jogadores, mas ainda é possível exibir o mesmo resultado para todos. Mantenha a opção ativada para que apenas a cópia do proprietário tome as decisões e faça essa cópia alterar elementos que o jogo já sincroniza. Em um prop, mover a raiz (o objeto com o `CVR Spawnable`) ou um objeto filho configurado para sincronização secundária faz o movimento chegar a todos os jogadores. O método `SetValue(index, value)` do `CVR Spawnable` do prop altera um de seus valores sincronizados (o índice `0` corresponde ao primeiro valor no Inspector. Carregue o módulo `CVR.CCK` antes de buscar o componente), e o parâmetro do Animator controlado por esse valor muda para todos. Em um avatar, a chamada a `SetParameter` no próprio avatar do jogador que o usa altera um parâmetro sincronizado para todos, da mesma forma que o menu ([AvatarAPI](./avatar-api#animator-parameters)).

## Leitura e alteração de objetos [#reading-and-changing-objects]

O script pode ler quase tudo que consegue acessar, como o avatar de outro jogador, um prop colocado na cena por outra pessoa, objetos no mundo e resultados de raycasts. Com exceção dos poucos métodos mencionados depois da tabela, ele só pode alterar objetos que pertencem ao próprio conteúdo.

| Conteúdo do script | Objetos que podem ser alterados |
| --- | --- |
| Avatar | Tudo que está na hierarquia a partir da raiz do avatar. |
| Prop | Tudo que está na hierarquia a partir da raiz do prop (o objeto com o `CVR Spawnable`). |
| Mundo | Objetos na cena do mundo. |

Toda escrita em uma propriedade de um objeto externo ao conteúdo do script gera um erro, assim como a maioria dos métodos que fazem alterações, a exemplo de `SetActive`, dos métodos do `Transform` e dos métodos de escrita do `Animator`. Alguns métodos dispensam essa verificação e funcionam em qualquer objeto acessível ao script. É o caso de `Rigidbody.AddForce` e dos outros métodos de aplicação de força, de `AudioSource.Play` e `Stop`, de `SkinnedMeshRenderer.SetBlendShapeWeight`, de `SetText` nos componentes de texto do TextMeshPro, de `SetParameter` em qualquer avatar ([AvatarAPI](./avatar-api#animator-parameters)), de `CVRSpawnable.SetValue`, da maioria dos métodos de `CVRPickupObject`, de `CVRAttachment.DeAttach` e de `CallGlobalFunction`, `Crash` e `Destroy` no `CVR Lua ClientBehaviour` de outro script ([Componente Lua](./lua-behaviour)). Scripts de outros conteúdos também podem chamar esses métodos nos objetos do conteúdo em questão, por isso prepare o conteúdo para continuar funcionando quando isso acontecer. O jogo remove os objetos criados por código com `UnityEngine.GameObject("name")` junto com o conteúdo do script. Esses objetos, porém, ficam no nível superior da cena, fora da hierarquia da raiz do conteúdo, e por isso um script de avatar ou prop também os considera externos ao próprio conteúdo.

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

A mesma regra se aplica aos objetos vinculados em [Bound Objects](./globals#bound-objects). Uma entrada que aponta para fora do conteúdo do script chega como `nil`, e o log do script explica o motivo. Só é possível vincular prefabs em scripts de mundo.

## Chamadas restritas ao proprietário [#calls-that-need-the-owner]

O proprietário de um avatar é quem o usa, e o proprietário de um prop é quem o colocou na cena. Os scripts de mundo sempre são considerados scripts do proprietário. Com a opção de execução ativada, apenas o proprietário executa o script, por isso essas restrições só precisam de atenção quando a opção é desativada.

| Chamada | Quem pode chamar |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | O proprietário. Consulte [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` e os demais pesos definidos por `SetBodyControl*` | O proprietário. |
| `Storage.Private`, assim como `Set*` e `Clear()` em qualquer um dos compartimentos | O proprietário. Todos podem ler `Storage.Public`. Consulte [Armazenamento](./storage). |

As chamadas relacionadas ao movimento, como `TeleportPlayerTo`, `AddForce` e `SetPosition`, não exigem que o jogador local seja o proprietário, mas o jogo só as aplica quando tanto a configuração de movimento do jogador quanto o mundo permitem. A seção [Quem pode fazer cada chamada](./player-api#who-can-call-what) apresenta as regras.

## Chamadas exclusivas de um tipo de conteúdo [#calls-that-only-work-on-one-content-type]

A maior parte da API funciona da mesma forma em scripts de avatar, prop e mundo. Os recursos a seguir são exceções.

| Disponível apenas em | Membros |
| --- | --- |
| Scripts de mundo | Criação de malhas (`UnityEngine.Mesh()` ou `UnityEngine.NewMesh()`) e todos os membros de `Mesh` e `MeshFilter`, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` e `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, o componente `CVRVideoPlayer` do CCK com suas listas de reprodução, `CVRVariableBuffer` e a interface `RCC`. |
| Scripts de avatar | `AvatarAPI.CurrentAvatar` e `UnityEngine.AudioRenderer` (apenas para quem usa o avatar). |

Uma chamada a um desses membros a partir de um tipo de conteúdo incompatível gera um erro que identifica o tipo de conteúdo, como `Access to property CurrentAvatar (get) denied in a PROP object context.`

## Erros de acesso [#when-a-call-is-denied]

Uma chamada proibida gera um erro Lua cuja mensagem identifica qual verificação falhou:

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

O erro encerra o evento que fez a chamada e interrompe a execução do script. O jogo registra `Script Runtime Exception (Deferred): ...` no log, seguido da mensagem e do número da linha, e desabilita o componente. O script permanece interrompido até o próximo carregamento do conteúdo. Como as funções `pcall` e `xpcall` não estão disponíveis, os scripts não conseguem capturar esses erros. Faça as verificações antes de chamar os membros. Imediatamente antes do erro, o jogo também grava no log uma linha que começa com `<CVRLuaContext` e indica o tipo de conteúdo e o contexto de proprietário em que o script foi executado.

| Trecho da mensagem | Significado | Ação |
| --- | --- | --- |
| `AVATAR`, `PROP` ou `WORLD object context` | O membro não funciona nesse tipo de conteúdo. | Consulte a tabela anterior ou mova o código para um conteúdo do tipo adequado. Se o script for compartilhado, verifique primeiro `RunningInAvatar`, `RunningInProp` ou `RunningInWorld`. |
| `OTHER owner context` | O jogador desse cliente não usa o avatar nem colocou o prop na cena. | Encerre a função antes da chamada, a menos que `IsWornByMe` ou `IsSpawnedByMe` seja verdadeiro, ou mantenha a opção de execução ativada. |
| `EXTERNAL_CONTENT scope context` | O objeto pertence a outro avatar, a outro prop ou ao mundo. | Limite o acesso a esse objeto à leitura e altere apenas objetos do próprio conteúdo do script. |
| `INTERNAL scope context` | O objeto pertence ao próprio jogo, como o rig do jogador ou os menus. | Use as APIs do jogo (`PlayerAPI`, `AvatarAPI`) em vez dos objetos. |
| `NONE scope context` | O objeto é um asset de prefab, e não um objeto da cena. | Lua não permite ler nem alterar um asset de prefab. Todos os membros dele geram esse erro. Um script de mundo pode vincular um prefab, passá-lo a `GameObject.Instantiate` e trabalhar com a cópia. |

## Verificações em código compartilhado [#guarding-shared-code]

Um script que possa ser executado nos clientes de outros jogadores que visualizam o conteúdo, ou que seja reutilizado em diferentes tipos de conteúdo, deve fazer verificações antes de chamar membros restritos ao proprietário ou a um tipo específico de conteúdo:

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

O carregamento de `UnityEngine` permite que o jogo passe o collider a `OnTriggerEnter` ([Eventos](./events#how-the-game-finds-your-functions)), e a verificação da camada impede que colliders de outros jogadores e props façam o jogador local reaparecer.

Essas verificações ocorrem no computador de cada jogador. Elas determinam o comportamento do script naquele cliente, sem controlar quais ações cada jogador tem permissão para executar na instância. A página [Segurança](../security) explica as consequências disso para operações que precisam ser protegidas.

## Tópicos relacionados [#related]

A página [Variáveis globais](./globals) lista os sinalizadores de contexto, [Eventos](./events) reúne as funções que o jogo chama e o [Catálogo de bindings](./bindings) apresenta os tipos acessíveis em Lua. Os scripts WASM usam um modelo semelhante, descrito na página [Permissões](/wasm/permissions) de WASM.
