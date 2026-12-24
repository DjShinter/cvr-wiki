---
title: Solução de problemas
description: Diagnóstico e correção das falhas mais comuns na compilação e na execução de scripts WASM no ChilloutVR.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

Os problemas mais comuns em scripts WASM para o ChilloutVR incluem falhas de build (no Unity ou na etapa de publicação do CCK), falhas em tempo de execução no jogo e erros de lógica relacionados a permissões, serialização, rede e armazenamento. O diagnóstico de cada problema parte dos sintomas e indica o que causa a falha e como corrigi-la.

O guia de [Erros de compilação e depuração](errors-and-debugging.md) reúne todos os IDs do validador, explica as causas dos erros do compilador C# no ChilloutVR e indica onde encontrar o log do jogo e quais linhas procurar nele.

## Falhas de build [#build-time]

### Por que a primeira build do CCK fica em "Installing..."? [#first-cck-build-hangs-at-installing]

Na primeira build, a barra de progresso pode exibir "Installing .NET SDK" ou "Installing WASI SDK" por vários minutos. Essa espera é normal, pois o CCK baixa os SDKs do .NET e do WASI, além do próprio módulo WASM, para `ChilloutVR/CVRBuildTools/`, na pasta local de dados de aplicativos. Deixe a primeira build terminar para que as próximas possam reutilizar os arquivos em cache. Se o download de fato travar, exclua as pastas incompletas `local-dotnet/` e `wasi-sdk/` e tente novamente. O método `WasmBuildUtility.EnsureDotnetInstalled` volta a baixar os arquivos.

### Por que aparece `error CS0103` em uma subclasse de WasmBehaviour? [#error-cs0103-inside-a-wasmbehaviour-subclass]

O Console do Unity exibe `The name 'Foo' does not exist in the current context` mesmo quando o tipo já foi importado. A publicação do WASM usa `Microsoft.NET.Sdk` com os assemblies adaptadores do módulo WASM do CCK no lugar da DLL completa `UnityEngine`. Por isso, tipos ausentes dos adaptadores, como `UnityEngine.Application`, causam erro na publicação com dotnet, ainda que a compilação no editor do Unity tenha aceitado o código. Remova a referência ao tipo ou use uma alternativa com binding. A página [APIs não expostas](api/not-exposed.md) lista os recursos indisponíveis.

### Por que a publicação indica que não há um framework compatível (`error NETSDK1005`)? [#error-netsdk1005-no-matching-frameworks]

Se a publicação com dotnet indicar um problema com o framework de destino, a versão instalada do dotnet não corresponde à que o CCK fixa em `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` no CCK atual). Exclua a pasta `local-dotnet` de `CVRBuildTools` para que a build reinstale a versão exigida.

### Por que a build falha com `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

Quando a build do CCK falha com essa exceção, logo acima dela aparece pelo menos uma linha com `error`, geralmente `error CS*`. Além de indicar o código de saída de `dotnet publish`, a mensagem repete todas as linhas da saída, exceto os avisos. A exceção indica que houve erros na compilação do script para WASM. Role para cima no Console do Unity até encontrar as linhas de erro e corrija o código. Entre as causas mais comuns estão uma API sem binding, como descrito acima, um método genérico que requer reflexão e não pode ser resolvido com `IlcDisableReflection=true` e métodos `async void` que retornam `Task` fora do escopo de `Update` ou de um manipulador de eventos.

### Por que o ILC sinaliza o uso de reflexão? [#ilc-complains-about-reflection]

Quando um trecho do código depende de reflexão em tempo de execução, os avisos `IL2026`, `IL3050` ou `IL3002` sobre "Using dynamic code" são tratados como erros, pois o csproj padrão contém `<IlcDisableReflection>true</IlcDisableReflection>`. Prefira eliminar a dependência de reflexão, que quase nunca é necessária para usar os bindings do Unity. Também é possível definir `CCKWasmProjectDescriptor.enableReflection = true`, embora essa opção aumente consideravelmente o tamanho do módulo.

## Erros em tempo de execução no log do CVR [#runtime-errors-visible-in-the-cvr-log]

Sempre que um binding encaminha uma exceção ao script, o host também grava a mensagem `<import> threw <Type>, dispatching to the wasm module to handle.` no log do CVR, onde é possível identificar a importação envolvida, como `Transform_set_position_1`.

### Por que a chamada lança `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`? [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

