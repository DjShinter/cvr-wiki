---
title: Criação de scripts WASM
description: "Criação de scripts WASM no ChilloutVR, recursos em mundos, props e avatares, equívocos comuns e onde encontrar guias, API e exemplos."
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "1eb8878be023"
---

Com WASM, é possível adicionar scripts C# a mundos, props e avatares. O desenvolvimento de um `WasmBehaviour` é semelhante ao de um `MonoBehaviour` do Unity. Durante a build, o CCK compila todos os scripts do conteúdo em um módulo WebAssembly, e o jogo executa esse módulo em uma sandbox em cada cliente que carrega o conteúdo.

Esta seção tem como referência o CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86) e a build do jogo de 31/12/2026 na branch public-scripting (build 27800895).

> Situação atual: o jogo já executa conteúdo WASM na branch public-scripting, que acompanha a versão estável, e na public-nightly, mas o CCK para WASM, que gera esse conteúdo, ainda está em testes fechados. O plano é substituir os scripts Lua do CVR por WASM, e tanto a API quanto as ferramentas de compilação ainda mudam de uma versão do CCK para outra.

## Scripts de mundos, props e avatares [#world-prop-and-avatar-scripts]

| | Mundo | Prop | Avatar |
| --- | --- | --- | --- |
| Duração máxima de uma chamada | 200 ms | 50 ms | 50 ms |
| Alterar objetos do mesmo conteúdo que o script | Sim | Sim | Não, lança uma exceção na build atual do jogo |
| Consultar outros objetos, jogadores e props | Sim | Sim | Apenas por métodos de consulta do CVR sem verificação de acesso |
| Criar objetos (`Instantiate`, `new GameObject`, `new Material`, `AddComponent` do Unity) | Sim | Não | Não |
| Adicionar classes de script do criador com `AddComponent<T>()` | Não, lança uma exceção na build atual do jogo | Não, lança uma exceção | Não |
| Configurações globais (renderização, física, tempo, qualidade), `Input`, shaders de computação | Sim | Não | Não |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Sim | Não | Não |
| `Player`, `Prop`, `Portal`, `Networking`, `LocalPlayer` | Sim | Sim | Apenas a maioria dos métodos de consulta e `Networking` |
| `WasmUtils.GetOwnerContext()` | `Any` em todos os clientes | `Self` no cliente de quem colocou o prop na cena, `Other` nos demais | `None` |

Uma chamada exclusiva de mundos em um script de prop ou avatar compila e é carregada, mas não tem efeito e retorna um valor padrão. Em avatares, a restrição é ainda maior: na build atual do jogo, todos os membros com verificação de acesso lançam exceções, o que abrange quase todos os membros do Unity, inclusive `transform.position` e `Time.deltaTime`. As páginas [Execução de scripts](architecture.md) e [Escopo de acesso dos scripts](permissions.md) explicam essas regras.

Para escrever scripts de prop, comece pelo [Guia de scripts para props](/wasm/prop-scripting/). Ele mostra quais chamadas estão disponíveis, como mirar e lançar raios a partir do ponto de vista do jogador, como detectar cliques e quais chamadas são executadas sem efeito e sem aviso.

## Verificações antes da implementação [#before-you-write-code]

Nem todos os membros do Unity estão disponíveis, e as falhas ocorrem de duas formas. Um membro ausente no módulo do CCK provoca um erro de compilação, geralmente `CS1061`, `CS0117`, `CS0103` ou `CS0246`. Um membro que compila, mas não funciona para determinado tipo de conteúdo, como uma chamada exclusiva de mundos em um prop, falha silenciosamente. A chamada retorna `0`, `false`, um vetor zero, `null` ou uma referência de objeto diferente de `null` que falha na primeira tentativa de acesso, sem registrar erro no log. Antes de usar um membro, consulte a página correspondente na [Referência de tipos](/wasm/api/types/) ou no catálogo de [Bindings disponíveis](/wasm/api/bindings-surface/). A tabela reúne os enganos mais frequentes de quem escreve scripts e dos assistentes de IA.

