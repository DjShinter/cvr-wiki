---
title: Ciclo de vida em tempo de execução
description: "Início de scripts WASM do ChilloutVR, ordem do construtor, Awake, OnEnable e Start, execução a cada quadro e efeitos da remoção ou do recarregamento."
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "1db24a98b7f5"
---

Um script WASM segue a ordem habitual do Unity (`Awake`, `OnEnable`, `Start` e depois os eventos de quadro), com algumas etapas anteriores para aplicar os valores do Inspector. Os scripts de mundo são executados em todos os clientes. Os scripts de avatar e de prop só são executados nos clientes em que o filtro de conteúdo Scripts permite. Esta página acompanha o ciclo de vida de um script, do carregamento à remoção, e termina com orientações de teste.

## Início da execução dos scripts [#when-your-scripts-start]

| Conteúdo | Quando o módulo inicia |
| --- | --- |
| Mundo | Durante o carregamento da cena do mundo, antes que qualquer objeto da cena execute `Awake`. |
| Prop | Durante o carregamento do prop, antes que apareça. |
| Avatar | Durante o carregamento do avatar de um jogador, antes que apareça. |

Na primeira vez que um cliente carrega um módulo, ele compila o módulo e guarda a cópia compilada no cache. Assim, os carregamentos posteriores do mesmo conteúdo começam mais rápido.

Quando o módulo inicia, o jogo cria de uma só vez todos os scripts do conteúdo, tanto em objetos ativos quanto em inativos, e os callbacks habituais do Unity ocorrem à medida que os objetos são ativados:

1. O jogo cria cada objeto de script com `new`, o que executa o construtor e os inicializadores de campo. Os valores do Inspector ainda não foram aplicados.
2. O jogo aplica, em cada script por vez, os valores do Inspector salvos durante a build e chama o `OnAfterDeserialize` desse script logo após aplicar os valores correspondentes. Nesse momento, outros scripts podem ainda não ter recebido os valores, portanto não leia campos de outros scripts em `OnAfterDeserialize`.
3. Para cada objeto ativo, o jogo executa `Awake`, seguido de `OnEnable` se o componente estiver habilitado.
4. O jogo executa `Start` antes do primeiro `Update` do script, se o componente estiver habilitado.
5. Começam os eventos de quadro.

Como as etapas 1 e 2 terminam para todos os scripts antes de qualquer `Awake`, cada script pode usar referências a outros scripts com segurança em `Awake`, pois os campos já contêm os valores do Inspector. Um script em um objeto inativo passa pelas etapas 1 e 2 no carregamento, mas seu `Awake` aguarda a primeira ativação do objeto. Em um componente desabilitado de um objeto ativo, o jogo executa `Awake`, enquanto `OnEnable` e `Start` aguardam a habilitação do componente. Desabilitar e habilitar novamente chama `OnDisable` e `OnEnable`, sem repetir `Awake` nem `Start`.

