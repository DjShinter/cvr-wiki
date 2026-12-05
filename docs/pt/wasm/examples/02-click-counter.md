---
title: "02: Contador de cliques"
description: Um botão da interface que incrementa um contador exibido em um rótulo do TextMeshPro por meio do redirecionamento de chamadas persistentes do Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Este exemplo mostra como um botão da interface chama um script WASM. A chamada persistente de `UnityEngine.UI.Button.onClick` aponta para um método `public` com o atributo `[ExternallyVisible]` no comportamento `ClickCounter`. Durante a build do CCK, a chamada é redirecionada para que o clique chegue ao módulo WASM como `TriggerScriptEvent("OnClicked")`. A contagem aparece em um rótulo `TextMeshProUGUI`.

## Configuração da cena (contexto de mundo)

Crie um `Canvas` no modo World Space com dois filhos, um `Button` (`UnityEngine.UI.Button`) e um `TextMeshProUGUI` para exibir a contagem. Um segundo `Button` para zerar o contador é opcional.

Adicione um GameObject com o componente `ClickCounter` e arraste o texto da contagem para o campo `Display`. Na lista **OnClick ()** do botão, selecione o componente `ClickCounter` como alvo e escolha `OnClicked`. Na lista do botão de zerar, escolha `OnResetClicked`. Adicione um `CCKWasmProjectDescriptor` à raiz do conteúdo (o mundo).

O script funciona sem guardar uma referência ao botão. Como os bindings do Unity não incluem `UnityEngine.UI.Button`, toda a ligação é feita pelo sistema de chamadas persistentes.

## Código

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

Arquivo de origem `examples/02_ClickCounter.cs`.

## O que acontece durante a build

Para cada `PersistentCall` de `Button.onClick` que aponta para um `WasmBehaviour`, o CCK redireciona `m_Target` para o `WasmRuntimeBehaviour` que o substitui no mesmo GameObject. Para callbacks sem retorno, como `OnClicked`, o CCK troca `m_MethodName` por `TriggerScriptEvent` e guarda o nome original do método, `"OnClicked"`, em `m_StringArgument`.

Em tempo de execução, o clique chama `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, que passa o nome do método para a função exportada pelo módulo `scripting_call_trigger_script_event`. O código gerado para encaminhar a chamada procura `OnClicked` nesse comportamento e executa o método. Como esse código só expõe métodos com `[ExternallyVisible]`, use o atributo em todo método que for alvo de um UnityEvent.

[Redirecionamento de eventos do Unity](../unity-events-rewiring.md) explica o mecanismo completo, inclusive a sequência de duas chamadas usada para argumentos tipados.

## Exemplos com argumentos tipados

| Método | Redirecionamento |
| --- | --- |
| `AddAmount(int)` | Vincule o método a um argumento estático do tipo int no Inspector. O processador insere a sequência `set__InternalEventIntArg(42)` + `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Funciona da mesma forma, com `set__InternalEventStringArg` + `TriggerScriptEventString`. |

Só é possível redirecionar métodos que recebem um único argumento (veja as regras em [Eventos](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)).

## Modelo de permissões

A entrada do Unity aciona `Button.onClick`. Daí, a chamada passa pela chamada persistente, por `WasmRuntimeBehaviour` e pela função exportada pelo módulo antes de chegar ao seu método. Para alterar `TextMeshProUGUI.text`, o rótulo precisa estar no seu próprio conteúdo (escopo `Self`). Um rótulo no mesmo mundo atende a esse requisito.

## O que experimentar

Você pode adicionar um segundo `TextMeshProUGUI` para mostrar o tempo desde o último clique. Calcule a diferença entre os valores de `Time.time` em `Update`. Você também pode usar um Slider. Aponte o evento `onValueChanged(float)` para um método `public` com `[ExternallyVisible]` e assinatura `void SetStep(float)`, pois o CCK consegue redirecionar uma chamada com um único argumento de ponto flutuante. Para manter a contagem entre sessões, combine este exemplo com [05: Bloco de notas com armazenamento de arquivos](05-file-storage-notepad.md).

[Eventos](../events.md) lista os tipos de argumento que um método de script pode receber.
