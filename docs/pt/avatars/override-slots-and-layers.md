---
title: "Slots de substituição e camadas"
description: "Slots de substituição de clipes no Animator (Emote1..Emote8, ToggleDefault..ToggleState7, LocSitting), constantes com os nomes das camadas e controle das camadas das mãos durante emotes legados."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "70408c688bcd"
---

Para reproduzir emotes e animações de assento e de morte ou aplicar alternâncias, o jogo procura o clipe de substituição no `AnimatorOverrideController` do avatar pelo nome do slot. O jogo também identifica quatro camadas do Animator pelo nome. Enquanto um emote legado está em reprodução, o jogo atribui às camadas `LeftHand` e `RightHand` o peso `0` para que os movimentos das mãos não interfiram na animação.

## Slots de emotes [#emote-slots]

| Nome do slot | Nome do clipe padrão | Função |
|-----------|-------------------|------|
| `Emote1` | `Wave` | Emote padrão 1 |
| `Emote2` | `Bow` | Emote padrão 2 |
| `Emote3` | `Die` | Emote padrão 3, cujo slot também recebe temporariamente a animação de morte |
| `Emote4` | `Backflip` | Emote padrão 4 |
| `Emote5` | `Point` | Emote padrão 5 |
| `Emote6` | `Sad` | Emote padrão 6 |
| `Emote7` | `Salute` | Emote padrão 7 |
| `Emote8` | `Dance` | Emote padrão 8 |

Os nomes das duas colunas ficam disponíveis em arrays. `AvatarAnimatorManager.DefaultEmoteSlotNames` contém os nomes dos slots que o `AnimatorOverrideController` procura, enquanto `AvatarAnimatorManager.DefaultEmoteNames` contém os nomes dos clipes padrão.

Durante a configuração do avatar, `FindLegacyEmotesAndToggles()` percorre `_originalOverrides` e registra em `_legacyOverrideEmoteNames` o nome do clipe de cada slot que tem uma substituição. O menu consulta essa lista com `AvatarAnimatorManager.GetLegacyEmoteNames()` e exibe como nome do emote o nome que o autor deu ao clipe.

## Slots de alternância [#toggle-slots]

| Nome do slot | Índice do estado na lista de alternâncias |
|-----------|----------------------|
| `ToggleDefault` | `0` (Default) |
| `ToggleState1` | `1` |
| `ToggleState2` | `2` |
| `ToggleState3` | `3` |
| `ToggleState4` | `4` |
| `ToggleState5` | `5` |
| `ToggleState6` | `6` |
| `ToggleState7` | `7` |

O menu também usa os nomes dos clipes de substituição como rótulos (`AvatarAnimatorManager.GetLegacyToggleNames()`), com `Default, State 1..State 7` como valores padrão. O slot ativo é determinado pelo parâmetro inteiro `Toggle` do Animator, descrito em [Parâmetros do Animator](/avatars/animator-parameters/).

## Slots especiais [#special-slots]

### `LocSitting` [#locsitting]

`CVRSeat` usa esse slot quando o assento fornece uma animação personalizada (`overrideAnimation`). Quando o jogador muda de assento, `PlayerBase.SetSeat` aplica a animação.

```csharp
if (overrideAnimation != null)
    AnimatorManager.SetOverrideAnimation("LocSitting", overrideAnimation);
else
    AnimatorManager.RestoreOverrideAnimation("LocSitting");
```

A animação é aplicada em todas as cópias do avatar, de modo que os outros jogadores também a vejam. As cópias remotas identificam o assento pelo sinalizador de que o jogador está sentado e pelo objeto pai de movimento ao qual ele está vinculado. Se o avatar for carregado ou trocado enquanto o jogador continua sentado, o jogo reaplica o clipe. Antes da versão 2026.4.0, a animação do assento era aplicada apenas na cópia local do avatar.

O controlador padrão reserva esse slot apenas para substituições e não inclui um clipe com esse nome.

### `Emote3` (animação de morte) [#emote3-death-animation]

`PuppetMaster.PlayDeathAnimation(AnimationClip deathAnimation, float time)` coloca temporariamente o clipe de morte no slot `Emote3` e o reproduz antes de restaurar a substituição anterior.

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

Se o avatar tiver uma substituição personalizada para `Emote3` (Die), o jogo restaura esse clipe quando a reprodução termina. O sistema de combate fornece o clipe de morte definido pelo mundo.

## Constantes com os nomes das camadas do Animator [#animator-layer-name-constants]

Em `AvatarDefinitions`, as constantes abaixo definem os nomes das quatro camadas que o jogo consulta.

```csharp
public const string LOCOMOTION_EMOTES_LAYER_NAME = "Locomotion/Emotes";
public const string HAND_LEFT_LAYER_NAME         = "LeftHand";
public const string HAND_RIGHT_LAYER_NAME        = "RightHand";
public const string TOGGLES_LAYER_NAME           = "Toggles";
```

A constante da camada `Toggles` serve ao controlador padrão do avatar e à configuração de substituições. O peso dessa camada nunca é alterado pelo jogo.

## Configuração do controlador [#controller-setup]

Ao carregar o avatar, `AvatarAnimatorManager.SetupManager` verifica o controlador do Animator. Se o controlador for um `AnimatorOverrideController`, o jogo preenche os slots sem substituição com as animações padrão (`CVRAnimatorManager.ReplaceDefaultAnimations`). Para qualquer outro tipo, o jogo usa o controlador padrão de avatares no lugar do controlador original.

## Peso das camadas das mãos durante emotes legados [#legacy-emote-layer-weight-gating]

Em cada atualização tardia do avatar local, `PlayerBase.LegacyEmoteCheck()` consulta `AnimatorManager.IsLegacyEmotePlaying()` e passa o resultado a `ApplyEmoteState`.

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

`IsLegacyEmotePlaying()` examina o clipe em reprodução na camada `Locomotion/Emotes` e retorna `true` se o nome contiver `Emote` ou coincidir com um dos nomes da lista de substituições de emotes. Durante a reprodução de qualquer clipe dessa lista, incluindo os personalizados, as camadas das mãos ficam desativadas.

O cliente de quem usa o avatar inclui no pacote de movimento um estado de cinemática inversa (IK) que indica se há um emote em reprodução. Cada cliente remoto usa esse estado ao chamar `ApplyEmoteState`, de modo que as mãos da cópia remota acompanhem o estado de quem usa o avatar sem precisar verificar o clipe em reprodução.

Para reproduzir um clipe que não seja um emote na camada `Locomotion/Emotes` sem zerar o peso das camadas das mãos, use um nome que não contenha `Emote` nem coincida com o de uma substituição. Como é fácil quebrar essa condição ao renomear o clipe, prefira colocá-lo em uma camada separada.