| Pergunta | Resposta na build atual do jogo |
| --- | --- |
| Um prop pode ler entradas do mouse ou do teclado? | `UnityEngine.Input` é exclusivo de mundos. Use `CVR.CVRInput`: no modo desktop, o botão esquerdo do mouse corresponde a `InteractRight` e o direito a `GripRight`. Consulte [Entrada do CVR](/wasm/api/cvr-input/). |
| O jogo dispara `OnMouseDown` e os demais eventos `OnMouse*`? | Esses eventos não são disparados em nenhum tipo de conteúdo. Consulte [Eventos](/wasm/events/#mouse-events). |
| Um prop pode lançar raios? | Sim. Todas as consultas de `Physics` têm binding para props, inclusive as sobrecargas com `Ray` e `QueryTriggerInteraction`. Apenas a alteração de `Physics.gravity` é exclusiva de mundos. |
| Qual é a origem da mira de um prop? | Use `Camera.main` (de somente leitura) ou `LocalPlayer.PlayerObject.GetViewPoint()` como alternativa. |
| Em quais clientes o código de entrada é executado? | Em todos os clientes que executam o script: todos os clientes em um mundo e, no caso de um prop, aqueles cujo filtro de conteúdo Scripts permite a execução. Em um prop, condicione o processamento da entrada a `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, que só é verdadeiro para quem colocou o prop na cena. Em um mundo, `GetOwnerContext()` é `Any` em todos os clientes. Faça cada cliente ler a entrada do jogador local e enviar aos outros clientes as informações de que precisam. |
| Um prop pode criar objetos ou adicionar componentes? | Objetos do Unity não podem ser criados: `Instantiate`, `AddComponent` para componentes do Unity, `new GameObject()`, `new Material(...)`, `new Mesh()` e os construtores de textura não têm efeito em props. Inclua todos os objetos e componentes no prop e alterne seu estado de ativação conforme necessário. Objetos pequenos que representam valores, como `new MaterialPropertyBlock()` e `new Keyframe(...)`, funcionam, assim como `new PhysicMaterial()` e a sobrecarga de `new Texture2D(...)` com oito argumentos. Adicionar uma classe de script do próprio criador com `AddComponent<T>()` também lança uma exceção na build atual do jogo (funciona apenas no modo de teste do CCK no editor). Adicione o script ao objeto no Unity, desative-o se necessário e ative-o com `enabled`. |
| Quais membros estão disponíveis para scripts de avatar? | Apenas membros sem verificação de acesso: os métodos de consulta do CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` e os métodos de consulta de `CharacterController`), `Networking`, `WasmUtils.GetOwnerContext` e `Debug.Log*`. Todos os demais lançam exceções, inclusive `transform.position`, `SetActive`, `Time.deltaTime` e `Player.GetUsername()`. Coloque a lógica que precisa produzir efeitos visíveis ou pela rede em um prop encaixado no avatar. Consulte [Scripts de avatar](/wasm/permissions/#avatar-scripts) e [Alternância de acessório](/wasm/examples/avatar/accessory-toggle/). |
| É possível capturar `WasmAccessDeniedException`? | Não. Cada erro do jogo chega ao script como uma `WasmScripting.WasmRemoteException` com a mensagem do jogo. Capture `Exception` e leia a mensagem. Consulte [Exceções no script](/wasm/architecture/#when-your-script-throws). |
| `[WasmSerialized]` preserva um valor entre sessões? | Não. O atributo apenas transfere um valor do editor para a build. Nenhuma alteração que o script faz em tempo de execução é salva. Um mundo pode salvar dados com `FileStorage`. Consulte [Serialização](/wasm/serialization/). |
| `Rigidbody.velocity` funciona? | Sim, em mundos e props, com o nome do Unity 2022. Use `velocity`, `drag` e `angularDrag`. O módulo do CCK não contém os nomes do Unity 6, `linearVelocity`, `linearDamping` e `angularDamping`, que por isso provocam o erro `CS1061`. O jogo encaminha as chamadas com os nomes antigos aos membros do Unity 6. O mesmo vale para `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` e cerca de 60 outros membros. Como em qualquer método de escrita, o alvo precisa pertencer ao mesmo conteúdo que o script. Consulte [Recursos não expostos](/wasm/api/not-exposed/#unity-2022-names). |
| Um script pode controlar um CVR Wheel Hub Controller? | Os componentes de veículo do CCK não têm binding WASM para controle direto. Use um Animator para controlar as entradas, leia a velocidade com um CVR Parameter Stream ou controle `WheelCollider` pelo script. Consulte [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Um prop pode alterar, em um `AudioSource`, os valores de `priority` ou `spatialize`? | Não. Os dois métodos de escrita são exclusivos de mundos e não têm efeito em props, embora seja possível ler os valores. `SetSpatializerFloat` não tem efeito em nenhum tipo de conteúdo e retorna `false`. Ajuste o som do prop com `spatialBlend`, `spread`, `minDistance` e `maxDistance`. Consulte [Recursos não expostos](/wasm/api/not-exposed/#in-the-module-but-not-callable). |
| Um mundo pode salvar arquivos? | Sim, com `FileStorage`, assim que o jogador conceder `FileStorageApiAllowed`. Na build atual do jogo, a criação de arquivos também exige `FileStorageReadRawFiles`. Esse problema passa despercebido no modo de teste do editor, que usa um código de armazenamento mais recente. Consulte [Armazenamento de arquivos](/wasm/file-storage/#differences-in-the-current-game-build). |
| Quem entra depois recebe as mensagens de rede já enviadas? | Não. Solicite o estado atual ao cliente responsável em `Start`. Consulte [Rede](/wasm/networking/). |

## Leitura das páginas em texto simples [#reading-these-pages-as-plain-text]

Cada página tem uma cópia em Markdown, acessível pelo endereço da página com `.md` no final, como https://cvr.wiki/wasm/events.md ou https://cvr.wiki/wasm/prop-scripting.md. Uma solicitação ao endereço normal com o cabeçalho `Accept: text/markdown` retorna a mesma cópia. O endereço https://cvr.wiki/llms.txt lista todas as páginas, e https://cvr.wiki/wasm/llms-full.txt e https://cvr.wiki/wasm/api/llms-full.txt reúnem o conteúdo de seções inteiras em um arquivo cada. Essas versões ajudam quando uma ferramenta retorna apenas um resumo da página renderizada ou omite os blocos de código.

## Organização desta seção [#how-this-section-is-organized]

### Primeiros passos [#start-here]

O [Guia rápido](/wasm/quickstart/) mostra como colocar um script "Hello, world!" em execução em poucos minutos. Para usar uma ferramenta de IA como auxílio, consulte [Criação de scripts com assistência de IA](/wasm/ai-assisted-authoring/) e use o [Gerador de prompts](/wasm/prompt-builder/).

### Conceitos [#concepts]

| Página | Conteúdo |
| --- | --- |
| [Convenções da API](/wasm/api-conventions/) | Métodos Get e Set, namespaces a importar, listas retornadas como cópias e membros renomeados. |
| [Execução de scripts](/wasm/architecture/) | Um módulo por conteúdo, referências de objetos, limite de tempo de processamento e exceções. |
| [Ciclo de vida dos scripts](/wasm/runtime-lifecycle/) | Ordem de carregamento, eventos por quadro, clientes que executam o código, remoção e recarregamento. |
| [Criação de scripts](/wasm/authoring/) | Regras para classes de script, comunicação entre scripts e símbolos de compilação condicional. |
| [Eventos](/wasm/events/) | Todos os eventos, com assinatura, momento do disparo e clientes em que são disparados. |
| [Escopo de acesso dos scripts](/wasm/permissions/) | Acesso ao mesmo conteúdo que o script, chamada exclusiva do proprietário, chamadas recusadas e limites dos avatares. |
| [Permissões de mundo](/wasm/world-permissions/) | Solicitação pela qual o jogador autoriza o acesso a IDs de usuário, o armazenamento de arquivos e as requisições web. |
| [Serialização](/wasm/serialization/) | Valores do Inspector que chegam aos campos do script, tipos compatíveis e campos UnityEvent. |
| [Limites](/wasm/limits/) | Limite de tempo de processamento, proteções e cotas. |
| [Chamadas a scripts por eventos do Unity](/wasm/unity-events-rewiring/) | Chamadas a métodos do script por botões, caixas de seleção, controles deslizantes e CVR Interactables. |

Para investigar uma falha, consulte [Solução de problemas](/wasm/troubleshooting/), [Erros de compilação e depuração de scripts WASM](/wasm/errors-and-debugging/) e o [Validador](/wasm/validator/). Na transição do VRChat para o CVR, consulte [Correspondências entre UdonSharp e CVR WASM](/wasm/udonsharp-mapping/).

### Build [#build]

A página [Geração de builds](/wasm/build-pipeline/) explica o que acontece ao clicar em Build & Test ou Build & Upload, o que a primeira build instala, como interpretar erros de build e as configurações do descritor de projeto.

### Entrada e saída [#io]

[Rede](/wasm/networking/) explica `SendType`, o agrupamento em lotes, os limites de envio e as sondas. [Armazenamento de arquivos](/wasm/file-storage/) explica os arquivos de cada mundo e suas cotas.

### Desempenho [#performance]

[Desempenho](/wasm/performance/) aborda o custo das chamadas ao jogo, o uso de cache, o agrupamento em lotes e a redução das alocações de memória.

### Referência da API [#api-reference]

Comece pela [Visão geral da API](/wasm/api/).

| Página | Conteúdo |
| --- | --- |
| [Bindings disponíveis](/wasm/api/bindings-surface/) | Todos os tipos do Unity com binding, incluindo a indicação dos que são exclusivos de mundos. |
| [API do CVR](/wasm/api/cvr-bindings/) | Todas as chamadas da API do CVR, com os tipos de conteúdo em que funcionam e as respectivas regras de acesso. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Movimentação e física do jogador local. |
| [API exposta do UnityEngine](/wasm/api/unity-surface/) | Membros do Unity que têm binding e os que são exclusivos de mundos. |
| [Recursos não expostos](/wasm/api/not-exposed/) | Recursos indisponíveis na sandbox e alternativas. |

### Exemplos [#examples]

O [Índice de exemplos](/wasm/examples/) reúne conjuntos de exemplos por contexto para [avatares](/wasm/examples/avatar/), [props](/wasm/examples/prop/) e [mundos](/wasm/examples/world/), além de [adaptações de scripts UdonSharp](/wasm/examples/ports/). A página [Exemplos da comunidade](/wasm/community-examples/) reúne scripts escritos por outros criadores.
