---
title: "01: Olá, mundo"
description: "Um script WASM mínimo que registra o início em Start, conta quadros em Update e registra o encerramento em OnDestroy."
tags: [wasm, examples]
source: docs/examples/01_HelloWorld.cs
sourceHash: "5f97828dfec4"
---

Compile este script primeiro para verificar se a configuração funciona antes de começar a desenvolver outros scripts. Ele grava uma linha no log do jogo ao iniciar, outra a cada 60 quadros e uma última quando é destruído. Funciona em mundos e props.

## Configuração da cena [#scene-setup]

1. Crie um GameObject vazio no mundo ou prop (no caso de um prop, coloque-o abaixo do objeto com o `CVR Spawnable`).
2. Adicione o componente `HelloWorld` a esse GameObject.
3. Mantenha `Log Every N Frames` em `60` ou ajuste o valor.

## Código [#code]

Este script funciona em mundos e props.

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

Também é possível baixar o arquivo [/assets/examples/01_HelloWorld.cs](/assets/examples/01_HelloWorld.cs).

## Resultado esperado [#what-you-should-see]

Assim que o conteúdo é carregado, o log do jogo exibe `HelloWorld: script started.` e, em seguida, uma linha a cada `logEveryNFrames` quadros, aproximadamente uma vez por segundo a 60 fps. Defina o campo como `0` ou um valor menor para desativar a mensagem periódica. Quando o objeto é destruído, por exemplo, quando o mundo é descarregado ou o prop é excluído, o log exibe `HelloWorld: script stopped.`

## Teste [#test-it]

Use Build & Test no painel de build do CCK para carregar um mundo no cliente local do ChilloutVR. Na build atual do jogo, Build & Test não coloca props na cena (o ChilloutVR exibe "Loading local test prop" e nada aparece). Para testar o script em um prop, envie o prop e coloque-o na cena. Em seguida, abra o log do jogo conforme descrito em [Logs do jogo](/logs/) e busque por `HelloWorld`. As linhas de log do WASM não têm uma tag própria, por isso as mensagens começam com o nome do script.

Se nenhuma mensagem aparecer, verifique se o jogo está em uma branch com suporte a scripts (public-scripting ou public-nightly) e procure no log por uma exceção próxima ao momento em que o conteúdo foi carregado.

## Funcionamento do script [#walkthrough]

`public int logEveryNFrames = 60;` declara um campo público. O valor definido no Inspector é salvo durante a build, e o script inicia com esse valor.

`[WasmSerialized] private int frames;` declara um campo privado que só é salvo por causa do atributo. A cada carregamento do conteúdo, o campo volta ao valor que tinha durante a build. Nenhum valor é mantido entre sessões.

`Debug.Log` grava mensagens no log do jogo. `Time.time` corresponde ao `Time.time` do Unity e indica quantos segundos se passaram desde o início do jogo, portanto seu valor não é zero quando o conteúdo é carregado.

## Tipos de conteúdo compatíveis [#where-it-works]

O script funciona sem alterações em mundos e props. Em avatares, `Debug.Log` funciona, mas `Time.time` lança uma exceção na build atual do jogo, o que impede o registro da mensagem periódica. A página [Exemplos no contexto de avatares](avatar/index.md) explica o motivo.

## Variações do exemplo [#things-to-try]

Altere `logEveryNFrames` no Inspector, gere outra build e confira se o novo valor é usado. Adicione `void OnEnable() => Debug.Log("Enabled");` e `void OnDisable() => Debug.Log("Disabled");` e alterne entre ativar e desativar o GameObject para observar a execução dos métodos. Se o campo `logEveryNFrames` receber o atributo `[NonWasmSerialized]`, o valor do Inspector deixa de ser salvo e o script usa o valor padrão do código.

A página [Eventos](../events.md) reúne os outros eventos do Unity que podem ser adicionados, e a página [Serialização](../serialization.md) explica as regras dos atributos.
