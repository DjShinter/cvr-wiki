---
title: "03: Animação por tempo"
description: Um transform que oscila ao longo de um eixo configurável, com métodos públicos para controlar o movimento em tempo de execução.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Este script move um `Transform` em um movimento senoidal em torno da posição inicial. Use-o para criar movimentos em repouso, como plataformas que sobem e descem ou objetos flutuantes que você pode pegar. A amplitude, a frequência e o eixo são campos públicos. `Play`, `Stop`, `SetAmplitude` e `SetFrequency` são métodos `[ExternallyVisible]` que você pode vincular a botões da interface ou gatilhos, ou chamar de outros scripts. Para alterar a posição, o alvo precisa estar no seu próprio conteúdo (escopo `Self`).

## Configuração da cena

Adicione o script `TimedAnimator` a um GameObject e um `CCKWasmProjectDescriptor` à raiz do conteúdo. Deixe o campo `Target` vazio para usar o transform do próprio script ou associe-o a um Transform na hierarquia abaixo da raiz do conteúdo.

## Código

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

O campo `cachedAxis` evita calcular o `sqrt` de `axis.normalized` a cada quadro. O campo `axis` continua público para que você possa ajustá-lo no Inspector, mas a mudança só entra em vigor na próxima chamada a `Play()`.

Arquivo de origem `examples/03_TimedAnimator.cs`.

## Modelo de permissões

| Chamada | Proprietário | Escopo |
| --- | --- | --- |
| `Transform.localPosition` (leitura) | Qualquer | `Self` ou conteúdo externo |
| `Transform.localPosition` (escrita) | Qualquer | Somente `Self` |
| `Time.time` | Qualquer | Qualquer |

`Mathf.Sin` e `Vector3.normalized` são operações em C# executadas no módulo, sem chamadas ao host. Se você arrastar um transform de outro conteúdo, como outro prop ou um jogador, para `Target`, a primeira atribuição lança `WasmAccessDeniedException`. [Permissões](../permissions.md) explica por que a escrita exige o escopo `Self`.

## Por que guardar `originLocalPosition`

Sem esse campo, o objeto oscilaria em torno de `(0,0,0)` no espaço local, perdendo como referência a posição que você escolheu no editor. Registrar a posição inicial na primeira chamada a `Start` mantém o movimento em torno desse ponto. O atributo `[WasmSerialized]` inclui o campo privado no estado serializado ([Serialização](../serialization.md) explica por que campos privados precisam dele).

## O que experimentar

Defina `axis` como `new Vector3(1f, 0f, 1f)` para mover o objeto na diagonal ou troque a escrita em `target.localPosition` por uma rotação com `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Adicione `[Range(0.1f, 5f)]` a `frequencyHz` para ter um controle deslizante no Inspector. Esse atributo só tem efeito no editor. Para ajustar o movimento enquanto ele roda, vincule `SetAmplitude(float)` a um Slider na interface.
