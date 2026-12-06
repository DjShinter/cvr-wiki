---
title: Desempenho
description: "Como reduzir o custo das chamadas entre a VM e o host, reutilizar valores em cache e evitar alocações por quadro em scripts WASM do CVR."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

A comunicação entre o módulo e o host costuma ser a principal fonte de lentidão em scripts WASM do CVR, pois cada chamada ao Unity ou ao CVR exige a conversão de dados pela camada de bindings. Em comparação, as operações que ficam no módulo custam pouco (`Mathf`, `Vector3`, LINQ sobre coleções do próprio módulo). Para reduzir o custo de execução, guarde em cache os valores já consultados, use APIs que agrupam operações quando estiverem disponíveis e evite alocações no código executado a cada quadro.

## Custo da interoperabilidade [#the-interop-cost-model]

Cada chamada do script à API do Unity ou do CVR percorre, em linhas gerais, as etapas abaixo.

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

Todo o tempo gasto em cada ida e volta entre o módulo e o host conta para o limite de processamento da VM, que é de até 50 ms por chamada e 50 ms por segundo para props e avatares, e de até 200 ms por chamada e 200 ms por segundo para mundos. Quando o script consome tempo de processamento mais rápido do que a VM repõe a cota, o saldo se esgota e a VM passa a conceder apenas o mínimo por chamada (2 ms ou 10 ms). Consulte os detalhes em [Limites](limits.md#compute-budget).

## Cache de valores consultados [#cache-what-you-fetched]

Cada leitura de uma propriedade do host exige uma ida e volta entre o módulo e o host. Quando o mesmo valor é usado várias vezes, leia a propriedade uma vez e guarde o resultado em uma variável local para reutilizá-lo.

### Leituras repetidas [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Referência em cache [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Mantenha o valor em cache no escopo mais amplo em que ainda fizer sentido reutilizá-lo.

| Quando | O que guardar em cache |
|-------|---------------|
| Uma vez em Start | Referências aos componentes que pertencem ao script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), o `transform` da própria raiz e a posição inicial. |
| Uma vez por evento | Referências temporárias que só aquele manipulador de eventos usa, como o `gameObject` do collider ou o identificador interno do avatar de um jogador. |
| Nunca em Update | Buscas como `GameObject.Find` a cada quadro. |

## APIs que agrupam operações [#use-batched-apis]

Passar todos os dados em uma única chamada custa menos do que passá-los um a um, pois cada chamada separada exige uma ida e volta entre o módulo e o host.

| Operações separadas | Operação agrupada |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Chamadas repetidas a `Material.SetFloat` / `SetColor` / `SetVector` | Monte um `MaterialPropertyBlock` uma vez e aplique-o em uma única chamada a `Renderer.SetPropertyBlock`. |
| Leitura ou escrita elemento por elemento em um array grande | Faça uma única chamada a `ReadBlock` / `WriteBlock` com um `Span<T>`. |
| `a.position.x`, `a.position.y`, `a.position.z` | Leia `a.position` uma vez e guarde o resultado em um `Vector3` local. |

Antes de recorrer a propriedades escalares, consulte a [Referência da API](/wasm/api/) para verificar se há uma chamada que agrupe as operações.

## Processamento no módulo [#push-computation-into-the-guest]

Operações em C# puro, como cálculos, manipulação de strings, ordenação, análise sintática e consultas LINQ sobre coleções do módulo, são executadas inteiramente no WASM à mesma velocidade do .NET compilado com AOT, sem chamadas ao host. Leia os valores necessários uma única vez, processe-os no módulo e escreva o resultado de volta no host em uma só chamada.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Compare o exemplo com a versão abaixo, que volta ao host para acessar cada coordenada.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Alocações por quadro [#watch-per-frame-allocations]

Operações como `new T[]`, interpolação de `string` e chamadas a `.ToArray()` do LINQ alocam memória a cada execução. Como o coletor de lixo usa a única thread do módulo, uma coleta demorada pode fazer a chamada atingir o limite de tempo do mecanismo de interrupção por épocas.

### Alocações a evitar em `Update` e `FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| Código | Custo |
|------|------|
| `$"{a} / {b}"` | A interpolação de strings aloca memória. Limite as atualizações do HUD a cerca de 10 Hz (veja [04: Sistema de corrida com voltas](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Aloca memória. |
| `new` com um tipo por referência | Aloca memória. Prefira estruturas, que são tipos por valor. |
| Closure que captura variáveis locais (`() => localVar`) | Aloca uma instância da closure. |

Quando o código precisar de espaço temporário a cada quadro, aloque o buffer uma única vez e mantenha-o no comportamento.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Seleção de eventos [#dont-subscribe-what-you-dont-need]

Durante a build, a etapa que procura métodos de evento ativa um bit para cada nome encontrado, e cada bit ativo indica que o host deve encaminhar o evento correspondente à VM. Se um comportamento define `OnPlayerTriggerEnter(Player)` sem usar gatilhos, a chamada ainda tem um custo toda vez que um jogador atravessa qualquer gatilho sob a raiz do conteúdo. Remova os métodos de evento que não são usados, pois até os que estão vazios ou sobraram de uma versão anterior têm custo em tempo de execução.

## Escolha da fase de execução [#sample-at-the-right-phase]

| Fase | Quando usar |
|-------|---------|
| `PostLateUpdate` | Para ler a pose final de um jogador, depois de Avatar IK e Network IK. Reserve essa leitura para esta fase, pois em `Update` e `LateUpdate` a pose ainda pode mudar. |
| `FixedUpdate` | Para operações que dependem da física. No CVR, `Time.fixedDeltaTime` varia com a taxa de atualização da tela (de 30 Hz a 144 Hz), então evite presumir que ela seja de 50 Hz. |
| `Update` | Para tarefas visuais, leitura de entrada e reações que não dependem da física. |

A 60 Hz, 20 comportamentos simples com duas chamadas ao host por `Update` somam 2400 chamadas por segundo, uma carga fácil de sustentar. Já com 200 comportamentos e 20 chamadas ao host por `Update`, o total chega a 240 000 chamadas por segundo, com impacto mensurável.

## Medição de desempenho [#profiling]

Como ainda não há uma ferramenta de perfil de desempenho no módulo, use medições indiretas. Leia `Time.realtimeSinceStartup` antes e depois do trecho a medir. Cada leitura exige uma chamada ao host, cujo custo é praticamente desprezível em relação ao tempo medido. Para medir intervalos dentro de uma mesma chamada, também é possível usar `System.Diagnostics.Stopwatch` no módulo, pois ele consulta o relógio do WASI (`clock_time_get`, definido em `WasmStubs`). Durante a medição, use `Debug.Log` com moderação, já que gravar no log também exige uma chamada ao host.

## Exemplo prático da equipe do CVR [#worked-example-official-pattern]

A própria equipe do CVR apresenta o exemplo abaixo em suas orientações.

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

Nesse exemplo, bastam quatro chamadas ao host para uma operação que exigiria seis ou mais com acessos separados, e a lógica fica mais fácil de acompanhar.

## Tópicos relacionados [#related]

A página [Limites](limits.md) explica o limite de processamento e em que condições ele interrompe a execução do script. [Ciclo de vida em tempo de execução](runtime-lifecycle.md) indica em que momento o host encaminha os eventos, e [Eventos](events.md) descreve os eventos de fim de fase e a ordem de execução.