O construtor, os inicializadores de campo e `OnAfterDeserialize` são as etapas que exigem mais cuidado. Uma exceção em qualquer uma delas interrompe o módulo inteiro (consulte [Execução de scripts](architecture.md#when-your-script-throws)). Mantenha essas etapas simples e deixe a lógica principal para `Awake` ou `Start`.

O script abaixo registra cada etapa para que seja possível acompanhar a ordem no log do jogo:

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## Eventos a cada quadro [#every-frame]

Cada script habilitado em um objeto ativo recebe os eventos de quadro que define.

| Evento | Quando |
| --- | --- |
| `FixedUpdate` | Zero ou mais vezes por quadro, no passo da física. A duração do passo depende da configuração de taxa de quadros do jogador ou da taxa de atualização do headset. Leia `Time.fixedDeltaTime` em vez de presumir 0,02 s. |
| `PostFixedUpdate` | Após cada passo da física, quando o jogo e todos os demais scripts já terminaram seu `FixedUpdate`. |
| `Update` | Uma vez por quadro. |
| `PostUpdate` | Depois que o jogo e todos os demais scripts terminam `Update`. |
| `LateUpdate` | Uma vez por quadro, após a animação. |
| `PostLateUpdate` | Depois de `LateUpdate`, quando o jogo já definiu a pose de todos os jogadores para aquele quadro. Leia aqui as posições finais dos ossos e dos pontos de vista. |
| `OnInputReady` | Uma vez por quadro, quando o jogo termina de coletar as entradas do quadro. |

Eventos do jogo, como `OnPlayerJoined`, `OnPropSpawned` ou a chegada de uma mensagem de rede, ocorrem entre esses eventos sempre que o jogo os dispara. Os eventos de quadro e a maioria dos eventos do jogo chegam apenas a scripts habilitados em objetos ativos. Já `OnWorldPermissionsChanged` chega a todos os scripts de um mundo, e os eventos de gatilho e colisão também chegam a scripts desabilitados, como no Unity. A página [Eventos](events.md) lista todos os eventos e quando ocorrem.

Dentro de um mesmo evento, os scripts são executados sem uma ordem fixa. O atributo `[DefaultExecutionOrder]` compila, mas não tem efeito no CCK atual (consulte [Ordem de execução](events.md#execution-order)).

## Clientes que executam o código [#who-runs-your-code]

Todos os clientes da instância carregam o mundo, além de cada prop e avatar que os filtros do jogador não bloqueiam. Os scripts de mundo são executados em todos os clientes. Os scripts de avatar e de prop só são executados quando o filtro de conteúdo Scripts do jogador permite. Cada jogador ajusta esse filtro em Settings, na aba Content Filters, separadamente para avatares e props. Por padrão, o filtro permite a execução de scripts nos próprios avatares e props do jogador e nos de seus amigos. Assim, quem não é amigo de quem usa o avatar ou colocou o prop na cena não tem sequer uma cópia do script. Quando um jogador força a exibição de um avatar pela moderação pessoal, os scripts desse avatar são executados no cliente desse jogador independentemente do filtro. Forçar a exibição de um prop não produz esse efeito. Os mundos nunca são filtrados.

O jogo não avisa o criador nem o jogador quando um script é removido. Nesse cliente, o avatar ou prop simplesmente funciona sem o script, sem receber nem enviar as mensagens de rede dele. Prepare o conteúdo para que tenha aparência e funcionamento aceitáveis sem o script. Com Enable Verbose Logging em Content Filter (nas configurações Experimental) ativado, o log desse jogador mostra linhas como `Destroying WasmRuntimeBehaviour on <name>.` e `Destroying WasmVMAnchor on <name>.`

As alterações na cópia do script de um cliente só chegam aos demais quando são enviadas pela [rede](networking.md). `WasmUtils.GetOwnerContext()` informa à cópia em qual contexto ela está:

| Conteúdo | `GetOwnerContext()` no cliente do proprietário | Em todos os outros clientes |
| --- | --- | --- |
| Mundo | `Any` | `Any` |
| Prop | `Self` no cliente de quem colocou o prop na cena | `Other` |
| Avatar | `None` na build atual do jogo, inclusive para quem usa o avatar | `None` |

Em um prop, deixe a cópia de quem o colocou na cena tomar as decisões e comunicá-las às demais. Em um mundo, todos os clientes executam o mesmo script, então cabe ao criador escolher a autoridade. A escolha habitual é o jogador com o menor ID de rede, que todos os clientes determinam da mesma forma (consulte [Padrões de autoridade](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` não retorna um jogador válido na build atual do jogo, portanto não dependa desse método.

Quem entra depois carrega o conteúdo desde o início. A cópia desse jogador começa na etapa 1 acima com os valores do Inspector, sem o estado que os outros clientes já alcançaram. Faça os novos participantes solicitarem o estado atual à autoridade. Em um mundo, `OnPlayerJoined` também é disparado para cada jogador que já estava na instância, porque o cliente carrega o mundo antes de se conectar à instância. Um prop ou avatar carrega depois que esses jogadores já estão presentes, então não recebe `OnPlayerJoined` para eles. Monte a lista inicial de jogadores a partir de `Player.GetAllPlayers()` em `Start`. Nos dois casos, ignore os jogadores que já constam na lista.

## Scripts criados em tempo de execução [#scripts-created-while-running]

Um script de mundo pode copiar objetos com `Instantiate`. Cada script da cópia é criado e recebe os valores do Inspector salvos durante a build, sem herdar os valores atuais dos campos do original. Em seguida, executa `Awake`, `OnEnable` e `Start` como qualquer outro script. O original precisa ser um objeto do conteúdo, pois um asset de prefab do projeto não serve.

A chamada `gameObject.AddComponent<MyScript>()` com uma classe de script criada no projeto lança uma exceção em scripts de mundo e de prop na build atual do jogo (só funciona no modo de teste do CCK no editor). Adicione o script ao objeto no Unity com o componente desabilitado e habilite-o quando necessário. Nesse momento, o jogo executa `OnEnable` e executa `Start` antes do próximo `Update`.

## Fim da execução dos scripts [#when-scripts-stop]

A chamada `SetActive(false)` em um objeto ou a atribuição `enabled = false` em um script chama `OnDisable`, e os eventos de quadro deixam de chegar ao script até que seja habilitado novamente. A chamada `Destroy` em um objeto do próprio conteúdo (em scripts de mundo e prop) chama `OnDisable` e `OnDestroy` nos scripts do objeto ao final do quadro.

O conteúdo inteiro é removido nos seguintes casos:

| Conteúdo | Quando é removido |
| --- | --- |
| Prop | Quando quem colocou o prop na cena o exclui, quando um script chama `Prop.Destroy()`, quando o jogo o exclui ou quando o jogador sai da instância. |
| Avatar | Quando quem usa o avatar troca de avatar ou sai da instância. No cliente de quem o visualiza, também quando o avatar permanece oculto por distância ou pelo limite de avatares exibidos desse jogador durante 60 segundos (valor padrão). Quando volta a ser exibido, o avatar carrega novamente a partir da etapa 1. |
| Mundo | Quando o jogador sai do mundo, entra em outra instância ou recarrega o mundo. |

O Unity então destrói os objetos do conteúdo, e o jogo remove o módulo na mesma etapa. Nesse momento, use `OnDisable` e `OnDestroy` para a limpeza dentro do próprio módulo. As mensagens que ainda estiverem na fila de envio quando o módulo for removido são descartadas, por isso comunique aos outros jogadores qualquer informação importante com antecedência. Os valores dos campos, inclusive dos campos `static`, desaparecem junto com o módulo. Para conservar dados até a próxima visita, um script de mundo precisa salvá-los com o [armazenamento de arquivos](file-storage.md).

Ao descarregar um mundo, o jogo também restaura as configurações globais que os scripts do mundo podem ter alterado, como `Time.timeScale`, gravidade, configurações de sombras, valores globais de shaders e dados da NavMesh (consulte [Limites](limits.md#guards)). Quando o mundo é carregado novamente, o módulo inicia na etapa 1 com os valores do Inspector, como se fosse a primeira vez. O jogo guarda entre visitas as escolhas do jogador na solicitação de permissões do mundo (consulte [Permissões de mundo](world-permissions.md)).

## Testes do ciclo de vida [#testing-the-lifecycle]

Use Build & Test no painel de controle do CCK para gerar a build de um mundo ou avatar e carregá-lo no ChilloutVR no cliente local, onde se aplicam as regras reais do jogo. Na build atual do jogo, Build & Test não coloca props na cena. Para testar o script de um prop, envie-o e coloque-o na cena. O modo de teste do CCK dentro do editor do Unity também executa os scripts. Na aba Builder do painel de controle do CCK, clique no pequeno botão de seta à direita da lista suspensa Selected Content e selecione Test in PlayMode. Para encerrar o teste, selecione Exit PlayMode no mesmo menu. As mensagens de `Debug.Log` dos scripts aparecem no Console do Unity, mas nesse ambiente todos os scripts são executados como proprietário, com acesso total. Por isso, falhas de acesso e exceções de scripts de avatar que ocorrem no jogo não aparecem no editor.

O conteúdo de Build & Test existe apenas no cliente local. Um mundo de teste carrega em uma instância de teste local sem outros jogadores, e os demais jogadores nunca recebem um avatar de teste. Para testar qualquer comportamento que dependa de quem executa o código, envie o conteúdo e entre na mesma instância a partir de um segundo cliente, por exemplo, com uma segunda conta ou com a ajuda de um amigo. Um prop colocado na cena retorna `Self` no cliente de quem o colocou e `Other` no outro cliente. Só o segundo cliente permite observar o que quem entra depois vê. Com o filtro Scripts padrão, o cliente de um amigo executa os scripts dos avatares e props do criador, enquanto o de um desconhecido não os executa. Teste as outras cópias em um cliente cujo jogador seja amigo do criador (ou cujo filtro Scripts esteja definido como Show) e verifique o que os demais veem em um cliente cujo jogador não seja amigo, ou cujo filtro Scripts esteja definido como Hide.

Recolha o log do jogo antes de reiniciá-lo, pois a cada inicialização o log é substituído. A página [Erros de compilação e depuração](errors-and-debugging.md) explica onde encontrá-lo e quais linhas procurar.

## Tópicos relacionados [#related]

A página [Eventos](events.md) reúne todos os eventos e suas assinaturas, [Execução de scripts](architecture.md) explica o que os scripts compartilham e como se comportam as exceções, [Serialização](serialization.md) mostra quais valores do Inspector chegam aos campos, e [Rede](networking.md) descreve como manter os clientes sincronizados.
