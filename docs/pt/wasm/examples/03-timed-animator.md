---
title: "03: Animação temporizada"
description: Um transform que oscila ao longo de um eixo configurável, com métodos públicos para controlar o movimento em tempo de execução.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

Este script movimenta um `Transform` segundo uma onda senoidal em torno da posição inicial, o suficiente para fazer objetos que podem ser pegos flutuarem, plataformas oscilarem e outros movimentos de repouso semelhantes. A amplitude, a frequência e o eixo são campos do Inspector, e `Play`, `Stop`, `SetAmplitude` e `SetFrequency` são métodos com o atributo `[ExternallyVisible]` que podem ser chamados por botões de interface, um `CVR Interactable` ou outros scripts. Funciona em mundos e props.

## Configuração da cena [#scene-setup]

1. Adicione o componente `TimedAnimator` a um GameObject no mundo ou prop.
2. Deixe `Target` vazio para movimentar esse GameObject, ou arraste outro transform que faça parte do mesmo mundo ou prop para o campo.
3. Configure `Axis`, `Amplitude` (em metros) e `Frequency Hz` e desmarque `Auto Start` se o movimento deve começar pelo acionamento de um botão.
4. Opcionalmente, vincule botões a `Play` e `Stop` nas respectivas listas On Click (), como no exemplo [02: Contador de cliques](02-click-counter.md).

## Código [#code]

Este script funciona em mundos e props.

```csharp
using UnityEngine;
using WasmScripting;

public partial class TimedAnimator : WasmBehaviour
{
    public Transform target;
    public Vector3 axis = Vector3.up;
    public float amplitude = 1.0f;
    public float frequencyHz = 0.5f;
    public bool autoStart = true;

    [WasmSerialized] private Vector3 originLocalPosition;
    [WasmSerialized] private Vector3 cachedAxis;
    [WasmSerialized] private bool running;
    [WasmSerialized] private float startTime;

    void Start()
    {
        if (target == null) target = transform;
        originLocalPosition = target.localPosition;
        cachedAxis = axis.normalized;
        if (autoStart) Play();
    }

    void Update()
    {
        if (!running || target == null) return;
        float t = Time.time - startTime;
        float offset = Mathf.Sin(t * frequencyHz * 2f * Mathf.PI) * amplitude;
        target.localPosition = originLocalPosition + cachedAxis * offset;
    }

    [ExternallyVisible]
    public void Play()
    {
        if (running) return;
        cachedAxis = axis.normalized;
        running = true;
        startTime = Time.time;
    }

    [ExternallyVisible]
    public void Stop()
    {
        running = false;
        if (target != null) target.localPosition = originLocalPosition;
    }

    [ExternallyVisible]
    public void SetAmplitude(float a) => amplitude = Mathf.Max(0f, a);

    [ExternallyVisible]
    public void SetFrequency(float hz) => frequencyHz = Mathf.Max(0.01f, hz);
}
```

Também é possível baixar o arquivo [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

O campo `cachedAxis` evita normalizar o eixo a cada quadro. `axis` permanece um campo público para permitir ajustes no Inspector, mas uma alteração só tem efeito na próxima chamada a `Play()`.

## Posição inicial em `originLocalPosition` [#why-store-originlocalposition]

Sem esse campo, o objeto oscilaria em torno de `(0,0,0)` no espaço local em vez de oscilar em torno da posição em que foi colocado no editor. O registro da posição inicial em `Start` preserva o posicionamento. O atributo `[WasmSerialized]` apenas indica que o valor do campo durante a build é salvo. O script reinicia a cada carregamento (consulte as regras em [Serialização](../serialization.md)).

## Tipos de conteúdo compatíveis [#where-it-works]

A leitura de um transform funciona em qualquer objeto, mas a escrita em `localPosition` só funciona em objetos do mesmo conteúdo que o script. Para um script de mundo, são os objetos da cena do mundo. Para um script de prop, são os objetos na hierarquia do prop. Se um transform de outro conteúdo for arrastado para `Target`, como o prop de outro jogador ou um avatar, a primeira tentativa de escrita lança uma exceção que informa que o alvo não pertence ao mesmo conteúdo que o script, e o erro aparece no log do jogo. `Mathf.Sin` e as operações com vetores são executadas dentro do script e funcionam em qualquer tipo de conteúdo. `Time.time` funciona em mundos e props. Em avatares, `Time.time` e as chamadas ao transform lançam exceções na build atual do jogo ([Exemplos no contexto de avatares](avatar/index.md)).

Cada cliente executa sua própria cópia do script, por isso o movimento não é sincronizado entre os jogadores. A oscilação começa quando o conteúdo é carregado em cada cliente, de modo que dois jogadores podem ver o objeto em pontos diferentes da onda. Em um mundo, isso geralmente não é um problema. Se for preciso sincronizar o movimento, controle a fase da onda a partir de um valor compartilhado por meio de [Rede](../networking.md).

## Teste [#test-it]

Use Build & Test no painel de build do CCK e observe o movimento do objeto. Se houver botões vinculados, pressione Stop para retornar o objeto à posição inicial e Play para reiniciar o movimento.

## Variações do exemplo [#things-to-try]

Defina `axis` como `new Vector3(1f, 0f, 1f)` para movimentar o objeto na diagonal, ou substitua a escrita em `target.localPosition` por uma rotação com `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Adicione `[Range(0.1f, 5f)]` a `frequencyHz` para exibir um controle deslizante no Inspector (o atributo só tem efeito no editor. `[Header]` e `[Tooltip]` também funcionam, mas `[Min]` e `[TextArea]` causam falha na build no módulo atual do CCK). Vincule `SetAmplitude(float)` a um controle deslizante da interface para ajustar o movimento em tempo de execução.
