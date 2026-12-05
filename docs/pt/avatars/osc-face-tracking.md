---
title: "Rastreamento facial via OSC"
description: "Como os parâmetros OSC alimentam o Animator e o buffer de rastreamento facial, com a lista completa de parâmetros de Unified Expressions (olhos, sobrancelhas, boca, mandíbula e língua) que os módulos OSC do CVR reconhecem."
tags: [avatars, osc, face-tracking, animator]
source: "ABI_RC.Systems.OSC.Modules.OSCAvatarModule (Assembly-CSharp.dll)"
sourceHash: "8ac23679be27"
---

Cada float enviado via OSC para `/avatar/parameters/<Name>` entra tanto na fila de parâmetros do Animator do avatar quanto na fila de rastreamento facial. Se o módulo OSC de rastreamento dos olhos ou da boca estiver ativo, os nomes desta página controlam o rastreamento facial mesmo que seu Animator não os declare. Valores OSC do tipo `int` e `bool` atualizam apenas o parâmetro do Animator. Os módulos OSC de olhos e boca deixam de sinalizar que há dados disponíveis após 5 s sem receber um parâmetro que reconheçam.

## Como funciona a escrita nas duas filas

`OSCAvatarModule.HandleIncoming` interpreta o endereço e o tipo do valor.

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

O hash dos dados de rastreamento facial vem do último segmento do caminho delimitado por `/`.

```csharp
ParameterHash = Animator.StringToHash(
    name.LastIndexOf('/') == -1 ? name : name.Substring(name.LastIndexOf('/') + 1));
```

Assim, `/avatar/parameters/EyeLidRight` e `/avatar/parameters/v2/EyeLidRight` geram o mesmo hash para o rastreamento facial. A fila do Animator do avatar usa todo o trecho após o endereço base (`v2/EyeLidRight`) como nome do parâmetro. Por isso, nomes com prefixo no estilo VRC ficam separados dos parâmetros sem prefixo no Animator, a menos que você declare um parâmetro com o nome literal `v2/Foo`.

No Animator, a escrita sempre passa por `PlayerSetup.ChangeAnimatorParam(name, value, ParameterChangeSource.OSC)`, como mostra a página [Escrita de parâmetros](/avatars/parameter-setters/).

## Parâmetros dos olhos e das sobrancelhas

O módulo OSC de rastreamento dos olhos (`ABI_RC.Systems.FaceTracking.Impl.OSCEyeTrackingModule`) reconhece os nomes abaixo.

| Parâmetro | Efeito |
| --- | --- |
| `EyeLeftX`, `EyeLeftY`, `EyeRightX`, `EyeRightY` | Direção do olhar de cada olho, de `-1` a `1`. O módulo combina os valores no ponto para onde os olhos olham e os separa pelo sinal para as expressões de olhar para a esquerda, direita, para cima e para baixo. |
| `EyeLidRight`, `EyeLidLeft` | A piscada usa `InverseLerp(0.75, 0, value)` (olho totalmente fechado em `0`), e a abertura do olho usa `InverseLerp(0.75, 1, value)`. |
| `EyeSquintRight`, `EyeSquintLeft` | Semicerrar os olhos. O módulo escreve o valor recebido sem ajustes. |
| `PupilDiameterRight`, `PupilDiameterLeft` | Tamanho da pupila de cada olho. O módulo guarda o menor e o maior valor que recebeu. Acima do ponto médio, o valor controla a dilatação da pupila. Abaixo dele, controla a contração. |
| `BrowPinchRight`, `BrowPinchLeft` | Aproxima as sobrancelhas. |
| `BrowLowererRight`, `BrowLowererLeft` | Abaixa a sobrancelha. |
| `BrowInnerUpRight`, `BrowInnerUpLeft` | Eleva a parte interna da sobrancelha. |
| `BrowOuterUpRight`, `BrowOuterUpLeft` | Eleva a parte externa da sobrancelha. |

