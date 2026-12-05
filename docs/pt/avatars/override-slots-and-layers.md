---
title: "Slots de substituição e camadas"
description: "Nomes das substituições de clipes no Animator (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), constantes com nomes de camadas e como os emotes legados desativam as camadas das mãos."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "3271920252fd"
---

Para reproduzir emotes, alternâncias e animações de assento ou morte, o jogo procura substituições de clipe por nome no `AnimatorOverrideController` do seu avatar. O jogo também identifica quatro camadas do Animator pelo nome. Durante um emote legado, ele define o peso das camadas `LeftHand` e `RightHand` como `0` para que os movimentos das mãos não interfiram no emote.

## Slots de emotes

| Nome do slot | Nome do clipe padrão | Função |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Emote padrão 1 |
| `Emote2` | `Bow` | Emote padrão 2 |
| `Emote3` | `Die` | Emote padrão 3, também reutilizado temporariamente para substituir a animação de morte (veja abaixo) |
| `Emote4` | `Backflip` | Emote padrão 4 |
| `Emote5` | `Point` | Emote padrão 5 |
| `Emote6` | `Sad` | Emote padrão 6 |
| `Emote7` | `Salute` | Emote padrão 7 |
| `Emote8` | `Dance` | Emote padrão 8 |

Os nomes estão disponíveis em dois arrays. `AvatarAnimatorManager.DefaultEmoteSlotNames` guarda os nomes dos slots (que o `AnimatorOverrideController` procura) e `AvatarAnimatorManager.DefaultEmoteNames` guarda os nomes dos clipes padrão.

Ao configurar o avatar, `FindLegacyEmotesAndToggles()` percorre `_originalOverrides` e registra em `_legacyOverrideEmoteNames` o nome do clipe que substitui o original em cada slot. O menu mostra esses nomes como os dos emotes (`AvatarAnimatorManager.GetLegacyEmoteNames()`), então os jogadores veem o nome que você deu ao clipe.

## Slots de alternância

| Nome do slot | Índice na lista de alternâncias |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

Os rótulos no menu também vêm dos nomes dos clipes de substituição (`AvatarAnimatorManager.GetLegacyToggleNames()`). Os rótulos padrão são `Default, State 1..State 7`. O parâmetro inteiro `Toggle` do Animator seleciona o slot ativo (veja [Parâmetros do Animator](/avatars/animator-parameters/)).

## Slots especiais

### `LocSitting`

`CVRSeat` usa este slot quando um assento fornece uma animação personalizada para sentar. A chamada vem de `PlayerSetup.SetSittingAnimation(AnimationClip clip)`.

```csharp
base.AnimatorManager.SetOverrideAnimation("LocSitting", clip);
```

O controlador padrão não tem um clipe com esse nome. O slot existe apenas para receber uma substituição.

:::note[Coming in public-nightly]
A partir da build 27075534 (2026-12-02), a animação personalizada do assento vai para o slot `LocSitting` na cópia do seu avatar de cada cliente. Assim, os outros jogadores também veem a animação. O jogo também reaplica a animação se seu avatar carregar ou for trocado enquanto você continua no assento.
:::

### `Emote3` (animação de morte)

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` troca temporariamente o clipe no slot `Emote3`, reproduz a animação de morte e depois restaura a substituição anterior.

```csharp
PlayDeathAnimation(deathAnimation, time):
    _deathAnimationRunning = true;
    AnimatorManager.CancelEmote = true;
    AnimatorManager.Grounded = true;
    StartCoroutine(ProcessDeathAnimation(deathAnimation, time));

ProcessDeathAnimation:
    yield return new WaitForSeconds(0.05);
    AnimatorManager.SetOverrideAnimation("Emote3", deathAnimation);
    yield return new WaitForSeconds(0.05);
    AnimatorManager.Emote = 3;                  // play the slot
    StartCoroutine(ResetDeathAnimation(time));

ResetDeathAnimation:
    yield return new WaitForSeconds(time);
    AnimatorManager.CancelEmote = true;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.RestoreOverrideAnimation("Emote3");
    _deathAnimationRunning = false;
    yield return new WaitForSeconds(0.05);
    AnimatorManager.CancelEmote = true;         // belt-and-braces
```

Se você criou sua própria substituição para `Emote3` ("Die"), o jogo a restaura ao fim da animação de morte. O clipe de morte é fornecido pelo sistema de combate do mundo.

## Constantes com os nomes das camadas do Animator

`AvatarDefinitions` declara os nomes de quatro camadas que o jogo usa.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

O jogo nunca altera o peso da camada `Toggles`. A constante serve para o controlador padrão do avatar e para a configuração de substituições.

## Configuração do controlador

Quando o avatar carrega, `AvatarAnimatorManager.SetupManager` verifica o controlador do Animator. Se for um `AnimatorOverrideController`, o jogo preenche com as animações padrão os slots que você não substituiu (`CVRAnimatorManager.ReplaceDefaultAnimations`). Se for qualquer outro controlador, o jogo o troca pelo controlador padrão de avatares.

## Peso das camadas das mãos durante emotes legados

No avatar local, `PlayerBase.LegacyEmoteCheck()` roda a cada atualização tardia e passa o resultado de `AnimatorManager.IsLegacyEmotePlaying()` para `ApplyEmoteState`.

```csharp
public void ApplyEmoteState(bool isEmotePlaying)
{
    if (isEmotePlaying && !IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 0f);
        AnimatorManager.SetLayerWeight("RightHand", 0f);
        IsEmotePlaying = true;
    }
    else if (!isEmotePlaying && IsEmotePlaying)
    {
        AnimatorManager.SetLayerWeight("LeftHand", 1f);
        AnimatorManager.SetLayerWeight("RightHand", 1f);
        IsEmotePlaying = false;
    }
}
```

`IsLegacyEmotePlaying()` verifica o clipe atual na camada `Locomotion/Emotes` e retorna `true` se o nome contiver `Emote` ou corresponder ao nome de um clipe que substitui um emote. Qualquer emote na lista de substituições, inclusive os seus, desativa as camadas das mãos enquanto está em reprodução.

Para avatares remotos, o cliente de quem usa o avatar envia o estado de IK que indica se há um emote em reprodução junto com o pacote de movimento. Cada cliente remoto chama `ApplyEmoteState` com esse valor. Assim, as mãos acompanham o estado de quem usa o avatar sem que as cópias remotas precisem verificar o clipe.

Se você quiser reproduzir um clipe que não é um emote na camada `Locomotion/Emotes` sem zerar o peso das camadas das mãos, o nome do clipe não pode conter `Emote` nem coincidir com o de uma substituição. É fácil quebrar essa regra ao renomear um clipe. Usar uma camada separada evita esse problema.
