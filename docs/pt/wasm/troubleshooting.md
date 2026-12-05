---
title: Solução de problemas
description: Saiba identificar e corrigir os problemas mais comuns ao compilar e executar scripts WASM no ChilloutVR.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

Quem escreve scripts WASM para o ChilloutVR pode encontrar falhas durante a build, no Unity ou na etapa de publicação do CCK, e em tempo de execução, dentro do jogo. Veja como reconhecer e corrigir essas falhas e como investigar problemas de lógica com permissões, serialização, rede e armazenamento.

Para consultar todos os IDs do validador, descobrir o que causa os erros do compilador C# no ChilloutVR e saber onde encontrar o log do jogo e quais linhas procurar, veja [Erros de compilação e depuração](errors-and-debugging.md).

## Durante a build

### A primeira build do CCK trava em "Installing..."

Na primeira build, a barra de progresso fica mais de alguns minutos em "Installing .NET SDK" ou "Installing WASI SDK". É normal demorar um pouco, pois o CCK baixa o SDK do .NET, o SDK do WASI e o módulo WASM do CCK para `ChilloutVR/CVRBuildTools/`, na pasta local de dados de aplicativos. Deixe a primeira build terminar. As seguintes reaproveitam os arquivos em cache. Se o download realmente travar, exclua as pastas incompletas `local-dotnet/` / `wasi-sdk/` e tente de novo. O método `WasmBuildUtility.EnsureDotnetInstalled` fará o download novamente.

### `error CS0103` em uma subclasse de WasmBehaviour

O Console do Unity mostra `The name 'Foo' does not exist in the current context` para um tipo que você já importou. A publicação do WASM usa `Microsoft.NET.Sdk` com os assemblies adaptadores do módulo WASM do CCK. Por isso, tipos da DLL completa `UnityEngine` que ficam fora desses adaptadores, como `UnityEngine.Application`, causam erro na etapa de publicação com dotnet, mesmo quando o Unity aceita o código ao compilar no editor. Remova o uso do tipo ou troque por uma alternativa com binding. A página [APIs não expostas](api/not-exposed.md) lista o que está indisponível.

### `error NETSDK1005`: nenhum framework compatível

Quando a publicação com dotnet acusa um problema com o framework de destino, a versão instalada do dotnet é diferente da versão fixada em `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` no CCK atual). Exclua a pasta `local-dotnet` dentro de `CVRBuildTools` e deixe a build reinstalar a versão exata.

### `WasmCompilationException: Failed To Compile Wasm`

A build do CCK falha com essa exceção e, logo acima dela, aparecem uma ou mais linhas com `error`, geralmente `error CS*`. O texto da exceção também mostra o código de saída de `dotnet publish` e repete todas as linhas da saída que não são avisos. O script tem erros na compilação do WASM. Role para cima no Console do Unity, encontre as linhas com erro e corrija o código. As causas mais comuns são uma API sem binding, como no caso acima, um método genérico que depende de reflexão e não pode ser resolvido com `IlcDisableReflection=true`, e métodos `async void` que retornam `Task` fora do escopo de `Update` ou de um manipulador de eventos.

### O ILC acusa uso de reflexão

Os avisos `IL2026` / `IL3050` / `IL3002` sobre "Using dynamic code" são tratados como erros. Algum trecho do código precisa de reflexão em tempo de execução, e o csproj padrão contém `<IlcDisableReflection>true</IlcDisableReflection>`. Prefira remover a reflexão, pois os bindings disponíveis do Unity quase nunca precisam dela. Você também pode definir `CCKWasmProjectDescriptor.enableReflection = true`, mas isso aumenta bastante o tamanho do módulo.

## Erros em tempo de execução no log do CVR

