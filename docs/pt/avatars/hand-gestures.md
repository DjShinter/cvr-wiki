---
title: "Gestos das mãos"
description: "Valores que o ChilloutVR escreve em GestureLeft e GestureRight, como cada controle de VR, modo desktop e gamepad os geram e como o Lookalike exibe mãos."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "51173e6f70c1"
---

O jogo escreve o gesto de cada mão em `GestureLeft` e `GestureRight` como um valor de ponto flutuante de `-1` a `6`. O valor `-1` representa a mão aberta, `0` a posição neutra, o intervalo de `0` a `1` o fechamento gradual do punho e os valores de `2` a `6` representam, respectivamente, polegar para cima, gesto de pistola, dedo indicador apontado, sinal de vitória e gesto do rock. Os botões e a flexão dos dedos que produzem cada valor dependem do tipo de controle, como mostram as seções a seguir.

## Valores dos gestos [#gesture-values]

Estes são os valores e os nomes dos gestos usados pelo CCK:

| Valor | Gesto |
| --- | --- |
| `-1` | Mão aberta |
| `0` | Posição neutra |
| `0` a `1` | Fechamento gradual do punho (`1` representa o punho totalmente fechado) |
| `2` | Polegar para cima |
| `3` | Gesto de pistola |
| `4` | Dedo indicador apontado |
| `5` | Sinal de vitória (sinal de paz) |
| `6` | Gesto do rock |

