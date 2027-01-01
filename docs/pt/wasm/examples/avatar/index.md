---
title: Exemplos no contexto de avatar
description: "Recursos e limitações dos scripts WASM em avatares na build atual do jogo e alternativas para o que ainda não funciona nesse contexto."
tags: [wasm, examples, avatar]
sourceHash: "3f54925fe0f7"
---

Um script de avatar é executado em todos os clientes que carregam o avatar e permitem a execução dos scripts, inclusive no de quem o usa. Por padrão, o filtro de conteúdo Scripts de quem vê o avatar só permite a execução se for o próprio jogador que usa o avatar ou um amigo dele, a menos que force a exibição do avatar (consulte [Quem executa o código](/wasm/runtime-lifecycle#who-runs-your-code)). Na build atual do jogo, os scripts em avatares têm poucos recursos: quase toda chamada que acessa um objeto do Unity falha, inclusive nos objetos filhos do próprio avatar. Leia a próxima seção antes de criar um script de avatar, pois em geral é melhor colocá-lo em um prop encaixado no avatar.

## Chamadas disponíveis atualmente em avatares [#what-runs-on-an-avatar-today]

Na build atual do jogo (public-scripting 27823568), o jogo considera que o script de avatar não tem proprietário e que todos os objetos pertencem a outro conteúdo, inclusive os filhos do próprio avatar. Por isso, toda chamada que lê ou altera um objeto do Unity lança uma exceção. Isso inclui `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` e quase todos os outros membros do Unity, além de chamadas do CVR como `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` e os métodos de escrita de `LocalPlayer.CharacterController`. A mensagem da exceção indica o membro e o motivo, como `requires Any owner context, this script runs as None.` em uma leitura ou `requires Self scope, the target object is ExternalContent.` em uma escrita. O mesmo texto aparece no log do jogo.

As seguintes chamadas ainda funcionam.

| Funciona em avatares | Observações |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Gravadas no log do jogo. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` e os demais membros de consulta de `Player`, `Avatar`, `AvatarPoint`, `Prop` e `Portal` | Inclui `Player.GetAllPlayers`, `GetRemotePlayers` e `GetNetworkId`. Não inclui `GetUsername` nem `GetUserId`. |
| `LocalPlayer.PlayerObject` e os membros de consulta de `LocalPlayer.CharacterController` | Os métodos de escrita lançam exceções. |
| Leitura de `CVRInput` | Sempre contém os comandos do jogador desse cliente. |
| `Networking.SendMessage` e `Networking.OnReceiveMessage` | São executados, com a limitação descrita abaixo. |
| `WasmUtils.GetObjectContext()` | Retorna `Avatar`. O contexto é definido quando o CCK compila o script. |
| `WasmUtils.GetOwnerContext()` | Retorna `None` em todos os clientes e, por isso, não distingue quem usa o avatar de quem o vê. |

Para identificar quem usa o avatar, compare `Avatar.GetCurrentAvatar().GetWearer()` com `LocalPlayer.PlayerObject`. Ambas as chamadas funcionam em avatares.

A comunicação pela rede também é limitada. A cópia do avatar de quem o usa e as cópias nos clientes dos outros jogadores não se reconhecem como o mesmo objeto. As mensagens enviadas pela cópia de quem usa o avatar nunca chegam às demais, e as mensagens destinadas a essa cópia também não chegam. As cópias de dois jogadores que veem o avatar conseguem se comunicar. A página [Rede](/wasm/networking/#batching-and-flushing) explica como o jogo associa as cópias.

Cada página da [referência de tipos](/wasm/api/types/) indica os membros que funcionam em avatares. Teste os scripts de avatar também no próprio jogo, além do editor.

## Recursos previstos para scripts de avatar [#what-avatar-scripts-are-meant-to-do]

O módulo do CCK descreve scripts de avatar capazes de distinguir quem usa o avatar (`Self`) de quem o vê (`Other`) e alterar objetos dentro do próprio avatar. A build atual do jogo ainda não fornece esse contexto aos scripts de avatar. Planeje qualquer alteração visível ou comunicação pela rede em um prop e limite os scripts de avatar às chamadas da tabela acima.

## Operações indisponíveis em scripts de avatar [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` e `World` são exclusivos de mundos. Em um avatar, as chamadas compilam, mas não têm efeito e retornam valores padrão. `OnWorldPermissionsChanged` nunca é executado nas cópias do avatar de outros jogadores. Na build atual do jogo, a própria cópia de quem usa o avatar recebe as escolhas de permissão do mundo, mas ainda não pode fazer solicitações nem usar `FileStorage` (consulte [Permissões de mundo](/wasm/world-permissions/#props-and-avatars)). A criação de objetos (`Instantiate`, `AddComponent`, `new GameObject()` e chamadas semelhantes) e os tipos do Unity exclusivos de mundos, como `Graphics`, `ComputeShader` e `Input`, têm o mesmo comportamento. As demais chamadas que acessam objetos do Unity lançam exceções, conforme descrito acima. Limite os scripts de avatar às chamadas da tabela.

Não há API de armazenamento para avatares, então o estado só dura enquanto o avatar estiver carregado. `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` e `OnGUI` nunca são chamados em nenhum script (a página [Eventos](/wasm/events/) lista os eventos disponíveis).

## Alternativas para a build atual [#working-with-these-limits]

Para alternâncias simples, as opções em Advanced Settings do avatar mostram e ocultam objetos sem precisar de script, e o jogo sincroniza o estado para todos que veem o avatar.

Para alterações visíveis ou comunicação pela rede, é melhor usar um prop encaixado no avatar com um `CVR Attachment`. Em um prop, `SetActive` funciona nos objetos filhos do próprio prop em todos os clientes que executam o script, `WasmUtils.GetOwnerContext()` identifica quem colocou o prop na cena e as mensagens chegam a todas as cópias do script. O exemplo de [alternância de acessórios](/wasm/examples/avatar/accessory-toggle/) demonstra esse procedimento.

Caso mantenha o script no avatar, lembre-se de que ele é executado em todos os clientes que o permitem. Condicione as operações que devem ocorrer uma única vez à verificação de quem usa o avatar, descrita acima. Processe `CVRInput` apenas no cliente de quem usa o avatar, pois no cliente de quem o vê a entrada corresponde aos comandos desse outro jogador.

## Teste [#test-it]

Envie o avatar (ou use Build & Test no CCK, que o carrega apenas no cliente local), use-o e abra o log do jogo conforme descrito em [Logs do jogo](/logs/). Cada chamada que falha gera uma linha de exceção no log. Para conferir o que os demais jogadores recebem, entre em uma instância com um segundo cliente, pois o script é executado separadamente em cada um. O cliente de um amigo permite observar uma cópia do script de quem vê o avatar. O cliente de um jogador fora da lista de amigos mostra o que a maioria dos jogadores recebe: com o filtro Scripts padrão, nenhuma cópia do script.

## Exemplo desta seção [#example-in-this-section]

O exemplo de [alternância de acessórios](/wasm/examples/avatar/accessory-toggle/) mostra como alternar acessórios na build atual do jogo, com uma opção Toggle em Advanced Settings que dispensa script ou com um prop encaixado no avatar cujo script mantém a seleção sincronizada entre os jogadores que o executam.

## Tópicos relacionados [#related]

A página [Permissões](/wasm/permissions/) explica o modelo de acesso, [Rede](/wasm/networking/) descreve a comunicação com outros clientes e [Entrada do CVR](/wasm/api/cvr-input/) apresenta as regras de leitura e escrita da entrada.
