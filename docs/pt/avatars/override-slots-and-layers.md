---
title: "Slots de substituição e camadas"
description: "Nomes dos clipes substituídos para emotes, alternâncias, assentos e mortes em combate (Emote1 a Emote8, ToggleDefault, LocSitting) e camadas do Animator."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "78ce6c0ae1ce"
---

Os emotes, os oito estados de alternância, as animações de assento e a animação de morte em combate funcionam por meio da substituição de clipes no controlador do campo Animation Overrides do [CVR Avatar](/cck/components/cvr-avatar). O jogo identifica cada slot pelo nome de um clipe no controlador em que se baseia o controlador de substituição. Por isso, cada slot só funciona se o controlador base contiver um clipe com exatamente esse nome. O controlador padrão `AvatarAnimator` do CCK contém todos eles.

## Configuração do controlador pelo jogo [#how-the-game-sets-up-your-controller]

Ao carregar o avatar, o jogo atribui o controlador do campo Animation Overrides do CVR Avatar ao `Animator` da raiz do avatar. Os slots deixados vazios recebem o clipe de mesmo nome do jogo, caso exista. Se o avatar não tiver um controlador de substituição e o `Animator` contiver um Animator Controller comum, o jogo substitui esse controlador pelo controlador padrão de avatares e as camadas personalizadas são perdidas.

O jogo também define algumas opções no `Animator` da raiz, independentemente dos valores salvos:

| Opção | Valor |
|--------|-------|
| Apply Root Motion | Desativada, para que o movimento da raiz dos clipes nunca mova o jogador |
| Update Mode | Normal (o CCK impede a build com qualquer outro modo) |
| Keep Animator State On Disable | Ativada, para preservar os estados e parâmetros quando o avatar é ocultado |
| Culling Mode | Always Animate, tanto no avatar local quanto nas cópias nos clientes dos outros jogadores |

As animações não podem mover nem girar o objeto raiz (o GameObject com o CVR Avatar e o `Animator`). No cliente local, o jogo guarda a posição local e a rotação local da raiz antes da execução do `Animator` e as restaura logo depois. O jogo faz o mesmo antes e depois das atualizações do `Animator` que ele próprio força. Nos clientes dos outros jogadores, o jogo redefine a posição e a rotação da raiz do avatar para as do jogador a cada quadro. Portanto, um clipe que anime a posição ou rotação da raiz não tem efeito visível. Anime um objeto filho, como o esqueleto do avatar. A escala da raiz é preservada, por isso as animações legadas de escala continuam sendo detectadas (consulte [Escala e culling](/avatars/scaling-and-culling#legacy-scaling-animations)). Antes da versão 2026.6.0, o jogo não restaurava a raiz.

## Slots de emotes [#emote-slots]

| Slot | Clipe padrão |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, cujo slot também é usado para a animação de morte em combate (veja abaixo) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

A página de ações do avatar no Quick Menu tem uma categoria Emotes com oito botões. Cada botão exibe o nome do clipe atribuído ao slot correspondente ou, se o slot estiver vazio, o nome padrão da tabela. Assim, o nome dado ao clipe é o que os jogadores leem. Quando o nome do botão coincide com um dos nomes padrão, o botão mantém o ícone daquele emote. Qualquer outro nome recebe o ícone de emote personalizado. Ao pressionar um botão, o jogo define o parâmetro principal `Emote` com o número do slot por 0,1 s. O controlador precisa fazer a transição com base nesse valor (consulte [Parâmetros do Animator](/avatars/animator-parameters/)). Quando o jogador se move durante a reprodução de um emote, o jogo define `CancelEmote`, que o controlador padrão usa para sair do emote. No modo desktop, as teclas numéricas de 1 a 8 reproduzem os mesmos oito emotes.

## Slots de alternância [#toggle-slots]

| Slot | Nome padrão do botão | Valor de `Toggle` |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

A mesma página do Quick Menu tem uma categoria Toggles com oito botões, cujos rótulos são os nomes dos clipes de substituição dos slots de alternância ou os nomes padrão nos demais slots. Ao pressionar um botão, o jogo define o parâmetro principal `Toggle` com o valor correspondente e envia esse valor aos demais jogadores nos dados de movimento. Os estados de alternância são independentes das Advanced Avatar Settings e não consomem o limite de sincronização do AAS. No modo desktop, Ctrl com uma tecla numérica de 1 a 8 seleciona os estados de alternância de `0` a `7`.

## Animações de assento: `LocSitting` [#seat-animations-locsitting]

Quando a ação Sit At Position de um [CVR Interactable](/cck/components/cvr-interactable) de um mundo ou prop tem um clipe em Overwrite Sit Animation, o jogo usa esse clipe no slot `LocSitting` do avatar enquanto o jogador permanece sentado ali. Quando o jogador se levanta, o jogo restaura o clipe `LocSitting` do próprio avatar. A substituição ocorre em todas as cópias do avatar. Os outros clientes identificam o assento pelo estado de quem está sentado e pelo objeto ao qual o jogador está vinculado. O clipe do assento também é reaplicado se o avatar carregar ou for trocado enquanto o jogador permanece sentado. Antes da versão 2026.4.0, apenas a cópia local recebia a animação do assento.

## Animação de morte em combate: `Emote3` [#combat-death-animation-emote3]

Em um mundo com um [Combat System](/cck/components/combat-system), os outros jogadores veem uma animação de morte no avatar de quem é abatido. Os clientes remotos substituem o clipe do slot `Emote3` pelo clipe de morte do próprio jogo, reproduzem o slot 3 e restauram o clipe `Emote3` do avatar após o intervalo definido em Respawn Time do Combat System. O mundo e o avatar não podem escolher esse clipe, e a cópia local do avatar não o reproduz. Durante a reprodução, as cópias remotas ignoram os valores de `Grounded` e `Emote` dos dados de movimento.

## Camadas usadas pelo jogo [#layers-the-game-uses]

| Nome da camada | Função no jogo |
|------------|----------------------------|
| `Locomotion/Emotes` | O jogo consulta o clipe em reprodução para determinar se há um emote ativo |
| `LeftHand` | Define o peso como `0` durante a reprodução de um emote e como `1` ao terminar |
| `RightHand` | Igual à camada `LeftHand` |
| `Toggles` | Nenhuma função específica. O nome faz parte do controlador padrão |

Um clipe na camada `Locomotion/Emotes` conta como emote quando o nome contém `Emote` ou coincide com um dos oito nomes de emotes: os nomes dos clipes de substituição e os nomes padrão (`Wave`, `Bow` e assim por diante) dos slots deixados vazios. Durante a reprodução de qualquer clipe que satisfaça essa condição, inclusive um clipe personalizado, o jogo desativa as duas camadas das mãos para que os gestos não interfiram no emote. Após o primeiro emote, o jogo deixa ambas as camadas das mãos com peso `1`, mesmo que o controlador as tenha inicializado com outro peso.

As cópias do avatar nos clientes dos outros jogadores não consultam o clipe. O cliente local informa nos dados de movimento que há um emote em reprodução. Cada cópia remota então ajusta as camadas das mãos da mesma forma, deixa de acompanhar a pose rastreada e reproduz o emote pelo próprio `Animator` até o fim.

Para colocar um clipe em `Locomotion/Emotes` sem desativar as camadas das mãos, use um nome que não contenha `Emote` nem coincida com o nome de um emote. Como é fácil quebrar essa condição ao renomear o clipe, é mais seguro colocá-lo em uma camada própria.
