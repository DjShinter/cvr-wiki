---
title: "01: Olá, mundo"
description: "Um script WASM mínimo que escreve no log em Start, conta quadros em Update e escreve no log de novo em OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "09fe27c5dbea"
---

Compile este script primeiro para conferir se o conjunto de ferramentas de compilação funciona antes de escrever seu próprio script. Ele deriva de `WasmBehaviour`, escreve no log com `Debug.Log`, lê `Time.time` e serializa um `int` privado. Todas essas operações são permitidas em scripts de mundos e props.

## Configuração da cena

Você precisa de um GameObject na hierarquia do conteúdo e de um `CCKWasmProjectDescriptor` na raiz do conteúdo. Adicione o script `HelloWorld` ao GameObject ou inclua-o em `includedScripts` no descritor.

## Código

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

Arquivo de origem `examples/01_HelloWorld.cs`.

## O que observar

Assim que o conteúdo carrega, o Console mostra `HelloWorld: script started.` e passa a registrar uma linha a cada `logEveryNFrames` quadros. O padrão é 60, o que dá cerca de uma linha por segundo a 60 fps. Use `0` ou menos para desativar o registro periódico. Quando a instância é descartada, por exemplo, quando você se teletransporta para outro lugar ou o mundo é descarregado, aparece `HelloWorld: script stopped.`

## Como o script funciona

`public int logEveryNFrames = 60;` é um campo público, então ele é serializado por padrão e você pode editá-lo no Inspector do Unity.

`[WasmSerialized] private int frames;` é um campo privado, então só é serializado por causa do atributo. O valor que ele tem na hora da build fica gravado no módulo. Ao recarregar o conteúdo, o script volta a usar esse valor inicial.

`Debug.Log` é um binding escrito à mão no jogo (`DebugLinks`) que escreve no log do CVR. `Time.time` é uma propriedade de somente leitura exposta por um binding e retorna o número de segundos desde que a cena foi carregada.

## Modelo de permissões

`Debug.Log` dispensa verificação de acesso, e a verificação de `Time.time` aceita qualquer proprietário e qualquer alvo. Por isso, `HelloWorld` funciona em mundos e props. Para saber o que funciona hoje em scripts de avatar, consulte [Contexto de avatar](avatar/index.md).

## O que experimentar

Depois que o script estiver rodando, altere `logEveryNFrames` no Inspector e confira se a nova build usa o valor. Você também pode adicionar `void OnEnable() => Debug.Log("Enabled");` e `void OnDisable() => Debug.Log("Disabled");` para acompanhar a ativação e a desativação. Se depois você marcar `logEveryNFrames` com `[NonWasmSerialized]`, as alterações feitas no Inspector deixam de chegar ao ambiente de execução.

[Eventos](../events.md) lista os outros eventos do Unity que você pode adicionar, e [Serialização](../serialization.md) explica as regras dos atributos.
