---
title: Desempenho
description: "Melhore o desempenho de scripts WASM no CVR com menos chamadas entre a VM e o host, valores em cache e menos alocações por quadro."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

Em um script WASM do CVR, o que mais pesa costuma ser a comunicação entre o módulo e o host. Cada chamada ao Unity ou ao CVR passa pela conversão de dados na camada que registra os bindings. Cálculos dentro do módulo (`Mathf`, `Vector3`, LINQ sobre coleções locais) custam bem menos. Guarde em cache os valores que você leu, agrupe operações em uma chamada quando a API permitir e evite alocações no código que roda a cada quadro.

## Custo da interoperabilidade

Uma chamada do seu script à API do Unity ou do CVR segue, em geral, estas etapas.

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

Cada ida e volta tem esse custo, e todo o tempo gasto conta para o limite de processamento da VM. Props e avatares têm até 50 ms por chamada e 50 ms por segundo. Mundos têm até 200 ms por chamada e 200 ms por segundo. Se o script gastar mais rápido do que a cota de processamento se repõe, ele esgota a cota e fica restrito ao mínimo por chamada (2 ms ou 10 ms). Veja os detalhes em [Limites](limits.md#compute-budget).

## Guarde em cache os valores que você leu

Ler uma propriedade do host a cada uso custa uma ida e volta por leitura. Leia uma vez, guarde o valor em uma variável local e reutilize-o.

### Leituras repetidas

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Referência em cache

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

Mantenha os valores em cache pelo maior tempo em que ainda forem úteis.

| Quando | O que guardar em cache |
|-------|---------------|
| Uma vez em Start | Referências aos componentes que pertencem ao script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), o `transform` da própria raiz e a posição inicial. |
| Uma vez por evento | Referências temporárias que só aquele manipulador de eventos usa, como o `gameObject` do collider ou o identificador interno do avatar de um jogador. |
| Nunca em Update | Buscas como `GameObject.Find` a cada quadro. |

## Use APIs que agrupam operações

Uma chamada que leva todos os dados custa menos que várias chamadas escalares, cada uma com sua própria passagem entre o módulo e o host.

| Operações separadas | Operação agrupada |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| Chamadas repetidas a `Material.SetFloat` / `SetColor` / `SetVector` | Monte um `MaterialPropertyBlock` uma vez e aplique-o em uma única chamada a `Renderer.SetPropertyBlock`. |
| Leitura ou escrita elemento por elemento em um array grande | Faça uma única chamada a `ReadBlock` / `WriteBlock` com um `Span<T>`. |
| `a.position.x`, `a.position.y`, `a.position.z` | Leia `a.position` uma vez e guarde o resultado em um `Vector3` local. |

Antes de usar propriedades escalares, consulte a [Referência da API](/wasm/api/) para ver se há uma variante que agrupa as operações.

## Faça os cálculos no módulo

Operações em C# puro, como cálculos, manipulação de strings, ordenação, análise de dados e LINQ sobre coleções locais, rodam inteiramente dentro do módulo WASM, sem fazer chamadas ao host. Elas rodam com a mesma velocidade do .NET compilado com AOT. Leia os valores de que você precisa uma vez, faça o trabalho no módulo e grave o resultado em uma única operação.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

Compare com a versão que volta ao host para cada coordenada.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Evite alocações por quadro

Cada `new T[]`, interpolação de `string` ou chamada LINQ a `.ToArray()` aloca memória. O coletor de lixo roda na única thread do módulo. Se a coleta demorar, a chamada pode atingir o limite de época.

### Alocações a evitar em `Update` / `FixedUpdate`

| Código | Custo |
|------|------|
| `$"{a} / {b}"` | A interpolação de strings aloca memória. Limite as atualizações do HUD a cerca de 10 Hz (veja [04: Sistema de corrida com voltas](examples/04-racing-system.md)). |
| `list.ToArray()` / `list.ToList()` | Aloca memória. |
| `new` com um tipo por referência | Aloca memória. Prefira estruturas, que são tipos por valor. |
| Closure que captura variáveis locais (`() => localVar`) | Aloca uma instância da closure. |

Se você precisa de espaço temporário a cada quadro, aloque o buffer uma vez e guarde-o no comportamento.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Escute só os eventos que você usa

Durante a build, a busca por métodos de evento ativa um bit para cada nome encontrado. Para cada bit ativado, o host dispara o evento correspondente na sua VM. Se você definir `OnPlayerTriggerEnter(Player)` em um comportamento que não usa gatilhos, ainda vai pagar o custo da chamada toda vez que um jogador atravessar qualquer gatilho na raiz do conteúdo. Métodos de evento vazios ou esquecidos também têm custo em tempo de execução. Apague os que você não usa.

## Faça a leitura na fase certa

| Fase | Quando usar |
|-------|---------|
| `PostLateUpdate` | Para ler a pose final de um jogador, depois de Avatar IK e Network IK. Reserve essa leitura para esta fase, pois em `Update` e `LateUpdate` a pose ainda pode mudar. |
| `FixedUpdate` | Para operações que dependem da física. No CVR, `Time.fixedDeltaTime` varia com a taxa de atualização da tela (de 30 Hz a 144 Hz), então evite presumir que ela seja de 50 Hz. |
| `Update` | Para tarefas visuais, leitura de entrada e reações que não dependem da física. |

A 60 Hz, 20 comportamentos simples com `Update` e duas chamadas ao host cada somam 2400 chamadas por segundo. Essa carga é fácil de sustentar. Com 200 comportamentos usando `Update` e 20 chamadas ao host cada, são 240 000 chamadas por segundo. Nessa escala, o impacto já é mensurável.

## Medição de desempenho

O módulo ainda não tem uma ferramenta própria de perfil de desempenho, então meça por outros meios. Ler `Time.realtimeSinceStartup` antes e depois de um trecho custa uma chamada ao host por leitura, com custo praticamente desprezível diante do que você mede. `System.Diagnostics.Stopwatch` também funciona dentro do módulo para medir intervalos dentro de uma mesma chamada, pois lê o relógio do WASI (`clock_time_get`, definido em `WasmStubs`). Use `Debug.Log` com moderação enquanto mede, porque registrar logs também exige uma chamada ao host.

## Exemplo prático (padrão oficial)

O exemplo segue a orientação da equipe do CVR.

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

O exemplo reduz para quatro chamadas ao host uma operação que poderia exigir seis ou mais, além de deixar a lógica mais fácil de ler.

## Veja também

[Limites](limits.md) explica o limite de processamento e quando ele interrompe o script. [Ciclo de vida em tempo de execução](runtime-lifecycle.md) mostra em que momento o host dispara os eventos. [Eventos](events.md) descreve os eventos de fim de fase e a ordem de execução.
