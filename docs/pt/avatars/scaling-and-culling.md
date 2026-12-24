---
title: "Escala e culling"
description: "Escala universal de avatares na build atual do jogo, com limites, aplicação, animações de escala legadas e endereços OSC, além do culling e da redução dos dados de rede de avatares remotos."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

O jogo permite redimensionar qualquer avatar, inclusive os que não têm menu próprio de escala. Cada cliente também pode ocultar avatares remotos ou receber menos dados de rede deles quando não precisa exibi-los em detalhe. Essas regras afetam a escala da raiz, o Animator e as expressões faciais do avatar na tela dos outros jogadores.

## Escala universal [#universal-scaling]

A escala universal permite que o jogador escolha a altura de qualquer avatar. A altura corresponde à posição dos olhos, em metros. Ao carregar o avatar, o jogo usa a coordenada Y de View Position em [CVR Avatar](/cck/components/cvr-avatar) como altura natural dos olhos e calcula todas as escalas a partir dela. A lógica de escala fica em `ABI_RC.Systems.AvatarScaling.UniversalScaling` e `ABI_RC.Core.Player.PlayerSetup`, em `Assembly-CSharp.dll`.

### Limites [#range]

A faixa permitida depende da origem da solicitação.

| Origem | Faixa | Uso |
|--------|-------|---------|
| User | `0.2` m a `5` m, ou a faixa mais estreita definida por uma regra do mundo | Controle deslizante Avatar Scale, gesto de escala, ação de redefinição de altura e botão Copy Height na página de um jogador |
| External | `0.01` m a `10000` m, ou a faixa do mundo, se definida | Endereço OSC `/avatar/eyeheight` e mods |
| World | `0.01` m a `10000` m | Regras do mundo |

Uma regra do mundo pode impedir o ajuste manual de escala ou restringir a faixa disponível ao jogador, com ambos os limites contidos no intervalo de `0.2` a `5` m. As regras deixam de valer ao sair do mundo. Se o mundo tiver definido a altura, o jogo restaura a escolhida pelo jogador. Na build atual, só mods definem essas regras. O CCK, Lua e WASM não oferecem esse recurso. Enquanto o ajuste manual estiver desabilitado, o jogo ignora solicitações do jogador e via OSC. Scripts podem consultar a altura (`Avatar` com `GetHeight` em Lua e os métodos `GetInitialHeight` e `GetCurrentHeight` em WASM), mas não alterá-la. Consulte [Bindings do CVR](/wasm/api/cvr-bindings).

### Aplicação da escala [#how-the-scale-is-applied]

