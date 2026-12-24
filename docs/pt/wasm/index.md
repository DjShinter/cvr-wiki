---
title: Criação de scripts WASM
description: Execução de scripts C# em uma sandbox WebAssembly com Wasmtime no ChilloutVR, com links para a documentação de arquitetura, criação de scripts, permissões, referência da API e exemplos.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

O CVR executa scripts C# como módulos WebAssembly em um ambiente Wasmtime integrado ao jogo. O CCK compila os scripts com as ferramentas NativeAOT da prévia do .NET 10 e com o WASI SDK 25, e o cliente carrega um módulo por raiz do conteúdo, seja de um mundo, de um prop ou de um avatar. A API completa fica disponível para mundos, enquanto props e avatares usam um conjunto reduzido que exclui a criação de objetos, as configurações globais e os serviços de mundo.

Esta seção tem como referência o CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86) e a build 27217775 do jogo, publicada na branch public-scripting em 2026-12-08 e correspondente à versão estável 2026.4.0 com suporte a scripts.

> O jogo já executa conteúdo WASM nas branches public-scripting, que acompanha a versão estável, e public-nightly, embora o CCK para WASM, que gera esse conteúdo, ainda esteja em testes fechados. O plano é substituir os scripts Lua do CVR por WASM, e tanto a API exposta quanto o conjunto de ferramentas de compilação ainda mudam de uma versão do CCK para outra.

## Scripts de mundos, props e avatares [#world-prop-and-avatar-scripts]