Sempre que um binding repassa uma exceção ao seu script, o host também registra `<import> threw <Type>, dispatching to the wasm module to handle.`. Assim, você encontra no log do CVR o nome da importação, como `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

Você tentou escrever em um objeto fora da hierarquia do seu conteúdo, como o avatar de outro jogador ou um objeto do mundo acessado a partir de um prop. Você pode ler objetos externos, mas, para escrever, precisa de uma referência a um descendente da raiz do seu conteúdo. Se o escopo do alvo for `None`, o objeto faz parte de um recurso de prefab. Use uma instância na cena.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

A chamada só funciona no cliente que tem a propriedade do conteúdo. No caso de um prop, é o cliente de quem o colocou na cena. Um exemplo é `Prop.Destroy`. Verifique `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` antes da chamada ou envie uma mensagem de rede ao proprietário para que ele faça a chamada.

### Toda chamada ao Unity lança uma exceção em um script de avatar

Um script de avatar lança `WasmAccessDeniedException` com a mensagem "this script runs as None", até em leituras como `transform.position`. O mesmo script funciona no modo de teste do CCK e em props. O cliente atribui `None` tanto ao escopo de objeto quanto ao contexto de proprietário das raízes dos avatares, e nenhuma máscara de acesso aceita `None`. Veja [Permissões](permissions.md#layer-2-the-script-context). Nesta build, o script não consegue alterar esse comportamento. No avatar, use apenas chamadas sem verificação de acesso ou mova essa lógica para um prop ou mundo.

### O script não faz nada e não registra erros

Uma chamada não tem efeito e nada aparece no log. Veja as causas mais comuns.

| Causa | O que verificar |
| --- | --- |
| A função é exclusiva de mundos e você a chamou de um prop ou avatar. O linker de props não oferece a função, então a importação recebe uma implementação vazia. | Consulte [Bindings disponíveis](api/bindings-surface.mdx) e [Arquitetura](architecture.md#what-only-the-world-linker-has). |
| A função não tem binding neste cliente. | Procure no jogo a classe que registra os bindings do tipo, como `WasmScripting.Bindings.UnityEngine.TransformLinks`, ou procure nas classes de bindings do CVR, como `PlayerBindings`. |
| Só algumas sobrecargas têm binding para props e avatares, e você chamou outra. Na build atual do jogo, nenhum membro faz essa distinção, então o caso só se aplica se uma build futura introduzi-la. | O selo do membro na página da [Referência de tipos](api/types/) indica qual sobrecarga funciona. |
| O módulo do CCK declara a API, mas o jogo não registra bindings para ela (`CVR.CVRClone`). | Consulte [APIs não expostas](api/not-exposed.md#in-the-module-but-not-callable). |
| Uma chamada com implementação vazia retornou um objeto. A implementação retorna o identificador interno `0`. Como ele não é nulo, a checagem passa e a próxima chamada falha ou age sobre outro objeto. | Verifique o tipo de conteúdo antes de fazer a chamada, pois o retorno não distingue esse caso. |
| O nome do método de evento difere do nome em `UnityEvents` ou `GameEvents`. | O nome correto é `OnWorldPermissionsChanged`. Se você usou `OnPermissionsResult`, corrija o nome. |
| Uma chamada persistente do UnityEvent ficou sem redirecionamento. | Confirme que o alvo é uma subclasse de `WasmBehaviour` e gere a build novamente. |
| Uma proteção restringiu o valor. Por exemplo, `Light.cullingMask` descarta as camadas 13 a 15 e há um limite para a distância das sombras. | Consulte [Limites](limits.md#guards). |

Confira os nomes dos seus eventos nos enums `WasmScripting.Enums.UnityEvents` e `GameEvents` e as suas chamadas nas listas de bindings. Envolva o código exclusivo de mundos em `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### `TrapException` no log

A chamada ultrapassou o limite de processamento ou houve uma interrupção do WASM no módulo. Isso pode acontecer por um acesso fora dos limites da memória, pela execução de uma instrução inalcançável ou por uma exceção que o módulo deixou sem tratamento. Se a interrupção acontecer durante o carregamento ou a criação do comportamento, a máquina virtual é marcada como encerrada por falha e os eventos deixam de rodar. Se acontecer em um evento posterior, a máquina virtual registra a interrupção e continua rodando. Por isso, se `Update` ultrapassar o limite, a falha se repete a cada quadro.

