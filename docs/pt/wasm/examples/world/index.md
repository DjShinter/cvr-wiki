---
title: Exemplos de scripts para mundos
description: "Recursos que os scripts WASM ganham no contexto de mundo, limites que ainda se aplicam e exemplos de jogos."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Scripts de mundo têm acesso ao conjunto completo de bindings, que inclui os recursos disponíveis para props, além de `FileStorage` (com permissão), `WorldPermissions`, `WorldSettings`, `World` e os tipos do Unity exclusivos de mundos. A verificação de escopo permite alterar um objeto da cena desde que ele faça parte da cena carregada do mundo. É nesse contexto que se encaixa a maioria dos jogos, pois eles precisam de armazenamento persistente e de uma autoridade que mantenha o estado compartilhado.

## Recursos disponíveis em scripts de mundo [#what-world-scripts-can-do]

Além das operações disponíveis para props, um script de mundo pode mover o jogador local e ajustar como ele se movimenta por meio de `LocalPlayer.CharacterController`. Para isso, o controlador oferece métodos como `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` e `IgnoreCollision`. A chamada `LocalPlayer.Respawn()` faz o jogador reaparecer.

Para guardar os dados de salvamento de cada mundo, use `FileStorage`, que exige `FileStorageApiAllowed` e, para criar arquivos na build atual do jogo, também `FileStorageReadRawFiles`. A chamada `WorldPermissions.Request(...)` solicita ao usuário permissão para acessar a identidade, fazer solicitações HTTP ou usar o armazenamento. Os métodos `WorldSettings.SetPropVisibility` e `WorldSettings.SetPlayerVisibility` funcionam, enquanto os demais métodos de `WorldSettings` presentes nas implementações vazias do CCK (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) ainda não têm binding no host e não produzem efeito. O script também pode ler `World.GetCurrentWorld().Name` e `ContentId`.

O escopo `Self` permite que o script leia e altere os transforms na cena do mundo. Também é possível mover portais com `Portal.SetPosition` / `SetRotation` e usar `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` e `RenderParams`.

Para que a escrita de valores de entrada com `CVRInput.Set*` surta efeito, faça a chamada dentro do método `OnInputReady()`. As máquinas virtuais de mundo copiam os valores de volta para o jogo logo após esse evento, e a cópia só acontece se o método estiver presente.

## Limites dos scripts de mundo [#what-world-scripts-still-cannot-do]

A verificação de escopo impede que um script de mundo altere a hierarquia de um avatar remoto, pois o avatar é conteúdo externo. Como cada cliente só pode mover o próprio jogador local, envie uma mensagem ao cliente do outro jogador para que ele aplique o movimento.

O script não pode criar portais nem colocar props na cena. O acesso ao sistema de arquivos e à rede fica restrito a `FileStorage`, `Networking` e ao acesso HTTP autorizado. Como `[DefaultExecutionOrder]` só ordena comportamentos dentro de uma máquina virtual, o atributo não pode alterar a ordem de execução dos scripts em relação aos sistemas do Unity ou do CVR.

## Padrões para scripts de mundo [#patterns-that-work]

Faça a solicitação de permissões uma única vez em `Start` e verifique novamente as permissões em `OnWorldPermissionsChanged`.

Para manter o estado compartilhado, como a pontuação, o turno ou a fase do jogo, atribua autoridade a um jogador. Como `Networking.GetInstanceOwner()` não retorna um jogador real na build atual do jogo, faça cada cliente selecionar quem tem o menor ID de rede na lista de `Player.GetAllPlayers()`. Dessa forma, todos chegam ao mesmo jogador. A página [Rede](/wasm/networking#authority-patterns) traz a função auxiliar. Para cada mensagem recebida, verifique se o remetente é o jogador que deve ter autoridade, seja ele escolhido pela lista ou definido de antemão. Monte as mensagens com `BufferWriter` e leia-as com `BufferReader`. Um marcador de mensagem de 1 byte seguido de alguns valores de tipos primitivos ocupa menos espaço que JSON e permite uma codificação determinística.

Como `FileStorage.WriteFile` regrava o arquivo inteiro, salve apenas em eventos relevantes ou use um temporizador que reinicie a cada alteração e só grave após uma pausa. Evite gravar a cada quadro e aplique o mesmo princípio ao HUD, atualizando o texto TMP apenas quando o estado mudar. Quando a partida terminar, restaure as configurações do jogador alteradas durante o jogo com `LocalPlayer.CharacterController.Reset()` ou `ResetOverrideGravity()`.

## Erros comuns [#common-mistakes]

Evite executar a cada quadro operações cujo custo pode crescer sem um limite definido, como percorrer listas de jogadores ou criar objetos temporários. Cada chamada do host ao módulo tem um limite de tempo controlado por épocas, de 50 ms para máquinas virtuais de mundo na build atual do jogo. Se a chamada ultrapassar esse limite, a máquina virtual interrompe a execução. Consulte [Desempenho](/wasm/performance/) para manter o custo das chamadas dentro do limite.

O jogo nunca dispara `OnApplicationQuit` nem os outros eventos bloqueados, e o atributo `[RuntimeInitializeOnLoadMethod]` do Unity também não aciona a execução do código. Use `Start` ou o atributo `[WasmRuntimeInitializeOnLoadMethod]` do CCK.

Como `Time.time` zera ao carregar a cena, a contagem não serve para medir o tempo decorrido entre sessões. Para essa medição, use `DateTimeOffset.UtcNow`.

## Exemplos desta seção [#included-in-this-book]

| Exemplo | O que ele mostra |
|---------|---------------|
| [Jogo de cliques](/wasm/examples/world/clicker/) | Jogo incremental de um botão que libera objetos quando a contagem atinge os limites de desbloqueio. |
| [Jogo idle](/wasm/examples/world/idle/) | Geração de recursos com o passar do tempo, inclusive fora do mundo. |
| [Visual novel](/wasm/examples/world/visual-novel/) | Árvore de diálogos com ramificações e revelação gradual do texto. |
| [Jogo por turnos](/wasm/examples/world/turn-based/) | Jogo em tabuleiro para dois jogadores, com uma autoridade que valida cada jogada. |
| [RPG](/wasm/examples/world/rpg/) | Atributos, progressão de nível e salvamento para um jogador. |
| [RPG em rede](/wasm/examples/world/networked-rpg/) | Versão multijogador em que uma autoridade controla o grupo. |

## Tópicos relacionados [#related]

O modelo de acesso está em [Permissões](/wasm/permissions/), e as operações que exigem a autorização do usuário estão em [Permissões de mundo](/wasm/world-permissions/). Para dados de salvamento, consulte [Armazenamento de arquivos](/wasm/file-storage/). Para a troca de mensagens entre clientes, consulte [Rede](/wasm/networking/).
