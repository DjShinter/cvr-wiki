---
title: "Gestos das mãos"
description: "Valores de GestureLeft e GestureRight por tipo de controle de VR e correspondência entre gestos e blendshapes em avatares bloqueados."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

O jogo registra o gesto de cada mão em `GestureLeft` e `GestureRight` com um valor de ponto flutuante entre `-1` e `6`. O valor `-1` indica a mão aberta, `0` corresponde à posição neutra e o intervalo de `0` a `1` representa o fechamento gradual do punho. Os valores de `2` a `6` representam, nessa ordem, polegar para cima, gesto de pistola, dedo indicador apontado, sinal de vitória e gesto do rock. Os botões e o grau de flexão dos dedos que produzem cada valor dependem do tipo de controle, conforme detalhado nas seções a seguir.

## Valores dos gestos [#gesture-values]

No CCK, os nomes dos gestos correspondentes a esses valores estão em `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Valor | Gesto |
| --- | --- |
| `-1` | Mão aberta |
| `0` | Posição neutra |
| `0` a `1` | Fechamento gradual do punho, totalmente fechado em `1` |
| `2` | Polegar para cima |
| `3` | Gesto de pistola |
| `4` | Dedo indicador apontado |
| `5` | Sinal de vitória (sinal de paz) |
| `6` | Gesto do rock |

`GestureLeftIdx` e `GestureRightIdx` armazenam os valores de gesto arredondados para o inteiro mais próximo, conforme descrito em [Parâmetros do Animator](/avatars/animator-parameters/). Em Lua, esses valores ficam disponíveis em `Player.Core`, na [PlayerAPI](/lua/api/player-api#gesture-values).

## Detecção de gestos por dispositivo [#per-device-behaviour]

`CVRXRModule.Update_Gestures()` seleciona um dos três esquemas de detecção de acordo com o tipo de controle.

```csharp
case eXRControllerType.Index:
case eXRControllerType.XRHand:
    Update_Gestures_Index(Type == eXRControllerType.Index);
    break;
case eXRControllerType.Vive:
case eXRControllerType.MixedReality:
    Update_Gestures_Vive();
    break;
default:
    Update_Gestures_Default();
    break;
```

### Esquema padrão (controles do tipo Touch) [#default-touch-style-controllers]

O esquema padrão vale para dispositivos fora das categorias Index, rastreamento de mãos, Vive e Mixed Reality. Para identificar o gesto, o jogo verifica se algum dos sensores de toque do polegar está ativo (`Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`) e se há toque ou pressão no gatilho (`TriggerTouch` ou `Trigger > 0`) e no botão de empunhadura (`GripTouch` ou `Grip > 0`).

| Toque do polegar | Gatilho | Empunhadura | Gesto |
| --- | --- | --- | --- |
| não | não | não | `-1` mão aberta |
| sim | sim | sim | fechamento gradual do punho, determinado pelo valor da empunhadura |
| não | sim | `> 0.5` | `2` polegar para cima |
| não | não | `> 0.5` | `3` gesto de pistola |
| sim | não | `> 0.5` | `4` dedo indicador apontado |
| sim | não | não | `5` sinal de vitória |
| sim | `> 0.5` | não | `6` gesto do rock |

Nas demais combinações, o resultado é `0`. O fechamento gradual do punho exige que as três entradas estejam ativas, e o grau de fechamento acompanha o eixo da empunhadura, independentemente do valor do gatilho depois de acionado.

### Vive e Windows Mixed Reality [#vive-and-windows-mixed-reality]

O jogo interpreta a posição no trackpad como um ângulo e escolhe o gesto conforme o setor em que o polegar está. A posição vem de `Primary2DAxis` ou do valor que o substitui enquanto o comando de emote é mantido pressionado. Dentro da zona morta `VrViveGestureDeadZone`, o gatilho controla o fechamento gradual do punho. Se a empunhadura passar de `0.5` sem um clique no trackpad, o valor do gesto será `-1`.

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

`Update_Gestures_Index` compara o grau de flexão normalizado de cada um dos cinco dedos com dois limiares. Valores abaixo de `VrIndexLowerBound` indicam flexão baixa, e valores iguais ou superiores a `VrIndexUpperBound` indicam flexão alta.

| Polegar | Indicador | Médio | Anelar | Mindinho | Gesto |
| --- | --- | --- | --- | --- | --- |
| baixa | baixa | baixa | baixa | baixa | `-1` mão aberta |
| qualquer dedo com flexão alta | | | | | valor do gatilho (fechamento gradual do punho), exceto nas combinações das linhas seguintes |
| baixa | alta | alta | alta | alta | `2` polegar para cima |
| baixa | baixa | alta | alta | alta | `3` gesto de pistola |
| alta | baixa | alta | alta | alta | `4` dedo indicador apontado |
| alta | baixa | baixa | alta | alta | `5` sinal de vitória |
| alta | alta | baixa | alta | alta | `6` |
| alta | abaixo do limiar superior | no limiar inferior ou acima dele | alta | abaixo do limiar superior | `6` gesto do rock |

O jogo armazena o resultado em `GestureRaw`. Nos controles Index, o jogo usa esse valor como gesto se a opção de rastreamento esquelético estiver ativa ou se a detecção de gestos a partir do rastreamento dos dedos estiver habilitada. No rastreamento de mãos em XR, o jogo usa `GestureRaw` enquanto a opção de rastreamento esquelético está ativa e a mão não está interagindo com um botão.

## Avatares bloqueados [#blocked-avatars]

Quando um avatar está bloqueado, `CVRBlockedAvatarController` exibe uma malha de mão com sete blendshapes. Para animá-la, o componente converte os valores de `GestureLeft` e `GestureRight` nos índices de blendshape indicados na tabela.

| Gesto | Índice do blendshape |
| --- | --- |
| `-1` mão aberta | `0` |
| `4` dedo indicador apontado | `1` |
| `3` gesto de pistola | `2` |
| `5` sinal de vitória | `3` |
| outro valor diferente de zero, como o fechamento gradual do punho | `4` |
| `2` polegar para cima | `5` |
| `6` gesto do rock | `6` |
