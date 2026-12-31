---
title: "Ferramentas de teste e desempenho"
description: "Ferramentas do jogo para testar e otimizar conteúdo: Shader Performance Viewer, modo alternativo para conteúdo sem SPI, MockHMD, gizmos em tempo de execução, logs, conteúdo de teste local, prévia do Lookalike, props offline e opções úteis de inicialização."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

O ChilloutVR oferece ferramentas que permitem verificar o conteúdo no próprio jogo, além dos testes no editor do Unity. Esta página explica onde encontrá-las, o que elas mostram, quais logs registram o que aconteceu com o conteúdo e o que os outros jogadores veem durante os testes.

A maioria das ferramentas de renderização fica no Quick Menu, na aba Toolbox, dentro da categoria Developer Tools, que inclui Toggle MockHMD, Force Multi-Pass e a página Shader Performance Viewer.

## Shader Performance Viewer [#shader-performance-viewer]

O Shader Performance Viewer sobrepõe um mapa de calor à imagem para mostrar o custo dos shaders, tanto no desktop quanto em VR. Abra o Quick Menu, acesse Toolbox, entre em Developer Tools e abra a página Shader Performance Viewer. O controle grande no topo ativa e desativa a ferramenta.

Ao ativar ou desativar a ferramenta, o jogo recarrega o mundo atual e bloqueia o controle por 5 segundos após cada acionamento. Na primeira ativação de cada sessão, o jogo prepara todos os shaders antes de carregar o mundo, o que pode tornar esse primeiro recarregamento bem mais demorado. O log registra a duração em uma linha que começa com `Shader warmup completed in`.

A ferramenta oferece quatro visualizações. Apenas uma fica ativa por vez e o botão correspondente fica desabilitado. Instructions é a visualização padrão.

| Visualização | O que cada pixel mostra | Limite padrão do mapa de calor |
| --- | --- | --- |
| Instruction Visualizer | O total de instruções de shader executadas para o pixel, somando todas as chamadas de desenho que o afetaram. | 8192 |
| Texture Fetch Visualizer | A quantidade de operações de amostragem de textura que os shaders realizaram para o pixel. | 256 |
| Overdraw Visualizer | Quantas vezes houve escrita no pixel. | 128 |
| Surface Instruction Visualizer | O número de instruções apenas da última chamada de desenho que escreveu no pixel, mostrando o custo do shader da superfície visível sem somar tudo que está atrás dela. | 2048 |

O controle deslizante Heatmap Range determina o valor que corresponde ao máximo do mapa de calor. A escala do controle é exponencial e o limite é dado por `2^(16 × slider)`, que vai de 16 na posição mais baixa até 65536 na mais alta. O texto acima do controle indica o valor atual. Tudo que ultrapassa o limite aparece em ciano. A seleção de uma visualização restaura o valor padrão correspondente na tabela.

Uma sequência prática para usar a ferramenta

1. Carregue o avatar ou o mundo e posicione a câmera no local de onde normalmente se observa o conteúdo.
2. Ative a ferramenta e aguarde até que o mundo seja recarregado.
3. Comece pela visualização Surface Instruction para localizar o material de maior custo. Depois passe para Instructions para verificar o custo acumulado dos efeitos transparentes sobrepostos.
4. Verifique Overdraw em partículas, planos de cabelo, camadas de pelagem e planos transparentes sobrepostos, pois costumam causar muitas escritas em um mesmo pixel.
5. Desative a ferramenta ao concluir. O mundo será recarregado mais uma vez.

## Conteúdo sem suporte a single pass instanced [#content-without-single-pass-instanced-support]

