---
title: Exemplos no contexto de mundo
description: "O que um script WASM em um mundo pode fazer além do que um prop permite, quais são os limites e quais jogos servem de exemplo."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Scripts de mundo têm o conjunto completo de bindings. Isso inclui tudo que os props podem usar, além de `FileStorage` (com permissão), `WorldPermissions`, `WorldSettings`, `World` e os tipos do Unity exclusivos de mundos. Alterações em objetos da cena passam na verificação de escopo quando o alvo pertence à cena carregada do mundo. O contexto de mundo atende à maioria dos jogos porque eles precisam de armazenamento persistente e de uma autoridade para o estado compartilhado.

## O que os scripts de mundo podem fazer

Um script de mundo pode fazer tudo que um script de prop faz. Ele também pode mover o jogador local e ajustar seu movimento por meio de `LocalPlayer.CharacterController`, com `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` e outros métodos. `LocalPlayer.Respawn()` faz o jogador reaparecer.

Use `FileStorage` para guardar dados de salvamento de cada mundo. A API exige `FileStorageApiAllowed` e, na build atual do jogo, `FileStorageReadRawFiles` para criar arquivos. `WorldPermissions.Request(...)` pede ao usuário acesso à identidade, a HTTP ou ao armazenamento. `WorldSettings.SetPropVisibility` e `WorldSettings.SetPlayerVisibility` funcionam. Os outros métodos que aparecem nas implementações vazias de `WorldSettings` no CCK (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) ainda não têm binding no host e não fazem nada. Um script de mundo também pode ler `World.GetCurrentWorld().Name` e `ContentId`.

O script pode ler e alterar transforms na cena do mundo (escopo `Self`), mover portais com `Portal.SetPosition` / `SetRotation` e usar `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` e `RenderParams`.

Escrever valores de entrada com `CVRInput.Set*` funciona dentro de um método `OnInputReady()`. As máquinas virtuais de mundo copiam os valores de volta para o jogo logo após esse evento. Sem o método, nenhum valor é copiado.

## O que os scripts de mundo ainda não podem fazer

Um script de mundo não pode alterar a hierarquia de um avatar remoto. Avatares são conteúdo externo e falham na verificação de escopo. Cada cliente só pode mover o próprio jogador local. Para mover outro jogador, envie uma mensagem e faça o cliente dele aplicar o movimento.

O script não pode criar portais nem colocar props na cena. O acesso à rede e ao sistema de arquivos fica restrito a `FileStorage`, `Networking` e à permissão de HTTP. Você também não pode mudar a ordem de execução dos scripts em relação aos sistemas do Unity ou do CVR. `[DefaultExecutionOrder]` só ordena comportamentos dentro de uma mesma máquina virtual.

## Como trabalhar com esses limites

Solicite as permissões uma vez em `Start` e confira novamente em `OnWorldPermissionsChanged`.

Para estados compartilhados, como pontuação, turno ou fase do jogo, dê autoridade a um jogador. Na build atual do jogo, `Networking.GetInstanceOwner()` não retorna um jogador real. Faça cada cliente escolher o jogador com o menor ID de rede em `Player.GetAllPlayers()`. Assim, todos escolhem a mesma pessoa. A página [Rede](/wasm/networking#authority-patterns) mostra a função auxiliar. Em cada mensagem recebida, verifique se o remetente é o jogador que deveria ter autoridade, seja ele o escolhido pela lista ou um jogador específico. Use `BufferWriter` para montar as mensagens e `BufferReader` para lê-las. Um marcador de mensagem de 1 byte seguido de alguns valores de tipos primitivos ocupa menos espaço que JSON e produz um formato determinístico.

`FileStorage.WriteFile` regrava o arquivo inteiro. Salve em eventos relevantes ou use um temporizador que reinicia a cada alteração e só salva após uma pausa. Evite salvar a cada quadro. No HUD, atualize o texto TMP quando o estado mudar. Quando a partida acabar, desfaça as mudanças no jogador com `LocalPlayer.CharacterController.Reset()` ou `ResetOverrideGravity()`.

## Erros comuns

Evite trabalho sem limite definido a cada quadro, como percorrer listas de jogadores ou criar objetos temporários. Cada chamada do host ao módulo tem um limite de tempo controlado por épocas (50 ms para máquinas virtuais de mundo na build atual do jogo). Se o limite estourar, a máquina virtual interrompe a execução. Veja em [Desempenho](/wasm/performance/) como respeitar esse limite.

O jogo nunca dispara `OnApplicationQuit` nem os outros eventos bloqueados. O `[RuntimeInitializeOnLoadMethod]` do Unity também não executa seu código. Use `Start` ou o atributo `[WasmRuntimeInitializeOnLoadMethod]` do CCK.

`Time.time` zera quando a cena é carregada. Use `DateTimeOffset.UtcNow` para medir o tempo entre sessões.

## Exemplos desta seção

| Exemplo | O que ele mostra |
|---------|---------------|
| [Jogo de cliques](/wasm/examples/world/clicker/) | Jogo incremental de um botão que libera objetos quando a contagem atinge os limites de desbloqueio. |
| [Jogo idle](/wasm/examples/world/idle/) | Geração de recursos com o passar do tempo, inclusive fora do mundo. |
| [Visual novel](/wasm/examples/world/visual-novel/) | Árvore de diálogos com ramificações e revelação gradual do texto. |
| [Jogo por turnos](/wasm/examples/world/turn-based/) | Jogo em tabuleiro para dois jogadores, com uma autoridade que valida cada jogada. |
| [RPG](/wasm/examples/world/rpg/) | Atributos, progressão de nível e salvamento para um jogador. |
| [RPG em rede](/wasm/examples/world/networked-rpg/) | Versão multijogador em que uma autoridade controla o grupo. |

## Veja também

[Permissões](/wasm/permissions/) explica o modelo de acesso, e [Permissões de mundo](/wasm/world-permissions/) mostra quais recursos precisam da aprovação do usuário. Para guardar dados de salvamento, consulte [Armazenamento de arquivos](/wasm/file-storage/). Para trocar mensagens entre clientes, veja [Rede](/wasm/networking/).
