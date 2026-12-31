---
title: "Escala e culling"
description: "Escala universal de avatares na build atual do jogo (limites, aplicação da escala, avatares genéricos, animações de escala legadas, configurações e OSC), além do culling de avatares remotos, sua representação por Lookalikes, o descarregamento e a redução dos dados de rede."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "9139927e76e3"
---

É possível redimensionar qualquer avatar dentro do jogo, mesmo que o criador não tenha configurado um menu de escala. O jogo também pode ocultar um avatar remoto, substituí-lo pelo Lookalike correspondente ou reduzir a quantidade de dados de rede recebidos quando quem visualiza a cena não precisa deles. Esses mecanismos determinam o comportamento da escala da raiz, do Animator e do rosto do avatar na tela dos demais jogadores.

## Escala universal [#universal-scaling]

Com a escala universal, quem usa o avatar pode escolher a altura independentemente do avatar selecionado. Essa medida corresponde à altura dos olhos do avatar, em metros. Quando o avatar é enviado e carregado, o jogo usa a coordenada Y do campo View Position do [CVR Avatar](/cck/components/cvr-avatar) como altura natural dos olhos e calcula todas as escalas em relação a ela.

### Limites [#range]

A faixa de alturas permitida depende da origem da solicitação.

| Origem | Faixa | Uso |
|--------|-------|---------|
| Jogador | `0.2` m a `5` m | Controle deslizante Avatar Height no Main Menu (começa em `0.25` m), botão para restaurar a altura, gesto de escala e botão Copy Height na página de um jogador |
| OSC | `0.01` m a `10000` m | `/avatar/eyeheight`, consulte [OSC](/avatars/osc/) |

Na build atual, os mundos não podem limitar a escala. O jogo prevê uma faixa de alturas específica do mundo e uma opção que impede o ajuste manual da escala. O OSC informa esses valores em `/avatar/eyeheightmin`, `/avatar/eyeheightmax` e `/avatar/eyeheightscalingallowed`, mas o CCK, Lua e WASM não oferecem recursos para defini-los, por isso os valores são sempre `0.2`, `5` e `true`. Os scripts podem consultar a altura, mas não alterá-la. Em Lua, a API `Avatar` oferece o método `GetHeight`. Em WASM, use `GetInitialHeight()` e `GetCurrentHeight()` de um `CVR.Player`, por exemplo `LocalPlayer.PlayerObject.GetCurrentHeight()` (consulte [Bindings do CVR](/wasm/api/cvr-bindings)).

Para fazer o gesto de escala em VR, acione a empunhadura dos dois controles (feche as mãos) e aproxime ou afaste uma mão da outra. Com Invert Scale Gesture desativada, aproximar as mãos aumenta a altura e afastá-las diminui a altura. A dica dessa configuração no menu descreve o comportamento inverso. Se Avatar Scale Gesture estiver configurado como Grip + Trigger, mantenha também os dois gatilhos pressionados. Enquanto o gesto está ativo, o jogo mostra a altura entre as mãos e ajusta o valor à altura natural do avatar ao passar por ela.

### Aplicação da escala [#how-the-scale-is-applied]

A cada quadro, o cliente local multiplica o valor do eixo Y da escala original da raiz do avatar enviado pela razão entre a altura escolhida e a altura natural dos olhos. O resultado é aplicado aos três eixos. O jogo usa apenas o valor do eixo Y da escala original da raiz, portanto uma escala não uniforme se torna uniforme enquanto a escala universal está ativa. Após a alteração, o jogo redimensiona o collider do personagem (nunca abaixo de `0.05`), a área de jogo, a câmera portátil, os menus e os raios dos controles.

Os demais jogadores recebem a medida da altura dos olhos. Os clientes desses jogadores aplicam a altura às respectivas cópias do avatar pelo mesmo cálculo, com base na altura dos olhos e na escala da raiz da cópia, e redimensionam a cápsula do jogador para uma altura de pelo menos `0.5` m e um raio de `height / 6` (no mínimo `0.05` m).

A escala também se aplica aos avatares genéricos. Os clientes remotos calculam a escala da raiz a partir da altura dos olhos do jogador e da altura do View Position do avatar genérico, desde que esta última seja maior que zero. A pose por IK pela rede ainda exige um avatar humanoide. Se o jogo não conseguir configurar o IK para o avatar no cliente local (na prática, um avatar cujo `Animator` não tem um Avatar humanoide), o cliente o identifica como genérico para os demais jogadores. As cópias remotas não recebem IK pela rede e, nas situações em que seria exibido um Lookalike humanoide ou a figura substituta, o jogo exibe o modelo genérico de substituição (consulte [Lookalikes](/avatars/lookalikes)).

