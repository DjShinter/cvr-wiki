---
title: "02: Contador de cliques"
description: Um botão de interface que incrementa um contador exibido em um rótulo TextMeshPro, vinculado ao script pela lista On Click do botão.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

Este exemplo cria um botão no espaço do mundo que conta cliques e exibe o total em um rótulo TextMeshPro. Ele demonstra como um botão de interface, ou qualquer outro UnityEvent, chama um método de um script. Selecione o método na lista On Click do botão. O método precisa ser `public` e ter o atributo `[ExternallyVisible]`. O exemplo foi escrito para mundos e também funciona em props.

## Configuração da cena [#scene-setup]

1. Crie um `Canvas` no mundo e configure a renderização como World Space.
2. Adicione um `Button` (`UnityEngine.UI.Button`) e um rótulo `TextMeshProUGUI` como objetos filhos. Um segundo `Button` para zerar o contador é opcional.
3. Crie um GameObject, adicione o componente `ClickCounter` e arraste o rótulo para o campo `Display`.
4. Adicione uma entrada à lista On Click () do botão, arraste o GameObject com `ClickCounter` para a entrada e selecione `ClickCounter > OnClicked`. Faça o mesmo no botão para zerar o contador com `OnResetClicked`.

O script nunca guarda uma referência ao botão. `UnityEngine.UI.Button` não está disponível para scripts, portanto não é possível adicionar listeners por código. Os vínculos são configurados no Inspector.

## Código [#code]

Este script funciona em mundos e props.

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

Também é possível baixar o arquivo [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs).

## Chamada do método ao clicar [#how-the-click-reaches-your-method]

Durante a build, o CCK reescreve cada entrada de UnityEvent que aponta para um script WASM, de modo que o jogo possa chamar o método pelo nome. O Console do Unity exibe uma linha `[RewireUnityEvents]` para cada entrada processada. No jogo, o clique executa o método como qualquer outro evento.

Duas regras determinam se a chamada funciona. O método precisa ser `public`, senão o Unity não o exibe na lista suspensa. Também precisa ter o atributo `[ExternallyVisible]`. O CCK só permite chamar por eventos os métodos com esse atributo, e um clique vinculado a um método sem ele simplesmente não produz efeito.

| Método | Configuração do vínculo |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | Sem argumento. Selecione o método na lista On Click (). |
| `AddAmount(int)` | Selecione o método e digite o número na entrada (um argumento estático), por exemplo, `5`. |
| `SetLabel(string)` | Da mesma forma, com uma string como argumento estático. |

Um método pode não receber argumentos ou receber um único argumento do tipo `int`, `float`, `string`, `bool` ou `UnityEngine.Object`. Além de um valor estático digitado na entrada, o argumento pode vir do próprio evento, como o `float` de On Value Changed de um `Slider` ou a `string` de um campo de entrada. A página [Eventos](../events.md#calling-your-methods-from-unity-events) apresenta todas as regras.

## Tipos de conteúdo compatíveis [#where-it-works]

Em um mundo, o rótulo faz parte da cena do mundo, portanto o script pode alterar seu texto. Em um prop, funciona da mesma forma desde que o rótulo esteja dentro do prop. Escrever em `text` de um rótulo que pertence a outro conteúdo lança uma exceção que informa que o alvo não pertence ao mesmo conteúdo que o script. Em um avatar, a alteração do rótulo lança uma exceção na build atual do jogo ([Exemplos no contexto de avatares](avatar/index.md)).

O contador é individual por cliente. Cada jogador tem sua própria contagem, e os demais não veem os cliques dele. O exemplo [06: Contador em rede](06-networked-counter.md) compartilha a contagem.

## Teste [#test-it]

Use Build & Test no painel de build do CCK. No jogo, clique no botão com o laser ou o mouse e observe a contagem aumentar no rótulo. Em seguida, pressione o botão para zerar o contador. Se o clique não produzir efeito, confira se a entrada On Click () ainda aponta para `ClickCounter` e se o método tem o atributo `[ExternallyVisible]`. Depois, procure uma exceção no log do jogo ([Logs do jogo](/logs/)).

## Variações do exemplo [#things-to-try]

Adicione um segundo `TextMeshProUGUI` que exiba o tempo desde o último clique, calculado a partir de `Time.time` em `Update`. Vincule On Value Changed (Single) de um `Slider` a um novo método `public`, com `[ExternallyVisible]`, de assinatura `void SetStep(float)` e selecione a entrada dinâmica para passar o valor do controle deslizante. Para manter a contagem entre sessões, combine este exemplo com [05: Bloco de notas com gravação em disco](05-file-storage-notepad.md).

A página [Redirecionamento de eventos do Unity](../unity-events-rewiring.md) detalha a etapa de build.
