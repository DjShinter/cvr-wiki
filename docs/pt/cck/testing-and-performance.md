---
title: "Ferramentas de teste e desempenho"
description: "Ferramentas do jogo para testar e otimizar conteúdo, com Shader Performance Viewer, avisos de incompatibilidade com SPI, MockHMD, gizmos em tempo de execução, conteúdo de teste local, props offline e opções de inicialização."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

O ChilloutVR inclui ferramentas para conferir conteúdo diretamente no jogo. Elas permitem analisar a renderização, inspecionar componentes em execução e testar conteúdo localmente, com efeitos diferentes para os outros jogadores.

A maioria das ferramentas de renderização fica no Quick Menu, na aba Toolbox, na categoria Developer Tools, que reúne Toggle MockHMD, Force Multi-Pass e a página Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

O Shader Performance Viewer sobrepõe à cena um mapa de calor do custo dos shaders, tanto no desktop quanto em VR. Abra o Quick Menu, acesse Toolbox, depois Developer Tools, e abra a página Shader Performance Viewer. Use o botão maior no topo da página para ativar ou desativar a ferramenta.

Ao ativar ou desativar a ferramenta, o jogo recarrega o mundo atual e bloqueia o botão por 5 segundos. Na primeira ativação da sessão, o jogo prepara todos os shaders antes de carregar o mundo. Por isso, esse primeiro recarregamento pode demorar mais. O log registra a duração em uma linha que começa com `Shader warmup completed in`.

A ferramenta oferece quatro visualizações, com uma ativa por vez. O botão da visualização ativa fica cinza, e Instructions é a opção padrão.

| Visualização | O que cada pixel mostra | Limite padrão do mapa de calor |
| --- | --- | --- |
| Instruction Visualizer | Total de instruções de shader executadas para o pixel, somadas todas as operações de desenho que escreveram nele. | 8192 |
| Texture Fetch Visualizer | Total de operações de amostragem de textura que os shaders fizeram para o pixel. | 256 |
| Overdraw Visualizer | Número de vezes que o pixel foi escrito. | 128 |
| Surface Instruction Visualizer | Número de instruções da última operação de desenho que escreveu no pixel. O valor mostra o custo do shader da superfície visível, sem somar as superfícies atrás dela. | 2048 |

O controle deslizante Heatmap Range define o valor máximo da escala do mapa de calor. A escala é exponencial, com limite calculado por `2^(16 × slider)`, de 16 no mínimo a 65536 no máximo. O texto acima do controle mostra o valor atual, e os valores acima do limite aparecem em ciano. Ao selecionar uma visualização, o controle volta ao valor padrão indicado na tabela.

Sequência de análise

1. Carregue o avatar ou mundo e posicione a câmera de onde o conteúdo normalmente seria visto.
2. Ative a ferramenta e aguarde o recarregamento do mundo.
3. Comece pela visualização Surface Instruction para identificar o material mais caro e passe para Instructions para conferir o custo acumulado dos efeitos transparentes sobrepostos.
4. Use Overdraw para inspecionar partículas, planos de cabelo, camadas de pelagem e planos transparentes sobrepostos, pois esses elementos costumam causar várias escritas no mesmo pixel.
5. Desative a ferramenta ao terminar. O mundo será recarregado novamente.

## Conteúdo sem suporte a single pass instanced [#content-without-single-pass-instanced-support]

Em VR, o jogo usa renderização estéreo single pass instanced (SPI). Conteúdo criado antes dessa mudança pode ser renderizado incorretamente em VR, por exemplo em apenas um olho. A API armazena uma versão de compatibilidade para cada envio (`NotSpi`, `ShouldBeSpi` ou `Unity2022`, em `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`). O jogo exibe avisos e aplica medidas de compatibilidade a conteúdo marcado como `NotSpi`. O aviso é baseado na marcação do envio, sem inspecionar shaders individuais.

