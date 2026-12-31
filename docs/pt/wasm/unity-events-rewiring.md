---
title: Chamadas de scripts por eventos do Unity
description: Como chamar um método de um script WASM do ChilloutVR a partir de um Button, Toggle, Slider ou campo de entrada da interface, de um CVR Interactable ou de outro UnityEvent, quais tipos de argumento são aceitos e como diagnosticar uma chamada sem efeito.
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "48e545845276"
---

Em um mundo ou prop, é possível associar um `Button`, `Toggle`, `Slider`, `Dropdown` ou campo de entrada da interface, um CVR Interactable ou qualquer outro componente com um UnityEvent a um método do script pelo Inspector, como em um script comum do Unity. O método precisa ser `public`, ter o atributo `[ExternallyVisible]` e não receber argumentos ou receber um único argumento do tipo `int`, `float`, `string`, `bool` ou `UnityEngine.Object`. Eventos de animação não podem chamá-lo diretamente (veja [Origens da chamada](#where-the-call-can-come-from)).

## Configuração [#setting-it-up]

1. Escreva um método `public` sem parâmetros ou com um parâmetro de um tipo aceito e aplique o atributo `[ExternallyVisible]`.
2. Selecione o componente que contém o evento, por exemplo, o `Button`, e clique em + abaixo do evento (On Click).
3. Arraste o GameObject que contém o script até o campo de objeto e selecione o script e o método na lista de funções. Para um método com parâmetro, selecione a opção em Dynamic para receber o valor do componente (o valor do controle deslizante, o estado de alternância ou o texto), ou a opção em Static para informar um valor fixo.
4. Gere a build. Durante a build, o CCK redireciona cada chamada para o script e registra uma linha `[RewireUnityEvents]` por chamada no Console do Unity.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## Atributo obrigatório `[ExternallyVisible]` [#externallyvisible-is-required]

O jogo chama o método pelo nome e só consegue localizar dessa forma os métodos marcados com `[ExternallyVisible]`. Sem o atributo, o Inspector mostra o método e a build termina com sucesso, mas em tempo de execução a chamada não tem efeito nem gera erro. O atributo também funciona em métodos privados, mas a lista de funções do Unity só oferece métodos públicos. Por isso, declare o método como `public`.

Dê um nome próprio a cada método chamado dessa forma. O módulo reconhece apenas um método por nome, o primeiro declarado na classe. As demais sobrecargas nunca são chamadas, e associar um nome com sobrecargas a um valor dinâmico pode causar uma falha na build.

O atributo é dispensável nos métodos que o jogo chama automaticamente, como os métodos dos eventos do Unity e do jogo `Update` e `OnPlayerJoined`, nos métodos inscritos em `Networking.OnReceiveMessage` e nas chamadas entre os próprios scripts.

## Tipos de argumento [#argument-types]

| Tipo do parâmetro | Valor estático do Inspector | Valor dinâmico do evento |
| --- | --- | --- |
| Nenhum | Sim | Não se aplica |
| `int` | Sim | Sim, por exemplo, de `Dropdown.onValueChanged` |
| `float` | Sim | Sim, por exemplo, de `Slider.onValueChanged` |
| `string` | Sim, exceto uma string vazia | Sim, exceto uma string vazia |
| `bool` | Sim | Sim, por exemplo, de `Toggle.onValueChanged` |
| `UnityEngine.Object` ou qualquer subclasse, como `GameObject`, `Transform` ou `Material` | Sim, exceto None | Sim, exceto None |
| Qualquer outro tipo, como `Vector2` de `ScrollRect.onValueChanged` | O Unity não oferece essa opção | Não |

Há três casos de falha em tempo de execução. Em todos eles, o jogo registra um erro no log e não chama o método. Uma string vazia, seja informada como valor estático ou enviada por um campo de entrada cujo texto foi apagado, gera uma `ArgumentNullException`. Um argumento de objeto com valor None gera uma `NullReferenceException`. O CCK descarta um valor dinâmico de tipo incompatível durante a build. Com isso, o jogo tenta chamar o método sem o argumento e a chamada falha com uma `IndexOutOfRangeException` antes de executar o método. Para esses eventos, use um método sem parâmetro e leia o valor diretamente do componente.

Além de chamar os métodos do script, um UnityEvent pode ativá-lo ou desativá-lo pela caixa de seleção `enabled`. Durante a build, o CCK desativa as chamadas herdadas que não têm função no jogo, como `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` e `StopAllCoroutines`.

## Origens da chamada [#where-the-call-can-come-from]

| Origem | Como configurar a chamada |
| --- | --- |
| Componentes da interface (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, campos de entrada), em mundos e props | Use o evento do componente no Inspector, conforme a configuração acima. Avatares não podem usar esses componentes, pois o jogo remove todos os objetos de interface do avatar ao carregá-lo. |
| CVR Interactable, em mundos e props | Adicione uma ação com a operação Method Call e associe o método ao evento. |
| Eventos de animação, em mundos e props | A chamada direta não funciona. Ao carregar o conteúdo, o jogo remove todos os eventos de animação cuja função esteja fora da lista restrita de funções dos componentes do CVR. Assim, um evento de animação com o nome de um método do script nunca chega ao método. A única forma é usar o gatilho personalizado do CVR Interactable. Dê à função do evento de animação o nome `CustomTrigger`, coloque um CVR Interactable no mesmo GameObject do `Animator` e adicione uma ação On Custom Trigger com um Method Call que chame o método. |
| Outros componentes do conteúdo | Qualquer UnityEvent de um componente que o jogo mantenha para o tipo de conteúdo. A página [Componentes permitidos](/cck/allowed-components) lista os componentes mantidos em cada tipo de conteúdo e as chamadas de eventos preservadas. |

## Cliente que executa o método [#which-client-runs-the-method]

Um UnityEvent é executado no cliente em que é disparado, sem enviar nada aos outros clientes. Um clique na interface executa o método apenas para quem clicou. Para que todos vejam o resultado, envie uma mensagem pela rede e trate-a em cada cliente.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

`loopback: true` também entrega a mensagem à cópia do remetente, de modo que o jogador que clicou ouve o sino pelo mesmo trecho de código. A página [Rede](networking.md) explica os limites de tamanho e frequência das mensagens.

O sentido inverso, um campo `UnityEvent` do script cujo evento é disparado por código, está descrito em [Campos UnityEvent](serialization.md#unityevent-fields). Os listeners desse campo nunca são executados no CCK atual.

## Por que a chamada não tem efeito? [#when-the-call-does-nothing]

Consulte o Console do Unity após gerar a build e o log do jogo após clicar. Durante a build, o CCK registra uma linha por chamada redirecionada, como `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` ou `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Sintoma | Causa e solução |
| --- | --- |
| Nenhuma linha `[RewireUnityEvents]` para a chamada | O evento não tem como alvo um script desse conteúdo ou o alvo está ausente. Verifique o campo de objeto do evento. |
| A linha aparece, mas o log do jogo não registra nada | Falta o atributo `[ExternallyVisible]` no método ou o método foi renomeado após a associação (nesse caso, o Unity indica que o alvo está ausente). Adicione o atributo ou selecione o método novamente. |
| `-> no-op (disabled)` | O evento chama um dos métodos herdados desativados, como `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` para um método com parâmetro | O tipo do valor do evento é incompatível. O log do jogo registra uma `IndexOutOfRangeException`. |
| Aviso `Unhandled argument mode` | A chamada usa um modo de argumento que o CCK não redireciona. Configure a chamada novamente com um tipo aceito. |
| `ArgumentNullException` ou `NullReferenceException` no log do jogo | A chamada recebeu uma string vazia ou um objeto com valor None. |
| `... threw ..., dispatching to the wasm module to handle.` | O método foi executado, mas uma chamada dentro dele foi recusada (veja [O que um script pode acessar](permissions.md)). |
| O efeito só aparece para quem clicou | Esse é o comportamento esperado dos eventos da interface. Envie uma mensagem pela rede conforme o exemplo acima. |

Adicione um `Debug.Log` com um identificador na primeira linha do método para verificar pelo log do jogo se o método chegou a ser executado.

## Tópicos relacionados [#related]

A página [Eventos](events.md) lista os eventos que o jogo chama pelo nome, [Criação de um script WASM](authoring.md) apresenta as regras para as classes dos scripts e [Erros de compilação e depuração](errors-and-debugging.md) indica onde encontrar o log do jogo.
