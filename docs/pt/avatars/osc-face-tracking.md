---
title: "Rastreamento facial via OSC"
description: "Rastreamento facial via OSC: valores float em /avatar/parameters, nomes oculares e de Unified Expressions, prefixo v2/, OSCQuery e bloco de dados faciais."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "02034ee2f5f5"
---

Aplicativos de rastreamento facial no computador podem controlar o rosto do avatar via OSC de duas formas: com valores individuais de ponto flutuante em `/avatar/parameters/<Name>` ou com um único bloco de dados binários de 102 bytes em `/tracking/face/v1`. O jogo lê os dados em qualquer um dos formatos quando o OSC é selecionado como módulo de rastreamento facial, e o avatar reproduz as expressões por meio dos componentes [CVR Face Tracking](/cck/components/cvr-face-tracking). Esta página lista os nomes dos parâmetros e a ordem dos bytes. As portas e os demais recursos do OSC estão em [OSC](/avatars/osc/).

## Ativação do rastreamento facial [#turning-it-on]

Selecione OSC em Settings > Implementation > Face tracking > Eye Tracking Module e Mouth Tracking Module. É possível selecionar cada módulo de forma independente. O próprio OSC também precisa estar ativado (consulte [OSC](/avatars/osc/)). O módulo OSC só indica que há dados disponíveis enquanto o servidor OSC está em execução. Após 5 s sem receber um valor reconhecido, o módulo deixa de indicar a disponibilidade dos dados até a chegada de novos valores. Os tipos Local Player Eye Tracking e Local Player Mouth Tracking de [fluxo de parâmetros](/avatars/parameter-streams/) consultam esse mesmo estado.

## Valores de ponto flutuante no Animator e no rastreamento facial [#floats-feed-the-animator-and-face-tracking]

Cada valor de ponto flutuante enviado a `/avatar/parameters/<Name>` tem dois efeitos. Assim como nas demais escritas via OSC, o jogo grava o valor no parâmetro do Animator com esse nome exato, se o avatar o declarar. O jogo também encaminha o valor aos módulos OSC de rastreamento facial ativos, que identificam a expressão pelo último trecho do nome, após a última `/`. Assim, tanto `/avatar/parameters/EyeLidRight` quanto `/avatar/parameters/v2/EyeLidRight` controlam o valor de rastreamento facial de `EyeLidRight`, mesmo que o Animator não declare nenhum dos dois nomes.

Para o Animator, vale o nome completo. `v2/EyeLidRight` grava apenas no parâmetro chamado exatamente `v2/EyeLidRight`. Desse modo, os nomes com prefixo nunca entram em conflito com os parâmetros sem prefixo do avatar. Valores inteiros e booleanos, assim como mensagens sem argumento, afetam apenas o parâmetro do Animator. O rastreamento facial aceita somente valores de ponto flutuante.

## Parâmetros dos olhos e das sobrancelhas [#eye-and-brow-parameters]

O módulo OSC de rastreamento ocular reconhece os seguintes nomes:

| Parâmetro | Efeito |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Direção do olhar de cada olho, de `-1` a `1`. O módulo combina os valores para determinar o ponto para onde o avatar olha e usa o sinal de cada valor para separar as expressões de olhar à esquerda, à direita, para cima e para baixo. |
| `EyeLidRight`, `EyeLidLeft` | Em `0`, o olho está fechado, em `0.75`, está aberto e relaxado, e em `1`, está bem aberto. O fechamento vai de `0.75` a `0` e a abertura acentuada vai de `0.75` a `1`. |
| `EyeSquintRight`, `EyeSquintLeft` | Movimento de semicerrar os olhos. O módulo aplica o valor diretamente. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Tamanho da pupila de cada olho. O módulo registra o menor e o maior valor recebidos. Valores acima do ponto médio do intervalo controlam a dilatação da pupila, e valores abaixo dele controlam a contração. |
| `BrowPinchRight`, `BrowPinchLeft` | Aproximação das sobrancelhas. |
| `BrowLowererRight`, `BrowLowererLeft` | Abaixamento da sobrancelha. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Elevação da extremidade interna da sobrancelha. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Elevação da extremidade externa da sobrancelha. |

`PupilDiameterRight` e `PupilDiameterLeft` substituem o parâmetro único `PupilDilation` das builds anteriores do jogo. Como o módulo determina o intervalo em tempo de execução, os primeiros valores após a inicialização podem produzir níveis irregulares de dilatação e contração.

