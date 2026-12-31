---
title: Desempenho
description: "Desempenho de scripts WASM do ChilloutVR: custo de chamadas ao jogo, cache, agrupamento em lotes, como evitar alocações por quadro e medir o desempenho."
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

As operações em C# executadas dentro do script são rápidas. O que consome tempo são as chamadas do script ao Unity ou ao CVR. Por isso, três práticas concentram a maior parte das recomendações desta página. Mantenha em cache os dados já consultados, use chamadas que realizam várias operações de uma vez e evite alocações no código executado a cada quadro. Todo esse tempo é descontado da cota descrita em [Limites](limits.md#compute-budget).

## Custo de uma chamada ao jogo [#what-a-call-into-the-game-costs]

O script é executado em uma sandbox própria. Cada acesso a um membro do Unity ou do CVR, inclusive a leitura de uma propriedade como `transform.position`, sai da sandbox. O jogo recebe uma cópia dos argumentos, verifica se o script tem acesso ao objeto, executa a chamada ao Unity e devolve uma cópia do resultado. Operações matemáticas com `Vector3`, `Quaternion` e `Mathf`, strings, coleções e LINQ sobre os dados do próprio script são processadas localmente, sem essa comunicação com o jogo.

Scripts de props e avatares dispõem de até 50 ms por chamada e cerca de 50 ms por segundo. Scripts de mundos dispõem de 200 ms por chamada e cerca de 200 ms por segundo. Se um script consumir tempo mais rápido do que essa taxa, esgota a cota e passa a ter apenas 2 ms por chamada (ou 10 ms em mundos) até que a cota seja reposta.

## Cache dos valores consultados [#cache-what-you-fetched]

Consultar uma propriedade do jogo toda vez que o valor é usado repete o custo da comunicação. Leia a propriedade uma vez em uma variável local e reutilize o valor.

### Exemplo inadequado [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### Exemplo recomendado [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

Mantenha os valores em cache pelo maior período em que ainda sejam válidos.

| Escopo | O que manter em cache |
|-------|---------------|
| Uma vez em `Start` | Componentes usados pelo script (`Rigidbody`, `Animator`, `TextMeshProUGUI`), o `transform` do próprio objeto e valores constantes. |
| Uma vez por evento | Dados consultados várias vezes no mesmo método de tratamento, como o `gameObject` de um collider ou o avatar de um jogador. |
| Nunca a cada quadro | Buscas com `GameObject.Find` e `GetComponent`. Faça a busca uma vez e guarde o resultado. |

Objetos do Unity mantidos em cache podem ser destruídos. Verifique-os com `== null` (ou `IsDestroyed()`) antes de usá-los e atualize as referências que podem mudar, como `Camera.main` quando o jogador alterna entre o modo desktop e VR.

## Agrupamento de operações em uma chamada [#use-calls-that-do-more-at-once]

Uma chamada que transmite todos os dados tem custo menor do que várias chamadas que se comunicam com o jogo separadamente.