Em VR, o jogo usa renderização estéreo single pass instanced (SPI). Conteúdo cuja build foi gerada antes dessa mudança pode apresentar erros de renderização em VR, por exemplo aparecer em apenas um olho. A API ainda pode marcar um envio como incompatível com SPI, mas o jogo deixou de emitir avisos sobre esses envios e de substituir os shaders. As notas da versão 2026.6.0 informam que os servidores do ChilloutVR agora corrigem esse conteúdo para que seja renderizado com SPI (consulte [Filtragem de conteúdo](/cck/content-filtering#shaders-without-single-pass-instanced-support)). A marcação vem do envio, sem que o jogo inspecione os shaders do conteúdo.

| Contexto | Comportamento |
| --- | --- |
| Mundo sem SPI em VR | O jogo renderiza usando o modo alternativo multi-pass manual. Ao entrar no modo VR nesse mundo, o jogo já não solicita confirmação. |
| Desktop | Nenhuma medida de compatibilidade é aplicada. |

A opção Force Multi-Pass em Developer Tools força todos os mundos a usar o modo alternativo multi-pass manual, como se fossem mundos sem SPI. A opção funciona apenas em VR, duplica o trabalho de renderização e exige confirmação na primeira ativação. Use-a para comparar a aparência do conteúdo com e sem o modo alternativo.

## MockHMD [#mockhmd]

O MockHMD simula no desktop a renderização estéreo de VR, com imagens para os olhos esquerdo e direito, para verificar se os shaders funcionam nesse modo sem precisar colocar um headset. Clique em Toggle MockHMD na categoria Developer Tools. O jogo solicita confirmação e, caso esteja em VR nesse momento, solicita outra confirmação porque a mudança encerra o modo VR. Clique novamente para retornar ao modo desktop normal.

Enquanto o MockHMD está ativo, o jogo continua tratando o jogador como usuário do modo desktop, inclusive no funcionamento dos controles e menus. As medidas de compatibilidade com conteúdo sem SPI da seção anterior ficam inativas nesse modo, o que permite observar exatamente como os shaders originais do conteúdo se comportam em estéreo. Essa é a finalidade da ferramenta, mas também significa que o conteúdo antigo de outros criadores pode apresentar problemas visuais durante o uso.

Também é possível iniciar o jogo diretamente no MockHMD com a opção de inicialização `--xrloader=mockhmd`. O tipo `CVRCameraRenderingMode` exibido pelo CCK no Unity, que inclui o valor `MockHMD`, está ausente da API usada para compilar scripts WASM. Por isso, um script que usa esse tipo não compila (consulte [CVR Camera](/wasm/api/cvr-camera)).

## Gizmos em tempo de execução [#runtime-gizmos]

Os gizmos em tempo de execução mostram a forma e o estado de vários componentes do CCK dentro do jogo, como volumes de gatilho, formas de ponteiros, áreas para pegar objetos, alcance de componentes interativos, objetos pai de movimento, influenciadores de física e raios de dano. Por padrão, ficam desativados. Para ativá-los, acesse Settings, na aba Experimental, e procure Runtime Gizmos, que também oferece uma opção para cada tipo de gizmo.

| Configuração | Padrão | Efeito |
| --- | --- | --- |
| Enable Gizmos | desativada | Controle geral. Enquanto estiver desativado, nenhum gizmo aparece. |
| Render on Top | desativada | Desenha os gizmos sobre a geometria para que ela não os oculte. |
| Show Text | ativada | Exibe os rótulos de texto que alguns gizmos acrescentam, como as tags de ponteiros e gatilhos. |
| Show Own Gizmos | ativada | Exibe os gizmos dos objetos no avatar local. Desative a opção quando os gatilhos e ponteiros desse avatar dificultarem a visualização do objeto em análise. |

As opções de cada tipo de gizmo vêm ativadas por padrão.

| Configuração por tipo de gizmo | Elementos exibidos |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | Todos os ponteiros, inclusive os que o jogo adiciona aos jogadores (consulte [CVR Pointer](/cck/components/cvr-pointer)) |
| Advanced Avatar Trigger | Gatilhos que pertencem a um avatar ([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | Gatilhos que pertencem a um prop ([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), além dos valores de dano de [Object Health](/cck/components/object-health) |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) e [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | Scripts Lua que desenham os próprios gizmos, consulte [DebugAPI](/lua/api/debug-api) |

O jogo só desenha os gizmos de ponteiros e gatilhos a até 15 m da câmera do jogador. Os gizmos de gatilhos aparecem em avatares e props, mas não nos gatilhos que fazem parte de um mundo.

A opção "Show Own Gizmos" funciona por camada. Quando desativada, omite os gizmos desenhados na camada do jogador local (camada 8, onde fica o avatar local).

### Ocultação de gizmos de um objeto [#hiding-one-objects-gizmo]

Inclua `[NoGizmo]` em qualquer posição do nome de um GameObject para impedir que o jogo desenhe gizmos em tempo de execução para os componentes desse objeto. A verificação distingue maiúsculas de minúsculas e ocorre uma única vez, na primeira ativação do componente. Por isso, renomear o objeto em tempo de execução não tem efeito. A regra se aplica a componentes interativos, objetos que podem ser pegos, objetos pai de movimento, influenciadores de física, aplicadores de força, emissores de raios de dano, pernas, rodas e componentes Lua. Os gizmos de ponteiros e gatilhos não consultam o nome, por isso `[NoGizmo]` não os oculta.

## Logs para identificar conteúdo ausente [#logs-that-explain-missing-content]

Outras duas opções da aba Experimental acrescentam linhas ao arquivo `Player.log` (consulte [Logs do jogo](/logs/) para localizar o arquivo). Ambas geram muitas linhas em uma instância movimentada, então desative-as ao terminar a análise.

| Configuração | O que registra |
| --- | --- |
| Content Filter, Enable Verbose Logging | Cada componente que o jogo remove de um avatar, prop ou mundo e cada chamada de evento do Unity que ele desativa, com o motivo, além do tempo gasto para verificar cada conteúdo carregado. A seção [Identificação do conteúdo removido](/cck/allowed-components#finding-out-what-was-removed) lista as mensagens. |
| Synced Objects, Enable Verbose Logging | Linhas que começam com `[sync]` sobre props e objetos de mundo sincronizados, incluindo quem tem e quem assume a propriedade, atualizações perdidas (`missed 1 relay(s), asking for a resync`) e divergências entre um valor sincronizado e o parâmetro correspondente do Animator, cuja mensagem termina com "so something is writing the parameter without going through the spawnable". |

Outras mensagens são registradas sempre. Procure as seguintes linhas quando um avatar ou o Lookalike correspondente não aparecer.

| Linha do log | Significado |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | Os filtros do jogador impediram o download de um avatar. Os motivos aparecem com nomes como `Visibility`, `Explicit`, `MaxDownloadSize` ou `MaxDecompressedSize`. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | O servidor anunciou o avatar de um jogador. A linha termina com `, failed job <id>` quando o processamento no servidor falha. |
| `Lookalike for avatar <id> could not be read: <reason>` | Não foi possível ler o arquivo do Lookalike baixado (se o download falhar, o log registra `Unable to finish download job for lookalike/<id>`). Se isso ocorrer no primeiro carregamento, o cliente local exibe a figura substituta para esse jogador. |
| `Lookalike for avatar <id> could not be created: <reason>` | O jogo leu o arquivo do Lookalike, mas não conseguiu configurar um nível de detalhe. Vale a mesma regra da figura substituta. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (ou `its rig could not be built`) | A opção Wear Lookalike falhou. |

A página [Lookalikes](/avatars/lookalikes#log-lines) lista os motivos, e a seção [Processamento no servidor](/cck/content-filtering#server-processing) lista as mensagens de envios cujo processamento falhou.

## Teste de builds locais [#testing-local-builds]

O botão Build & Test do CCK gera a build do conteúdo e entrega o bundle ao jogo em execução por meio de um link `chilloutvr://test/...`, permitindo testá-lo sem fazer o envio. O recurso funciona com avatares e mundos, e o HUD mostra "Loading local test avatar" ou "Loading local test world". Na build atual do jogo, o teste de props não funciona. O HUD mostra "Loading local test prop", mas o prop nunca aparece na cena e os outros jogadores não recebem nada. Nesse caso, envie o prop e coloque-o na cena (isso funciona offline também, consulte [Colocação de props offline](#spawning-props-offline)).

Ao carregar um mundo de teste local, o jogo primeiro desconecta o jogador da instância em que está. O jogador fica sozinho em uma instância de teste local e a página de detalhes da instância informa apenas que não há detalhes disponíveis.

### Avatares de teste local e outros jogadores [#local-test-avatars-and-other-players]

Ao carregar um avatar de teste local em uma instância online, o jogo anuncia ao servidor uma troca para teste local em vez de enviar o bundle. Os outros jogadores nunca baixam a build de teste. Os clientes deles exibem, no lugar do avatar, a figura substituta com as cores do jogador (ou o Lookalike, apenas se o servidor o enviar), com o status Incompatible abaixo da placa de identificação.

Enquanto o jogador usa um avatar de teste local, o jogo não envia as Advanced Avatar Settings desse avatar, por isso ninguém recebe os valores dos parâmetros. Há um limite de frequência para trocas de avatar. Se as builds forem geradas e testadas em sequência rápida demais, o HUD mostra "Switching avatar too fast" junto de "Others still see your previous avatar".

Ao recarregar um avatar de teste local em uso, o jogo carrega novamente o mesmo arquivo em disco em vez de buscar o último avatar enviado. Se o arquivo não existir mais (o CCK exclui o bundle de teste anterior quando cria outro), o avatar não é recarregado e o log registra essa situação. O jogo diferencia os bundles de teste local pelo nome, tamanho e horário da última gravação do arquivo, por isso mesmo uma nova build com o mesmo tamanho é carregada como um novo bundle.

### Prévia do Lookalike [#previewing-your-lookalike]

A opção Wear Lookalike, no painel Lookalike da página de detalhes de um avatar enviado pelo jogador, permite usar o Lookalike desse avatar no cliente local (consulte [Lookalikes](/avatars/lookalikes#wearing-your-lookalike)). Para os demais jogadores, isso conta como teste local. Eles veem a figura substituta com o status Incompatible e o jogo não envia nenhuma configuração do avatar. Tanto a opção Reload Avatar, que recarrega o avatar usado anteriormente, quanto a troca de avatar encerram a prévia.

## Colocação de props offline [#spawning-props-offline]

É possível colocar na cena props já enviados sem estar conectado a uma instância, por exemplo em um mundo de teste local. Ao colocar um prop na cena sem conexão, o jogo consulta os detalhes do prop pela API e o coloca na cena apenas no cliente local. Nada é sincronizado e o jogador local conta como quem colocou o prop na cena, portanto a lógica reservada ao proprietário é executada nesse cliente.

Se os servidores do ChilloutVR ainda estiverem processando o prop, o HUD mostra Prop is being processed e o prop aparece na cena assim que o processamento termina, desde que o jogador ainda esteja no mesmo mundo. Se o processamento falhar ou estiver pausado, o HUD mostra Cannot spawn prop e o motivo (consulte [Processamento no servidor](/cck/content-filtering#server-processing)).

As verificações habituais continuam valendo. O mundo precisa permitir props, o filtro de conteúdo do jogador precisa permitir props, o mundo não pode ocultar props para esse jogador e o limite de props por jogador também inclui os props offline.

Props offline e props de instância nunca coexistem. O jogo destrói os props colocados na cena offline assim que o jogador se conecta a uma instância e destrói os props colocados na cena em uma instância quando o jogador se desconecta dela.

## Opções de inicialização para testes [#launch-options-for-testing]

Configure as opções de inicialização nas propriedades do jogo no Steam. A página [ChilloutVR no Linux](/linux) lista as opções de vídeo e VR.

| Opção de inicialização | Efeito |
| --- | --- |
| `--xrloader=mockhmd` | Inicia o jogo no modo MockHMD. |
| `--safe-mode` | Carrega o avatar e o mundo inicial padrão no lugar dos escolhidos pelo jogador e desativa a opção do servidor OSC. Use esta opção quando o avatar ou o mundo inicial provocar o fechamento do jogo. Para obter o efeito sobre o avatar e o mundo sem a opção de inicialização, mantenha Left Ctrl, Left Shift e S pressionados enquanto o jogo entra no mundo após o login. |
| `--profile=<name>` | Mantém o login salvo em um arquivo separado para o perfil informado, o que permite manter uma conta de teste conectada junto da conta principal. Caracteres proibidos em nomes de arquivo são removidos. |
| `--videoplayer-debug` | Ativa o log detalhado no backend de vídeo do VLC, útil para investigar falhas no reprodutor de vídeo de um mundo. |