Distribua o trabalho pesado entre vários quadros, evite laços longos sobre jogadores ou objetos da cena e trate as exceções esperadas nos seus manipuladores. Props e avatares têm até 50 ms por chamada e 50 ms de processamento por segundo. Mundos têm até 200 ms por chamada e 200 ms por segundo. Veja [Limites](limits.md#compute-budget).

### `InvalidOperationException` em uma chamada de textura, shader ou física

Uma proteção rejeitou os argumentos. As proteções rejeitam texturas acima de 16384 pixels ou 1 GiB, texturas sem inicialização, propriedades globais de shader sem um dos prefixos `_CCK`, `_AudioTexture` ou `_Udon`, gravidade acima de 1000 e valores não finitos. Use valores dentro das faixas descritas em [Limites](limits.md#guards).

### `OnWorldPermissionsChanged` nunca dispara

O jogador muda uma permissão na interface do CVR e seu script não reage. O nome do método pode estar diferente do enum ou o método pode ser estático ou ter parâmetros. O método pode ser privado, pois a busca usa `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`, mas esse evento não aceita parâmetros. Confirme que a assinatura é exatamente `void OnWorldPermissionsChanged()`.

## Mudanças sem aviso após gerar a build novamente

### O campo público volta ao valor padrão após a build

Um valor que você definiu no Inspector do Unity volta ao padrão depois de uma build do CCK. O campo é `public`, mas usa um tipo incompatível, ou a classe que o contém está sem `[WasmSerialized]`. Use um tipo compatível, conforme a página [Serialização](serialization.md), ou adicione `[WasmSerialized]` à classe se for um tipo personalizado.

### O campo privado volta ao valor inicial a cada carregamento

Um contador ou cache privado que deveria sobreviver ao recarregamento do script volta a zero, pois os campos privados ficam fora da serialização por padrão. Adicione `[WasmSerialized]` ao campo.

### O campo público mantém o valor quando deveria ser reiniciado

Um campo com o estado da interface ou um contador de depuração mantém o valor, pois os campos públicos são serializados por padrão. Adicione `[NonWasmSerialized]` ao campo.

## Rede

### `Networking.SendMessage` falha sem aviso

Você chama `Networking.SendMessage(...)` e nenhum cliente remoto recebe a mensagem. Isso pode acontecer por vários motivos. O pacote de dados pode passar de 8113 bytes ou a fila pode passar de 256 KB. Nos dois casos, `Networking.WillMessageBeDropped(size)` retorna verdadeiro. Você pode ter atingido o limite para picos de envio. Confira com `Networking.NetworkCloggedPercentage()` e reduza o ritmo enquanto o valor estiver alto. Os IDs em `playerIds` podem ser todos de jogadores que saíram ou só do seu jogador. Se você esperava receber a própria mensagem enviada a todos, use `loopback: true`.

Conforme a causa, divida o pacote de dados em partes, envie com menos frequência ou atualize a lista de jogadores. A página [Rede](networking.md) descreve todas as regras de descarte.

### Os manipuladores disparam no cliente errado

Uma lógica que deveria rodar em um só cliente roda em todos ou em nenhum. Todos os clientes executam o mesmo script, e cabe ao seu código decidir quem tem autoridade. Se você usar `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` como condição, o trecho não roda em cliente algum. Na build atual do jogo, `GetInstanceOwner()` é provisório e não retorna um jogador real, então a comparação sempre dá falso.

Faça cada cliente escolher a autoridade pelo mesmo critério. Pegue o jogador com o menor ID de rede em `Player.GetAllPlayers()`. Assim todos chegam ao mesmo resultado. Encerre a função de envio logo no início se esse jogador for diferente de `LocalPlayer.PlayerObject`. No recebimento, aceite o estado apenas desse jogador. Veja em [Rede](networking.md#authority-patterns) a função auxiliar e como tratar entradas e saídas. Em um prop, use `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` como condição, para que a autoridade seja de quem colocou o prop na cena.

## Armazenamento de arquivos

### Chamadas a `FileStorage` lançam exceções ou não têm efeito

Em props e avatares, as funções são implementações vazias e não lançam exceções. Em mundos, elas lançam "File Storage API is currently not permitted." até o jogador aprovar `FileStorageApiAllowed`.

Se o script for de avatar ou prop, mova o armazenamento de arquivos para um script de mundo e deixe esse script decidir qual cliente salva. No script de mundo, chame `WorldPermissions.Request(...)` uma vez em `Start` e faça chamadas a `FileStorage` apenas se `CurrentPermissions.FileStorageApiAllowed` estiver ativo.

### O primeiro salvamento lança `ArgumentNullException`

O jogador autorizou o armazenamento de arquivos, mas gravar um arquivo que ainda não existe lança `ArgumentNullException`. O mesmo ocorre com `ReadFile`, `GetFileSize` e `DeleteFile` quando o nome não corresponde a um arquivo existente. Na build atual do jogo, a busca por um nome sem arquivo retorna vazia se `FileStorageReadRawFiles` também não tiver sido concedida. Solicite `FileStorageReadRawFiles = true` junto com `FileStorageApiAllowed` e verifique `FileExists` antes de ler. O problema não aparece no modo de teste do CCK no editor porque o CCK 4.0.3-Preview.2-WASM traz código de armazenamento mais recente que o da build do jogo. A página [Armazenamento de arquivos](file-storage.md#differences-in-the-current-game-build) lista todas as diferenças.

### Cota excedida

As gravações começam a falhar quando o mundo chega perto da cota. A gravação faria a pasta `LocalStorage` do mundo ultrapassar `FileStorageStorageLimit` em bytes, ou o mundo já tem 1000 arquivos. Exclua arquivos antes de gravar ou solicite uma cota maior chamando `WorldPermissions.Request` novamente com um valor maior de `FileStorageStorageLimit`.

## Redirecionamento de eventos do Unity

### A chamada persistente não chega ao script

O botão do Unity dispara o evento, mas o método não roda dentro do WASM. Confira as causas mais comuns.

| Causa | Como corrigir |
| --- | --- |
| A chamada persistente ainda aponta para o tipo `WasmBehaviour`. Confira o Inspector depois da build. O alvo deve aparecer como `WasmRuntimeBehaviour`. | Gere a build pelo CCK para refazer o redirecionamento. |
| O método do script não é `public`. O código de redirecionamento pressupõe métodos públicos. | Torne o método público. |
| O método tem vários parâmetros. O redirecionamento só funciona com métodos de um argumento ou sem argumentos. | Reúna os argumentos em uma estrutura e passe a estrutura em um único argumento de string ou bytes. |

## Como pedir ajuda

Ao relatar um problema, inclua as versões do CCK e do Unity, as opções que você usou no `CCKWasmProjectDescriptor` e a linha exata do erro. Para falhas durante a build, pegue a linha no Console do Unity. Para falhas em tempo de execução, use o `Player.log`. A seção [Erros de compilação e depuração](errors-and-debugging.md#where-the-log-is) mostra onde encontrar o arquivo. Inclua o menor script que reproduza a falha, de preferência como um diff em relação a um dos [Exemplos](/wasm/examples/).

## Páginas relacionadas

[Permissões](permissions.md) explica a divisão entre os linkers e as verificações de acesso. [Permissões de mundo](world-permissions.md) mostra como solicitar e aprovar permissões. [Redirecionamento de eventos do Unity](unity-events-rewiring.md) explica como as chamadas persistentes são redirecionadas.
