---
title: "Gestos das mãos"
description: "Os valores que o jogo escreve em GestureLeft e GestureRight, como cada tipo de controle de VR os gera e como os avatares bloqueados os usam."
tags: [avatars, animator, gestures, input]
source: "ABI_RC.Systems.InputManagement.XR.CVRXRModule (Assembly-CSharp.dll)"
sourceHash: "da6f53ec3c80"
---

O jogo escreve o gesto de cada mão em `GestureLeft` e `GestureRight` como um float de `-1` a `6`. O valor `-1` indica mão aberta, `0` é neutro, de `0` a `1` representa o fechamento gradual do punho, e de `2` a `6` correspondem a polegar para cima, pistola, apontar, vitória e gesto do rock. Os botões e as formas de dobrar os dedos que produzem esses gestos variam conforme o tipo de controle.

## Valores dos gestos

O CCK dá nome a esses valores em `ABI.CCK.Scripts.CVRCommon.GestureIndex`.

| Valor | Gesto |
| --- | --- |
| `-1` | Mão aberta |
| `0` | Neutro |
| `0` a `1` | Fechamento gradual do punho (`1` é o punho totalmente fechado) |
| `2` | Polegar para cima |
| `3` | Pistola |
| `4` | Apontar com o indicador |
| `5` | Vitória (sinal de paz) |
| `6` | Gesto do rock |

`GestureLeftIdx` e `GestureRightIdx` guardam os mesmos valores arredondados para inteiros (veja [Parâmetros do Animator](/avatars/animator-parameters/)). No Lua, você pode lê-los em `Player.Core` (veja [PlayerAPI](/lua/api/player-api#gesture-values)).

## Comportamento por dispositivo

`CVRXRModule.Update_Gestures()` escolhe um de três esquemas conforme o tipo de controle.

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

### Padrão (controles do tipo Touch)

O esquema padrão atende a controles que não se encaixam nas categorias Index, rastreamento de mãos, Vive ou Mixed Reality. O jogo verifica se o polegar está em contato com uma superfície (qualquer um entre `Primary2DAxisTouch`, `PrimaryTouch`, `SecondaryTouch`), se o gatilho está ativo (`TriggerTouch` ou `Trigger > 0`) e se o botão de empunhadura está ativo (`GripTouch` ou `Grip > 0`).

| Toque do polegar | Gatilho | Empunhadura | Gesto |
| --- | --- | --- | --- |
| não | não | não | `-1` mão aberta |
| sim | sim | sim | fechamento gradual do punho, conforme o valor da empunhadura |
| não | sim | `> 0.5` | `2` polegar para cima |
| não | não | `> 0.5` | `3` pistola |
| sim | não | `> 0.5` | `4` apontar com o indicador |
| sim | não | não | `5` vitória |
| sim | `> 0.5` | não | `6` gesto do rock |

Qualquer outra combinação dá `0`. Para fechar o punho gradualmente, as três entradas precisam estar ativas, e o grau de fechamento acompanha o eixo da empunhadura.

### Vive e Windows Mixed Reality

O jogo lê a posição no trackpad (`Primary2DAxis` ou o valor que a substitui enquanto você mantém um emote pressionado) como um ângulo. O gesto depende do setor em que está seu polegar. Dentro da zona morta `VrViveGestureDeadZone`, o gatilho controla o fechamento gradual do punho. Apertar a empunhadura além de `0.5` sem clicar no trackpad dá `-1`.

| Setor do trackpad | Mão esquerda | Mão direita |
| --- | --- | --- |
| `(252°, 324°]` | `2` | `5` |
| `(180°, 252°]` | `3` | `6` |
| `(324°, 360°]` e `[0°, 36°]` | `4` | `4` |
| `(36°, 108°]` | `5` | `2` |
| `(108°, 180°]` | `6` | `3` |
| dentro da zona morta, sem clique | valor do gatilho | valor do gatilho |
| empunhadura `> 0.5`, sem clique | `-1` | `-1` |

### Index e rastreamento de mãos em XR

`Update_Gestures_Index` compara o grau de flexão normalizado dos cinco dedos com dois limiares. A flexão conta como baixa abaixo de `VrIndexLowerBound` e como alta a partir de `VrIndexUpperBound`.

| Polegar | Indicador | Médio | Anelar | Mindinho | Gesto |
| --- | --- | --- | --- | --- | --- |
| baixa | baixa | baixa | baixa | baixa | `-1` mão aberta |
| qualquer dedo com flexão alta | | | | | valor do gatilho (fechamento gradual do punho), salvo se uma das linhas abaixo se aplicar |
| baixa | alta | alta | alta | alta | `2` polegar para cima |
| baixa | baixa | alta | alta | alta | `3` pistola |
| alta | baixa | alta | alta | alta | `4` apontar com o indicador |
| alta | baixa | baixa | alta | alta | `5` vitória |
| alta | alta | baixa | alta | alta | `6` |
| alta | abaixo do limiar superior | no limiar inferior ou acima dele | alta | abaixo do limiar superior | `6` gesto do rock |

O jogo guarda o resultado em `GestureRaw`. Nos controles Index, o gesto segue esse valor quando a opção de rastreamento esquelético está ativa ou quando a inferência de gestos pelo rastreamento dos dedos está habilitada. Com o rastreamento de mãos em XR, o gesto segue `GestureRaw` enquanto a opção de rastreamento esquelético está ativa e a mão não interage com um botão.

## Avatares bloqueados

Quando um avatar é bloqueado, `CVRBlockedAvatarController` exibe uma malha de mão com sete blendshapes e a controla com `GestureLeft` e `GestureRight`. Cada valor de gesto é convertido em um índice de blendshape conforme a tabela.

| Gesto | Índice da blendshape |
| --- | --- |
| `-1` mão aberta | `0` |
| `4` apontar com o indicador | `1` |
| `3` pistola | `2` |
| `5` vitória | `3` |
| qualquer outro valor diferente de zero (por exemplo, o fechamento gradual do punho) | `4` |
| `2` polegar para cima | `5` |
| `6` gesto do rock | `6` |
