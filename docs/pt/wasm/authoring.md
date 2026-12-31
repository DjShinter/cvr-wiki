---
title: Criação de um script WASM
description: "Criação de scripts WASM do ChilloutVR: regras para classes de scripts, chamadas entre scripts, adição em tempo de execução e recursos indisponíveis do C#."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

Um script WASM é uma classe C# que herda de `WasmBehaviour` e funciona como componente de um objeto dentro de um mundo, prop ou avatar. A escrita do script segue o padrão de um `MonoBehaviour` do Unity, com algumas regras decorrentes da compilação para um módulo isolado em uma sandbox. Esta página apresenta essas regras e os padrões de comunicação entre scripts.

## Criação de um comportamento WASM [#create-a-behaviour]

Na janela Project, selecione Create > CVR Wasm Behavior (C#). O Unity cria `NewWasmBehavior.cs` a partir deste modelo e atribui à classe o mesmo nome do arquivo:

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Adicione o script como componente a qualquer objeto do conteúdo e gere a build. O CCK localiza automaticamente todos os componentes de script do conteúdo, inclusive os que estão em objetos inativos, sem necessidade de configuração adicional. O CCK Wasm Project Descriptor é opcional e serve apenas para definir configurações de build (consulte [Pipeline de build](build-pipeline.md#project-descriptor)).

## Regras para classes de scripts [#rules-for-script-classes]

| Regra | O que acontece se a regra não for seguida |
| --- | --- |
| Herde de `WasmBehaviour`, diretamente ou por meio de uma classe base personalizada. | Uma classe que herda de `MonoBehaviour` não compila para o módulo, gera o erro `CS7036` e não é executada no jogo. |
| Declare a classe como `partial`. | A build acrescenta a outra parte da classe e falha com o erro `CS0260`. |
| Mantenha um construtor público sem parâmetros ou deixe a classe sem construtor explícito. | Um construtor com parâmetros faz a build falhar com `CS7036` em um arquivo gerado pela própria build. Um construtor `private` ou `protected` sem parâmetros gera o erro `WASM0001`. Faça a inicialização em `Awake` ou `Start`. |
| Coloque uma classe de script em cada arquivo, com o mesmo nome do arquivo. | O Unity exige nomes iguais para os componentes. Uma classe de script adicional no arquivo também pode fazer o jogo criar o script errado, pois a build numera as classes de scripts pelo nome. |
| Dê um nome exclusivo a cada classe de script, mesmo entre namespaces diferentes. | A build distingue as classes de scripts apenas pelo nome. Duas classes de scripts com o mesmo nome fazem a build falhar mesmo que estejam em namespaces diferentes. O aviso `CS8785` informa que o nome de um arquivo gerado precisa ser exclusivo, seguido de `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| Declare os métodos de eventos de uma classe base compartilhada como `protected`. | Um método de evento `private` em uma classe base faz a build falhar com `CS0122`. |
| Não declare campos públicos como `readonly`. | A build falha com `CS0192` (consulte [Serialização](serialization.md#which-fields-are-included)). |

É possível usar classes base abstratas, desde que as classes adicionadas aos objetos sejam concretas. Também é possível usar um namespace com escopo de arquivo.

## Comunicação entre scripts [#how-scripts-work-together]

Todos os scripts de um mesmo conteúdo são executados no mesmo módulo e interagem como os scripts do Unity. Um campo cujo tipo é uma classe de script aparece no Inspector e chega ao jogo como referência ao objeto do outro script. `GetComponent<T>()`, `GetComponentInChildren<T>()`, `GetComponentInParent<T>()` e suas versões no plural localizam os scripts do mesmo conteúdo pela classe. Os campos `static` são compartilhados entre todos os scripts do conteúdo. Chamar um método de outro script é uma chamada C# comum, sem custo adicional.

Estes dois scripts funcionam em mundos e props:

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

`[ExternallyVisible]` permite que um botão da interface ou um CVR Interactable chame `Hit` (consulte [Chamadas a scripts por eventos do Unity](unity-events-rewiring.md)). Scripts de outros conteúdos ficam fora do alcance. Um prop não consegue localizar nem chamar um script de mundo. Para se comunicar com as cópias do conteúdo em outros clientes, envie uma mensagem pela API de [Rede](networking.md).

## Adição de scripts em tempo de execução [#adding-scripts-at-run-time]

`AddComponent<T>()` com uma classe de script personalizada compila e funciona no modo de teste do CCK dentro do editor, mas na build atual do jogo lança uma exceção em scripts de mundos e props. Adicione o script ao objeto no Unity com a caixa de seleção do componente desmarcada, configure os campos por código e ative-o com `enabled = true`. `OnEnable` é executado nesse momento, e `Start` é executado antes do próximo `Update` do componente. Estes dois scripts funcionam em mundos e props:

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

A adição de componentes do Unity, como um `Light`, é exclusiva de mundos (consulte [Chamadas exclusivas de scripts de mundos](architecture.md#what-only-world-scripts-can-call)). Na build atual do jogo, scripts de avatares não podem adicionar nenhum componente.

## Símbolos de compilação [#compile-defines]

A build define exatamente um símbolo correspondente ao tipo de conteúdo, o que permite excluir código que não se aplica:

| Símbolo | Definido em qual build |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | Mundo |
| `CVR_SCRIPTING_CONTEXT_PROP` | Prop |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | Avatar |
| `CVR_SCRIPTING_ENVIRONMENT` | Sempre na build WASM, nunca na compilação do próprio Unity |

Coloque as chamadas exclusivas de mundos dentro de `#if CVR_SCRIPTING_CONTEXT_WORLD`. Em props ou avatares, elas compilariam, mas não teriam efeito. Use `#if !CVR_SCRIPTING_ENVIRONMENT` para o código destinado apenas ao Unity, como ferramentas auxiliares do editor ou atributos que não existem no módulo. Os símbolos personalizados vêm do campo Project Defines do descritor de projeto.

Este exemplo funciona em um mundo ou prop. Em um avatar, `lamp.enabled = true` lança uma exceção na build atual do jogo (consulte [Scripts de avatares](permissions.md#avatar-scripts)).

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## Recursos indisponíveis [#what-is-not-available]

| Recurso indisponível | Alternativa |
| --- | --- |
| `StartCoroutine`, `Invoke`, `InvokeRepeating` | Essas chamadas não compilam. Contabilize o tempo em `Update`. |
| Threads e código `async` que aguarda uma operação | O módulo não tem threads, e nada retoma a execução de um método em espera (consulte [Execução dos scripts](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO`, `System.Net`, `UnityEngine.Application` e outras APIs fora da sandbox | A página [APIs não expostas](api/not-exposed.md) apresenta alternativas, como o [Armazenamento de arquivos](file-storage.md) em mundos. |
| Reflexão (`Type.GetType`, `GetMethod`, `Activator.CreateInstance`) | Use um `switch` ou delegates, ou ative Enable Reflection (consulte [Pipeline de build](build-pipeline.md#reflection)). |
| `OnMouseDown` e os demais eventos do mouse, `OnGUI` | Use um botão da interface, um CVR Interactable ou `CVRInput` (consulte [Eventos](events.md#mouse-events)). |
| `Debug.DrawLine` e `Debug.DrawRay` | As chamadas compilam, mas não desenham nada. |
| Dados em assets personalizados do tipo ScriptableObject | Mantenha os dados compartilhados em campos de um script. |
| Scripts em assets de prefab fora da cena | Coloque o objeto na cena ou no prop, inativo se necessário, e copie-o com `Instantiate` (somente em mundos). |
| Um `Animator` que anima campos do script | Controle os valores por código ou leia os parâmetros do Animator. |

## Verificações antes da build [#before-you-build]

Verifique se todas as classes adicionadas a objetos herdam de `WasmBehaviour` e são declaradas como `partial`, se as chamadas exclusivas de mundos nos scripts compartilhados estão dentro de `#if CVR_SCRIPTING_CONTEXT_WORLD` e se cada método chamado por um botão tem `[ExternallyVisible]`. O [Validador de scripts](validator.mdx) verifica se um script atende a essas regras antes de iniciar uma build no Unity.

## Tópicos relacionados [#related]

[Eventos](events.md) lista todos os eventos e suas assinaturas. [Serialização](serialization.md) indica quais campos chegam ao jogo, [Acesso dos scripts](permissions.md) explica por que uma chamada pode ser recusada e [Pipeline de build](build-pipeline.md) descreve o que acontece ao acionar a build.