| Contexto | Comportamento |
| --- | --- |
| Páginas de detalhes de avatares e props | A página recebe a marcação `NotSpi` do envio. Assim, o menu pode exibir um aviso antes que o avatar seja usado ou o prop seja colocado na cena. |
| Detalhes do mundo | Os dados do mundo incluem a mesma marcação. |
| Mudança para VR em um mundo `NotSpi` | A caixa de diálogo NonSpi World Detected avisa que o jogo usará a renderização multi-pass, que é mais lenta, e que os shaders de avatares e props serão mantidos nesse mundo. |
| Mundo `NotSpi` em VR | O jogo usa a renderização multi-pass manual como alternativa. |
| Avatares e props `NotSpi` em um mundo SPI em VR | O jogo tenta substituir os shaders por alternativas compatíveis. O log registra isso na linha `AF0010` do filtro de assets, descrita em [Logs do jogo](/logs/). |
| Desktop | As medidas de compatibilidade ficam inativas. |

Materiais trocados por animação passam pela mesma filtragem de shaders que os materiais iniciais do objeto. Assim, os shaders de um material inserido pela animação também são substituídos.

A opção Force Multi-Pass em Developer Tools faz todos os mundos usarem a renderização multi-pass manual, como nos mundos `NotSpi`. Ela só funciona em VR, duplica o trabalho de renderização e exige confirmação na primeira ativação. Use a opção para comparar a aparência do conteúdo com e sem o modo alternativo.

## MockHMD [#mockhmd]

O MockHMD simula a renderização estéreo de VR no desktop, com vistas para os olhos esquerdo e direito, o que permite verificar a compatibilidade dos shaders sem usar um headset. Clique em Toggle MockHMD em Developer Tools. O jogo pede confirmação e, se estiver em VR, pede uma segunda confirmação porque a mudança encerra o modo VR. Clique na opção novamente para voltar ao modo desktop normal.

Com o MockHMD ativo, controles e menus continuam funcionando como no desktop. As medidas de compatibilidade para conteúdo sem SPI ficam inativas, o que permite conferir como os shaders originais do conteúdo são renderizados em estéreo. Com isso, conteúdo antigo de outros criadores também pode apresentar problemas visuais durante o teste.

Para iniciar o jogo diretamente no MockHMD, use a opção `--xrloader=mockhmd`. Scripts WASM podem identificar esse modo de renderização da câmera por `CVRCameraRenderingMode.MockHMD`. Consulte [CVR Camera](/wasm/api/cvr-camera).

## Gizmos em tempo de execução [#runtime-gizmos]

Os gizmos mostram a forma e o estado de vários componentes do CCK no jogo, como volumes de gatilho, formas de ponteiros, áreas para pegar objetos, alcance de componentes interativos, objetos pai de movimento, influenciadores de física e raios de dano. Eles vêm desativados por padrão. Ative os gizmos nas configurações Experimental, que também oferecem uma opção para cada tipo.

| Configuração | Padrão | Efeito |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | desativada | Controla a exibição de todos os gizmos. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | desativada | Desenha os gizmos sobre a geometria para que ela não os oculte. |
| Show text (`ExperimentalGizmosShowText`) | ativada | Exibe os rótulos de texto dos gizmos que os fornecem. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | ativada | Desenha os gizmos dos objetos no avatar local. Desative a opção se os gatilhos e ponteiros do próprio avatar atrapalharem a inspeção. |

As opções individuais de cada tipo vêm ativadas por padrão.

| Configuração por tipo de gizmo | Elementos exibidos |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | Ponteiros, que correspondem a todos os emissores de contato. Consulte [CVR Pointer](/cck/components/cvr-pointer). |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | Gatilhos que pertencem a um avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)). |
| `ExperimentalGizmosShowSpawnableTrigger` | Gatilhos que pertencem a um prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)). |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) e valores de dano de [Object Health](/cck/components/object-health). |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) e [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller). |
| `ExperimentalGizmosShowLUA` | Scripts Lua que desenham os próprios gizmos. Consulte [DebugAPI](/lua/api/debug-api). |

O sistema de contatos produz os gizmos de ponteiros e gatilhos e os desenha apenas para contatos a até 15 m da câmera. A exibição inclui os gatilhos de avatares e props.

A opção Show Own Gizmos usa a camada para identificar o avatar local. Quando está desativada, o jogo omite os gizmos desenhados na camada 8, reservada ao jogador local.

