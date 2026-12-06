---
title: "01: Olá, mundo"
description: "Um script WASM mínimo que registra o início em Start, conta quadros em Update e registra o encerramento em OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Antes de escrever outro script, compile este exemplo para verificar se o conjunto de ferramentas de compilação está funcionando. A classe deriva de `WasmBehaviour`, registra mensagens com `Debug.Log`, lê `Time.time` e serializa um `int` privado, operações permitidas tanto em mundos quanto em props.

## Configuração da cena [#scene-setup]

Use um GameObject na hierarquia do conteúdo e adicione um `CCKWasmProjectDescriptor` à raiz. Anexe o script `HelloWorld` ao GameObject ou inclua o script em `includedScripts` no descritor.

## Código [#code]

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    public int logEveryNFrames = 60;

    [WasmSerialized] private int frames;

    void Start()
    {
        Debug.Log("HelloWorld: script started.");
    }

    void Update()
    {
        if (logEveryNFrames <= 0) return;
        frames++;
        if (frames % logEveryNFrames == 0)
        {
            Debug.Log($"HelloWorld: frame {frames}, t={Time.time:F2}s");
        }
    }

    void OnDestroy()
    {
        Debug.Log("HelloWorld: script stopped.");
    }
}
```

O código está em `examples/01_HelloWorld.cs`.

## Mensagens no console [#what-to-look-for]

Assim que o conteúdo é carregado, o console exibe `HelloWorld: script started.` e, em seguida, uma linha a cada `logEveryNFrames` quadros. O valor padrão de 60 quadros corresponde a cerca de uma mensagem por segundo a 60 fps. Para desativar o registro periódico, defina o campo como `0` ou um valor negativo. Quando a instância é descartada, como ocorre se o jogador se teletransporta para outro local ou se o mundo é descarregado, o script registra `HelloWorld: script stopped.`

## Funcionamento do script [#walkthrough]

Como `public int logEveryNFrames = 60;` declara um campo público, o CCK serializa o valor por padrão e o campo pode ser editado no Inspector do Unity.

A declaração `[WasmSerialized] private int frames;` inclui o atributo que permite serializar o campo privado. O CCK grava no módulo o valor que o campo tem durante a build, e o script retoma esse valor inicial sempre que o conteúdo é recarregado.

O jogo oferece `Debug.Log` por meio de um binding implementado manualmente (`DebugLinks`) para registrar mensagens no log do CVR. A propriedade `Time.time` também é exposta por um binding, aceita apenas leitura e retorna quantos segundos se passaram desde o carregamento da cena.

## Modelo de permissões [#permission-model]

Como `Debug.Log` dispensa verificação de acesso e `Time.time` aceita qualquer proprietário e qualquer alvo nessa verificação, `HelloWorld` funciona tanto em mundos quanto em props. A página [Contexto de avatar](avatar/index.md) descreve a situação atual dos scripts de avatar.

## Variações do exemplo [#things-to-try]

Depois de confirmar que o script funciona, altere `logEveryNFrames` no Inspector e verifique se a nova build incorpora o valor. Para registrar o momento em que o script é ativado ou desativado, adicione `void OnEnable() => Debug.Log("Enabled");` e `void OnDisable() => Debug.Log("Disabled");`. Se o campo `logEveryNFrames` for marcado com `[NonWasmSerialized]`, as alterações no Inspector deixam de surtir efeito em tempo de execução.

A página [Eventos](../events.md) reúne os demais eventos do Unity que o script pode tratar, e [Serialização](../serialization.md) explica as regras dos atributos.