No cliente local, o jogo grava a `localScale` da raiz do avatar a cada quadro.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` é a escala da raiz enviada com o avatar. Como o jogo usa apenas o eixo Y, uma escala não uniforme se torna uniforme enquanto a escala universal estiver ativa. Após a alteração, o jogo redimensiona o collider do personagem, com mínimo de `0.05`, o espaço de jogo, a câmera portátil, os menus e os raios dos controles.

A altura dos olhos segue nos dados de rede da raiz. Os outros clientes usam a altura dos olhos e a escala da raiz das respectivas cópias do avatar para aplicar a mesma regra. Também dimensionam a cápsula do jogador para uma altura de pelo menos `0.5` m e um raio de `height / 6`, com mínimo de `0.05` m. Como a escala remota depende do rig de IK da rede, ela só é aplicada a avatares humanoides.

| Chave da configuração | Padrão | Significado |
|-------------|---------|---------|
| `AvatarHeight` | `0` (nenhuma altura salva) | Última altura escolhida, em metros. |
| `AvatarScalingPersistHeight` | `false` | Preserva a altura ao trocar de avatar. Com a opção desativada, cada avatar começa com a própria altura dos olhos. |
| `AvatarScalingSmooth` | `false` | Aplica uma transição suave até a nova altura. |
| `GestureAvatarScale` | `2` | Gesto de escala em VR. `0` desativa, `1` usa a empunhadura e `2` usa a empunhadura e o gatilho. |
| `GestureAvatarScaleInvert` | `false` | Inverte o movimento das mãos que aumenta ou diminui a escala. |
| `ControlScalingDetectLegacy` | `true` | Detecta animações de escala, conforme descrito abaixo. |

### Animações de escala legadas [#legacy-scaling-animations]

Avatares antigos podem animar a `localScale` da raiz a partir de um botão de alternância ou controle deslizante do menu. Para evitar conflito com a escala universal, o jogo detecta essas alterações. Se a detecção de escala legada estiver ativa e a escala da raiz mudar para um valor que o jogo não gravou mais de um segundo após a última alteração de escala universal, o jogo entra no modo legado. Nesse modo, a animação passa a controlar a escala da raiz e a altura armazenada é ajustada para corresponder a ela (`initialEyeHeight * animatedScale.y / InitialScale.y`). Como essa é a altura enviada pela rede, os outros jogadores também veem o tamanho animado.

Na próxima solicitação pelo controle deslizante, pelo gesto ou por OSC, a escala universal volta a controlar a raiz e substitui a animação. Se a detecção de escala legada estiver desativada, as animações de escala da raiz não produzem efeito. Como a detecção também fica suspensa durante o primeiro segundo após o carregamento do avatar, a escala universal substitui qualquer escala da raiz definida por um estado padrão.

### Endereços OSC [#osc-endpoints]

O módulo de avatar do OSC expõe a escala. Os valores de somente leitura também aparecem no OSCQuery. Os demais endereços estão descritos em [Rastreamento facial via OSC](/avatars/osc-face-tracking).

| Endereço | Direção | Tipo | Significado |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | entrada e saída | float | Altura atual dos olhos, em metros. Um valor de ponto flutuante recebido define a altura como solicitação externa. O jogo envia o valor quando a altura muda e após uma troca de avatar. |
| `/avatar/eyeheightmin` | saída | float | Altura mínima que o jogador pode escolher. |
| `/avatar/eyeheightmax` | saída | float | Altura máxima que o jogador pode escolher. |
| `/avatar/eyeheightscalingallowed` | saída | bool | `false` quando uma regra do mundo proíbe o ajuste de escala. Nesse caso, o jogo ignora escritas em `/avatar/eyeheight`. |

### Configuração do avatar para escala universal [#what-to-do-as-a-creator]

1. Posicione View Position de [CVR Avatar](/cck/components/cvr-avatar) na altura dos olhos. Esse ponto define a referência de escala. Se ficar alto demais, o avatar ficará pequeno demais em qualquer altura escolhida.
2. Remova os botões e controles deslizantes que animam a escala da raiz. A escala universal atende a todos os jogadores, enquanto quem desativa a detecção de escala legada não vê essas animações.
3. Para redimensionar apenas uma parte do avatar, anime um objeto filho. O jogo só substitui a escala da raiz.

## Culling de avatares remotos [#remote-avatar-culling]

Cada cliente decide, para cada jogador remoto, se deve exibir o avatar e quantos dados deve solicitar pela rede. A lógica fica em `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` e no respectivo `CullingJob`, ambos em `Assembly-CSharp.dll`.

### Câmeras consideradas [#cameras-that-count]

O jogo avalia cada jogador remoto em relação a uma lista de câmeras que inclui a visão do jogador local, identificada pelo Audio Listener ativo, e até oito câmeras marcadas como importantes. A câmera portátil e a câmera de trajetória se registram como importantes. Assim, os avatares filmados por elas contam como visíveis mesmo quando o jogador olha para outro lado. A lista só inclui câmeras ativas e habilitadas, sem incluir espelhos.

Um jogador está no campo de visão se a raiz estiver a até `3` m de qualquer câmera considerada ou a um ângulo de menos de aproximadamente 101 graus em relação à direção frontal de uma delas, com produto escalar de pelo menos `-0.2`. O teste usa um cone amplo em vez do frustum da câmera. As regras abaixo usam a distância até a câmera considerada mais próxima.

### Critérios de culling [#why-an-avatar-gets-culled]

A ocultação de avatares depende das opções do filtro de conteúdo de quem vê a cena. Com as três opções desativadas, o culling não oculta avatares.

| Motivo | Chave da configuração | Padrão | Regra |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, distância em `ContentFilterBlockAvatarsAtDistanceDistance` | desativada, `10` m | Oculta além da distância configurada. O avatar só volta a aparecer quando estiver `0.5` m para dentro desse limite. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | desativada | Oculta enquanto estiver fora do campo de visão. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, quantidade em `ContentFilterBlockAvatarsMaximumLimit` | desativada, `10` | Exibe apenas os avatares mais próximos, até o limite. Avatares já exibidos têm uma vantagem de `1.5` m para evitar alternância constante perto do limite. |

Amigos ficam isentos do culling por distância ou classificação, a menos que o jogador local ative `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`. Amigos isentos não contam para o limite de classificação.

As placas de identificação têm culling independente. A placa aparece enquanto o jogador está no campo de visão e a até `25` m.

### Sequência de culling de um avatar [#what-happens-when-an-avatar-is-culled]

1. No quadro em que o jogo decide ocultar o avatar, ele define o parâmetro principal `IsAnimatorEnabled` como `false`, e o Animator ainda executa uma avaliação com esse valor. Use o parâmetro para colocar o avatar em um estado apropriado para permanecer congelado. Consulte [Parâmetros do Animator](/avatars/animator-parameters).
2. No quadro seguinte, o GameObject raiz do avatar é desativado. O Animator preserva o estado enquanto está desativado.
3. Enquanto o avatar está oculto, o cliente deixa de aplicar os parâmetros principais do pacote de movimento e cancela a inscrição no fluxo de [Advanced Avatar Settings](/avatars/aas-bookkeeping) do jogador.
4. Quando o avatar volta a ser exibido, a raiz é reativada, `IsAnimatorEnabled` volta a `true`, os valores de AAS armazenados são aplicados, todos os parâmetros principais são regravados e `CancelEmote` é forçado por um quadro.

Com a raiz inativa, param o Animator, Dynamic Bones, Magica Cloth (consulte [Dinâmica](/avatars/dynamics)), constraints do Unity, partículas, fontes de áudio, luzes, scripts Lua, atualizações de Custom Render Texture e tudo que só executa com o GameObject ativo. Continuam em execução os elementos que ficam fora do avatar, como a voz, o collider da cápsula do jogador (ainda redimensionado pela altura recebida pela rede), a placa de identificação, a posição da raiz e o recebimento de dados de rede com interesse reduzido.

Se um avatar permanecer oculto por distância ou classificação por mais tempo que `ExperimentalDormantAvatarSeconds` (padrão de `60`), o jogo o descarrega por completo. Quando o avatar volta ao alcance, o jogo o baixa e monta novamente. O culling por campo de visão nunca descarrega o avatar.

Avatares remotos visíveis continuam sujeitos ao culling do Unity. O jogo configura o Animator como Cull Update Transforms, de modo que a máquina de estados continua em execução fora da tela, mas os ossos deixam de ser atualizados enquanto nenhum renderizador do avatar estiver visível.

## Níveis de interesse para IK pela rede [#network-ik-interest]

Independentemente da ocultação, cada cliente informa ao servidor o nível de interesse nos dados de cada jogador remoto. O cálculo usa a distância à câmera considerada mais próxima, se o avatar está sendo exibido e se está no campo de visão. Uma histerese de `0.5` m evita oscilações. O cliente envia alterações no máximo uma vez a cada `0.15` s, e o servidor reduz o tamanho e a frequência dos pacotes de IK do jogador conforme o interesse, de forma semelhante ao controle de fluxo de voz.

O cliente só solicita dados faciais, oculares e dos dedos para jogadores no campo de visão. À medida que o interesse diminui, os dados faciais e oculares são cortados primeiro, seguidos pelos dedos. Nos níveis mais baixos, pouco além da raiz segue no pacote, com frequência limitada para as atualizações dos músculos do corpo. Avatares ocultos recebem um nível reduzido próprio. Os limites exatos de distância pertencem ao protocolo do servidor e não estão expostos em `Assembly-CSharp.dll`.

Se o nível de interesse de um avatar remoto deixar de incluir dados faciais, o jogo desativa os componentes de sincronização labial e movimento dos olhos. Nessa cópia, os visemas, as piscadas, os movimentos dos olhos e os valores de [rastreamento facial via OSC](/avatars/osc-face-tracking) param de atualizar até o jogador voltar a estar perto e no campo de visão. Considere esse comportamento ao criar efeitos que dependam de parâmetros faciais. Quem vê a cena não verá esses efeitos se o avatar estiver longe ou atrás da câmera.

## Tópicos relacionados [#related]

[Parâmetros do Animator](/avatars/animator-parameters) lista `IsAnimatorEnabled` e os demais parâmetros principais. [Rastreamento facial via OSC](/avatars/osc-face-tracking) descreve os outros recursos OSC, e [CVR Avatar](/cck/components/cvr-avatar) é o componente em que se define View Position.