`GestureLeftIdx` e `GestureRightIdx` armazenam o mesmo valor arredondado para um número inteiro (consulte [Parâmetros do Animator](/avatars/animator-parameters/)). Em Lua, esses valores podem ser lidos por meio de `Player.Core` (consulte [PlayerAPI](/lua/api/player-api#gesture-values)).

## Detecção de gestos por dispositivo [#per-device-behaviour]

Em VR, o jogo seleciona um dos três esquemas de detecção conforme o tipo de controle de cada mão. Os controles Valve Index e o rastreamento de mãos em XR usam a flexão dos dedos, os controles Vive e Windows Mixed Reality usam o trackpad e os demais controles (como os do tipo Touch) usam o esquema padrão.

### Esquema padrão (controles do tipo Touch) [#default-touch-style-controllers]

O esquema padrão vale para dispositivos fora das categorias Index, rastreamento de mãos, Vive e Mixed Reality. O jogo verifica se o polegar está apoiado no analógico ou em um dos dois botões frontais, se há algum toque ou pressão no gatilho e se há algum toque ou pressão no botão de empunhadura.

| Toque do polegar | Gatilho | Empunhadura | Gesto |
| --- | --- | --- | --- |
| não | não | não | `-1` mão aberta |
| sim | sim | sim | fechamento gradual do punho, conforme o valor da empunhadura |
| não | sim | `> 0.5` | `2` polegar para cima |
| não | não | `> 0.5` | `3` gesto de pistola |
| sim | não | `> 0.5` | `4` dedo indicador apontado |
| sim | não | não | `5` sinal de vitória |
| sim | `> 0.5` | não | `6` gesto do rock |

Qualquer outra combinação resulta em `0`. O fechamento gradual do punho exige que as três entradas estejam ativas e acompanha o eixo da empunhadura, independentemente do valor do gatilho depois de acionado.

### Vive e Windows Mixed Reality [#vive-and-windows-mixed-reality]

O jogo interpreta a posição no trackpad (`Primary2DAxis`) como um ângulo e escolhe o gesto conforme o setor em que o polegar está. Dentro da zona morta no centro do trackpad (30% do raio), o gatilho controla o fechamento gradual do punho. Se a pressão na empunhadura ultrapassar `0.5` sem um clique no trackpad, o valor do gesto será `-1`.

| Setor do trackpad | Mão esquerda | Mão direita |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` e `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| dentro da zona morta, sem clique | valor do gatilho | valor do gatilho |
| empunhadura `> 0.5`, sem clique | `-1` | `-1` |

### Index e rastreamento de mãos em XR [#index-and-xr-hand-tracking]

O jogo compara o grau de flexão dos cinco dedos (de `0`, estendido, a `1`, totalmente flexionado) com os limiares `0.5` e `0.75`:

| Flexão dos dedos | Gesto |
| --- | --- |
| Os cinco abaixo de `0.5` | `-1` mão aberta |
| Polegar abaixo de `0.5`, os outros quatro em `0.75` ou acima | `2` polegar para cima |
| Polegar e indicador abaixo de `0.5`, os outros três em `0.75` ou acima | `3` gesto de pistola |
| Indicador abaixo de `0.5`, os outros quatro em `0.75` ou acima | `4` dedo indicador apontado |
| Indicador e médio abaixo de `0.5`, polegar, anelar e mindinho em `0.75` ou acima | `5` sinal de vitória |
| Médio abaixo de `0.5`, os outros quatro em `0.75` ou acima | `6` |
| Indicador e mindinho abaixo de `0.75`, médio em `0.5` ou acima, polegar e anelar em `0.75` ou acima | `6` gesto do rock |
| Qualquer outra posição com algum dedo em `0.75` ou acima | valor do gatilho (fechamento gradual do punho) |
| Demais casos | o valor anterior é mantido |

Nos controles Index, o gesto segue a tabela enquanto Finger Gesture Recognition (em Settings > Controls > VR Finger Tracking, ativada por padrão) ou a entrada de gestos por rastreamento esquelético estiver ativa. A entrada de gestos por rastreamento esquelético começa desativada nos controles Index. Para alternar esse modo, pressione o botão primário do controle esquerdo (com o modo de uma mão desativado) ou acione o comando `ControllerToggleGestures` no SteamVR. A ativação também desliga o rastreamento individual dos dedos, e o HUD exibe um aviso a cada alternância, salvo quando Skeletal Input Change estiver desativada em Settings > User Interface > HUD Notifications. Com os dois recursos desativados, o gesto mantém o último valor.

No rastreamento de mãos em XR, o gesto segue a tabela enquanto a entrada de gestos por rastreamento esquelético e a opção Enable Hand Gestures (em Settings > Experimental > OpenXR Hand Tracking, ativada por padrão) estiverem ativas. Nesse caso, a entrada de gestos por rastreamento esquelético começa ativada. Para alterná-la, faça uma pinça com o mindinho da mão direita, com a palma voltada para o headset. O gesto também mantém o último valor enquanto a palma da mão estiver voltada para o headset ou enquanto uma pinça iniciada nessa posição for mantida, pois o jogo interpreta essas pinças como acionamentos de botões.

No SteamVR, também é possível atribuir um botão ao comando `ControllerLockGestures`, que congela os gestos das duas mãos até o próximo acionamento.

### Modo desktop e gamepad [#desktop-and-gamepad]

Com os comandos padrão, mantenha pressionado o Shift esquerdo para a mão esquerda ou o Shift direito para a mão direita e pressione uma tecla numérica de 1 a 8. O valor do gesto é o número da tecla menos dois. A tecla 1 corresponde à mão aberta (`-1`), 2 à posição neutra (`0`), 3 ao punho totalmente fechado (`1`), 4 ao polegar para cima, 5 ao gesto de pistola, 6 ao dedo indicador apontado, 7 ao sinal de vitória e 8 ao gesto do rock. O gesto permanece até a seleção de outro, então Shift e 2 retornam a mão à posição neutra. No gamepad, mantenha pressionado o botão superior esquerdo ou direito e pressione o direcional digital. As oito direções, em sentido horário a partir de cima, correspondem aos números de 1 a 8. Essa é a maneira mais rápida de testar as animações de gestos sem um headset.

## Gestos quando o avatar não está visível [#when-a-viewer-doesnt-see-your-avatar]

Quando um avatar está bloqueado, filtrado, ainda em carregamento ou oculto pela distância para outro jogador, esse jogador vê o [Lookalike](/avatars/lookalikes) ou a figura substituta. Nenhum dos dois lê `GestureLeft` ou `GestureRight`. Ambos reproduzem a pose dos dedos do avatar a partir dos dados de IK recebidos pela rede. Os efeitos das animações de gestos ou do rastreamento dos dedos sobre os dedos do avatar também aparecem nessas figuras, desde que o cliente de quem as visualiza receba os dados dos dedos. Para isso, o jogador precisa estar no campo de visão e suficientemente próximo. Quando um jogador aparece como Lookalike por estar oculto pela distância ou pela classificação por distância, o cliente de quem o visualiza solicita somente os dados do corpo, e os dedos deixam de acompanhar a pose.
