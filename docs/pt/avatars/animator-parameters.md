---
title: "Parâmetros do Animator"
description: "Parâmetros que o ChilloutVR lê ou escreve no Animator do avatar: os 25 principais, transmissão aos outros jogadores, prefixo local # e uso por scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

O jogo controla 25 parâmetros do Animator do avatar. Basta declarar um deles com o nome correspondente no controlador para que o jogo preencha seu valor. Scripts, OSC e o menu Advanced Settings não podem escrever nesses parâmetros. Nos clientes dos outros jogadores, os valores vêm dos dados de movimento de quem usa o avatar ou são calculados pelo próprio cliente receptor. Os demais parâmetros são sincronizados pelas [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Parâmetros principais [#core-parameters]

Os 25 parâmetros principais são de somente leitura para os demais mecanismos de escrita de parâmetros (consulte [Escrita de parâmetros](/avatars/parameter-setters/)). A coluna Tipo indica o tipo de valor que o jogo escreve. É possível declarar um parâmetro principal com outro tipo, e o jogo converte o valor da mesma forma que em qualquer operação de escrita. Para Int, o valor é arredondado. Para Bool, o valor é `true` a partir de `0.5`. Para Trigger, o valor é ativado a partir de `0.5` e redefinido abaixo desse limite. O controlador padrão `AvatarAnimator` do CCK declara `Emote` e `Toggle` como Float e `CancelEmote` como Trigger.

| Nome | Tipo | Origem do valor no cliente remoto | Observações |
| --- | --- | --- | --- |
| `MovementX` | `float` | dados de movimento | Entrada de movimento lateral. Para o jogador local, o valor de entrada é multiplicado pelo multiplicador de corrida e dividido pelo multiplicador de corrida do mundo, de modo que fica abaixo de `1.0` ao caminhar e chega a `1.0` ao correr. |
| `MovementY` | `float` | dados de movimento | Entrada de movimento para a frente, com o mesmo ajuste. |
| `Grounded` | `bool` | sinalizador de movimento | Ativo enquanto o jogador está no chão, nadando, sentado ou com o jogo pausado. |
| `Crouching` | `bool` | sinalizador de movimento | Estado de agachamento. |
| `Prone` | `bool` | sinalizador de movimento | Estado deitado de bruços. |
| `Flying` | `bool` | sinalizador de movimento | Ativo durante o voo ou o uso dos controles de gravidade zero. |
| `Sitting` | `bool` | sinalizador de movimento | Ativo enquanto o jogador ocupa um assento. |
| `Swimming` | `bool` | sinalizador de movimento | Ativo enquanto o controlador usa a animação de nado. |
| `GestureLeft` | `float` | dados de movimento | Gesto da mão esquerda, conforme descrito em [Gestos das mãos](/avatars/hand-gestures/). |
| `GestureRight` | `float` | dados de movimento | Gesto da mão direita. |
| `GestureLeftIdx` | `int` | calculado | Valor de `GestureLeft` arredondado para o inteiro mais próximo, gravado sempre que o jogo escreve em `GestureLeft`. |
| `GestureRightIdx` | `int` | calculado | Mesmo comportamento para a mão direita. |
| `Toggle` | `int` | dados de movimento (byte) | Estado de alternância selecionado, de `0` a `7`. |
| `Emote` | `int` | dados de movimento (byte) | `0` indica ausência de emote, e os valores de `1` a `8` reproduzem de `Emote1` a `Emote8`. Para o jogador local, o valor volta a `0` após 0,1 s. |
| `CancelEmote` | `bool` | calculado | Ativado quando um emote deve parar. Nas cópias remotas, o valor é calculado a cada quadro, conforme descrito abaixo. |
| `AFK` | `bool` | sinalizador de movimento | Ativo quando a detecção de AFK em VR está habilitada e o jogador tira o headset, ou quando aciona a opção AFK. |
| `IsLocal` | `bool` | calculado | `true` no avatar local e `false` em todas as cópias remotas. |
| `IsFriend` | `bool` | calculado | Indica se quem vê o avatar tem amizade com quem o usa. Sempre `false` no avatar local. |
| `DistanceTo` | `float` | calculado | Distância em metros entre o jogador local e o avatar em questão. Vale `0` no avatar local. |
| `VisemeIdx` | `int` | calculado | Visema atual, de `0` a `14`, obtido da sincronização labial do próprio receptor. |
| `VisemeLoudness` | `float` | calculado | Intensidade do visema. No modo de sincronização labial por visemas, vale `1 - peak` enquanto o visema é `0` (silêncio). Para obter uma curva que indique a fala, inverta o valor. Nos modos de blendshape único e osso da mandíbula, recebe o peso bruto. |
| `VelocityX` | `float` | calculado | Velocidade no eixo X do espaço do mundo, obtida do controlador no avatar local e da velocidade da raiz recebida pela rede nos avatares remotos. |
| `VelocityY` | `float` | calculado | Velocidade no eixo Y (vertical) do espaço do mundo. |
| `VelocityZ` | `float` | calculado | Velocidade no eixo Z do espaço do mundo. |
| `IsAnimatorEnabled` | `bool` | calculado | `true` a partir da configuração. Nos avatares remotos, vale `false` enquanto o jogo oculta o avatar (fora do campo de visão, por distância ou por classificação). |

Evite depender dos valores padrão que o controlador atribui aos parâmetros principais. O jogo os sobrescreve ao configurar o avatar, após inserir uma animação de assento ou de morte em um [slot de substituição](/avatars/override-slots-and-layers/), quando a opção Dehumanize Remote Avatars de quem vê o avatar remove ou restaura seu rig humanoide e quando um avatar remoto oculto volta a aparecer. Na configuração, `IsAnimatorEnabled` vale `true` em todos os avatares, inclusive no local, e `DistanceTo` vale `-1` até a primeira atualização. Em Lua, `Player.Core` fornece `GestureLeftIdx` e `GestureRightIdx` mesmo quando o controlador não os declara.

### Mudanças nos parâmetros principais [#what-changed]

O conjunto de parâmetros principais agora inclui `Swimming`, `AFK` e `IsAnimatorEnabled`. Em builds anteriores do jogo, era possível escrever em `Swimming` e `AFK`, e seus valores ficavam restritos ao cliente local. Agora são de somente leitura e chegam aos outros jogadores pelos sinalizadores de movimento. `IsAnimatorEnabled` é novo.

O CCK 4.0.4 não contabiliza `IsAnimatorEnabled` no limite de bits de sincronização de Advanced Avatar Settings.

## Transmissão dos valores dos parâmetros principais [#how-core-values-reach-other-players]

Os dados de movimento de quem usa o avatar incluem `MovementX`, `MovementY`, `GestureLeft` e `GestureRight` como valores de ponto flutuante, `Emote` e `Toggle` como bytes, e `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` e `AFK` como sinalizadores de um bit. A cada quadro, todos os clientes remotos gravam esses valores em suas cópias do avatar. Eles calculam o próprio valor de `CancelEmote`, conforme descrito abaixo, sem aplicar o valor de quem usa o avatar.

Há uma exceção. Durante uma animação de morte em combate, as cópias remotas deixam de aplicar `Grounded` e `Emote` dos dados de movimento até o fim da animação.

Cada receptor calcula os demais valores a partir do próprio estado: `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` e `IsAnimatorEnabled`.

No avatar local, `CancelEmote` vale `true` enquanto há um emote em reprodução e o jogador aciona um controle de movimento. Nos avatares remotos, a atualização de cada quadro define `CancelEmote` como `true` apenas enquanto há um emote em reprodução e o jogador aciona um controle de movimento (exceto durante uma animação de morte em combate), e como `false` nos demais casos. O jogo também força o valor `true` quando volta a exibir um avatar remoto oculto e no início e no fim de uma animação de morte, até a próxima atualização regular. Antes da versão 2026.4.0, os receptores aplicavam o valor de `CancelEmote` que vinha nos dados de movimento de quem usava o avatar.

## Prefixo `#` para parâmetros locais [#local-only--prefix]

Um parâmetro cujo nome começa com `#` é local. Parâmetros locais e parâmetros do tipo `Trigger` nunca são sincronizados nem consomem bits do limite do AAS. Use o prefixo `#` nos nomes de parâmetros de estado do menu, opções de depuração ou outros valores que devam ficar restritos ao cliente local.

## Sincronização dos demais parâmetros por AAS [#everything-else-aas-sync]

O jogo sincroniza pelas Advanced Avatar Settings os parâmetros que não são locais, do tipo Trigger, principais nem controlados por curvas de animação, desde que a caixa Advanced Settings no [CVR Avatar](/cck/components/cvr-avatar) esteja marcada e o parâmetro caiba no limite de 3200 bits. Os critérios estão detalhados em [Sincronização e perfis do AAS](/avatars/aas-bookkeeping/).

## Acesso por scripts [#scripting-view]

Os scripts Lua podem ler parte desses parâmetros por meio de `Player.Core` (consulte [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` e `AFK`.

Os parâmetros `IsLocal`, `IsFriend`, `IsAnimatorEnabled` e `VelocityX/Y/Z` não estão disponíveis em `Player.Core`. Quando o avatar os declara, leia-os no próprio avatar com `Avatar.GetParameterAsBool` ou `GetParameterAsFloat`.

Scripts WASM de mundos e props podem ler os parâmetros principais de qualquer jogador no `Animator` raiz do avatar, mas não podem alterá-los. Obtenha o avatar com `GetWornAvatar()` em um `CVR.Player` e sua raiz com `GetRootObject()`. Em seguida, chame `GetComponent<Animator>()` e `GetFloat`, `GetBool` ou `GetInteger`. Verifique se o resultado de cada etapa é `null`, pois o avatar do jogador pode não estar carregado nesse cliente. Ele pode ainda estar carregando, estar bloqueado ou filtrado, ter sido substituído à força pelo Lookalike ou ter sido descarregado após permanecer oculto por algum tempo. Um jogador oculto apenas por distância ou pelo limite Max Shown Avatar Limit de quem o vê é exibido como [Lookalike](/avatars/lookalikes), mas `GetWornAvatar()` continua retornando seu avatar até que o jogo o descarregue (Unload Hidden Avatars After, 60 segundos por padrão). Para um jogador oculto pela opção Cull Avatars by View, a chamada continua retornando o avatar, pois o culling por campo de visão nunca o descarrega. Em ambos os casos, a raiz fica inativa e os parâmetros principais deixam de ser atualizados até que o avatar volte a aparecer (consulte [Escala e culling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Consulte o Animator novamente a cada acesso, pois ele é substituído quando o jogador troca de avatar ou quando um avatar oculto é carregado novamente. A leitura de um parâmetro que o controlador não declara retorna `0`. Os métodos de escrita lançam uma exceção porque o avatar não pertence ao mesmo conteúdo que o script (`... requires Self scope, the target object is ExternalContent.`). Em um script de avatar, `GetComponent` e os métodos de leitura também lançam exceções, assim como todas as chamadas com verificação de acesso (consulte [Escrita de parâmetros](/avatars/parameter-setters/#wasm-scripts)).

Este script de mundo ou prop registra uma mensagem a cada quadro enquanto o jogador local aponta com a mão esquerda e `Grounded` está ativo.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

Para acompanhar os valores durante os testes, use um monitor OSC na porta de envio do jogo. O jogo informa por OSC cada parâmetro declarado quando seu valor muda, inclusive os parâmetros principais (consulte [OSC](/avatars/osc/)).
