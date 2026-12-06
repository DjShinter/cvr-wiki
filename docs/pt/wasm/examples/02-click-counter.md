---
title: "02: Contador de cliques"
description: Um contador de cliques no TextMeshPro que um botão da interface atualiza por meio de uma chamada persistente do Unity redirecionada a um script WASM.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Neste exemplo, um botão da interface chama um script WASM para atualizar um contador de cliques. A chamada persistente de `UnityEngine.UI.Button.onClick` tem como alvo um método `public` com o atributo `[ExternallyVisible]` no comportamento `ClickCounter`. Durante a build, o CCK redireciona essa chamada para que o clique chegue ao módulo WASM como `TriggerScriptEvent("OnClicked")`, e a contagem aparece em um rótulo `TextMeshProUGUI`.

## Configuração da cena (contexto de mundo) [#scene-setup-world-context]

Crie um `Canvas` no modo World Space e adicione dois filhos ao GameObject do Canvas, um com o componente `Button` do tipo `UnityEngine.UI.Button` e outro com o `TextMeshProUGUI` que exibirá a contagem. Para incluir a opção de zerar o contador, adicione um segundo `Button`.

Crie um GameObject com o componente `ClickCounter` e arraste o componente que exibe a contagem para o campo `Display`. Na lista **OnClick ()** do primeiro botão, indique o `ClickCounter` como alvo e selecione `OnClicked`. Se houver um botão para zerar a contagem, use o mesmo alvo e selecione `OnResetClicked`. Adicione um `CCKWasmProjectDescriptor` à raiz do mundo.

Como os bindings do Unity não incluem `UnityEngine.UI.Button`, o script não guarda nenhuma referência ao botão. Todo o vínculo passa pelo sistema de chamadas persistentes.

## Código [#code]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

O código está em `examples/02_ClickCounter.cs`.

## Redirecionamento durante a build [#what-happens-at-build-time]

Em cada `PersistentCall` de `Button.onClick` que tem um `WasmBehaviour` como alvo, o CCK atualiza `m_Target` para apontar para o `WasmRuntimeBehaviour` que substitui o comportamento no mesmo GameObject. No caso de callbacks sem retorno, como `OnClicked`, o CCK substitui o valor de `m_MethodName` por `TriggerScriptEvent` e guarda o nome original do método, `"OnClicked"`, em `m_StringArgument`.

Em tempo de execução, o clique aciona `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, que envia o nome do método à função `scripting_call_trigger_script_event` exportada pelo módulo. O código gerado para encaminhar a chamada localiza `OnClicked` nesse comportamento e executa o método. Como esse código só expõe métodos com `[ExternallyVisible]`, aplique o atributo a todo método que receber chamadas de um UnityEvent.

A página [Redirecionamento de eventos do Unity](../unity-events-rewiring.md) descreve o mecanismo completo, incluindo as duas chamadas necessárias para encaminhar um argumento tipado.

## Exemplos com argumentos tipados [#typed-argument-examples]

| Método | Redirecionamento |
| --- | --- |
| `AddAmount(int)` | Vincule o método a um argumento estático do tipo int no Inspector. O processador insere a sequência `set__InternalEventIntArg(42)` + `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Funciona da mesma forma, com `set__InternalEventStringArg` + `TriggerScriptEventString`. |

O redirecionamento de chamadas com argumentos só funciona para métodos que recebem um único argumento. A página [Eventos](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) reúne as regras.

## Modelo de permissões [#permission-model]

O Unity processa a entrada e dispara `Button.onClick`, cuja chamada persistente passa por `WasmRuntimeBehaviour` e pela função exportada pelo módulo até chegar ao método do script. A escrita em `TextMeshProUGUI.text` exige que o rótulo pertença ao mesmo conteúdo que o script (escopo `Self`), requisito atendido quando ambos estão no mesmo mundo.

## Variações do exemplo [#things-to-try]

Para mostrar quanto tempo se passou desde o último clique, adicione um segundo `TextMeshProUGUI` e calcule a diferença entre os valores de `Time.time` em `Update`. Também é possível usar um Slider. Vincule `onValueChanged(float)` a um método `public` com `[ExternallyVisible]` e a assinatura `void SetStep(float)`, pois o CCK consegue redirecionar chamadas com um único argumento de ponto flutuante. Para manter a contagem entre sessões, combine este exemplo com [05: Bloco de notas com gravação em disco](05-file-storage-notepad.md).

Os tipos de argumento aceitos pelos métodos do script estão em [Eventos](../events.md).
