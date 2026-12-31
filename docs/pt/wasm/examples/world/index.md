---
title: Exemplos de scripts para mundos
description: "Recursos adicionais do WASM em mundos em relação aos props, limites que ainda se aplicam e o conjunto completo de exemplos de jogos."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

Os scripts de mundo dispõem do maior conjunto de recursos. Além de tudo que está disponível em props, eles têm acesso a `FileStorage` (com a permissão do jogador), `WorldPermissions`, `WorldSettings`, à criação de objetos em tempo de execução e aos tipos do Unity exclusivos de mundos. Também podem alterar qualquer objeto da própria cena do mundo. A maioria dos jogos se encaixa nesse contexto porque precisa salvar o progresso e manter um estado compartilhado entre todos os jogadores.

## Recursos disponíveis em scripts de mundo [#what-world-scripts-can-do]

Um script de mundo pode fazer tudo que um script de prop faz. Isso inclui mover o jogador local e ajustar seu movimento com `LocalPlayer.CharacterController` (`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` e outros), fazê-lo reaparecer com `LocalPlayer.Respawn()` e mover portais com `Portal.SetPosition` e `SetRotation`. Os recursos exclusivos de mundos estão descritos a seguir.

Para salvar dados por jogador e por mundo, use `FileStorage`. O jogador precisa conceder `FileStorageApiAllowed` e, na build atual do jogo, também `FileStorageReadRawFiles` para que seja possível criar um arquivo. `WorldPermissions.Request(...)` solicita ao jogador permissão para acessar a identidade do usuário, armazenar arquivos ou acessar HTTPS, e `OnWorldPermissionsChanged` informa quais permissões foram concedidas. `WorldSettings.SetPropVisibility` e `WorldSettings.SetPlayerVisibility` funcionam. Na versão de `WorldSettings` do CCK, os métodos `SetPropUsability`, `SetPenVisibility` e `SetPenUsability` aparecem apenas em um comentário. Portanto, não existem no Unity nem no módulo de script, e um script que os chame não compila. `World.GetCurrentWorld()` existe, mas na build atual do jogo lança uma exceção (o log do jogo mostra `NotImplementedException`), assim como `Name` e `ContentId`.

Um script de mundo pode ler e modificar qualquer objeto da cena do mundo, criar objetos com `Instantiate`, `AddComponent`, `new GameObject()` e `new Material(...)`, e usar `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` e `RenderParams`.

Um script de mundo também pode alterar os dados de entrada do jogador. Dentro de um método chamado `OnInputReady()`, os valores definidos com `CVRInput.Set*` substituem os dados de entrada do jogador naquele quadro. Fora de `OnInputReady`, assim como em props e avatares, as gravações não têm efeito.

## Limites dos scripts de mundo [#what-world-scripts-still-cannot-do]

