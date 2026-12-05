---
title: "Parâmetros do Animator"
description: "Os 25 parâmetros principais que a build do ChilloutVR lê ou escreve no Animator de um avatar, como eles chegam aos outros jogadores, o prefixo local # e o acesso por scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

O jogo controla 25 parâmetros no Animator do seu avatar, listados em `AvatarDefinitions.CoreParameter`. Declare um parâmetro com o nome e o tipo correspondentes para que o jogo escreva o valor. Scripts, OSC e o menu AAS não podem alterá-los. Nos clientes dos outros jogadores, os valores vêm do seu pacote de movimento ou de cálculos feitos localmente. Os demais parâmetros são sincronizados por [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Parâmetros principais

Os 25 parâmetros principais são de somente leitura para mecanismos externos de escrita (veja [Escrita de parâmetros](/avatars/parameter-setters/)). O próprio jogo os escreve por meio de propriedades tipadas de `AvatarAnimatorManager`.

| Nome | Tipo | Como chega aos jogadores remotos | Observações |
| --- | --- | --- | --- |
| `MovementX` | `float` | pacote de movimento | Entrada de movimento lateral. No jogador local, o jogo multiplica a entrada pelo multiplicador de corrida e divide pelo multiplicador de corrida do mundo. Assim, andar fica abaixo de `1.0` e correr chega a `1.0`. |
| `MovementY` | `float` | pacote de movimento | Entrada de movimento para frente, com o mesmo cálculo. |
| `Grounded` | `bool` | sinalizador de movimento | Verdadeiro enquanto o jogador está no chão, nadando, sentado ou com o jogo pausado. |
| `Crouching` | `bool` | sinalizador de movimento | Indica se o jogador está agachado. |
| `Prone` | `bool` | sinalizador de movimento | Indica se o jogador está deitado de bruços. |
| `Flying` | `bool` | sinalizador de movimento | Verdadeiro enquanto o jogador está voando ou usando os controles de gravidade zero. |
| `Sitting` | `bool` | sinalizador de movimento | Verdadeiro enquanto o jogador está em um assento. |
| `Swimming` | `bool` | sinalizador de movimento | Verdadeiro enquanto o controlador usa a animação de nado. |
| `GestureLeft` | `float` | pacote de movimento | Gesto da mão esquerda. Veja [Gestos das mãos](/avatars/hand-gestures/). |
| `GestureRight` | `float` | pacote de movimento | Gesto da mão direita. |
| `GestureLeftIdx` | `int` | calculado localmente | `Mathf.RoundToInt(GestureLeft)`, escrito a cada escrita em `GestureLeft`. |
| `GestureRightIdx` | `int` | calculado localmente | O mesmo para a mão direita. |
| `Toggle` | `int` | pacote de movimento (byte) | Estado de alternância selecionado, de `0` a `7`. |
| `Emote` | `int` | pacote de movimento (byte) | `0` indica que não há emote. De `1` a `8`, reproduz de `Emote1` a `Emote8`. No jogador local, volta a `0` após 0,1 s. |
| `CancelEmote` | `bool` | sinalizador de movimento | Ativado quando um emote precisa parar. Os avatares remotos também o ativam sempre que o jogador se move. |
| `AFK` | `bool` | sinalizador de movimento | Verdadeiro quando a detecção de AFK em VR está ativa e o jogador está sem o headset, ou quando ele ativa o modo AFK manualmente. |
| `IsLocal` | `bool` | calculado localmente | `true` no avatar local e `false` em todas as cópias remotas. |
| `IsFriend` | `bool` | calculado localmente | Indica se quem vê o avatar tem quem o usa na lista de amigos. Sempre `false` no avatar local. |
| `DistanceTo` | `float` | calculado localmente | Distância do jogador local até este avatar, em metros. Vale `0` no avatar local. |
| `VisemeIdx` | `int` | calculado localmente | Visema atual, de `0` a `14`, calculado pela sincronização labial do próprio receptor. |
| `VisemeLoudness` | `float` | calculado localmente | Intensidade do visema. No modo de sincronização labial por visemas, vale `1 - peak` enquanto o visema é `0` (silêncio). Inverta o valor se você quiser uma curva que indique fala. Nos modos com uma única blendshape ou com o osso da mandíbula, o valor é o peso bruto. |
| `VelocityX` | `float` | calculado localmente | Velocidade no eixo X do mundo. No avatar local, vem do controlador. Nos remotos, vem da velocidade da raiz recebida pela rede. |
| `VelocityY` | `float` | calculado localmente | Velocidade no eixo Y (vertical) do mundo. |
| `VelocityZ` | `float` | calculado localmente | Velocidade no eixo Z do mundo. |
| `IsAnimatorEnabled` | `bool` | calculado localmente | Recebe `true` quando um avatar remoto carrega e `false` quando o jogo o oculta por estar fora do campo de visão, por distância ou por classificação. O avatar local nunca escreve esse parâmetro, então defina `true` como valor padrão. |

:::note[Coming in public-nightly]
A partir da build 27075534 (2026-12-02), o jogo guarda uma cópia de cada valor principal e a escreve no Animator quando configura o avatar, após aplicar uma substituição de clipe (animações de assento ou de morte), quando troca a definição humanoide de um avatar remoto e quando um avatar remoto oculto volta a aparecer. Nesses momentos, o jogo sobrescreve os valores padrão dos parâmetros principais no controlador. A cópia começa com `IsAnimatorEnabled` em `true` e `DistanceTo` em `-1`. Assim, o avatar local passa a receber `IsAnimatorEnabled` como `true` na configuração, sem depender do valor padrão recomendado na tabela.
:::

:::note[Coming in public-nightly]
A partir da build 27075534 (2026-12-02), o jogo acompanha `GestureLeftIdx` e `GestureRightIdx` mesmo quando o controlador não os declara, então `Player.Core` sempre informa os dois no Lua. Em avatares remotos, a atualização de cada quadro passa a calcular `CancelEmote` no cliente receptor. O valor é `true` apenas se houver um emote em reprodução, o jogador der algum comando de movimento e nenhuma animação de morte em combate estiver em curso. Nos demais casos, o valor é `false`. O jogo ainda força `true` quando volta a exibir um avatar remoto oculto e no início e no fim de uma animação de morte, até a próxima atualização normal.
:::

### O que mudou

`Swimming`, `AFK` e `IsAnimatorEnabled` agora são parâmetros principais. Em builds anteriores, `Swimming` e `AFK` podiam ser alterados e ficavam apenas no cliente local. Agora são de somente leitura e chegam aos outros jogadores pelos sinalizadores de movimento. `IsAnimatorEnabled` é novo.

## Como os valores principais chegam aos outros jogadores

Seu pacote de movimento leva `MovementX`, `MovementY`, `GestureLeft` e `GestureRight` como floats, `Emote` e `Toggle` como bytes e `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` e `AFK` como bits sinalizadores. A cada quadro, cada cliente remoto escreve esses valores na cópia do seu avatar.

Cada receptor calcula os demais valores a partir do próprio estado (`GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` e `IsAnimatorEnabled`).

Durante uma animação de morte em combate, os avatares remotos deixam de aplicar `Grounded` e `Emote` do pacote até ela terminar.

:::note[Coming in public-nightly]
A partir da build 27075534 (2026-12-02), seu pacote de movimento ainda leva o bit de `CancelEmote`, mas os receptores deixam de aplicá-lo. Cada receptor calcula `CancelEmote` com base na reprodução do seu emote e no seu movimento, então o parâmetro passa a fazer parte dos valores calculados localmente.
:::

## Prefixo `#` para parâmetros locais

Um parâmetro cujo nome começa com `#` fica no cliente local.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Parâmetros locais e parâmetros do tipo `Trigger` nunca são sincronizados e não ocupam espaço no limite do AAS. Comece o nome com `#` para estados de menu, opções de depuração ou qualquer outro valor que deva ficar só no seu cliente.

## Sincronização dos demais parâmetros por AAS

Para sincronizar um parâmetro por Advanced Avatar Settings, habilite o recurso no `CVRAvatar` (`avatarUsesAdvancedSettings`) e verifique se o parâmetro cabe no limite de 3200 bits. Ficam de fora os parâmetros locais, os triggers, os parâmetros principais e os controlados por curvas de animação. Veja [Sincronização e perfis do AAS](/avatars/aas-bookkeeping/) para os detalhes.

## Acesso por scripts

Scripts Lua podem ler parte desses parâmetros em `Player.Core` (veja [PlayerAPI](/lua/api/player-api#core-parameters)). São eles `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` e `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` e `VelocityX/Y/Z` não estão em `Player.Core`. Se o avatar declarar esses parâmetros, leia os valores com `Avatar.GetParameterAsBool` ou `GetParameterAsFloat`.
