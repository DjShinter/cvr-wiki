---
title: "Escrita de parâmetros"
description: "Como OSC, o menu AAS, perfis, fluxos de parâmetros, drivers de animação, contatos, sensores, Lua e WASM escrevem parâmetros do Animator do avatar em tempo de execução e quais alterações são sincronizadas."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Vários mecanismos podem escrever nos parâmetros do avatar, e a sincronização depende do caminho que a escrita segue. A maioria passa por `AvatarAnimatorManager.SetParameter`, que ignora parâmetros principais e parâmetros controlados por curvas. No cliente de quem usa o avatar, esse método também alimenta o pacote de dados de sincronização do AAS. Para o avatar local, `PlayerSetup.ChangeAnimatorParam` chama o método e atualiza os menus. Contatos, sensores e WASM chamam diretamente o `Animator` do Unity e alteram apenas a cópia do Animator no cliente que fez a chamada.

## Mecanismos

| Mecanismo | Código do jogo | Caminho | Sincroniza? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Aceita int, float e bool. Uma mensagem sem argumento escreve `1.0`. Floats também alimentam o rastreamento facial. Veja [Rastreamento facial via OSC](/avatars/osc-face-tracking/). | sim |
| Menu AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` ou `ChangeAnimatorParam(..., MainMenu)`. | sim |
| Perfis | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` chama `SetParameter` para cada valor salvo. | sim |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | O destino `AvatarAnimator` chama `ChangeAnimatorParam` apenas no avatar do próprio jogador local. Outros destinos escrevem em um `Animator` do Unity, em um `CVRVariableBuffer` ou em um valor de um objeto que pode ser colocado na cena. Veja [Fluxos de parâmetros](/avatars/parameter-streams/). | só no destino `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | No Animator do avatar local, chama `AvatarAnimatorManager.SetParameter`. Em qualquer outro Animator, chama diretamente `Animator.SetFloat`/`SetInteger`/`SetBool`. | no avatar local |
| Contatos (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Escreve o valor do contato com `Animator.SetFloat`, `SetInteger` ou `SetBool`. | não |
| Sensores (`Sensor`) | `Koneko.Sensors.Sensor` | Escreve `Distance`, `BoxDistance`, os componentes de distância com sinal e de rotação e os valores de cada alvo com `Animator.Set*`. | não |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` chama `ChangeAnimatorParam` no avatar local e `AvatarAnimatorManager.SetParameter` nas cópias remotas (a alteração fica no cliente). Veja [AvatarAPI](/lua/api/avatar-api#animator-parameters). | no avatar local |
| WASM | namespace `WasmScripting.Bindings.UnityEngine` | Os scripts chamam `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` do Unity nos componentes Animator aos quais têm acesso. | não |

Quando a tabela indica “não”, a alteração fica fora do pacote de dados do AAS. Isso normalmente funciona bem para contatos e sensores, pois eles costumam rodar em todos os clientes, e cada um calcula seu próprio valor.

## Método central de escrita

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

`ParameterChangeSource` pode ser `Default`, `QuickMenu`, `MainMenu` ou `OSC`. Ele só define quais menus recebem o aviso de mudança, para que um menu não receba de volta a alteração que ele mesmo fez. A escrita sempre passa por `AvatarAnimatorManager.SetParameter`.

## Proteção de parâmetros de somente leitura

No gerenciador do Animator, `SetParameter(name, value)` só escreve se o parâmetro existir, for válido e aceitar escrita.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Um parâmetro é de somente leitura quando uma curva de animação o controla ou quando ele é um dos 25 [parâmetros principais](/avatars/animator-parameters/). Hoje, eles incluem `Swimming`, `AFK` e `IsAnimatorEnabled`, que aceitavam escrita em builds anteriores. O jogo escreve nos parâmetros principais por meio de propriedades tipadas de `AvatarAnimatorManager` (por exemplo, `MovementX = 1f`), que não passam por essa verificação.

## O que acontece com a sincronização

`AvatarAnimatorManager` redefine os métodos de escrita de float, int e bool. Depois de escrever no Animator, ele dispara `OnParameterChangedFloat`/`Int`/`Bool` (que o OSC usa para enviar valores). No cliente de quem usa o avatar, também atualiza a entrada do parâmetro no pacote de dados do AAS e a marca como alterada. Ficam fora desse pacote os parâmetros sem slot de sincronização, incluindo os locais com nome iniciado por `#`, os triggers, os que excedem o limite e todos os parâmetros de avatares sem Advanced Avatar Settings. Os triggers nunca alteram o pacote de dados. Veja o layout em [Sincronização e perfis do AAS](/avatars/aas-bookkeeping/).

:::note[Coming in public-nightly]
A partir da build 27075534 (2026-12-02), o jogo guarda o último valor float, int ou bool que escreveu em cada parâmetro. Até que o próprio jogo reinicialize o Animator (por exemplo, após substituir um clipe), ele pula escritas com o mesmo valor sem consultar o valor atual do Animator. Se um contato, um sensor ou um método Lua de escrita no `Animator` alterar o valor nesse meio-tempo, tentar escrever de novo o valor anterior por `SetParameter`, `ChangeAnimatorParam` ou um driver de animação não tem efeito. Triggers disparam a cada escrita.
:::

## Processamento de mensagens OSC

`OSCAvatarModule` registra uma fila para cada tipo de valor. Cada fila busca o parâmetro pelo hash do nome e chama `ChangeAnimatorParam` com `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Valores bool são enviados como `1` ou `0`. Se você quiser que um mod acompanhe as escritas recebidas via OSC, use os callbacks estáticos `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` e `OnIncomingAvatarNullOSCParameter`.