Um script de mundo não pode alterar props ou avatares, mesmo que estejam no mundo, pois são conteúdo de outras pessoas. Tentar modificá-los lança uma exceção que informa que o alvo não faz parte do conteúdo do próprio script. A exceção é a remoção de props. `prop.Destroy()` exclui um prop colocado na cena pelo jogador local e oculta um prop de outra pessoa apenas nesse cliente, com o mesmo efeito da opção Hide no menu. Um script de mundo é executado em cada cliente, então fazer a chamada em todos eles remove o prop para todos ([API do CVR](/wasm/api/cvr-bindings/#prop)). O script também não pode mover outro jogador. Cada cliente só pode mover o próprio jogador local. Envie uma mensagem para que o cliente do outro jogador aplique o movimento.

O script não pode criar portais nem colocar props na cena, e o acesso ao sistema de arquivos e à rede se limita a `FileStorage` e `Networking`. As permissões de mundo incluem HTTPS Requests, mas o módulo atual do CCK ainda não oferece uma API para que os scripts façam essas solicitações. `[DefaultExecutionOrder]` compila, mas não tem efeito no CCK atual e não altera a ordem de execução de nenhum script ou outro sistema. Quando a ordem importar, chame um script a partir do outro.

## Padrões para scripts de mundo [#patterns-that-work]

Solicite as permissões uma única vez em `Start` e trate o resultado em `OnWorldPermissionsChanged`. Esse evento é executado com as escolhas salvas quando o mundo é carregado e sempre que o jogador aplicar novas escolhas.

Para um estado compartilhado, como pontuação, turno ou fase do jogo, atribua autoridade a um jogador. `Networking.GetInstanceOwner()` não serve para isso na build atual do jogo, pois não retorna um jogador real. Faça cada cliente escolher o jogador com o menor ID de rede na lista de `Player.GetAllPlayers()`. Todos chegarão ao mesmo jogador (a página [Rede](/wasm/networking#authority-patterns) traz a função auxiliar). A cada mensagem recebida, verifique se o remetente é quem deve ter autoridade. Empacote as mensagens com `BufferWriter` e leia-as com `BufferReader`. Um marcador de 1 byte seguido de alguns valores ocupa menos espaço e tem um formato mais previsível que JSON.

`FileStorage.WriteFile` regrava o arquivo inteiro, então salve em eventos importantes ou com um temporizador, nunca a cada quadro. Aplique o mesmo princípio ao HUD e atualize o texto apenas quando o estado mudar. Quando a partida terminar, desfaça as alterações feitas no jogador com `LocalPlayer.CharacterController.Reset()` ou `ResetOverrideGravity()`.

## Erros comuns [#common-mistakes]

Evite operações sem limite de custo em um único evento, como percorrer listas extensas de jogadores ou criar objetos temporários grandes a cada quadro. Cada chamada ao script tem um limite de tempo, de 10 a 200 ms em mundos. Se a chamada ultrapassar esse limite, a execução é interrompida e o log do jogo registra um erro. A página [Limites](/wasm/limits/) apresenta os valores, e [Desempenho](/wasm/performance/) explica como respeitá-los.

`OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` e `OnGUI` nunca são chamados. O atributo `[RuntimeInitializeOnLoadMethod]` do Unity e `[WasmRuntimeInitializeOnLoadMethod]` do CCK não estão disponíveis para scripts e não compilam. Coloque o código de inicialização em `Awake` ou `Start`.

`Time.time` conta os segundos desde o início do jogo. Por isso, não serve para medir o tempo entre sessões nem para comparar horários entre clientes. Use `DateTimeOffset.UtcNow`, que fornece a hora UTC real dentro dos scripts.

## Testes de scripts de mundo [#testing-world-scripts]

Build & Test, no ferramenta de build do CCK, carrega o mundo no cliente local. Isso permite testar a lógica para um jogador, o salvamento e a solicitação de permissões. Para testar recursos de rede, envie o mundo e entre na mesma instância com um segundo cliente (outro jogador ou uma segunda conta). Para redefinir os arquivos salvos e as escolhas de permissões de um mundo, exclua a pasta correspondente em `%LOCALAPPDATA%\ChilloutVR\WorldData\`, conforme descrito em [05: Bloco de notas com gravação em disco](../05-file-storage-notepad.md). Build & Test usa um ID de mundo próprio, por isso sua pasta é diferente da pasta do mundo enviado.

## Exemplos desta seção [#examples-in-this-section]

| Exemplo | O que demonstra |
|---------|---------------|
| [Jogo de cliques](/wasm/examples/world/clicker/) | Jogo incremental com um botão e limites de desbloqueio. |
| [Jogo idle](/wasm/examples/world/idle/) | Geração de recursos em função do tempo, incluindo progresso offline. |
| [Visual novel](/wasm/examples/world/visual-novel/) | Árvore de diálogos com ramificações e revelação gradual do texto. |
| [Jogo por turnos](/wasm/examples/world/turn-based/) | Jogo em grade para dois jogadores em que uma autoridade valida cada jogada. |
| [RPG](/wasm/examples/world/rpg/) | Atributos, progressão de nível, salvamento e carregamento para um jogador. |
| [RPG em rede](/wasm/examples/world/networked-rpg/) | Versão multijogador em que uma autoridade controla o grupo. |

## Tópicos relacionados [#related]

A página [Permissões](/wasm/permissions/) descreve o modelo de acesso, e [Permissões de mundo](/wasm/world-permissions/) explica as escolhas que cabem ao jogador. Para dados de salvamento, consulte [Armazenamento de arquivos](/wasm/file-storage/). Para mensagens entre clientes, consulte [Rede](/wasm/networking/).