`PupilDiameterRight` e `PupilDiameterLeft` substituem o parâmetro único `PupilDilation` das builds anteriores. Como o módulo aprende o intervalo em tempo de execução, os primeiros valores podem produzir resultados irregulares.

## Boca, mandíbula e língua (Unified Expressions)

O módulo OSC de rastreamento da boca (`ABI_RC.Systems.FaceTracking.Impl.OSCMouthTrackingModule`) associa cada nome de Unified Expressions v2 a uma expressão da boca. Ele reconhece os nomes abaixo.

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

### Parâmetros bipolares da boca

Alguns parâmetros recebem um único float com sinal. O módulo usa o sinal para decidir em qual das duas expressões de Unified Expressions escrever.

| Parâmetro | Efeito do valor positivo | Efeito do valor negativo |
|-----------|-----------------------|-----------------------|
| `CheekPuffSuckRight` | infla a bochecha direita | puxa a bochecha direita para dentro |
| `CheekPuffSuckLeft` | infla a bochecha esquerda | puxa a bochecha esquerda para dentro |
| `JawX` | mandíbula para a direita | mandíbula para a esquerda |
| `JawZ` | mandíbula para frente | mandíbula para trás |
| `MouthUpperX` | parte superior da boca para a direita | parte superior da boca para a esquerda |
| `MouthLowerX` | parte inferior da boca para a direita | parte inferior da boca para a esquerda |
| `TongueX` | língua para a direita | língua para a esquerda |
| `TongueY` | língua para cima | língua para baixo |
| `TongueArchY` | língua arqueada para cima | língua arqueada para baixo |
| `TongueShape` | forma positiva da língua | forma negativa da língua |

O parâmetro do Animator recebe o float com sinal sem alterações. A separação só ocorre no rastreamento facial.

## Tempo limite

Os dois módulos registram quando receberam pela última vez um parâmetro que reconhecem. Após 5 s sem receber um deles, `IsDataAvailable()` retorna `false` até chegarem novos dados. O retorno também é `false` enquanto o servidor OSC está fora de operação.

## Parâmetros expostos via OSCQuery

Quando o servidor OSC está associado a um endereço, `OSCAvatarModule.SetupOSCQuery` expõe todos os parâmetros do avatar em `/avatar/parameters/...`. Se o módulo de olhos ativo for o do OSC, o jogo também expõe os nomes dos olhos com o prefixo `v2/` (`v2/EyeLeftX`, `v2/EyeLidRight`, `v2/PupilDiameterRight` e outros). O mesmo vale para o módulo da boca, mesmo que o Animator do avatar não declare esses nomes. Com isso, um cliente OSCQuery remoto pode enviar dados de rastreamento facial pelo canal padrão `/avatar/parameters/` sem que você precise declarar cada expressão no avatar.

:::note[Em breve na public-nightly]
Desde a build 27002562 (2026-11-29), o jogo também recebe dados de rastreamento facial em uma única mensagem OSC no endereço `/tracking/face/v1`. O único argumento é um blob de exatamente 102 bytes, com um byte por expressão de Unified Expressions. Os valores de 0 a 255 são mapeados para o intervalo de 0 a 1. O módulo OSC dos olhos lê os primeiros 26 bytes e o módulo OSC da boca lê os outros 76. O jogo ignora blobs de qualquer outro tamanho. O OSCQuery também lista `/avatar/name`, uma string de somente leitura com o nome do avatar atual, e `/avatar/avatarfullfacetracking`, um bool de somente leitura. O bool é verdadeiro quando o avatar tem rastreamento facial, não tem parâmetros sincronizados com o prefixo `v2/` e pelo menos um dos módulos OSC, o dos olhos ou o da boca, está em execução. O aplicativo que envia os dados pode consultar esse valor para decidir entre o blob e o canal `/avatar/parameters/`.
:::