## Boca, mandíbula e língua (Unified Expressions) [#mouth-jaw-and-tongue-unified-expressions]

O módulo OSC de rastreamento da boca associa cada nome de Unified Expressions v2 a uma expressão da boca. Os nomes reconhecidos são:

```text
NoseSneerRight       NoseSneerLeft
NasalDilationRight   NasalDilationLeft
NasalConstrictRight  NasalConstrictLeft
CheekSquintRight     CheekSquintLeft
JawOpen              MouthClosed
JawClench            JawMandibleRaise
LipSuckUpperRight    LipSuckUpperLeft
LipSuckLowerRight    LipSuckLowerLeft
LipSuckCornerRight   LipSuckCornerLeft
LipFunnelUpperRight  LipFunnelUpperLeft
LipFunnelLowerRight  LipFunnelLowerLeft
LipPuckerUpperRight  LipPuckerUpperLeft
LipPuckerLowerRight  LipPuckerLowerLeft
MouthUpperUpRight    MouthUpperUpLeft
MouthLowerDownRight  MouthLowerDownLeft
MouthUpperDeepenRight MouthUpperDeepenLeft
MouthCornerPullRight MouthCornerPullLeft
MouthCornerSlantRight MouthCornerSlantLeft
MouthDimpleRight     MouthDimpleLeft
MouthFrownRight      MouthFrownLeft
MouthStretchRight    MouthStretchLeft
MouthRaiserUpper     MouthRaiserLower
MouthPressRight      MouthPressLeft
MouthTightenerRight  MouthTightenerLeft
TongueOut            TongueRoll
TongueTwistRight     TongueTwistLeft
SoftPalateClose      ThroatSwallow
NeckFlexRight        NeckFlexLeft
```

`SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` e `NeckFlexLeft` são novos na build atual do jogo.

### Parâmetros da boca com sinal [#signed-mouth-parameters]

Alguns parâmetros recebem um único valor de ponto flutuante com sinal. O módulo direciona o valor a uma de duas expressões conforme o sinal:

| Parâmetro | Efeito do valor positivo | Efeito do valor negativo |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | infla a bochecha direita | puxa a bochecha direita para dentro |
| `CheekPuffSuckLeft` | infla a bochecha esquerda | puxa a bochecha esquerda para dentro |
| `JawX` | mandíbula para a direita | mandíbula para a esquerda |
| `JawZ` | mandíbula para a frente | mandíbula para trás |
| `MouthUpperX` | parte superior da boca para a direita | parte superior da boca para a esquerda |
| `MouthLowerX` | parte inferior da boca para a direita | parte inferior da boca para a esquerda |
| `TongueX` | língua para a direita | língua para a esquerda |
| `TongueY` | língua para cima | língua para baixo |
| `TongueArchY` | língua arqueada para cima | língua arqueada para baixo |
| `TongueShape` | forma positiva da língua | forma negativa da língua |

Se o avatar declarar um desses nomes, o parâmetro do Animator ainda recebe o valor original de ponto flutuante com o sinal preservado. A separação ocorre somente no rastreamento facial.

## OSCQuery [#oscquery]

O OSCQuery lista todos os parâmetros declarados pelo avatar em `/avatar/parameters/`. Enquanto o módulo OSC de rastreamento ocular está em execução, também lista `v2/EyeLeftX`, `v2/EyeLeftY`, `v2/EyeRightX`, `v2/EyeRightY`, `v2/EyeLidRight` e `v2/EyeLidLeft`. Se o avatar tiver um componente CVR Face Tracking, o OSCQuery acrescenta os demais nomes de parâmetros oculares com prefixo `v2/` (`v2/EyeSquintRight`, `v2/PupilDiameterRight` e outros) enquanto o módulo ocular OSC estiver em execução. Também acrescenta todos os nomes de parâmetros da boca com prefixo `v2/` enquanto o módulo da boca estiver em execução. Um nome é omitido quando algum dos parâmetros do próprio avatar já termina com esse nome. Assim, um aplicativo compatível com OSCQuery encontra um canal para cada forma de expressão facial, mesmo que o avatar não declare todos os parâmetros.