O script tentou escrever em um objeto fora da hierarquia do próprio conteúdo, como o avatar de outro jogador ou um objeto do mundo acessado a partir de um prop. É possível ler objetos externos, mas a escrita exige uma referência a um descendente da raiz do conteúdo ao qual o script pertence. Se o escopo do alvo for `None`, o objeto faz parte de um asset de prefab. Nesse caso, use uma instância na cena.

### Por que a chamada lança `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`? [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

A chamada só funciona no cliente do proprietário do conteúdo. Para um prop, por exemplo, `Prop.Destroy` só funciona no cliente de quem o colocou na cena. Verifique `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` antes de executar a chamada ou envie uma mensagem pela rede para que o cliente do proprietário a execute.

### Por que todas as chamadas ao Unity lançam exceções em um script de avatar? [#every-unity-call-throws-in-an-avatar-script]

Mesmo que funcione no modo de teste do CCK e em props, um script de avatar lança `WasmAccessDeniedException` com a mensagem "this script runs as None" até em leituras como `transform.position`. Isso ocorre porque o cliente atribui `None` tanto ao escopo de objeto quanto ao contexto de proprietário das raízes dos avatares, e nenhuma máscara de acesso aceita `None`, conforme explicado em [Permissões](permissions.md#layer-2-the-script-context). Nesta build, o script não tem como corrigir esse comportamento. Restrinja a lógica do avatar a chamadas sem verificação de acesso ou transfira essa lógica para um prop ou mundo.

### Por que o script não tem efeito nem registra erros? [#the-script-silently-does-nothing]

Quando uma chamada não produz efeito nem deixa registro no log, as causas mais comuns são as seguintes.

| Causa | O que verificar |
| --- | --- |
| A função é exclusiva de mundos e você a chamou de um prop ou avatar. O linker de props não oferece a função, então a importação recebe uma implementação vazia. | Consulte [Bindings disponíveis](api/bindings-surface.mdx) e [Arquitetura](architecture.md#what-only-the-world-linker-has). |
| A função não tem binding neste cliente. | Procure no jogo a classe que registra os bindings do tipo, como `WasmScripting.Bindings.UnityEngine.TransformLinks`, a classe de compatibilidade `WasmScripting.Bindings.Legacy2022.Legacy2022Links` ou as classes de bindings do CVR, como `PlayerBindings`. |
| A chamada usa uma sobrecarga sem binding para props ou avatares. Na build atual do jogo, isso ocorre com `new Texture2D(...)` e `Graphics.DrawMeshInstanced`, que em props só têm a sobrecarga registrada pelas importações para compatibilidade com o Unity 2022. | O selo do membro na página da [Referência de tipos](api/types/) indica qual sobrecarga funciona. |
| O módulo do CCK declara a API, mas o jogo não registra bindings para ela (`CVR.CVRClone`). | Consulte [APIs não expostas](api/not-exposed.md#in-the-module-but-not-callable). |
| Uma chamada com implementação vazia retornou um objeto. A implementação retorna o identificador interno `0`. Como ele não é nulo, a checagem passa e a próxima chamada falha ou age sobre outro objeto. | Verifique o tipo de conteúdo antes de fazer a chamada, pois o retorno não distingue esse caso. |
| O nome do método de evento difere do nome em `UnityEvents` ou `GameEvents`. | O nome correto é `OnWorldPermissionsChanged`. Se você usou `OnPermissionsResult`, corrija o nome. |
| Uma chamada persistente do UnityEvent ficou sem redirecionamento. | Confirme que o alvo é uma subclasse de `WasmBehaviour` e gere a build novamente. |
| Uma proteção restringiu o valor. Por exemplo, `Light.cullingMask` descarta as camadas 13 a 15 e há um limite para a distância das sombras. | Consulte [Limites](limits.md#guards). |

Em geral, compare os nomes dos eventos do script com os dos enums `WasmScripting.Enums.UnityEvents` e `GameEvents` e confira se as chamadas constam das listas de bindings. Use `#if CVR_SCRIPTING_CONTEXT_WORLD` para delimitar os trechos de código exclusivos de mundos.

### Por que o log registra `TrapException`? [#trapexception-in-the-log]

A mensagem indica que a chamada excedeu o limite de processamento ou que o módulo sofreu uma interrupção do WASM, por exemplo, por acessar uma região fora dos limites da memória, atingir uma instrução inalcançável ou lançar uma exceção sem tratamento. A consequência depende do momento da interrupção. Durante o carregamento ou a criação do comportamento, a máquina virtual entra em estado de falha e deixa de processar eventos. Se a interrupção ocorrer em um evento posterior, ela fica registrada no log e a máquina virtual continua em execução. Por isso, se `Update` exceder o limite, a falha se repete a cada quadro.

Distribua as operações mais custosas entre vários quadros, evite percorrer jogadores ou objetos da cena em laços longos e trate as exceções esperadas nos próprios manipuladores de eventos. Conforme descrito em [Limites](limits.md#compute-budget), props e avatares dispõem de até 50 ms por chamada e 50 ms de processamento por segundo, enquanto mundos dispõem de até 200 ms por chamada e 200 ms por segundo.

### Por que uma chamada relacionada a texturas, shaders ou física lança `InvalidOperationException`? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

Essa exceção indica que uma proteção rejeitou os argumentos da chamada. As proteções impedem o uso de texturas que excedam 16384 pixels ou 1 GiB, texturas ainda não inicializadas, propriedades globais de shader sem os prefixos `_CCK`, `_AudioTexture` ou `_Udon`, valores de gravidade acima de 1000 e valores não finitos. Respeite as faixas indicadas em [Limites](limits.md#guards).

### Por que o evento `OnWorldPermissionsChanged` nunca é disparado? [#onworldpermissionschanged-never-fires]

Se o script não reagir quando o jogador alterar uma permissão na interface do CVR, o nome do método pode não coincidir exatamente com o nome no enum, ou o método pode ser estático ou declarar parâmetros. A busca usa `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`, portanto o método pode ser privado, desde que não receba parâmetros. Confirme que a assinatura é exatamente `void OnWorldPermissionsChanged()`.

## Mudanças de comportamento sem aviso após uma nova build [#runtime-silent-behaviour-changes-after-rebuild]

### Por que um campo público volta ao valor padrão após a build? [#public-field-reset-after-rebuild]

Se um valor definido no Inspector do Unity volta ao padrão depois de uma build do CCK, o campo é `public`, mas tem um tipo incompatível, ou falta o atributo `[WasmSerialized]` na classe que contém o campo. Use um dos tipos compatíveis descritos em [Serialização](serialization.md) ou, se a classe for um tipo personalizado, adicione `[WasmSerialized]` à classe.

### Por que um campo privado volta ao valor inicial a cada carregamento? [#private-field-resets-on-every-load]

Como os campos privados não são serializados por padrão, um contador ou cache privado que deveria manter o valor quando o script é recarregado volta a zero. Adicione `[WasmSerialized]` ao campo para preservar o valor.

### Por que um campo público mantém o valor quando deveria ser reiniciado? [#public-field-unexpectedly-persists]

O inverso ocorre com os campos públicos, que são serializados por padrão. Por isso, um campo que guarda o estado da interface ou um contador de depuração mantém o valor mesmo quando deveria voltar ao estado inicial. Adicione `[NonWasmSerialized]` ao campo.

## Rede [#networking]

### Por que `Networking.SendMessage` falha sem aviso? [#networkingsendmessage-silently-fails]

Se nenhum cliente remoto receber a mensagem após uma chamada a `Networking.SendMessage(...)`, uma causa possível é o tamanho dos dados ou o da fila. Se os dados excederem 8113 bytes ou a fila exceder 256 KB, `Networking.WillMessageBeDropped(size)` retorna verdadeiro. Também é possível que o limite para picos de envio tenha sido atingido. Verifique o valor com `Networking.NetworkCloggedPercentage()` e reduza a frequência de envio enquanto ele estiver alto. Outra possibilidade é que todos os IDs em `playerIds` correspondam a jogadores que já saíram ou que a lista contenha apenas o ID do jogador local. Para que o remetente também receba a mensagem enviada a todos, use `loopback: true`.

Conforme a causa, divida os dados da mensagem em partes, diminua a frequência de envio ou atualize a lista de jogadores. Consulte [Rede](networking.md) para conhecer todas as regras de descarte.

### Por que os manipuladores são executados no cliente errado? [#handlers-fire-on-the-wrong-client]

Um trecho que deveria ser executado em apenas um cliente acaba sendo executado em todos ou em nenhum. Como todos os clientes executam o mesmo script, cabe ao código determinar quem tem autoridade. Usar `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` como condição impede a execução em qualquer cliente, pois na build atual do jogo `GetInstanceOwner()` é provisório e não retorna um jogador real, de modo que a comparação é sempre falsa.

Defina a autoridade no próprio script. Para que todos os clientes cheguem ao mesmo resultado, cada cliente seleciona o jogador com o menor ID de rede da lista retornada por `Player.GetAllPlayers()`. A função deve retornar logo no início se o jogador escolhido não for `LocalPlayer.PlayerObject`. Ao receber mensagens, aceite o estado apenas desse jogador. A página sobre [Rede](networking.md#authority-patterns) traz a função auxiliar e explica como lidar com a entrada e a saída de jogadores. Em um prop, use `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` como condição para atribuir autoridade a quem o colocou na cena.

## Armazenamento de arquivos [#file-storage]

### Por que as chamadas a `FileStorage` lançam exceções ou não têm efeito? [#filestorage-calls-throw-or-do-nothing]

Em props e avatares, as funções só têm implementações vazias, de modo que as chamadas não têm efeito nem lançam exceções. Em mundos, as chamadas lançam uma exceção com a mensagem "File Storage API is currently not permitted." até que o jogador conceda a permissão `FileStorageApiAllowed`.

Transfira a lógica de armazenamento de arquivos do script de avatar ou prop para um script de mundo, que deverá decidir qual cliente grava os arquivos. No script de mundo, chame `WorldPermissions.Request(...)` uma única vez em `Start` e só faça chamadas a `FileStorage` se `CurrentPermissions.FileStorageApiAllowed` estiver ativo.

### Por que o primeiro salvamento lança `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

Mesmo com a autorização do jogador para armazenar arquivos, gravar um arquivo que ainda não existe lança `ArgumentNullException`, assim como chamar `ReadFile`, `GetFileSize` ou `DeleteFile` com um nome que não corresponde a um arquivo existente. Na build atual do jogo, a busca por esse nome não retorna nenhum resultado se o jogador não tiver concedido também a permissão `FileStorageReadRawFiles`. Solicite `FileStorageReadRawFiles = true` junto com `FileStorageApiAllowed` e consulte `FileExists` antes de ler o arquivo. O problema não ocorre no modo de teste do CCK no editor porque o CCK 4.0.3-Preview.2-WASM inclui uma versão do código de armazenamento mais recente que a da build do jogo. A página de [Armazenamento de arquivos](file-storage.md#differences-in-the-current-game-build) descreve todas as diferenças.

### Por que as gravações falham quando o mundo se aproxima da cota? [#quota-exceeded]

Uma gravação pode falhar quando o mundo se aproxima da cota, seja porque o total de bytes na pasta `LocalStorage` ultrapassaria `FileStorageStorageLimit` com a gravação, seja porque o mundo já tem 1000 arquivos. Exclua arquivos antes de gravar ou solicite uma cota maior com uma nova chamada a `WorldPermissions.Request`, indicando um valor maior de `FileStorageStorageLimit`.

## Redirecionamento de eventos do Unity [#unityevent-rewiring]

### Por que a chamada persistente não chega ao script? [#persistent-call-doesnt-reach-the-script]

Quando o botão do Unity dispara o evento, mas o módulo WASM não executa o método, verifique as causas mais comuns na tabela.

| Causa | Como corrigir |
| --- | --- |
| A chamada persistente ainda aponta para o tipo `WasmBehaviour`. Confira o Inspector depois da build. O alvo deve aparecer como `WasmRuntimeBehaviour`. | Gere a build pelo CCK para refazer o redirecionamento. |
| O método do script não é `public`. O código de redirecionamento pressupõe métodos públicos. | Torne o método público. |
| O método tem vários parâmetros. O redirecionamento só funciona com métodos de um argumento ou sem argumentos. | Reúna os argumentos em uma estrutura e passe a estrutura em um único argumento de string ou bytes. |

## Informações para o suporte [#asking-for-help]

Ao relatar um problema, informe as versões do CCK e do Unity, as opções selecionadas em `CCKWasmProjectDescriptor` e a linha exata do erro. Em caso de falha na build, copie a linha do Console do Unity. Em caso de falha em tempo de execução, copie a linha do `Player.log`, cuja localização está indicada em [Erros de compilação e depuração](errors-and-debugging.md#where-the-log-is). Um script mínimo que reproduza a falha facilita o diagnóstico, de preferência na forma de um diff em relação a um dos [exemplos](/wasm/examples/).

## Tópicos relacionados [#related]

A página [Permissões](permissions.md) descreve o que cada linker oferece e como o jogo verifica o acesso, enquanto [Permissões de mundo](world-permissions.md) detalha o fluxo de solicitação e aprovação. A página [Redirecionamento de eventos do Unity](unity-events-rewiring.md) explica como o CCK redireciona as chamadas persistentes.