### Ocultação de gizmos de um objeto [#hiding-one-objects-gizmo]

Inclua `[NoGizmo]` em qualquer ponto do nome do GameObject para ocultar os gizmos em tempo de execução dos componentes desse objeto. A verificação distingue maiúsculas de minúsculas e ocorre uma única vez, quando o componente é ativado pela primeira vez. Renomear o objeto durante a execução não altera o resultado. A regra vale para componentes que registram o próprio gizmo, como componentes interativos, objetos que podem ser pegos, objetos pai de movimento, influenciadores de física, aplicadores de força, emissores de raios de dano, pernas, rodas e comportamentos Lua. O sistema de contatos desenha os gizmos de ponteiros e gatilhos sem consultar o nome do objeto.

## Teste de builds locais [#testing-local-builds]

O botão Build & Test do CCK gera a build do conteúdo e entrega o bundle ao jogo em execução por um link `chilloutvr://test/...`, o que permite testar sem enviar o conteúdo. O recurso funciona com avatares, mundos e props, e o HUD mostra Loading local test avatar, Loading local test prop ou Loading local test world.

Ao carregar um mundo de teste local, o jogo primeiro desconecta o jogador da instância atual e o coloca sozinho em uma instância de teste local. A página de detalhes da instância informa apenas que não há detalhes disponíveis.

### Avatares de teste local e outros jogadores [#local-test-avatars-and-other-players]

Ao carregar um avatar de teste local em uma instância online, o jogo informa ao servidor que a troca é um teste local, sem enviar o bundle. Os clientes dos outros jogadores exibem o avatar substituto usado para conteúdo que o jogo não consegue carregar, com o rótulo Content Incompatible.

Enquanto o avatar de teste local está em uso, o jogo deixa de enviar os valores dos parâmetros das Advanced Avatar Settings aos outros jogadores. Existe um limite para a frequência de trocas de avatar. Se as builds forem testadas em sequência rápida demais, o HUD mostra Switching avatar too fast e Others still see your previous avatar.

Ao recarregar um avatar de teste local, o jogo usa o mesmo arquivo em disco, sem baixar o último avatar enviado. Se o arquivo já tiver sido removido, o jogo registra o motivo no log e não recarrega o avatar. O CCK exclui o bundle de teste anterior ao criar outro.

## Colocação de props offline [#spawning-props-offline]

Props já enviados podem ser colocados na cena sem conexão a uma instância, por exemplo em um mundo de teste local. O jogo consulta os detalhes do prop na API e instancia o objeto apenas localmente, sem sincronizar seu estado. O jogador local é considerado quem colocou o prop na cena, portanto a lógica reservada a esse jogador funciona.

As verificações habituais continuam valendo. O mundo precisa permitir props e exibi-los para o jogador, o filtro de conteúdo local precisa permitir props e os props offline contam para o limite por jogador.

Props offline e props de instância só existem no contexto em que foram colocados. O jogo remove os props offline ao conectar a uma instância e remove os props colocados na instância ao desconectar.

## Opções de inicialização para testes [#launch-options-for-testing]

Configure as opções de inicialização nas propriedades do jogo na Steam. A página [ChilloutVR no Linux](/linux) lista as opções de vídeo e VR.

| Opção de inicialização | Efeito |
| --- | --- |
| `--xrloader=mockhmd` | Inicia o jogo no modo MockHMD. |
| `--safe-mode` | Carrega o avatar e o mundo inicial padrão no lugar dos definidos pelo jogador e desativa a opção de servidor OSC. Use a opção quando o avatar ou o mundo inicial provocar o fechamento do jogo. Para obter apenas o efeito sobre o avatar e o mundo, mantenha Left Ctrl, Left Shift e S pressionados enquanto o jogo entra no mundo após o login. |
| `--profile=<name>` | Guarda o login em um arquivo separado para o perfil informado. Assim, é possível manter uma conta de teste conectada junto da conta principal. Caracteres proibidos em nomes de arquivo são removidos. |
| `--videoplayer-debug` | Ativa o log detalhado no backend de vídeo do VLC para investigar problemas no reprodutor de vídeo de um mundo. |
