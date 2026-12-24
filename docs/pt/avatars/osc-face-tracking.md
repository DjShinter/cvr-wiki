---
title: "Rastreamento facial via OSC"
description: "Distribuição dos parâmetros OSC entre o Animator e o buffer de rastreamento facial, com a lista completa de parâmetros de Unified Expressions reconhecidos pelo ChilloutVR para olhos, sobrancelhas, boca, mandíbula e língua."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "171e8157dead"
---

Ao receber um valor de ponto flutuante pelo endereço OSC `/avatar/parameters/<Name>`, o jogo o coloca em duas filas, uma para os parâmetros do Animator do avatar e outra para o rastreamento facial. Quando o rastreamento facial usa o módulo OSC dos olhos ou da boca, os parâmetros desta página controlam as expressões mesmo que o Animator não os declare. Os valores OSC dos tipos `int` e `bool` atualizam apenas o parâmetro do Animator. Cada módulo OSC deixa de indicar que há dados disponíveis se passar 5 s sem receber um parâmetro que reconheça.

## Distribuição dos valores entre as filas [#how-the-dual-write-works]

`OSCAvatarModule.HandleIncoming` examina o endereço da mensagem e o tipo do valor recebido.

```csharp
if (address.StartsWith("/avatar/parameters/"))
{
    string name = address.Substring("/avatar/parameters/".Length);

    if (arg is int   i) _avatarIntParamQueue.Enqueue(...);
    if (arg is float f)
    {
        _avatarFloatParamQueue.Enqueue(...);
        _faceTrackingParamQueue.Enqueue(new FaceTrackingParameterPayload(name, f));
    }
    if (arg is bool  b) _avatarBoolParamQueue.Enqueue(...);
    // a message with no argument goes to _avatarNullParamQueue and is applied as 1.0
}
```

Para calcular o hash usado no rastreamento facial, o módulo divide o caminho pelo separador `/` e usa apenas o último segmento.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Por isso, `/avatar/parameters/EyeLidRight` e `/avatar/parameters/v2/EyeLidRight` produzem o mesmo hash no rastreamento facial. A fila do Animator usa como nome do parâmetro todo o trecho após o endereço base (`v2/EyeLidRight`). Assim, um nome com prefixo no estilo VRC só coincide com um parâmetro do Animator se o controlador declarar o nome completo com o prefixo, como `v2/Foo`.

Toda escrita no Animator passa por `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, conforme descrito em [Escrita de parâmetros](/avatars/parameter-setters/).

## Parâmetros dos olhos e das sobrancelhas [#eye-and-brow-parameters]

O módulo OSC de rastreamento ocular (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) reconhece os parâmetros da tabela.

| Parâmetro | Efeito |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Direção do olhar de cada olho, de `-1` a `1`. O módulo combina os valores para determinar o ponto para onde o avatar olha e usa o sinal de cada valor para distinguir as expressões de olhar à esquerda, à direita, para cima e para baixo. |
| `EyeLidRight`, `EyeLidLeft` | O módulo calcula a intensidade da piscada com `InverseLerp(0.75, 0, value)` (o olho fica totalmente fechado em `0`) e a abertura acentuada do olho com `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Movimento de semicerrar os olhos. O módulo aplica o valor sem alterações. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Diâmetro da pupila de cada olho. O módulo registra o menor e o maior valor recebidos e usa o ponto médio desse intervalo como referência. Valores acima dele controlam a dilatação da pupila, enquanto os inferiores controlam a contração. |
| `BrowPinchRight`, `BrowPinchLeft` | Aproximação das sobrancelhas. |
| `BrowLowererRight`, `BrowLowererLeft` | Abaixamento da sobrancelha. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Elevação da extremidade interna da sobrancelha. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Elevação da extremidade externa da sobrancelha. |

`PupilDiameterRight` e `PupilDiameterLeft` substituem o parâmetro único `PupilDilation` das builds anteriores do jogo. Como o módulo determina o intervalo em tempo de execução, as primeiras leituras após a inicialização podem resultar em níveis irregulares de dilatação e contração.

## Boca, mandíbula e língua (Unified Expressions) [#mouth-jaw-tongue-unified-expressions]

O módulo OSC de rastreamento da boca (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) associa cada nome de Unified Expressions v2 a uma expressão da boca. A lista reúne os nomes aceitos pelo módulo.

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

A build atual do jogo acrescenta os parâmetros `SoftPalateClose`, `ThroatSwallow`, `NeckFlexRight` e `NeckFlexLeft`.

### Parâmetros bipolares da boca [#bipolar-mouth-parameters]

Alguns parâmetros recebem um único valor de ponto flutuante com sinal. Conforme o valor seja positivo ou negativo, o módulo o direciona a uma das duas expressões correspondentes de Unified Expressions.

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

Essa separação ocorre apenas no rastreamento facial. O parâmetro do Animator recebe o valor original de ponto flutuante, com o sinal preservado.

## Tempo limite de disponibilidade dos dados [#timeout]

Cada módulo registra o instante em que recebeu o último parâmetro reconhecido. Passados 5 s sem receber outro, `IsDataAvailable()` retorna `false` até a chegada de novos dados. A função também retorna `false` enquanto o servidor OSC estiver inativo.

## Parâmetros expostos via OSCQuery [#oscquery-surface]

Quando o servidor OSC está vinculado a um endereço, `OSCAvatarModule.SetupOSCQuery` expõe todos os parâmetros do avatar em `/avatar/parameters/...`. Se o módulo OSC de rastreamento ocular estiver ativo, o jogo também expõe os parâmetros dos olhos com o prefixo `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` e outros). A mesma regra vale para o módulo OSC de rastreamento da boca, inclusive quando esses nomes não estão declarados no Animator do avatar. Assim, um cliente OSCQuery remoto pode enviar dados de rastreamento facial pelo canal padrão `/avatar/parameters/` sem que o autor do avatar precise declarar cada expressão.

O OSCQuery também lista `/avatar/name`, uma string de somente leitura com o nome do avatar atual, e `/avatar/avatarfullfacetracking`, um booleano de somente leitura. Esse booleano é verdadeiro quando o avatar tem rastreamento facial, nenhum parâmetro sincronizado tem um nome que começa com `v2/` ou contém `/v2/` e pelo menos um dos módulos OSC de rastreamento ocular ou da boca está ativo. O aplicativo que envia os dados pode consultar esse valor para escolher entre o blob facial descrito abaixo e o canal `/avatar/parameters/`.

## Blob de rastreamento facial [#face-blob]

O jogo também recebe dados de rastreamento facial em uma única mensagem OSC no endereço `/tracking/face/v1`. O único argumento é um blob de exatamente 102 bytes, um por forma de Unified Expressions, com valores de 0 a 255 convertidos para o intervalo de 0 a 1. O módulo OSC de rastreamento ocular lê os primeiros 26 bytes e o módulo OSC de rastreamento da boca lê os 76 restantes. O jogo ignora blobs de qualquer outro tamanho e mensagens com mais de um argumento.