Essas configurações do jogador ficam em Settings > Interactions > Avatar Scaling.

| Configuração (chave) | Padrão | Significado |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | ativada | Permite que a animação de escala do próprio avatar assuma o controle, conforme descrito abaixo. |
| Persistent Height (`AvatarScalingPersistHeight`) | desativada | Mantém a altura escolhida ao trocar de avatar e reiniciar o jogo. Com a opção desativada, cada avatar começa com a própria altura dos olhos. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | desativada | Inverte a direção do gesto, de modo que afastar as mãos aumenta a altura. |
| Smooth Scaling (`AvatarScalingSmooth`) | desativada | Aplica uma transição suave até a nova altura em vez de uma mudança instantânea. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip ou Grip + Trigger. |

A última altura escolhida fica salva em `AvatarHeight` (`0` quando não há altura salva).

### Animações de escala legadas [#legacy-scaling-animations]

Avatares antigos alteram o próprio tamanho por meio de animações da escala da raiz, acionadas por um botão de alternância ou controle deslizante no menu. O jogo detecta essas alterações para evitar conflitos com a escala universal. Com Detect Legacy Scaling ativada, se já passou mais de um segundo desde o último ajuste de escala universal e a escala da raiz muda para um valor que o jogo não atribuiu, o jogo entra no modo legado. Nesse modo, deixa de sobrescrever a escala da raiz, permite que a animação controle a escala e ajusta a altura armazenada de acordo com ela. Como os outros jogadores recebem essa altura, também veem o tamanho definido pela animação.

No próximo ajuste pelo controle deslizante, pelo gesto ou por OSC, a escala universal volta a controlar a raiz e substitui a escala da animação. Com Detect Legacy Scaling desativada, o jogo mantém o controle da raiz e as animações de escala da raiz não produzem efeito. A detecção também fica bloqueada durante o primeiro segundo após o carregamento do avatar, de modo que o jogo sobrescreve a escala da raiz definida por um estado padrão.

### Endereços OSC [#osc-endpoints]

A escala está disponível via OSC, e os valores de somente leitura também aparecem no OSCQuery. Os demais recursos estão descritos em [OSC](/avatars/osc/).