O OSCQuery também lista `/avatar/avatarfullfacetracking`, um booleano de somente leitura que é verdadeiro quando o avatar tem um componente CVR Face Tracking, nenhum parâmetro sincronizado tem um nome que começa com `v2/` ou contém `/v2/` e pelo menos um dos módulos OSC de rastreamento ocular ou da boca está em execução. O aplicativo que envia os dados pode consultar esse sinalizador (o jogo também o envia após cada troca de avatar) para escolher entre o bloco de dados faciais e o canal `/avatar/parameters/`.

## Bloco de dados faciais [#face-blob]

O jogo também recebe dados de rastreamento facial em uma única mensagem OSC no endereço `/tracking/face/v1`, cujo único argumento é um bloco de dados binários de exatamente 102 bytes, um byte por forma de Unified Expressions, com valores de `0` a `255` convertidos para o intervalo de `0` a `1`. O módulo OSC de rastreamento ocular lê os primeiros 26 bytes e o módulo OSC de rastreamento da boca lê os 76 restantes. O jogo ignora blocos de qualquer outro tamanho e mensagens com mais de um argumento. Se vários blocos chegarem no mesmo quadro, apenas o mais recente é usado. A direção do olhar é calculada a partir das quatro formas de expressão que indicam para onde cada olho olha.

| Bytes | Formas, em ordem |
|-------|------------------|
| `0` a `7` | EyeLookOutRight, EyeLookInRight, EyeLookUpRight, EyeLookDownRight, EyeLookOutLeft, EyeLookInLeft, EyeLookUpLeft, EyeLookDownLeft |
| `8` a `9` | EyeClosedRight, EyeClosedLeft |
| `10` a `13` | EyeDilationRight, EyeDilationLeft, EyeConstrictRight, EyeConstrictLeft |
| `14` a `17` | EyeSquintRight, EyeSquintLeft, EyeWideRight, EyeWideLeft |
| `18` a `25` | BrowPinchRight, BrowPinchLeft, BrowLowererRight, BrowLowererLeft, BrowInnerUpRight, BrowInnerUpLeft, BrowOuterUpRight, BrowOuterUpLeft |
| `26` a `35` | NasalDilationRight, NasalDilationLeft, NasalConstrictRight, NasalConstrictLeft, CheekSquintRight, CheekSquintLeft, CheekPuffRight, CheekPuffLeft, CheekSuckRight, CheekSuckLeft |
| `36` a `43` | JawOpen, JawRight, JawLeft, JawForward, JawBackward, JawClench, JawMandibleRaise, MouthClosed |
| `44` a `57` | LipSuckUpperRight, LipSuckUpperLeft, LipSuckLowerRight, LipSuckLowerLeft, LipSuckCornerRight, LipSuckCornerLeft, LipFunnelUpperRight, LipFunnelUpperLeft, LipFunnelLowerRight, LipFunnelLowerLeft, LipPuckerUpperRight, LipPuckerUpperLeft, LipPuckerLowerRight, LipPuckerLowerLeft |
| `58` a `65` | MouthUpperUpRight, MouthUpperUpLeft, MouthUpperDeepenRight, MouthUpperDeepenLeft, NoseSneerRight, NoseSneerLeft, MouthLowerDownRight, MouthLowerDownLeft |
| `66` a `85` | MouthUpperRight, MouthUpperLeft, MouthLowerRight, MouthLowerLeft, MouthCornerPullRight, MouthCornerPullLeft, MouthCornerSlantRight, MouthCornerSlantLeft, MouthFrownRight, MouthFrownLeft, MouthStretchRight, MouthStretchLeft, MouthDimpleRight, MouthDimpleLeft, MouthRaiserUpper, MouthRaiserLower, MouthPressRight, MouthPressLeft, MouthTightenerRight, MouthTightenerLeft |
| `86` a `101` | TongueOut, TongueUp, TongueDown, TongueRight, TongueLeft, TongueRoll, TongueBendDown, TongueCurlUp, TongueSquish, TongueFlat, TongueTwistRight, TongueTwistLeft, SoftPalateClose, ThroatSwallow, NeckFlexRight, NeckFlexLeft |

## Teste do rastreamento facial [#testing]

Ative Settings > Implementation > OSC > Enable Verbose Logging e procure no log do jogo a linha `[Receiving] Found handler and Queued action for /tracking/face/v1` ou os endereços dos parâmetros do avatar (consulte [OSC](/avatars/osc/#testing-your-setup)). Os outros jogadores só veem os movimentos do rosto do avatar quando estão próximos e olhando para ele. Consulte [Escala e culling](/avatars/scaling-and-culling/#network-ik-interest).
