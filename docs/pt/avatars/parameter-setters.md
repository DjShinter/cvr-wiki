---
title: "Escrita de parâmetros"
description: "Escrita de parâmetros do Animator do avatar em tempo de execução por OSC, menu AAS, perfis, fluxos de parâmetros, drivers de animação, contatos, sensores, Lua e WASM, com indicação das alterações sincronizadas."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

A sincronização de um parâmetro do avatar depende do mecanismo que escreve o valor. A maioria dos mecanismos passa por `AvatarAnimatorManager.SetParameter`, que ignora os parâmetros principais e os controlados por curvas de animação e, no cliente de quem usa o avatar, atualiza os dados de sincronização do AAS. No avatar local, `PlayerSetup.ChangeAnimatorParam` chama esse método e também atualiza os menus. Contatos, sensores e WASM escrevem diretamente no `Animator` do Unity, de modo que a alteração fica restrita ao Animator do cliente que fez a chamada.

## Mecanismos [#mechanisms]

| Mecanismo | Código do jogo | Modo de escrita | Sincronização |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | A escrita passa por `ChangeAnimatorParam(..., OSC)`. As mensagens OSC podem conter inteiros, valores de ponto flutuante ou booleanos. Se a mensagem não tiver argumento, o jogo escreve `1.0`. Os valores de ponto flutuante também são encaminhados ao [rastreamento facial via OSC](/avatars/osc-face-tracking/). | sim |
| Menu AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` ou `ChangeAnimatorParam(..., MainMenu)`. | sim |
| Perfis | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | Ao aplicar o perfil, `ApplyAdvancedSettingsFileProfile` chama `SetParameter` uma vez por valor salvo. | sim |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | O destino `AvatarAnimator` chama `ChangeAnimatorParam` somente no avatar do jogador local. Os demais destinos escrevem em um `Animator` do Unity, em um `CVRVariableBuffer` ou em um valor de um objeto que pode ser colocado na cena. Os destinos são descritos em [Fluxos de parâmetros](/avatars/parameter-streams/). | apenas para o destino `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Se o destino for o Animator do avatar local, o driver chama `AvatarAnimatorManager.SetParameter`. Para os demais componentes Animator, o driver chama `Animator.SetFloat`/`SetInteger`/`SetBool` diretamente. | no avatar local |
| [Comportamento de estado Animator Driver](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | No Animator principal do avatar local, as tarefas de entrada e saída chamam `PlayerSetup.ChangeAnimatorParam`, pelo mesmo caminho que o menu. Em cópias remotas, props e componentes Animator de mundos, o comportamento escreve diretamente no Animator. | No Animator principal do avatar local. Nos demais casos, a alteração fica restrita a cada cliente. |
| Contatos (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Grava o valor do contato por meio de `Animator.SetFloat`, `SetInteger` ou `SetBool`. | não |
| Sensores (`Sensor`) | `Koneko.Sensors.Sensor` | Grava `Distance`, `BoxDistance`, os componentes da distância com sinal e da rotação, além dos valores por alvo, por meio de `Animator.Set*`. | não |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` usa `ChangeAnimatorParam` para o avatar local e `AvatarAnimatorManager.SetParameter` para cópias remotas, caso em que a alteração fica restrita ao cliente que a fez. A [AvatarAPI](/lua/api/avatar-api#animator-parameters) detalha a chamada. | no avatar local |
| WASM | namespace `WasmScripting.Bindings.UnityEngine` | Os scripts chamam os métodos `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` do Unity nos componentes Animator que podem acessar. | não |

Quando a tabela indica “não”, a alteração fica fora dos dados de sincronização do AAS. Em geral, contatos e sensores dispensam essa sincronização, pois costumam ser processados em todos os clientes, e cada cliente calcula o valor localmente.

## Método central de escrita e atualização dos menus [#the-central-dispatcher]

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

O valor de `ParameterChangeSource`, que pode ser `Default`, `QuickMenu`, `MainMenu` ou `OSC`, serve apenas para definir quais menus recebem a notificação, evitando que o menu de origem receba a própria alteração. Em todos os casos, a escrita passa por `AvatarAnimatorManager.SetParameter`.

## Proteção de parâmetros de somente leitura [#read-only-protection]

No gerenciador do Animator, `SetParameter(name, value)` só grava o valor em parâmetros existentes, válidos e que aceitem escrita.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

O gerenciador considera de somente leitura os parâmetros controlados por curvas de animação e os 25 [parâmetros principais](/avatars/animator-parameters/). Entre os principais agora estão `Swimming`, `AFK` e `IsAnimatorEnabled`, que em builds anteriores ficavam fora dessa proteção contra escrita. Para alterar os parâmetros principais, o jogo usa propriedades tipadas de `AvatarAnimatorManager` (por exemplo, `MovementX = 1f`), que escrevem sem passar por essa verificação.

## Efeitos da escrita na sincronização [#sync-side-effects]

`AvatarAnimatorManager` redefine os métodos que escrevem valores de ponto flutuante, inteiros e booleanos. Após gravar o valor no Animator, o gerenciador dispara `OnParameterChangedFloat`/`Int`/`Bool`, que o OSC usa no envio de valores. No cliente de quem usa o avatar, o gerenciador também atualiza a entrada correspondente nos dados de sincronização do AAS e a marca como alterada. Essa etapa é omitida para parâmetros sem slot de sincronização, como os locais cujo nome começa com `#`, os do tipo Trigger, os que excedem o limite de bits e todos os parâmetros de avatares com as Advanced Avatar Settings desativadas. Parâmetros do tipo Trigger nunca alteram os dados de sincronização. O layout está descrito em [Sincronização e perfis do AAS](/avatars/aas-bookkeeping/).

## Escritas com valores repetidos [#repeated-values-are-skipped]

O jogo guarda o último valor de ponto flutuante, inteiro ou booleano que escreveu em cada parâmetro. Até que o próprio jogo reinicialize o Animator, por exemplo após aplicar uma substituição de clipe, ele ignora escritas que repetem o valor registrado, sem consultar o valor atual no componente. Uma escrita ignorada também deixa de emitir o evento de alteração e não modifica os dados de sincronização do AAS. Se um contato, um sensor ou um método Lua de escrita no `Animator` alterar o parâmetro nesse intervalo, escrever novamente o valor anterior por `SetParameter`, `ChangeAnimatorParam` ou um driver de animação não produz efeito. Os parâmetros do tipo Trigger são uma exceção e disparam a cada escrita. Antes da versão 2026.4.0, todas as escritas chegavam ao Animator.

## Processamento de mensagens OSC [#osc-dispatch]

`OSCAvatarModule` registra uma fila por tipo de valor. Ao processar cada mensagem, a fila localiza o parâmetro pelo hash do nome e chama `ChangeAnimatorParam` com `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Valores booleanos são enviados como `1` ou `0`. Um mod pode acompanhar as escritas recebidas por OSC pelos callbacks estáticos `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` e `OnIncomingAvatarNullOSCParameter`.
