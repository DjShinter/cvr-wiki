---
title: Criação de scripts WASM
description: Como o ChilloutVR executa scripts C# como módulos WebAssembly em uma sandbox no Wasmtime e onde encontrar informações sobre arquitetura, criação de scripts, permissões, referência da API e exemplos.
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

O CVR executa seus scripts C# como módulos WebAssembly no ambiente de execução integrado do Wasmtime. O CCK compila os scripts com o conjunto de ferramentas de compilação NativeAOT da prévia do .NET 10 e com o WASI SDK 25. O cliente carrega um módulo por raiz do conteúdo, ou seja, um por mundo, prop ou avatar. Mundos têm acesso à API completa. Props e avatares têm acesso a uma parte da API, sem criação de objetos, configurações globais e serviços de mundo.

Esta seção cobre o CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86) e a build do jogo public-scripting de 2026-11-28 (build 27001621).

> O conteúdo WASM já roda na branch public-scripting, que acompanha a versão estável, e na public-nightly. O CCK com suporte a WASM, que compila esse conteúdo, ainda está em testes fechados. A ideia é que o WASM substitua os scripts Lua no CVR. Tanto a API exposta quanto o conjunto de ferramentas de compilação ainda mudam entre versões do CCK.

## Scripts de mundos, props e avatares

