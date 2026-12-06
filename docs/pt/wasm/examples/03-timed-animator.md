---
title: "03: Animação oscilatória"
description: Um script que faz um transform oscilar em um eixo configurável e oferece métodos públicos para ajustar o movimento em tempo de execução.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

Este script faz um `Transform` oscilar em torno da posição inicial com um movimento senoidal. A oscilação serve para animações de repouso, como plataformas que sobem e descem ou objetos que flutuam e podem ser pegos. Os campos públicos definem a amplitude, a frequência e o eixo, enquanto os métodos `Play`, `Stop`, `SetAmplitude` e `SetFrequency`, marcados com `[ExternallyVisible]`, podem ser vinculados a botões da interface ou a gatilhos, além de receber chamadas de outros scripts. Para que o script possa alterar a posição, o alvo precisa pertencer ao mesmo conteúdo que o script (escopo `Self`).

## Configuração da cena [#scene-setup]

Adicione o script `TimedAnimator` a um GameObject e o `CCKWasmProjectDescriptor` à raiz do conteúdo. Para animar o transform do GameObject ao qual o script está anexado, deixe o campo `Target` vazio. Para animar outro objeto, selecione um Transform na hierarquia abaixo da raiz do conteúdo.

## Código [#code]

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

Ao guardar o eixo já normalizado, `cachedAxis` evita repetir o cálculo da raiz quadrada (`sqrt`) de `axis.normalized` a cada quadro. O campo `axis` permanece público e pode ser ajustado no Inspector, mas o script só aplica a alteração na próxima chamada a `Play()`.

O código está em `examples/03_TimedAnimator.cs`.

## Modelo de permissões [#permission-model]

| Chamada | Proprietário | Escopo |
| --- | --- | --- |
| `Transform.localPosition` (leitura) | Qualquer | `Self` ou conteúdo externo |
| `Transform.localPosition` (escrita) | Qualquer | Somente `Self` |
| `Time.time` | Qualquer | Qualquer |

As operações `Mathf.Sin` e `Vector3.normalized` são executadas em C# no módulo, sem chamadas ao host. Se o campo `Target` apontar para um transform de outro conteúdo, como outro prop ou um jogador, a primeira tentativa de alterar a posição lança `WasmAccessDeniedException`. A página [Permissões](../permissions.md) explica por que a escrita exige o escopo `Self`.

## Posição inicial em `originLocalPosition` [#why-store-originlocalposition]

Sem esse campo, o objeto oscilaria em torno de `(0,0,0)` no espaço local. Ao registrar a posição inicial na primeira chamada a `Start`, o script mantém como centro da oscilação o ponto definido no editor. O atributo `[WasmSerialized]` inclui o campo privado no estado serializado. A página [Serialização](../serialization.md) explica por que o atributo é necessário para campos privados.

## Variações do exemplo [#things-to-try]

Para movimentar o objeto na diagonal, defina `axis` como `new Vector3(1f, 0f, 1f)`. Para gerar uma rotação, substitua a escrita em `target.localPosition` por `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. Adicione `[Range(0.1f, 5f)]` a `frequencyHz` para exibir um controle deslizante no Inspector. O atributo só tem efeito no editor. Para ajustar o movimento em tempo de execução, vincule `SetAmplitude(float)` a um Slider da interface.
