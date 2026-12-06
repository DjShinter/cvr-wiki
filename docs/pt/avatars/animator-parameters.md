---
title: "Parâmetros do Animator"
description: "Parâmetros que o ChilloutVR lê ou escreve no Animator do avatar, com os 25 parâmetros principais, a transmissão dos valores, o prefixo # para uso local e o acesso por scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

O jogo controla os 25 parâmetros do Animator do avatar listados em `AvatarDefinitions.CoreParameter`. Para que o jogo preencha os valores, declare os parâmetros com o nome e o tipo correspondentes. Scripts, OSC e o menu AAS não podem alterá-los. Nos clientes dos outros jogadores, os valores vêm do pacote de movimento de quem usa o avatar ou são calculados pelo próprio cliente receptor. A sincronização dos demais parâmetros fica a cargo das [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Parâmetros principais [#core-parameters]

O jogo preenche os 25 parâmetros principais por meio de propriedades tipadas de `AvatarAnimatorManager`. Para qualquer mecanismo externo, os parâmetros ficam disponíveis apenas para leitura, conforme descrito em [Escrita de parâmetros](/avatars/parameter-setters/).

| Nome | Tipo | Origem do valor no cliente remoto | Observações |
| --- | --- | --- | --- |
| `MovementX` | `float` | pacote de movimento | Comando de movimento lateral. Para o jogador local, o jogo multiplica o valor de entrada pelo multiplicador de corrida e divide o resultado pelo multiplicador de corrida do mundo. Com isso, o valor fica abaixo de `1.0` ao caminhar e chega a `1.0` ao correr. |
| `MovementY` | `float` | pacote de movimento | Comando de movimento para a frente, com o mesmo ajuste aplicado ao movimento lateral. |
| `Grounded` | `bool` | sinalizador de movimento | Fica ativo enquanto o jogador está no chão, nadando, sentado ou com o jogo pausado. |
| `Crouching` | `bool` | sinalizador de movimento | Estado de agachamento do jogador. |
| `Prone` | `bool` | sinalizador de movimento | Fica ativo quando o jogador está deitado de bruços. |
| `Flying` | `bool` | sinalizador de movimento | Fica ativo durante o voo ou o uso dos controles de gravidade zero. |
| `Sitting` | `bool` | sinalizador de movimento | Fica ativo enquanto o jogador ocupa um assento. |
| `Swimming` | `bool` | sinalizador de movimento | Fica ativo enquanto o controlador reproduz a animação de nado. |
| `GestureLeft` | `float` | pacote de movimento | Valor do gesto da mão esquerda, descrito em [Gestos das mãos](/avatars/hand-gestures/). |
| `GestureRight` | `float` | pacote de movimento | Valor do gesto da mão direita. |
| `GestureLeftIdx` | `int` | calculado localmente | Resultado de `Mathf.RoundToInt(GestureLeft)`, gravado sempre que o jogo escreve em `GestureLeft`. |
| `GestureRightIdx` | `int` | calculado localmente | Mesmo arredondamento, aplicado ao gesto da mão direita. |
| `Toggle` | `int` | pacote de movimento (byte) | Estado de alternância ativo, de `0` a `7`. |
| `Emote` | `int` | pacote de movimento (byte) | `0` indica ausência de emote, enquanto os valores de `1` a `8` reproduzem os clipes de `Emote1` a `Emote8`, respectivamente. Para o jogador local, o valor volta a `0` após 0,1 s. |
| `CancelEmote` | `bool` | sinalizador de movimento | Fica ativo quando é preciso interromper um emote. Em avatares remotos, também é ativado sempre que o jogador se move. |
| `AFK` | `bool` | sinalizador de movimento | Fica ativo quando o jogador está sem o headset com a detecção de AFK em VR habilitada ou quando ativa manualmente o modo AFK. |
| `IsLocal` | `bool` | calculado localmente | `true` no avatar local e `false` em todas as cópias remotas. |
| `IsFriend` | `bool` | calculado localmente | Indica se quem usa o avatar está na lista de amigos de quem o vê. No avatar local, o valor é sempre `false`. |
| `DistanceTo` | `float` | calculado localmente | Distância, em metros, entre o jogador local e o avatar avaliado. No avatar local, o valor é `0`. |
| `VisemeIdx` | `int` | calculado localmente | Índice do visema atual, de `0` a `14`, obtido da sincronização labial do cliente receptor. |
| `VisemeLoudness` | `float` | calculado localmente | Intensidade do visema. Na sincronização labial por visemas, o valor é `1 - peak` enquanto o visema vale `0` (silêncio). Para obter uma curva que indique a fala, inverta o valor. Nos modos que usam um único blendshape ou o osso da mandíbula, o parâmetro recebe o peso bruto. |
| `VelocityX` | `float` | calculado localmente | Componente da velocidade no eixo X do espaço do mundo. No avatar local, a velocidade vem do controlador, enquanto nos avatares remotos ela vem da velocidade da raiz recebida pela rede. |
| `VelocityY` | `float` | calculado localmente | Componente vertical da velocidade, no eixo Y do espaço do mundo. |
| `VelocityZ` | `float` | calculado localmente | Componente da velocidade no eixo Z do espaço do mundo. |
| `IsAnimatorEnabled` | `bool` | calculado localmente | Recebe `true` ao carregar um avatar remoto e fica em `false` enquanto o jogo o oculta por distância, por classificação ou por estar fora do campo de visão. Defina `true` como valor padrão, pois o jogo não escreve nesse parâmetro no avatar local. |

:::note[Prévia na public-nightly]
A partir da build 27075534 (2026-12-02), o jogo guarda uma cópia do valor de cada parâmetro principal. O jogo grava esses valores no Animator ao configurar o avatar, após aplicar uma substituição de clipe (animação de assento ou de morte), ao trocar a definição humanoide de um avatar remoto e quando um avatar remoto oculto volta a ficar visível. Em cada um desses casos, os valores armazenados substituem os padrões do controlador. Como a cópia começa com `IsAnimatorEnabled` em `true` e `DistanceTo` em `-1`, o jogo inicializa `IsAnimatorEnabled` com `true` no avatar local e dispensa o valor padrão recomendado na tabela.
:::

:::note[Prévia na public-nightly]
A partir da build 27075534 (2026-12-02), o jogo mantém `GestureLeftIdx` e `GestureRightIdx` mesmo quando o controlador não os declara, de modo que `Player.Core` sempre disponibiliza os dois valores em Lua. Nos avatares remotos, o cliente receptor passa a calcular `CancelEmote` a cada quadro sem usar o sinalizador de quem usa o avatar. O resultado é `true` apenas quando há um emote em reprodução e o jogador aciona um controle de movimento, desde que nenhuma animação de morte em combate esteja em curso. Nos demais casos, o valor é `false`. Ao voltar a exibir um avatar remoto oculto, ou no início e no fim de uma animação de morte, o jogo ainda força o valor `true` até a próxima atualização normal.
:::

### Mudanças nos parâmetros principais [#what-changed]

O conjunto de parâmetros principais agora inclui `Swimming`, `AFK` e `IsAnimatorEnabled`. Em builds anteriores, era possível escrever em `Swimming` e `AFK`, e os valores ficavam restritos ao cliente local. Os dois passaram a ser de somente leitura e chegam aos outros jogadores pelos sinalizadores de movimento. O parâmetro `IsAnimatorEnabled` é novo.

## Transmissão dos parâmetros principais [#how-core-values-reach-other-players]

O pacote de movimento de quem usa o avatar inclui `MovementX`, `MovementY`, `GestureLeft` e `GestureRight` como valores de ponto flutuante, `Emote` e `Toggle` como bytes e `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` e `AFK` como sinalizadores de um bit. A cada quadro, os clientes remotos aplicam esses valores à própria cópia do avatar.

Os demais valores são calculados no cliente receptor com base no estado local (`GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` e `IsAnimatorEnabled`).

Durante uma animação de morte em combate, os clientes remotos suspendem a aplicação de `Grounded` e `Emote` recebidos no pacote de movimento até que a animação termine.

:::note[Prévia na public-nightly]
A partir da build 27075534 (2026-12-02), o pacote de movimento ainda inclui o bit de `CancelEmote`, mas o cliente receptor passa a calcular `CancelEmote` localmente com base no movimento de quem usa o avatar e na presença de um emote em reprodução.
:::

## Prefixo `#` para parâmetros locais [#local-only--prefix]

O prefixo `#` no nome restringe o parâmetro ao cliente local.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Parâmetros locais e parâmetros do tipo `Trigger` sempre ficam fora da sincronização e, portanto, não consomem bits do limite do AAS. Use o prefixo `#` nos nomes de parâmetros de estado do menu, opções de depuração e outros valores que devam ficar restritos ao cliente local.

## Sincronização dos demais parâmetros por AAS [#everything-else-aas-sync]

Com a opção Avatar Uses Advanced Settings ativa no `CVRAvatar` (`avatarUsesAdvancedSettings`), o jogo sincroniza os parâmetros que couberem no limite de 3200 bits, com exceção dos locais, dos que são do tipo Trigger, dos principais e dos controlados por curvas de animação. Os critérios estão detalhados em [Sincronização e perfis do AAS](/avatars/aas-bookkeeping/).

## Acesso por scripts [#scripting-view]

Em scripts Lua, a interface `Player.Core` descrita na [PlayerAPI](/lua/api/player-api#core-parameters) dá acesso de leitura a `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` e `AFK`.

Os parâmetros `IsLocal`, `IsFriend`, `IsAnimatorEnabled` e `VelocityX/Y/Z` ficam fora de `Player.Core`. Quando o avatar os declara, leia os valores diretamente no avatar com `Avatar.GetParameterAsBool` ou `GetParameterAsFloat`.