| Endereço | Direção | Tipo | Significado |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | entrada e saída | float | Altura atual dos olhos, em metros. O envio de um valor de ponto flutuante define a altura. O jogo envia o valor sempre que a altura muda e após uma troca de avatar. |
| `/avatar/eyeheightmin` | saída | float | Altura mínima que o jogador pode escolher. |
| `/avatar/eyeheightmax` | saída | float | Altura máxima que o jogador pode escolher. |
| `/avatar/eyeheightscalingallowed` | saída | bool | Indica se o ajuste manual da escala é permitido. Sempre `true` na build atual, consulte [Limites](#range). |

### Configuração do avatar para escala universal [#what-to-do-as-a-creator]

1. Posicione o View Position do [CVR Avatar](/cck/components/cvr-avatar) na altura dos olhos. O campo define a altura de referência para todos os cálculos de escala, de modo que um ponto de vista alto demais faz o avatar ficar pequeno demais em qualquer altura escolhida. O mesmo vale para avatares genéricos, pois os clientes remotos só ajustam a escala deles se a altura do View Position for maior que zero.
2. Remova os botões de alternância e os controles deslizantes que animam a escala da raiz. A escala universal atende a todos os jogadores, e quem deixar Detect Legacy Scaling desativada nunca verá essas animações.
3. Para criar um efeito de escala em uma parte do avatar, anime um objeto filho. O jogo só sobrescreve a escala da raiz. Faça o mesmo para a posição e a rotação, pois o jogo restaura a posição e a rotação locais da raiz após a execução do `Animator`, tanto no cliente local quanto nos remotos (consulte [Slots de substituição e camadas](/avatars/override-slots-and-layers)). Assim, só é possível mover um objeto filho, como a armature, por meio de uma animação.

Para testar, mova o controle deslizante Avatar Height e observe o avatar em um espelho. Depois, verifique em um segundo cliente se os outros jogadores veem o mesmo tamanho.

## Culling de avatares remotos [#remote-avatar-culling]

Cada cliente decide se deve exibir o avatar de cada jogador remoto e quantos dados deve solicitar pela rede.

### Câmeras consideradas [#cameras-that-count]

O jogo avalia cada jogador remoto em relação à visão do jogador local e, enquanto estiverem em uso, à câmera portátil e ao modo de câmera de trajetória. Assim, os jogadores filmados por elas contam como visíveis mesmo quando o jogador local olha para outro lado. Espelhos e câmeras de mundos ou props ficam fora dessa avaliação, que se restringe às câmeras mencionadas. Com Cull Avatars by View ativada, um jogador fora do campo de visão (conforme descrito abaixo) também fica oculto em um espelho ou na tela de uma câmera do mundo que o esteja filmando.

Um jogador está no campo de visão se a raiz estiver a até `3` m de qualquer uma dessas câmeras ou em um ângulo inferior a aproximadamente 101 graus em relação à direção frontal de uma delas (produto escalar de pelo menos `-0.2`). A avaliação usa um cone amplo em vez do frustum de visão. Todos os critérios abaixo usam a distância até a câmera considerada mais próxima.

### Critérios de culling [#why-an-avatar-gets-culled]

Cada um dos critérios abaixo corresponde a uma configuração de quem visualiza a cena, em Settings > Content Filters > Avatar Distance Disabling. Com as três opções desativadas, nenhum avatar é ocultado pelo culling, mas a ocultação por distância vem ativada de fábrica. Um arquivo de configurações novo ou redefinido começa com Disable Avatars at Distance ativada a `25` m e Filter Friends ativada. O jogo salva todas as configurações, inclusive os valores padrão, de modo que os jogadores que já tinham um arquivo de configurações antes da versão 2026.6.0 mantêm os valores salvos. Quem nunca alterou essas configurações mantém os padrões antigos, com a ocultação por distância desativada, a distância de `10` m e os amigos isentos. Os padrões abaixo são os da build atual do jogo.

| Motivo | Configuração (chave) | Padrão | Regra |
|--------|---------------|---------|------|
| Distância | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), com a distância em Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, de `5` a `50` m) | ativada, `25` m | Oculta o avatar além da distância configurada. Um avatar oculto reaparece quando se aproxima `0.5` m para dentro desse limite. |
| Campo de visão | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | desativada | Oculta o avatar enquanto estiver fora do campo de visão. |
| Classificação por distância | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), com a quantidade em Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, de `5` a `50`) | desativada, `10` | Exibe apenas os avatares mais próximos, até a quantidade configurada. Os avatares já exibidos têm uma vantagem de `1.5` m na classificação para evitar que desapareçam e reapareçam constantemente perto do limite. |

Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`) vem ativada, portanto os amigos ficam sujeitos ao culling por distância e por classificação como qualquer outro jogador. Ao desativar a opção, quem visualiza a cena isenta os amigos desses dois critérios, e os amigos isentos não ocupam vagas no limite de avatares exibidos. A antiga opção que exibia um avatar provisório à distância deixou de existir. O jogo exibe o Lookalike correspondente no lugar de um avatar oculto.

As placas de identificação têm culling independente. A placa aparece enquanto o jogador está no campo de visão e a até `25` m.

### Sequência de culling de um avatar [#what-happens-when-an-avatar-is-culled]

Enquanto o avatar está oculto por distância ou classificação, o cliente de quem visualiza a cena exibe o [Lookalike](/avatars/lookalikes) do jogador, ou a figura substituta, no lugar do avatar, com a pose definida pelo IK recebido pela rede. Isso ocorre enquanto o jogador estiver no campo de visão ou Cull Avatars by View estiver desativada. Se o jogador estiver oculto por Cull Avatars by View, nada é exibido.

1. No quadro em que o avatar passa a ficar oculto, o jogo define o parâmetro principal `IsAnimatorEnabled` como `false` e o Animator ainda executa uma avaliação com esse valor. Use esse parâmetro para que o avatar entre em um estado adequado para permanecer congelado (consulte [Parâmetros do Animator](/avatars/animator-parameters)).
2. No quadro seguinte, o jogo desativa o GameObject raiz do avatar e exibe o Lookalike em seu lugar. O Animator mantém o estado enquanto está desativado.
3. Enquanto o avatar está oculto, o cliente deixa de aplicar os parâmetros principais dos dados de movimento do jogador e de receber os valores das [Advanced Avatar Settings](/avatars/aas-bookkeeping).
4. Quando o avatar volta a ser exibido, ele reaparece no fim do quadro, depois que a pose recebida pela rede nesse quadro é aplicada. O Lookalike desaparece no mesmo instante. O jogo reativa a raiz, `IsAnimatorEnabled` volta a `true`, os valores mais recentes das Advanced Avatar Settings são aplicados, todos os valores dos parâmetros principais são regravados e `CancelEmote` é forçado a ficar ativo por um quadro.

Com a raiz inativa, tudo no avatar deixa de funcionar, incluindo o Animator, Dynamic Bones e Magica Cloth (consulte [Dinâmica](/avatars/dynamics)), as restrições do Unity, as partículas, as fontes de áudio, as luzes, os scripts Lua, as atualizações de Custom Render Texture e qualquer outro recurso que dependa do GameObject ativo para funcionar. Continuam em funcionamento os elementos externos ao avatar, como a voz do jogador, o collider da cápsula do jogador (que continua a ser redimensionado de acordo com a altura), a placa de identificação, a posição da raiz, o Lookalike exibido no lugar do avatar e o recebimento de dados de rede (consulte [Níveis de interesse para IK pela rede](#network-ik-interest)).

Se um avatar permanecer oculto por distância ou classificação por mais tempo que o definido em Unload Hidden Avatars After (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, padrão de `60`, com `0` para mantê-los carregados), o jogo o descarrega por completo e volta a baixá-lo e montá-lo quando o jogador retorna ao alcance. O culling por campo de visão nunca descarrega avatares. O Lookalike permanece enquanto o avatar está descarregado. Quando o jogador retorna ao alcance, a placa de identificação exibe os status Queued, Downloading N% e Loading até o avatar voltar a aparecer. O avatar recarregado começa do zero, com os componentes configurados novamente. Enquanto um jogador permanece oculto por qualquer um dos três motivos, o download do avatar fica em espera. Assim, um jogador que entra longe aparece como Lookalike até se aproximar o suficiente.

Um avatar remoto visível continua animado mesmo quando nenhum de seus renderizadores aparece na tela. O jogo configura o `Animator` de todos os avatares, tanto o avatar local quanto as cópias dos demais jogadores, como Always Animate, de modo que a máquina de estados continue em execução e os ossos continuem sendo atualizados. Somente o culling por distância, campo de visão e classificação do próprio jogo interrompe esse processo, ao desativar o avatar inteiro.

Com Dehumanize Remote Avatars ativada (na mesma seção, desativada por padrão), o cliente de quem visualiza a cena remove o rig humanoide dos avatares dos outros jogadores que têm até 256 camadas e 1024 parâmetros enquanto os movimenta por IK pela rede. Durante a reprodução de um emote, o cliente restaura o rig sem perder o estado do Animator. O menu alerta que os emotes podem apresentar travamentos breves e reiniciar transições em andamento.

## Níveis de interesse para IK pela rede [#network-ik-interest]

Independentemente da ocultação, quanto mais longe um jogador estiver das câmeras consideradas pelo cliente de quem visualiza a cena, menos dados de rastreamento desse jogador o cliente recebe. A quantidade diminui ainda mais enquanto o avatar está oculto ou fora do campo de visão. O servidor define as faixas exatas de distância.

O cliente só solicita dados de rastreamento facial e ocular e dos dedos para jogadores no campo de visão. Conforme o nível de interesse diminui, os dados de rastreamento facial e ocular são cortados primeiro, depois os dos dedos. Nos níveis mais baixos, pouco além dos dados da raiz é enviado, e a frequência de atualização do corpo é limitada. Se um jogador oculto for exibido como Lookalike, o cliente continua recebendo as atualizações do corpo na frequência normal para aquela distância, sem os dados faciais, oculares ou dos dedos. O nível de interesse reduzido para avatares ocultos só se aplica aos jogadores ocultos dos quais nada é exibido (fora do campo de visão com Cull Avatars by View ativada).

Se o nível de interesse em um avatar remoto deixar de incluir dados faciais, o jogo desativa a sincronização labial e o movimento dos olhos. Naquela cópia, os visemas, as piscadas, o movimento dos olhos e os valores de [rastreamento facial via OSC](/avatars/osc-face-tracking) deixam de ser atualizados até que o jogador volte a estar perto e dentro do campo de visão. Considere esse comportamento ao criar efeitos que dependam dos parâmetros de rastreamento facial, pois quem visualiza a cena não verá o movimento desses efeitos em avatares distantes ou atrás da câmera.

## Tópicos relacionados [#related]

[Parâmetros do Animator](/avatars/animator-parameters) apresenta `IsAnimatorEnabled` e os demais parâmetros principais, [Lookalikes](/avatars/lookalikes) explica o que os clientes exibem no lugar de um avatar oculto, [OSC](/avatars/osc) apresenta os demais recursos disponíveis via OSC e [CVR Avatar](/cck/components/cvr-avatar) é o componente em que se define o View Position.
