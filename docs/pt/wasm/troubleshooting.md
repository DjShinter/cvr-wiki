---
title: Solução de problemas
description: "Quando um script não funciona: como identificar e corrigir os problemas de build e de execução mais comuns dos scripts WASM para o CVR."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

Esta página reúne falhas comuns na criação de scripts WASM para o CVR, com os sintomas, as causas e as correções de cada uma. Os problemas estão agrupados conforme o momento em que aparecem: durante a build no Unity, em tempo de execução com ou sem erros no log, e no uso de permissões, armazenamento, rede e UnityEvents.

A página de [Erros de compilação e depuração](errors-and-debugging.md) reúne todos os IDs do validador, explica as causas dos erros do compilador C# no ChilloutVR e indica onde encontrar o log do jogo e quais linhas procurar.

## Problemas durante a build [#build-time]

### Por que a primeira build do CCK fica em "Installing..."? [#first-cck-build-hangs-at-installing]

Na primeira build, a barra de progresso permanece em "Installing .NET SDK" ou "Installing WASI SDK" por mais de alguns minutos. É normal haver uma espera, pois o CCK baixa os SDKs do .NET e do WASI e o módulo WASM do CCK para `ChilloutVR/CVRBuildTools/`, na pasta local de dados de aplicativos. Aguarde a conclusão da primeira build para que as próximas reutilizem os arquivos baixados. Se o download realmente travar, exclua a pasta incompleta `local-dotnet` ou `wasi-sdk` e gere a build novamente. A próxima build repetirá o download.

### Por que aparece `error CS0103` mesmo com o tipo importado? [#error-cs0103-for-a-type-that-is-clearly-imported]

O Console do Unity exibe `The name 'Foo' does not exist in the current context`, embora a compilação do Unity tenha aceitado o script. O CCK compila os scripts uma segunda vez com o módulo WASM do CCK, que contém apenas os recursos do Unity disponíveis para scripts. Por isso, tipos ausentes do módulo, como `UnityEngine.Application`, provocam erros nessa etapa. Remova a referência ou use uma alternativa disponível. A página de [APIs não expostas](api/not-exposed.md) lista o que falta.

### Por que ocorre `error CS0104`: 'Object' is an ambiguous reference? [#error-cs0104-object-is-an-ambiguous-reference]

Na compilação, o CCK acrescenta `using System;` e alguns outros namespaces a cada script, de modo que o nome isolado `Object` pode se referir a `System.Object` ou a `UnityEngine.Object`. Escreva o nome completo `UnityEngine.Object`.

### Por que ocorre `error NETSDK1005`: No matching frameworks? [#error-netsdk1005-no-matching-frameworks]

O SDK do .NET instalado não corresponde à versão fixada pelo CCK (`10.0.100-preview.5.25277.114` no CCK atual). Exclua a pasta `local-dotnet` dentro de `CVRBuildTools` e deixe a build reinstalar a versão exata.

### Por que a build falha com `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

Quando a build do CCK falha com essa exceção, logo acima aparece uma ou mais linhas com `error`, geralmente `error CS`. A mensagem da exceção também informa o código de saída de `dotnet publish` e repete todas as linhas da saída que não sejam avisos. Role o Console do Unity para cima até encontrar as linhas de erro e corrija os problemas apontados. As causas mais frequentes são o uso de um membro indisponível para scripts, código que requer reflexão quando ela está desativada (a configuração padrão) e a ausência de `partial` em um `WasmBehaviour` (`CS0260`).

### Por que aparecem erros ou avisos de reflexão? [#reflection-warnings-or-errors]

As mensagens `IL2026`, `IL3050` ou `IL3002` indicam o uso de reflexão ou contêm o texto "Using dynamic code". Algum trecho do código precisa de reflexão em tempo de execução, que a build desativa por padrão. Prefira eliminar a dependência de reflexão, pois scripts quase nunca precisam dela. Outra opção é ativar `enableReflection` no `CCKWasmProjectDescriptor`, mas isso aumenta bastante o tamanho do módulo.

## Erros no log em tempo de execução [#runtime-an-error-in-the-log]