| | Mundo | Prop | Avatar |
| --- | --- | --- | --- |
| Linker do host | Linker de mundos | Linker de props | Linker de props |
| Limite de processamento por chamada | 10 a 200 ms | 2 a 50 ms | 2 a 50 ms |
| Criação de objetos (`Instantiate`, `AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new Texture2D`, `new RenderTexture`) | Sim | Não | Não |
| Configurações globais de renderização, física, tempo e qualidade | Sim | Não | Não |
| `Input`, shaders de computação, `Graphics` | Sim | Não | Não |
| `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | Sim | Não | Não |
| APIs Player, Prop, Portal, Networking e LocalPlayer | Sim | Sim | Só membros sem verificação de acesso (os métodos de consulta e `Networking`) |
| Membros do Unity com verificação de acesso (quase todos, inclusive `transform.position`) | Sim | Sim, nos alvos que passam na verificação | Não, lançam exceções |
| Contexto de proprietário | `Any` | `Self` para quem colocou o prop na cena, `Other` nos demais casos | `None` nesta build |

Uma chamada exclusiva de mundos feita por um prop ou avatar compila e carrega, mas não faz nada. Em avatares, as restrições vão além. Na build atual do jogo, o script de avatar lança uma exceção ao usar qualquer membro que execute uma verificação de acesso. Isso inclui todos os membros do Unity, exceto `Debug.Log*`, `Object.ToString` e `Object.GetHashCode`. Cerca de 137 membros com binding funcionam em avatares, na maioria métodos de consulta do CVR. Consulte [Arquitetura](architecture.md) e [Permissões](permissions.md) para ver os detalhes.

Se você está escrevendo um script para um prop, comece pelo [Guia de criação de scripts para props](/wasm/prop-scripting/). Ele mostra o que um prop pode chamar, como mirar e lançar um raio do ponto de vista do jogador, como ler cliques e quais chamadas não fazem nada nem registram erro.

## Antes de escrever código

Alguns membros do Unity não têm binding. Mesmo assim, a build passa se você usar um membro sem binding ou exclusivo de mundos. A chamada retorna `0`, `false`, um vetor zero ou um identificador interno diferente de `null` que falha no primeiro uso. Nenhum desses casos registra um erro no log. Antes de usar um membro, confira a página dele na [Referência de tipos](/wasm/api/types/) ou nos [Bindings disponíveis](/wasm/api/bindings-surface/) e leia a página do seu tipo de conteúdo. A tabela reúne os erros mais comuns de quem escreve scripts, inclusive com assistentes de IA.

| Pergunta | Resposta na build atual do jogo |
| --- | --- |
| Um prop pode ler entradas do mouse ou do teclado? | `UnityEngine.Input` é exclusivo de mundos. Use `CVR.CVRInput`. No modo desktop, o botão esquerdo do mouse é `InteractRight` e o direito é `GripRight`. Consulte [Entrada do CVR](/wasm/api/cvr-input/). |
| Os eventos `OnMouseDown` e os demais `OnMouse*` disparam? | Não disparam em nenhum tipo de conteúdo. Consulte [Eventos](/wasm/events/). |
| Um prop pode lançar um raio? | Sim. Todas as consultas de `Physics` têm bindings para props, inclusive as sobrecargas com `Ray` e `QueryTriggerInteraction`. Só a alteração de `Physics.gravity` é exclusiva de mundos. |
| De onde parte a mira de um prop? | Use `Camera.main`, que é de somente leitura, ou `LocalPlayer.PlayerObject.GetViewPoint()` como alternativa. |
| Quem executa o código de entrada? | Todos os clientes executam o script. Processe a entrada só quando `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, condição que só vale para quem colocou o prop na cena. |
| Um prop pode criar objetos ou adicionar componentes? | Não. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` e todos os construtores de textura são implementações vazias em props. Inclua tudo no próprio prop e ative ou desative os objetos conforme precisar. Objetos pequenos que representam valores, como `new MaterialPropertyBlock()` e `new Keyframe(...)`, funcionam. |
| O que um script de avatar pode chamar? | Só os membros sem verificação de acesso. Isso inclui os métodos de consulta do CVR (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal` e os métodos de consulta de `CharacterController`), além de `Networking`, `WasmUtils.GetOwnerContext` e `Debug.Log*`. Os demais, inclusive `transform.position` e `SetActive`, lançam `WasmAccessDeniedException` na build atual do jogo. `GetOwnerContext()` retorna `None`, e as mensagens enviadas pela cópia do script de quem usa o avatar não chegam aos outros clientes. Coloque a lógica com efeito visível ou em rede em um prop acoplado ao avatar. Consulte [Alternar um acessório](/wasm/examples/avatar/accessory-toggle/). |
| `Rigidbody.velocity` funciona? | Não. A build atual do jogo removeu os nomes do Unity 2022 que o módulo do CCK ainda oferece (`velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping` e cerca de 110 outros). Os nomes do Unity 6, como `linearVelocity`, também estão sem binding. As chamadas compilam, mas não fazem nada e retornam valores padrão, inclusive em mundos. Leia a velocidade com `rb.GetPointVelocity(rb.worldCenterOfMass)` e altere com `AddForce(..., ForceMode.VelocityChange)`. Consulte [Recursos não expostos](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds). |
| Um script pode controlar um CVR Wheel Hub Controller? | Os componentes de veículo do CCK não têm bindings WASM para controle direto. Controle as entradas com um Animator, leia a velocidade com um CVR Parameter Stream ou controle `WheelCollider` no script. Consulte [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script). |
| Um mundo pode salvar arquivos? | Sim, com `FileStorage`, depois que o usuário conceder `FileStorageApiAllowed`. Na build atual do jogo, criar um arquivo também exige `FileStorageReadRawFiles`. O modo de teste no editor usa uma implementação mais recente que mascara o problema. Consulte [Armazenamento de arquivos](/wasm/file-storage/#differences-in-the-current-game-build). |
| Quem entra depois recebe as mensagens de rede anteriores? | Não. Peça o estado atual ao proprietário em `Start`. Consulte [Rede](/wasm/networking/). |

## Como ler estas páginas em texto simples

Cada página tem uma cópia em Markdown disponível no mesmo endereço com `.md` no final, como https://cvr.wiki/wasm/events.md ou https://cvr.wiki/wasm/prop-scripting.md. Você também pode solicitar o endereço normal com `Accept: text/markdown` para receber a mesma cópia. https://cvr.wiki/llms.txt lista todas as páginas, e https://cvr.wiki/wasm/llms-full.txt e https://cvr.wiki/wasm/api/llms-full.txt reúnem seções inteiras em um só arquivo cada. Isso ajuda quando uma ferramenta só retorna um resumo da página renderizada ou omite os blocos de código.

## Organização desta seção

### Comece aqui

Com o [Guia rápido](/wasm/quickstart/), você coloca um script "Hello, world!" para rodar em cinco minutos. Se quiser usar uma ferramenta de IA, leia [Criação de scripts com IA](/wasm/ai-assisted-authoring/) e use o [Gerador de prompts](/wasm/prompt-builder/).

### Conceitos

| Página | Conteúdo |
| --- | --- |
| [Convenções da API](/wasm/api-conventions/) | API baseada em métodos, namespaces e convenções de nomes. |
| [Arquitetura](/wasm/architecture/) | Integração do Wasmtime, linkers de mundos e de props, e um Store por raiz do conteúdo. |
| [Ciclo de vida em tempo de execução](/wasm/runtime-lifecycle/) | Carregamento, instanciação, disparo de eventos e limpeza. |
| [Criação de scripts](/wasm/authoring/) | Como criar subclasses de `WasmBehaviour`, detecção de eventos e `CCKWasmProjectDescriptor`. |
| [Eventos](/wasm/events/) | Eventos do Unity, da física e do jogo. |
| [Permissões](/wasm/permissions/) | Separação entre linkers, verificações de proprietário e de escopo. |
| [Permissões do mundo](/wasm/world-permissions/) | Recursos que dependem da aprovação do usuário (identidade, armazenamento e domínios HTTP). |
| [Serialização](/wasm/serialization/) | `[WasmSerialized]`, `[NonWasmSerialized]` e valores padrão. |
| [Limites](/wasm/limits/) | Limite de processamento, proteções e cotas. |
| [Redirecionamento de eventos do Unity](/wasm/unity-events-rewiring/) | Como `Button.onClick` chega ao seu script. |

Se algo der errado, consulte [Solução de problemas](/wasm/troubleshooting/), [Erros de compilação e depuração](/wasm/errors-and-debugging/) e o [Validador](/wasm/validator/). Se você vem do VRChat, leia [Correspondências entre UdonSharp e CVR WASM](/wasm/udonsharp-mapping/).

### Build

[Pipeline de build](/wasm/build-pipeline/) explica o arquivo `WasmModule.csproj` gerado, a etapa `dotnet publish` e como as ferramentas são instaladas sob demanda.

### Entrada e saída

[Rede](/wasm/networking/) explica `SendType`, agrupamento em lotes, limites e sondas. [Armazenamento de arquivos](/wasm/file-storage/) explica como funcionam os arquivos de chave e valor e as cotas de cada mundo.

### Desempenho

[Desempenho](/wasm/performance/) aborda o custo das chamadas entre o módulo e o host, o uso de cache, o agrupamento em lotes e a redução de alocações.

### Referência da API

Comece pela [Visão geral da API](/wasm/api/).

| Página | Conteúdo |
| --- | --- |
| [Bindings disponíveis](/wasm/api/bindings-surface/) | Todos os tipos do Unity com binding, com indicação de quais são exclusivos de mundos. |
| [Funções do host do CVR](/wasm/api/cvr-bindings/) | O módulo de importação `CVR` (`Player_fn_GetUserId_1` e as demais funções). |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | Movimento e física do jogador local. |
| [API exposta do UnityEngine](/wasm/api/unity-surface/) | Como os bindings do Unity são gerados, separados e protegidos. |
| [Recursos não expostos](/wasm/api/not-exposed/) | O que a sandbox deixa de fora e o que você pode usar no lugar. |

### Exemplos

O [Índice de exemplos](/wasm/examples/) reúne conjuntos de exemplos por contexto para [avatares](/wasm/examples/avatar/), [props](/wasm/examples/prop/) e [mundos](/wasm/examples/world/), além de [adaptações do UdonSharp](/wasm/examples/ports/). Em [Exemplos da comunidade](/wasm/community-examples/), você encontra scripts de outros criadores.

## Código de referência

No jogo, o ambiente de execução do host fica no namespace `WasmScripting` de `Assembly-CSharp.dll` (VM, bindings e proteções) e em `ABI_RC.Systems.WasmScripting` (integração com o carregamento de conteúdo e página de permissões). Os bindings gerados do Unity ficam em `WasmScripting.Bindings.*`.

No CCK, o código do editor e da build é compilado em `Assembly-CSharp-Editor.dll` (`WasmBuildProcessor`, `WasmBuildUtility`, `CCKWasmProjectDescriptorEditor`). A cópia do ambiente de execução, os atributos, os enums, as implementações vazias e os bindings são compilados em `Assembly-CSharp.dll`, principalmente nos namespaces `WasmScripting`, `WasmScripting.Bindings.*`, `WasmScripting.Enums` e `CVR`.

O Wasmtime vem com o CCK em `Assets/CVR.CCK.Wasm/Wasmtime/`, na forma de `CVR.Wasmtime.dll` e dos ambientes de execução nativos para `win-x64` e `android-aarch64`.