| Em vez de | Use |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`, `a.position.y`, `a.position.z` | Leia `a.position` uma vez em uma variável local do tipo `Vector3`. |
| Alterar `mesh.vertices[i]` em um loop (cada leitura de `mesh.vertices` copia o array inteiro) | Mantenha um `Vector3[]` ou `List<Vector3>` no script, faça as alterações nele e passe o resultado a `mesh.SetVertices(...)` uma vez. |
| `renderer.material.SetFloat(...)` em vários renderizadores (cada acesso a `.material` cria uma cópia do material) | Mantenha um `MaterialPropertyBlock`, defina os valores e aplique-os com `renderer.SetPropertyBlock(block)`. |

## Processamento dentro do script [#push-the-work-into-your-script]

Cálculos, manipulação de strings, ordenação, análise de dados e operações LINQ sobre as coleções do próprio script são executados inteiramente no script. Leia os valores necessários uma vez, processe-os e grave o resultado de uma só vez.

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

Compare com a versão que consulta o jogo para cada componente do vetor.

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## Alocações no código executado a cada quadro [#keep-allocations-out-of-per-frame-code]

Cada `new T[]`, concatenação ou interpolação de strings e chamada LINQ a `.ToArray()` aloca memória. O coletor de lixo é executado dentro do script, na mesma thread, e uma coleta grande pode fazer uma chamada ultrapassar o limite de tempo. A memória adicional ocupada pelo script não é devolvida enquanto o conteúdo permanece carregado.

| Código em `Update` ou `FixedUpdate` | Custo |
|------|------|
| `$"{a} / {b}"` | Aloca uma string. Atualize o texto algumas vezes por segundo em vez de a cada quadro (consulte [04: Corrida com contagem de voltas](examples/04-racing-system.md)). |
| `list.ToArray()`, `list.ToList()` | Aloca uma nova coleção. |
| `new` de uma classe | Aloca memória. Prefira estruturas para valores de curta duração. |
| Lambdas que capturam variáveis locais (`() => localVar`) | Alocam uma closure a cada execução. |

Para dados temporários usados a cada quadro, aloque o buffer uma vez e mantenha-o no comportamento. Como faz parte do estado em tempo de execução, não precisa de `[WasmSerialized]`.

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## Eventos processados a cada quadro [#what-runs-every-frame-anyway]

Enquanto um conteúdo tiver pelo menos um comportamento habilitado, o jogo o chama a cada quadro para executar `Update`, `PostUpdate`, `LateUpdate` e `PostLateUpdate`, e a cada passo da física para executar `FixedUpdate` e `PostFixedUpdate`. Cada chamada percorre todos os comportamentos habilitados no conteúdo, mesmo os que não definem o método correspondente. O custo por comportamento é baixo, mas se acumula quando há centenas deles. Desabilite os comportamentos (ou os objetos que os contêm) que não têm trabalho a fazer e concentre a lógica executada por quadro em poucos comportamentos.

Os demais eventos só são executados nos comportamentos que os definem. É o caso dos eventos de colisão e de gatilho (as variantes Stay a cada passo da física enquanto houver contato), de `OnWillRenderObject` e `OnRenderObject` para cada câmera que renderiza o objeto, e dos eventos de jogadores e props. Mesmo um `OnTriggerStay` ou `OnCollisionStay` vazio é chamado a cada passo da física. Remova os métodos de evento que não são usados.

## Momento da leitura dos dados [#sample-at-the-right-phase]

| Fase | Finalidade |
|-------|---------|
| `PostLateUpdate` | Leitura da pose final de um jogador, após a IK do avatar e a IK pela rede. `Update` e `LateUpdate` leem a pose antes dessas etapas. |
| `FixedUpdate` | Operações de física. A frequência da física acompanha a taxa de atualização da tela de cada jogador (30 a 144 passos por segundo). Use `Time.fixedDeltaTime` em vez de presumir uma frequência de 50 Hz. |
| `Update` | Efeitos visuais, entrada e outras operações que não envolvem física. |

Para ter uma noção da escala, 20 comportamentos simples com `Update` a 60 Hz e duas chamadas ao jogo cada um fazem 2.400 chamadas por segundo, um volume que o jogo suporta com folga. Já 200 comportamentos com `Update` e 20 chamadas cada um fazem 240.000 chamadas por segundo, com impacto mensurável.

## Medição de desempenho [#measuring]

Como não há uma ferramenta de perfil de desempenho para scripts, use temporizadores. Ler `Time.realtimeSinceStartup` no início e no fim de um trecho de código custa uma chamada por leitura, um custo desprezível em relação ao que se mede. `System.Diagnostics.Stopwatch` também funciona dentro do script, sem realizar chamadas ao Unity. Use `Debug.Log` com moderação durante a medição, pois cada linha de log também exige uma chamada e o jogo precisa gravá-la em `Player.log`.

Faça a medição no jogo com Build & Test, mantendo a opção Enable Debugging desativada no `CCKWasmProjectDescriptor`. O modo de teste do CCK no Unity sempre gera um módulo Debug, assim como a opção Enable Debugging. O módulo Debug não passa por otimização e registra informações adicionais em cada instrução para os relatórios de erros, por isso é mais lento do que o módulo enviado.

## Exemplo prático [#worked-example]

Este padrão vem das orientações da própria equipe do CVR.

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

São seis chamadas, enquanto a versão direta, com `transform.position = Camera.current.transform.position;` seguida da mesma linha para `rotation`, faz dez. A lógica também fica mais fácil de ler.

## Tópicos relacionados [#related]

[Limites](limits.md) descreve o limite de processamento e o que acontece quando uma chamada o ultrapassa, [Ciclo de vida em tempo de execução](runtime-lifecycle.md) mostra quando cada evento é executado e [Eventos](events.md) aborda os eventos de fim de fase e a ordem de execução.