Quando o jogo recusa uma chamada, o log identifica a chamada e o tipo da exceção, e o script recebe a exceção com a mesma mensagem (consulte [Exceções no script](errors-and-debugging.md#exceptions-in-your-script)).

### Por que um `catch` de um tipo específico de exceção nunca é executado ou não compila? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

Em uma build Release (configuração padrão para Build & Test e envios), toda exceção que o jogo lança no script chega como `WasmScripting.WasmRemoteException`, independentemente do tipo indicado no log. Em uma build Debug (modo de teste do CCK ou opção Enable Debugging no `CCKWasmProjectDescriptor`), cada exceção é encapsulada antes de chegar ao `catch`. Também não é possível usar os nomes dos tipos: `WasmRemoteException` não existe na cópia do CCK que o Unity usa para compilar os scripts, e `catch (WasmAccessDeniedException)` faz a build do CCK falhar com `CS0246`. Capture `Exception` e leia `e.GetBaseException().Message` (consulte [Exceções no script](errors-and-debugging.md#exceptions-in-your-script)).

### Por que aparece `requires Self scope, the target object is ExternalContent.`? [#requires-self-scope-the-target-object-is-externalcontent]

O script tentou escrever em um objeto de outro conteúdo, como o avatar de outro jogador ou um objeto do mundo a partir de um prop. É possível ler objetos de outros conteúdos, mas a escrita exige um objeto que pertença ao mesmo mundo, prop ou avatar que o script. Se o escopo indicado para o alvo for `None`, o objeto é um asset de prefab. Nesse caso, use uma instância na cena.

### Por que aparece `requires Self owner context, this script runs as Other.`? [#requires-self-owner-context-this-script-runs-as-other]

A chamada só funciona no cliente do proprietário do conteúdo. No caso de um prop, esse é o cliente de quem o colocou na cena. Um exemplo é `Prop.Destroy`. Verifique `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` antes da chamada ou envie uma mensagem pela rede para que o cliente de quem colocou o prop na cena a execute.

### Por que todas as chamadas ao Unity lançam exceções em um script de avatar? [#every-unity-call-throws-in-an-avatar-script]

Um script de avatar lança exceções com a mensagem "this script runs as None" até em acessos de leitura como `transform.position`, embora o mesmo script funcione no modo de teste do CCK e em props. A build atual do jogo não atribui um proprietário aos scripts de avatar. Assim, toda chamada sujeita à verificação de acesso é recusada, e não há como corrigir isso pelo script (consulte [Permissões](permissions.md#avatar-scripts)). Restrinja a lógica do avatar a chamadas que funcionam nesse contexto (os métodos de consulta do CVR, `Networking`, `Debug.Log`) ou transfira essa lógica para um prop ou mundo.

### Por que o log registra `TrapException`? [#trapexception-in-the-log]

O jogo interrompeu uma chamada porque ela excedeu o limite de processamento ou porque ocorreu um erro fatal no script. Se a interrupção ocorrer durante a criação dos comportamentos do conteúdo, o jogo marca os scripts desse conteúdo como falhos e deixa de executá-los. Se o limite for excedido no meio da execução do código em um evento posterior, a interrupção também é definitiva. O jogo continua tentando fazer chamadas, mas todas as chamadas seguintes aos scripts daquele conteúdo falham imediatamente. Com isso, o log registra uma `TrapException` a cada quadro e nenhum desses scripts funciona até que o conteúdo seja carregado novamente. Uma exceção que sai de `OnWorldPermissionsChanged` sem tratamento também registra uma `TrapException`, mas nesse caso os scripts continuam funcionando.

Distribua as operações mais custosas entre vários quadros e evite laços longos que percorrem jogadores ou objetos da cena. Props e avatares dispõem de no máximo 50 ms por chamada e cerca de 50 ms de processamento por segundo. Mundos dispõem de 200 ms por chamada e cerca de 200 ms por segundo (consulte [Limites](limits.md#compute-budget)).

### Por que uma chamada relacionada a texturas, shaders ou física lança uma exceção? [#an-exception-from-a-texture-shader-or-physics-call]

Uma proteção rejeitou os argumentos da chamada. As proteções rejeitam texturas com mais de 16384 pixels por lado ou mais de 1 GiB, texturas não inicializadas, propriedades globais de shader sem um dos prefixos `_CCK`, `_AudioTexture` ou `_Udon`, valores de gravidade acima de 1000 e valores numéricos não finitos. Respeite as faixas indicadas em [Limites](limits.md#guards).

### Por que o erro de um script interrompe o `Update` dos demais? [#one-scripts-error-stops-other-scripts-update]

Cada comportamento habilitado de um conteúdo recebe `Update` (e os demais eventos por quadro) em uma única sequência de chamadas, em uma ordem que o script não pode controlar (`[DefaultExecutionOrder]` não tem efeito, consulte [Ordem de execução](events.md#execution-order)). Uma exceção que sai do `Update` de um comportamento sem tratamento interrompe essa sequência no quadro atual, de modo que os comportamentos que ainda aguardavam a chamada também deixam de receber seu `Update`. O log registra a exceção a cada quadro. Corrija a exceção ou capture-a dentro do `Update` que falhou.

## Problemas em tempo de execução sem registro no log [#runtime-nothing-in-the-log]

### Por que o script não tem efeito nem registra erros? [#the-script-silently-does-nothing]

Uma chamada não produz efeito e o log não registra nada. Estas são as causas mais comuns.

| Causa | O que verificar |
| --- | --- |
| A chamada é exclusiva de mundos e o script está em um prop ou avatar, onde ela compila, mas não produz efeito. | Confira o selo do membro na página da [Referência de tipos](api/types/) ou consulte os [Bindings disponíveis](api/bindings-surface.mdx). |
| O módulo do CCK contém a API, mas ela não tem efeito no jogo (`CVR.CVRClone`). | Consulte [APIs não expostas](api/not-exposed.md#in-the-module-but-not-callable). |
| Uma chamada exclusiva de mundos retornou um objeto. O valor retornado é diferente de `null`, por isso a verificação de nulidade passa, mas a próxima chamada sobre o objeto falha ou afeta um objeto sem relação com a chamada. | Verifique o tipo de conteúdo antes da chamada, pois o resultado não permite identificar esse caso. |
| O nome de um método de evento está incorreto e o jogo nunca o chama. | Compare o nome com os da página de [Eventos](events.md). O evento de permissões é `OnWorldPermissionsChanged`. Os comentários do próprio CCK ainda mencionam o nome antigo, `OnPermissionsResult`, que nunca é chamado. |
| Falta `[ExternallyVisible]` no método alvo de um UnityEvent. | Consulte [Por que as chamadas de UnityEvent não chegam ao script?](#unityevent-calls-do-not-reach-the-script). |
| Uma proteção restringiu o valor. Por exemplo, `Light.cullingMask` descarta as camadas 13 a 15 e a distância das sombras é limitada. | Consulte [Limites](limits.md#guards). |
| O código é executado em uma cópia na qual a verificação do proprietário provoca um retorno antecipado. | Registre `WasmUtils.GetOwnerContext()` no log de cada cliente. |

Delimite o código exclusivo de mundos com `#if CVR_SCRIPTING_CONTEXT_WORLD`, para que a build de um prop ou avatar exclua essas chamadas sem efeito.

### Por que um prop deixa de responder após a saída de quem o colocou na cena? [#a-prop-stops-responding-after-its-spawner-leaves]

O proprietário do prop é fixado no momento em que cada cópia é carregada. Se o prop continuar na cena após a saída de quem o colocou, todas as cópias restantes serão executadas como `Other`. Assim, o código condicionado a `Self` deixa de ser executado em todos os clientes, e `Prop.GetCurrentProp().GetSpawner()` é igual a `null` na comparação. Trate o evento `OnPlayerLeft` para identificar a saída de quem colocou o prop na cena e congele o prop, conforme o exemplo em [Guia de criação de scripts para props](prop-scripting.md#when-the-spawner-leaves).

## Serialização após uma nova build [#serialization-after-a-rebuild]

### Por que um campo público volta ao valor padrão após a build? [#public-field-reset-after-rebuild]

Um valor definido no Inspector do Unity volta ao padrão após uma build do CCK. O campo é `public`, mas tem um tipo incompatível, ou é de uma classe ou estrutura personalizada que contém algum campo incompatível (basta um campo privado sem `[SerializeField]`, uma propriedade automática ou um campo de tipo incompatível para o tipo inteiro ser ignorado). Use um tipo compatível, marque o tipo personalizado com `[Serializable]` e `partial` e corrija seus campos (consulte [Serialização](serialization.md#your-own-classes-and-structs)).

### Por que um campo privado perde o valor definido no Inspector? [#private-field-loses-its-inspector-value]

No jogo, um campo privado começa com o valor padrão em vez do valor definido no Inspector. Adicione `[SerializeField]`, como no Unity, para exibir o campo no Inspector e incluir seu valor na build. O atributo `[WasmSerialized]` sozinho não exibe o campo no Inspector. Ele apenas inclui o valor que o campo contém no editor no momento da build. Nenhum dos dois atributos salva as alterações de valor feitas pelo script em tempo de execução. O campo volta ao valor da build sempre que o conteúdo é carregado. Por isso, guarde os dados que precisam persistir entre visitas no [Armazenamento de arquivos](file-storage.md).

### Por que um campo público mantém um valor inesperadamente? [#public-field-unexpectedly-keeps-a-value]

Um campo público destinado a guardar o estado em tempo de execução conserva o valor que tinha no editor, pois campos públicos são serializados por padrão. Adicione `[NonWasmSerialized]` ao campo.

## Permissões de mundo [#world-permissions]

### Por que a solicitação de permissões nunca aparece? [#the-permission-prompt-never-appears]

O jogo exibe no máximo uma solicitação por carregamento do mundo e não exibe nenhuma quando o pedido coincide com as escolhas que o jogador já salvou para esse mundo. Confira estes pontos em ordem:

1. O script precisa ser um script de mundo. Em um prop ou avatar, `WorldPermissions.Request` não tem efeito.
2. A solicitação deve ocorrer em `Start` ou depois. O jogo pode descartar uma solicitação feita em `Awake` ou na chamada a `OnWorldPermissionsChanged` que o mundo recebe durante o carregamento.
3. Nenhum outro pedido deve ter sido feito antes na mesma visita. Só conta a primeira solicitação que abre a página de permissões.
4. O jogador ainda não deve ter respondido com as mesmas opções solicitadas. Exclua `WasmPermissions.json` da pasta de dados do mundo para testar a solicitação novamente (consulte a localização em [Permissões de mundo](world-permissions.md#testing)).
5. A chamada a `Request` não pode ter lançado uma exceção. Um domínio em `HttpAllowedDomains` que não começa com `https://` provoca a exceção `only https protocol is allowed in http api`.

### Por que a solicitação aparece em todas as visitas? [#the-prompt-appears-on-every-visit]

A resposta salva pelo jogador difere do pedido do script, por isso o jogo volta a solicitar permissões a cada visita. O jogador pode ter desativado uma opção, ou o valor de `FileStorageStorageLimit` pode não corresponder a um dos incrementos do controle deslizante, de modo que o valor salvo nunca coincide com o pedido. Solicite um valor disponível no controle, como 64 KB, 1 MB ou 4 MB, e consulte [Permissões de mundo](world-permissions.md#asking) para solicitar permissões uma única vez.

### Por que `OnWorldPermissionsChanged` nunca é disparado? [#onworldpermissionschanged-never-fires]

O nome do método está incorreto (o nome certo é `OnWorldPermissionsChanged`), ou o script está em um prop ou na cópia do avatar de outro jogador, onde o evento não é disparado (a cópia local de quem usa o avatar recebe o evento do mundo, consulte [Permissões de mundo](world-permissions.md#props-and-avatars)). O método também não é executado quando o jogador pressiona Ignore na solicitação. Tanto `void OnWorldPermissionsChanged()` quanto `void OnWorldPermissionsChanged(WorldPermissions granted)` funcionam, com acesso privado ou público. O método é executado uma vez durante o carregamento do mundo, mesmo sem nenhuma solicitação. Declare o método sem parâmetros ou com exatamente um parâmetro `WorldPermissions`. Com qualquer outro tipo de parâmetro, a build ainda é bem-sucedida, mas a chamada falha com uma conversão de tipo inválida sempre que o evento é disparado.

### Por que `Player.GetUserId()` retorna `00000000-0000-0000-0000-000000000000`? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

O jogador não concedeu a permissão User Identity para esse mundo ou a consulta ocorreu dentro da chamada a `OnWorldPermissionsChanged` que ocorre logo após o jogador pressionar Apply. Nessa chamada, o retorno ainda corresponde à escolha anterior. Consulte o valor no quadro seguinte.

## Armazenamento de arquivos [#file-storage]

### Por que as chamadas a `FileStorage` lançam exceções ou não têm efeito? [#filestorage-calls-throw-or-do-nothing]

Em um prop ou avatar, as chamadas não têm efeito e retornam valores vazios, sem gerar erros. Em um mundo, lançam uma exceção com a mensagem "File Storage API is currently not permitted." até que o jogador conceda a permissão File Storage.

Transfira o armazenamento para um script de mundo e deixe que ele determine qual cliente salva os dados. No script de mundo, chame `WorldPermissions.Request(...)` em `Start` e só use `FileStorage` depois que `OnWorldPermissionsChanged` indicar a permissão `FileStorageApiAllowed`.

### Por que o primeiro salvamento lança `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

Mesmo com a permissão File Storage concedida pelo jogador, gravar um arquivo que ainda não existe lança `ArgumentNullException`, assim como chamar `ReadFile`, `GetFileSize` e `DeleteFile` com um nome inexistente. Na build atual do jogo, isso ocorre se o jogador não tiver concedido também a permissão Read User Files (`FileStorageReadRawFiles`). Solicite as duas permissões e chame `FileExists` antes de ler. O problema não aparece no modo de teste do CCK no editor, pois o CCK 4.0.3-Preview.2-WASM inclui código de armazenamento mais recente que o do jogo. A página de [Armazenamento de arquivos](file-storage.md#differences-in-the-current-game-build) lista todas as diferenças.

### Por que os salvamentos deixam de funcionar depois de algum tempo? [#saves-stop-working-after-a-while]

Uma gravação lança uma exceção com a mensagem "The directory size limit was reach..." ou "The max file limit was reached...". O tamanho total dos arquivos salvos do mundo, de seus cabeçalhos e do arquivo de índice do próprio jogo ultrapassaria a cota escolhida pelo jogador, ou o mundo já tem 1000 arquivos. Sobrescreva os arquivos que não são mais necessários com menos dados e reutilize os nomes em vez de criar arquivos novos (a sobrescrita conta apenas a diferença de tamanho, e `DeleteFile` não consegue remover um arquivo salvo na build atual do jogo). Mantenha os dados compactos ou solicite uma cota maior com `WorldPermissions.Request`. O jogador também pode ter reduzido a cota na página Permissions do mundo.

### Por que um arquivo salvo não é encontrado novamente? [#a-saved-file-cannot-be-found-again]

O nome contém caracteres fora do conjunto ASCII, que a build atual do jogo salva, mas não consegue localizar depois. Outra possibilidade é que dois nomes difiram apenas em caracteres que o Windows não permite em nomes de arquivos (como `/`). Esses caracteres são removidos e os dois nomes acabam correspondendo ao mesmo arquivo. Use nomes curtos e apenas caracteres ASCII.

## Rede [#networking]

### Por que `Networking.SendMessage` falha sem aviso? [#networkingsendmessage-silently-fails]

O script envia uma mensagem e nenhum outro cliente a recebe. Os dados da mensagem podem ter mais de 8113 bytes, ou a fila pode ter mais de 256 KB. Em ambos os casos, `Networking.WillMessageBeDropped(size)` retorna verdadeiro (meça o tamanho com `BufferWriter.Position`, pois `Length` não serve para essa medição). As mensagens podem estar na fila porque o limite para picos de envio foi atingido, o que é indicado por `Networking.NetworkCloggedPercentage()`. Todos os IDs em `playerIds` podem pertencer a jogadores que já saíram ou apenas ao próprio remetente. Para que o remetente também receba a mensagem, é necessário usar `loopback: true`. Também é possível que a cópia do conteúdo no cliente receptor ainda não estivesse carregada quando a mensagem chegou.

Conforme a causa, divida os dados da mensagem em partes, reduza a frequência de envio, atualize a lista de jogadores ou faça as cópias carregadas posteriormente solicitarem o estado. A página sobre [Rede](networking.md) reúne todas as regras.

### Por que as mensagens de um avatar nunca chegam ao destino? [#messages-from-an-avatar-never-arrive]

Na build atual do jogo, a cópia do avatar de quem o usa não consegue trocar mensagens com as outras cópias, pois recebe um endereço de rede diferente. Coloque a lógica de rede em um prop que o avatar coloca na cena. A página sobre [Rede](networking.md#avatar-scripts) explica a causa.

### Por que os manipuladores são executados no cliente errado? [#handlers-run-on-the-wrong-client]

Um trecho de código destinado a um único cliente é executado em todos os clientes ou em nenhum. Todos executam o mesmo script, e cabe ao código definir quem tem autoridade. Se o código usar a condição `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, ele nunca será executado. Na build atual do jogo, `GetInstanceOwner()` retorna um objeto que não representa um jogador real, de modo que a comparação é falsa em todos os clientes.

Defina a autoridade no próprio script. Cada cliente seleciona o jogador com o menor ID de rede entre os retornados por `Player.GetAllPlayers()`, o que produz o mesmo resultado em todos os clientes, e retorna logo no início se esse jogador for diferente de `LocalPlayer.PlayerObject`. Ao receber mensagens, aceite o estado apenas desse jogador. A página sobre [Rede](networking.md#authority-patterns) contém a função auxiliar e mostra como lidar com a entrada e a saída de jogadores. Em um prop, use a condição `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` para atribuir autoridade a quem o colocou na cena.

## UnityEvents [#unityevents]

### Por que as chamadas de UnityEvent não chegam ao script? [#unityevent-calls-do-not-reach-the-script]

Um botão dispara o evento, mas o método do script não é executado. Verifique as causas mais comuns:

| Causa | Como corrigir |
| --- | --- |
| Falta `[ExternallyVisible]` no método. | Adicione o atributo. Sem ele, a build ainda redireciona a chamada, mas o script nunca encontra o método. |
| O método não é `public`. | Torne o método público. |
| O método recebe mais de um parâmetro. Chamadas persistentes passam zero ou um argumento. | Receba um argumento do tipo `int`, `float`, `string`, `bool` ou `Object`, ou nenhum argumento. |
| A chamada não foi redirecionada durante a build. | Gere a build novamente pelo CCK e procure o alvo nas linhas com `[RewireUnityEvents]` no Console. |

A página de [Redirecionamento de eventos do Unity](unity-events-rewiring.md) explica como funciona o redirecionamento e o significado das linhas do Console.

## Informações para o suporte [#asking-for-help]

Ao relatar um problema, informe as versões do CCK e do Unity, as opções alteradas em `CCKWasmProjectDescriptor` e a linha exata do erro no Console do Unity (para problemas de build) ou no `Player.log` (para problemas em tempo de execução, consulte a localização do arquivo em [Erros de compilação e depuração](errors-and-debugging.md#where-the-log-is)). Um script mínimo que reproduza o problema facilita muito o diagnóstico, de preferência com uma comparação com um dos [Exemplos](/wasm/examples/).

## Tópicos relacionados [#related]

A página de [Permissões](permissions.md) explica o que um script pode acessar, [Permissões de mundo](world-permissions.md) descreve a solicitação e as respostas possíveis, [Armazenamento de arquivos](file-storage.md) aborda as particularidades do armazenamento e [Redirecionamento de eventos do Unity](unity-events-rewiring.md) explica como as chamadas persistentes chegam a um script.
