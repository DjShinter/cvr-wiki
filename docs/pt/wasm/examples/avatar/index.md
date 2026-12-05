---
title: Exemplos no contexto de avatar
description: "O que um script WASM em um avatar consegue fazer na build atual do jogo, quais são os limites e como trabalhar com eles."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

Um script de avatar roda em todos os clientes que carregam o avatar, inclusive no de quem o usa. Os módulos de avatar usam o mesmo conjunto de bindings que os props. Por isso, `FileStorage`, `WorldPermissions`, `WorldSettings` e `World` são implementações vazias nesse contexto. Na build atual do jogo, a raiz do avatar fica sem contexto de script. Com isso, todas as chamadas que fazem verificação de acesso lançam exceções. Leia a próxima seção antes de criar um script para avatar.

## Estado atual na versão 4.0.3-Preview.2-WASM

Na build atual do jogo, `CVRScriptContext` atribui contextos apenas a raízes `CVRSpawnable` (prop) e `CVRWorld` (mundo). Uma raiz de avatar (`CVRAvatar`) recebe `None` tanto para o contexto de objeto quanto para o de proprietário. Por isso, todo binding que faz verificação de acesso lança `WasmAccessDeniedException`. O valor `None` não satisfaz nenhum requisito de proprietário, nem mesmo `Any`.

Isso vale para todos os membros do Unity, com exceção de `Debug.Log*`, `Object.ToString` e `Object.GetHashCode`. Assim, `transform.position`, `Time.time` e `GetComponent` lançam exceções, assim como as chamadas do CVR que verificam o acesso, como `Player.GetUsername`, `LocalPlayer.Respawn` e `Avatar.SetCollisionExcludeLayers`. Os objetos do avatar ficam fora do escopo `Self`, então o jogo rejeita escritas como `GameObject.SetActive` nos próprios filhos do avatar. Além disso, `WasmUtils.GetOwnerContext()` retorna `None` em vez de `Self` ou `Other`.

As chamadas sem verificação de acesso continuam funcionando. Isso inclui `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, os demais métodos de consulta de `Player`, `Avatar`, `AvatarPoint`, `Prop` e `Portal`, `LocalPlayer.PlayerObject`, os métodos de consulta de `LocalPlayer.CharacterController` e a leitura de `CVRInput`. Para identificar quem usa o avatar, compare `Avatar.GetCurrentAvatar().GetWearer()` com `LocalPlayer.PlayerObject`. As duas chamadas dispensam verificação de acesso.

As chamadas de `Networking` executam, mas a comunicação tem uma limitação. O ID de rede vem do nome do objeto raiz. No cliente de quem usa o avatar, o objeto do jogador se chama `_PLAYERLOCAL`, enquanto nos demais clientes ele leva o ID de usuário desse jogador como nome. Assim, a cópia do avatar de quem o usa fica com um ID diferente do das outras cópias. As mensagens enviadas por quem usa o avatar nunca chegam às outras cópias, e as mensagens enviadas à cópia desse jogador também não chegam. A página [Rede](/wasm/networking/#batching-and-flushing) explica como o ID é usado.

Cada página da [Referência de tipos](/wasm/api/types/) indica quais membros funcionam em avatares. Teste seus scripts no cliente atual antes de depender deles. O restante desta página e os exemplos descrevem o funcionamento previsto para quando o jogo passar a atribuir contextos aos avatares.

## O que está previsto para scripts de avatar

O comportamento a seguir é o previsto. Na build atual do jogo, as chamadas à hierarquia abaixo lançam exceções e `WasmUtils.GetOwnerContext()` retorna `None` em todos os clientes.

Um script de avatar pode ler e alterar sua própria hierarquia, incluindo `transform`, cada `GameObject` filho e seus componentes. Ele responde a eventos do ciclo de vida do Unity (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) e a eventos de gatilho e colisão dos próprios colliders. Também pode escutar eventos do jogo como `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (disparado quando muda o proprietário da instância, embora `Networking.GetInstanceOwner()` não retorne um jogador real na build atual) e `OnInputReady`.

O script distingue quem usa o avatar dos demais jogadores com `WasmUtils.GetOwnerContext()`, que deve retornar `Self` no cliente de quem usa o avatar e `Other` no de quem o vê. Ele envia e recebe mensagens de rede com `WasmScripting.Networking`. Na build atual, essa API não conecta a cópia de quem usa o avatar às demais. O script lê a entrada com `CVR.CVRInput`, cujos valores sempre vêm do usuário local. As escritas com `CVRInput.Set*` só surtem efeito nas máquinas virtuais de mundos.

## O que os scripts de avatar não podem fazer

`FileStorage`, `WorldPermissions`, `WorldSettings` e `World` não têm bindings para avatares, então as chamadas não fazem nada nem geram aviso. Os tipos do Unity exclusivos de mundos (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) também ficam indisponíveis.

Um script de avatar não pode alterar objetos fora da raiz do próprio avatar, pois a verificação de escopo falha. Ele também nunca recebe `OnWorldPermissionsChanged`, que só é disparado nas máquinas virtuais de mundos.

## Como trabalhar com esses limites

Na build atual do jogo, `WasmUtils.GetOwnerContext()` retorna `None` em avatares. Por isso, uma condição `== Self` nunca é verdadeira. Para saber se o jogador local usa o avatar, compare `Avatar.GetCurrentAvatar().GetWearer()` com `LocalPlayer.PlayerObject` uma vez em `Start` e guarde o resultado.

Use um prop para o que precisa mudar visualmente ou ser sincronizado em rede. Um prop encaixado no avatar com `CVR Attachment` pode chamar `SetActive` nos próprios filhos e sincronizar o estado entre os clientes. Para alternâncias simples, basta usar Advanced Settings do avatar.

O código visual roda em todos os clientes. Se uma lógica precisa rodar uma única vez, deixe-a a cargo de quem usa o avatar. Use a verificação acima para limitar operações pesadas ou que exijam autoridade a esse jogador. Faça o mesmo para a entrada. No cliente de quem vê o avatar, `CVRInput` representa a entrada desse jogador. Só o cliente de quem usa o avatar deve agir com base nela.

Conecte a interface a métodos `public` com `[ExternallyVisible]` por meio de chamadas persistentes de UnityEvents. Use `[WasmSerialized]` em campos privados que guardam valores definidos no Inspector, como o estado de uma alternância ou o índice de um acessório.

## Erros comuns

Alterar o estado do mundo a partir de um script de avatar falha na verificação de escopo. O mesmo acontece ao tentar escrever em transforms de outro conteúdo por meio de referências guardadas. Até a leitura depende da máscara de escopo de cada binding.

Avatares não têm API de armazenamento. O estado dura apenas enquanto o avatar está carregado. O jogo também não dispara `OnApplicationQuit`, `OnGUI` nem `OnApplicationFocus`. A página [Eventos](/wasm/events/) lista o que você pode escutar em um avatar.

## Exemplos desta seção

[Alternância de acessórios](/wasm/examples/avatar/accessory-toggle/) mostra como alternar acessórios na build atual do jogo. Você pode usar um Toggle em Advanced Settings sem escrever código ou encaixar no avatar um prop com um script que sincroniza o estado entre os clientes.

## Veja também

[Permissões](/wasm/permissions/) explica o modelo de acesso, [Rede](/wasm/networking/) mostra como alcançar outros clientes e [CVR Input](/wasm/api/cvr-input/) descreve as regras de leitura e escrita da entrada.