| | Mundo | Prop | Avatar |
| --- | --- | --- | --- |
| Linker do host | Linker de mundos | Linker de props | Linker de props |
| Limite de processamento por chamada | 10 a 200 ms | 2 a 50 ms | 2 a 50 ms |
| Criação de objetos (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` e a maioria das sobrecargas de `new Texture2D`) | Sim | Não | Não |
| Configurações globais de renderização, física, tempo e qualidade | Sim | Não | Não |
| `Input`, shaders de computação, `Graphics` (com exceção de uma sobrecarga de `DrawMeshInstanced`) | Sim | Não | Não |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Sim | Não | Não |
| APIs Player, Prop, Portal, Networking e LocalPlayer | Sim | Sim | Apenas os membros sem verificação de acesso (os métodos de consulta e `Networking`) |
| Membros do Unity com verificação de acesso (quase todos, inclusive `transform.position`) | Sim | Sim, para os alvos permitidos pela verificação | Não, as chamadas lançam exceções |
| Contexto de proprietário | `Any` | `Self` no cliente de quem colocou o prop na cena, `Other` nos demais | `None` nesta build |

Um script de prop ou avatar que faz uma chamada exclusiva de mundos compila e é carregado normalmente, mas a chamada não tem efeito. A restrição é maior em avatares. Na build atual do jogo, qualquer membro que faça uma verificação de acesso provoca uma exceção quando chamado por um script de avatar, o que abrange todos os membros do Unity, exceto `Debug.Log*`, `Object.ToString` e `Object.GetHashCode`. Em avatares, funcionam cerca de 137 membros com binding, a maioria métodos de consulta do CVR. Os detalhes estão em [Arquitetura](architecture.md) e [Permissões](permissions.md).

Para escrever um script de prop, comece pelo [Guia de scripts para props](/wasm/prop-scripting/), que mostra quais chamadas estão disponíveis, como mirar e lançar raios a partir do ponto de vista do jogador, como detectar cliques e quais chamadas são executadas sem efeito e sem aviso.

## Verificações antes da implementação [#before-you-write-code]

Como a compilação aceita chamadas a membros sem binding ou exclusivos de mundos, uma build bem-sucedida não garante que essas chamadas funcionem. Sem registrar erro no log, a chamada pode retornar `0`, `false`, um vetor zero ou um identificador interno diferente de `null` que falha assim que o script tenta usá-lo. Antes de usar um membro, consulte a página correspondente na [Referência de tipos](/wasm/api/types/) ou no catálogo de [Bindings disponíveis](/wasm/api/bindings-surface/). Confira também a página do tipo de conteúdo em questão, pois o comportamento pode diferir do habitual no Unity. A tabela reúne os enganos mais frequentes de quem escreve scripts e dos assistentes de IA.

| Pergunta | Resposta na build atual do jogo |
| --- | --- |
| Um prop pode ler entradas do mouse ou do teclado? | Como `UnityEngine.Input` é exclusivo de mundos, use `CVR.CVRInput`. No modo desktop, o botão esquerdo do mouse corresponde a `InteractRight` e o direito, a `GripRight`. Consulte [Entrada do CVR](/wasm/api/cvr-input/). |
| O jogo dispara `OnMouseDown` e os demais eventos `OnMouse*`? | Esses eventos não são disparados em nenhum tipo de conteúdo. Consulte [Eventos](/wasm/events/). |
| Um prop pode lançar raios? | Sim, todas as consultas de `Physics` têm binding para props, inclusive as sobrecargas com `Ray` e `QueryTriggerInteraction`. Apenas a alteração de `Physics.gravity` é exclusiva de mundos. |
| Qual é a origem da mira de um prop? | Use `Camera.main`, que permite apenas leitura, ou recorra a `LocalPlayer.PlayerObject.GetViewPoint()` como alternativa. |
| Em quais clientes o código de entrada é executado? | O script é executado em todos os clientes. Para processar a entrada somente no cliente de quem colocou o prop na cena, use a condição `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. |
| Um prop pode criar objetos ou adicionar componentes? | As chamadas a `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` e aos construtores de textura têm implementação vazia em props. Inclua os objetos e componentes no prop e alterne o estado deles conforme necessário. A criação de objetos pequenos que representam valores, como `new MaterialPropertyBlock()` e `new Keyframe(...)`, funciona. Também funcionam `new PhysicMaterial()` e a sobrecarga de `new Texture2D(...)` com oito argumentos, que têm binding em props pelas importações do jogo para compatibilidade com o Unity 2022. |
| Quais membros estão disponíveis para scripts de avatar? | Apenas os que dispensam verificação de acesso, entre eles os métodos de consulta do CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` e os métodos de consulta de `CharacterController`), além de `Networking`, `WasmUtils.GetOwnerContext` e `Debug.Log*`. Na build atual do jogo, os demais membros, inclusive `transform.position` e `SetActive`, lançam `WasmAccessDeniedException`. Como `GetOwnerContext()` retorna `None` e as mensagens da cópia do script de quem usa o avatar nunca chegam aos outros clientes, coloque a lógica que precisa ter efeito visível ou em rede em um prop acoplado ao avatar. Consulte [Alternar um acessório](/wasm/examples/avatar/accessory-toggle/). |
| `Rigidbody.velocity` funciona? | Sim, em mundos e props. O jogo registra as importações para compatibilidade com o Unity 2022 nos dois linkers, de modo que os nomes usados pelo módulo do CCK acionam os membros correspondentes do Unity 6. `velocity` lê e altera `linearVelocity`, enquanto `drag` e `angularDrag` correspondem a `linearDamping` e `angularDamping`. `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial` e cerca de 60 outros membros funcionam pelo mesmo mecanismo. Assim como nas demais operações de escrita, o alvo precisa fazer parte do conteúdo do próprio script. O mesmo vale para `GetInstanceID`. Em avatares, essas chamadas lançam exceções, como qualquer outra chamada com verificação de acesso. Consulte [Recursos não expostos](/wasm/api/not-exposed/#unity-2022-names). |
| Um script pode controlar um CVR Wheel Hub Controller? | Os componentes de veículo do CCK não têm binding WASM para controle direto. Use um Animator para controlar as entradas, leia a velocidade com um CVR Parameter Stream ou controle `WheelCollider` pelo script. Consulte [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Um mundo pode salvar arquivos? | Um mundo pode usar `FileStorage` assim que o usuário conceder `FileStorageApiAllowed`. Na build atual do jogo, a criação de arquivos também exige `FileStorageReadRawFiles`, um problema que passa despercebido no modo de teste do editor porque ele usa uma implementação mais recente. Consulte [Armazenamento de arquivos](/wasm/file-storage/#differences-in-the-current-game-build). |
| Quem entra depois recebe as mensagens de rede já enviadas? | O jogo não reenvia as mensagens anteriores para quem entra depois. Solicite o estado atual ao proprietário em `Start`. Consulte [Rede](/wasm/networking/). |

## Leitura das páginas em texto simples [#reading-these-pages-as-plain-text]

O endereço de cada página com `.md` no final retorna uma cópia em Markdown, como em https://cvr.wiki/wasm/events.md ou https://cvr.wiki/wasm/prop-scripting.md. Uma solicitação ao endereço normal com o cabeçalho `Accept: text/markdown` retorna a mesma cópia. O arquivo em https://cvr.wiki/llms.txt lista todas as páginas, e os endereços https://cvr.wiki/wasm/llms-full.txt e https://cvr.wiki/wasm/api/llms-full.txt oferecem um arquivo por seção, com o conteúdo completo. Essas versões ajudam quando a ferramenta resume a página renderizada ou omite os blocos de código.

## Organização desta seção [#how-this-section-is-organized]

### Primeiros passos [#start-here]

O [Guia rápido](/wasm/quickstart/) mostra como colocar um script "Hello, world!" em execução em cinco minutos. Para usar uma ferramenta de IA, consulte [Criação de scripts com assistência de IA](/wasm/ai-assisted-authoring/) e use o [Gerador de prompts](/wasm/prompt-builder/).

### Conceitos [#concepts]

| Página | Conteúdo |
| --- | --- |
| [Convenções da API](/wasm/api-conventions/) | Métodos da API, namespaces e convenções de nomenclatura. |
| [Arquitetura](/wasm/architecture/) | Integração do Wasmtime, linkers de mundos e de props e uso de um Store por raiz do conteúdo. |
| [Ciclo de vida em tempo de execução](/wasm/runtime-lifecycle/) | Carregamento e instanciação do módulo, disparo de eventos e encerramento. |
| [Criação de um script WASM](/wasm/authoring/) | Criação de subclasses de `WasmBehaviour`, detecção de eventos e uso de `CCKWasmProjectDescriptor`. |
| [Eventos](/wasm/events/) | Eventos do Unity, da física e do jogo. |
| [Permissões](/wasm/permissions/) | Divisão da API entre linkers e verificações de proprietário e de escopo. |
| [Permissões de mundo](/wasm/world-permissions/) | Recursos sujeitos à aprovação do usuário, como identidade, armazenamento e domínios HTTP. |
| [Serialização](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` e valores padrão. |
| [Limites](/wasm/limits/) | Limites de processamento, proteções e cotas. |
| [Redirecionamento de eventos do Unity](/wasm/unity-events-rewiring/) | Caminho do evento `Button.onClick` até o script. |

Para investigar uma falha, consulte [Solução de problemas](/wasm/troubleshooting/), [Erros de compilação e depuração de scripts WASM](/wasm/errors-and-debugging/) e o [Validador](/wasm/validator/). Na transição do VRChat para o CVR, consulte [Correspondências entre UdonSharp e CVR WASM](/wasm/udonsharp-mapping/).

### Build [#build]

O [Pipeline de build](/wasm/build-pipeline/) descreve o arquivo `WasmModule.csproj` que o CCK gera, a etapa `dotnet publish` e a instalação das ferramentas conforme a necessidade.

### Entrada e saída [#io]

[Rede](/wasm/networking/) descreve `SendType`, o agrupamento em lotes, os limites de envio e as sondas. Em [Armazenamento de arquivos](/wasm/file-storage/), estão o funcionamento do armazenamento de chave e valor e a cota de cada mundo.

### Desempenho [#performance]

[Desempenho](/wasm/performance/) explica o custo das chamadas entre o módulo e o host e aborda o uso de cache, o agrupamento em lotes e formas de reduzir as alocações.

### Referência da API [#api-reference]

A [Visão geral da API](/wasm/api/) é o ponto de partida para consultar a referência.

| Página | Conteúdo |
| --- | --- |
| [Bindings disponíveis](/wasm/api/bindings-surface/) | Relação completa dos tipos do Unity com binding, incluindo a indicação dos que são exclusivos de mundos. |
| [Funções do host do CVR](/wasm/api/cvr-bindings/) | Funções do módulo de importação `CVR`, entre elas `Player_fn_GetUserId_1`. |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Movimentação e física do jogador local. |
| [API exposta do UnityEngine](/wasm/api/unity-surface/) | Geração, divisão e proteção dos bindings do Unity. |
| [Recursos não expostos](/wasm/api/not-exposed/) | Recursos indisponíveis na sandbox e alternativas. |

### Exemplos [#examples]

O [Índice de exemplos](/wasm/examples/) agrupa os exemplos por tipo de conteúdo, com conjuntos para [avatares](/wasm/examples/avatar/), [props](/wasm/examples/prop/) e [mundos](/wasm/examples/world/), além de [adaptações de scripts UdonSharp](/wasm/examples/ports/). A página [Exemplos da comunidade](/wasm/community-examples/) reúne scripts de outros criadores.

## Código de referência [#reference-sources]

No jogo, o ambiente de execução do host está no namespace `WasmScripting` de `Assembly-CSharp.dll`, onde ficam a VM, os bindings e as proteções, e em `ABI_RC.Systems.WasmScripting`, que reúne a integração com o carregamento de conteúdo e a página de permissões. Os bindings gerados para o Unity ficam em `WasmScripting.Bindings.*`.

No CCK, a compilação gera `Assembly-CSharp-Editor.dll` a partir do código do editor e da build (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). A cópia do ambiente de execução, os atributos, os enums, as implementações vazias e os bindings ficam em `Assembly-CSharp.dll`, principalmente nos namespaces `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` e `CVR`.

O CCK inclui o Wasmtime em `Assets/CVR.CCK.Wasm/Wasmtime/`, que contém `CVR.Wasmtime.dll` e os ambientes de execução nativos para `win-x64` e `android-aarch64`.
