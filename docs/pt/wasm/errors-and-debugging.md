---
title: Erros de compilação e depuração
description: Veja como investigar erros em scripts WASM do ChilloutVR, dos IDs do validador a falhas de build no Unity e mensagens no log do jogo.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Um script WASM pode falhar em três lugares. O validador da cvr.wiki mostra os IDs do compilador C# (`CS` e `WASM`) e os do ChilloutVR (`CVR`). O Console do Unity mostra o que deu errado quando o CCK tentou compilar o módulo, e o `Player.log` do jogo registra o que acontece em tempo de execução. Corrija primeiro todos os erros do validador e depois procure falhas de build no Console do Unity. Se o script compilar e mesmo assim não funcionar, pegue o `Player.log` antes de reiniciar o jogo.

## De onde vêm os erros

Até chegar ao jogo, o script passa por três verificações. Cada uma aponta problemas em um lugar diferente.

| Etapa | Onde aparece | IDs ou marcadores | O que detecta |
| --- | --- | --- | --- |
| 1. Validador | [Validador de scripts](validator.mdx), `POST https://cvr.wiki/api/validate` ou a ferramenta MCP `validate_script` | `CS####`, `WASM####` (origem `roslyn`) e `CVR####` (origem `cvr`) | Erros de C# encontrados ao compilar com o módulo WASM 0.0.86 do CCK e seu gerador de código-fonte, além de violações das regras do ChilloutVR, como APIs sem binding, chamadas exclusivas de mundos em props e avatares, componentes removidos e ausência de `partial` ou `[ExternallyVisible]`. |
| 2. Build do CCK no Unity | Console do Unity, seguido da caixa de diálogo "Script Compilation Failed" | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Os mesmos erros de compilação, agora em todos os scripts coletados para a build, além de problemas no download e na instalação do conjunto de ferramentas de compilação. |
| 3. Execução no jogo | `Player.log` na pasta de dados do jogo | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` e outros | Falhas nas verificações de acesso e de proteção, estouros do limite de processamento, módulos ausentes, permissões do mundo, falhas de rede e as mensagens que você registra com `Debug.Log`. |

Siga essa ordem. Um script que falha na validação também falha na build do CCK. Mesmo que a build passe, o script ainda pode não fazer nada em tempo de execução. Quando as duas primeiras etapas passam, é no log do jogo que você precisa procurar.

## Verificações do ChilloutVR (IDs CVR)

O validador emite esses IDs com `source: "cvr"`, e cada ID tem um significado fixo. No modo automático, cada verificação usa a primeira severidade indicada. Quando você seleciona um tipo de conteúdo (`world`, `prop` ou `avatar`), as verificações de tipo de conteúdo (`CVR0101` a `CVR0104`) passam a usar a segunda.

| ID | Severidade | Significado | Como corrigir |
| --- | --- | --- | --- |
| `CVR0001` | Erro | Um delimitador `{` `(` `[` ficou sem par, ou uma string, string interpolada, literal de caractere ou comentário de bloco ficou sem fechamento. | Feche o delimitador ou o literal indicado na mensagem. Os erros seguintes muitas vezes somem junto. |
| `CVR0002` | Erro | Um `using` para um namespace que a sandbox não oferece, como `System.IO`, `System.Net` ou `System.Runtime.InteropServices`. | Remova o `using` e o código que depende dele. Veja as alternativas em [APIs não expostas](api/not-exposed.md). |
| `CVR0003` | Erro | Um tipo que a sandbox não oferece, como `UnityEngine.Application` ou `System.IO.File`. | Use uma alternativa com binding. Em um mundo, por exemplo, use `FileStorage` no lugar de `File`. |
| `CVR0004` | Erro | O módulo não pode carregar bibliotecas nativas com `[DllImport]`. | Remova esse atributo. O módulo não tem suporte a interoperabilidade nativa. |
| `CVR0005` | Aviso | Uso de reflexão por meio de `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` ou `dynamic`. A build padrão define `IlcDisableReflection`. | Use um `switch` ou uma tabela de delegates. Se precisar de reflexão, ative `enableReflection` no `CCKWasmProjectDescriptor` e conte com um módulo maior. |
| `CVR0006` | Erro | Uma classe herda de `MonoBehaviour`. | Faça a classe herdar de `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Aviso | Nenhuma classe do arquivo herda de `WasmBehaviour`, então a etapa de coleta da build não encontra nada para executar. | Isso é normal em um arquivo auxiliar. Nos outros casos, faça a classe do script herdar de `WasmBehaviour`. |
| `CVR0008` | Aviso | Uma classe `WasmBehaviour` ou um tipo com `[WasmSerialized]` não tem o modificador `partial`. | Declare a classe como `public partial class`. No caso de `WasmBehaviour`, a compilação também falha com `CS0260`. |
| `CVR0009` | Aviso | Um evento do Unity que o WASM nunca dispara, como `OnGUI` ou `OnApplicationQuit`. Em `WasmBehaviour`, ele tem uma implementação vazia. | Mova a lógica para um evento que o WASM dispara. Veja [Eventos](events.md). |
| `CVR0010` | Informação | Lista os eventos do Unity que o script implementa. | Confira se todos os eventos esperados aparecem. Se houver erro de digitação no nome de um evento, ele fica fora da lista. |
| `CVR0011` | Informação | Lista os eventos do jogo que o script implementa. | Vale a mesma orientação de `CVR0010`. |
| `CVR0012` | Erro | Uma chamada a um membro de um tipo da API do CVR que não existe nas implementações vazias do CCK. A mensagem lista os métodos disponíveis e indica o mais parecido. | Use um dos métodos da lista. Não invente métodos auxiliares. |
| `CVR0013` | Aviso | Um membro de um tipo do Unity com binding que a classe responsável pelos bindings do jogo não expõe. A mensagem indica o membro mais parecido. | Corrija o nome ou escolha um membro com binding em [Bindings disponíveis](api/bindings-surface.mdx). |
| `CVR0014` | Aviso | Uma variável local cujo tipo não tem binding, não consta no CCK e não está declarado no script. | Adicione o `using` que falta ou verifique o tipo com todos os scripts juntos (veja `CS0246` abaixo). |
| `CVR0015` | Aviso | O mesmo problema, mas em um campo. | Vale a mesma orientação de `CVR0014`. |
| `CVR0016` | Informação | Um campo privado sem `[WasmSerialized]`. O valor desse campo se perde na serialização. | Adicione `[WasmSerialized]` se precisar manter o valor. Caso contrário, ignore a mensagem. Veja [Serialização](serialization.md). |
| `CVR0017` | Aviso | Um tipo de interface sem classe própria para registrar bindings, como `UnityEngine.UI.Button` ou `TMP_InputField`. | Conecte a interface ao script com UnityEvents persistentes no Inspector e evite chamar os métodos do componente pelo script. |
| `CVR0018` | Informação | Um método público, não estático, com retorno `void` e no máximo um argumento, que não é um evento. Se um UnityEvent chamar esse método, ele precisa de `[ExternallyVisible]`. | Adicione `[ExternallyVisible]` a cada método chamado por um botão, um Toggle ou um `CVRInteractable`. |
| `CVR0019` | Aviso | Um método com `[ExternallyVisible]` que não é público. | Declare o método como `public`. |
| `CVR0020` | Aviso | Um método com `[ExternallyVisible]` que recebe mais de um argumento. Chamadas persistentes passam no máximo um. | Receba um único argumento do tipo `int`, `float`, `string`, `bool` ou `Object`. |
| `CVR0021` | Aviso | Um método citado em `TriggerScriptEvent("Name")` ou `SendCustomEvent("Name")` não tem `[ExternallyVisible]`, então a chamada por nome não encontra o método. | Adicione `[ExternallyVisible]`. |
| `CVR0101` | Aviso, erro | Uma API exclusiva de mundos usada em um prop ou avatar. Ela carrega, mas a chamada fica sem efeito e retorna os valores padrão. | Coloque a chamada dentro de um bloco `#if CVR_SCRIPTING_CONTEXT_WORLD` ou mova a lógica para um mundo. |
| `CVR0102` | Aviso, erro | Um tipo de componente que é removido desse tipo de conteúdo, por isso `GetComponent` nunca encontra uma instância. | Use um componente da lista de permissões do tipo de conteúdo. |
| `CVR0103` | Informação, erro | Uma API que lança uma exceção nesse tipo de conteúdo. Na build atual do jogo, isso acontece com todo membro que faz uma verificação de acesso em um script de avatar. | Evite a chamada nesse tipo de conteúdo. Veja [Permissões](permissions.md). |
| `CVR0104` | Informação, aviso | Um componente que só é mantido no seu próprio avatar. | Conte com a ausência dele nas cópias que os outros jogadores veem. |
| `CVR0105` | Informação, aviso | Um membro do qual apenas algumas sobrecargas têm binding para props e avatares. Nenhum membro tem essa diferença na build atual do jogo, então você não deve ver esse diagnóstico hoje. | Use a sobrecarga indicada na página do tipo ou mova a chamada para um script de mundo. |

O campo `success` da resposta fica falso assim que qualquer uma das duas origens retorna um diagnóstico com severidade de erro. As verificações do CVR leem um arquivo por vez. Se um tipo estiver declarado em outro script seu, ele gera `CVR0014` ou `CVR0015` a menos que você envie todos os arquivos juntos em `files`.

## Erros do compilador C#

Os diagnósticos de `roslyn` vêm da compilação do script com o módulo WASM do CCK. São os mesmos erros que o Unity mostra durante a build do CCK. A tabela reúne erros que criadores encontram com frequência, com as mensagens reais do validador e as causas no ChilloutVR.

| ID | Mensagem (abreviada) | Causa no ChilloutVR | Como corrigir |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | O gerador de código-fonte do CCK acrescenta uma segunda declaração `partial` a cada `WasmBehaviour` para serializar dados e disparar eventos. | Escreva `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Um erro de digitação ou um membro ausente nos assemblies adaptadores. O validador também mostra `CVR0013` com uma sugestão. | Use o membro sugerido ou consulte [Bindings disponíveis](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Um membro estático que não existe no tipo da API do CVR. O validador também mostra `CVR0012` com os métodos disponíveis. | Escolha um método da lista. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Falta um `using` ou o tipo foi declarado em outro script seu que ficou fora da compilação. | Adicione o `using`. No validador, envie todos os scripts em `files`. No Unity, confira se o outro script está em um `WasmBehaviour` na Hierarchy ou se consta em `includedScripts` no `CCKWasmProjectDescriptor`. Classes auxiliares que não são comportamentos precisam constar nessa lista. |
| `CS0103` | The name 'Application' does not exist in the current context | Uma variável não declarada ou um tipo do Unity ausente no adaptador. Nesse segundo caso, a compilação do editor do Unity aceita o tipo, mas a compilação WASM falha. Para tipos ausentes na sandbox, o validador também mostra `CVR0003`. | Declare a variável ou use um tipo com binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Um erro de tipo, muitas vezes porque o tipo de retorno de um método do CVR foi presumido sem consultar a assinatura. | Confira a assinatura em [Funções do host do CVR](api/cvr-bindings.md) e faça a conversão explícita. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Em `WasmBehaviour`, os métodos que tratam eventos do Unity são identificados pelo nome, sem precisar sobrescrever um método da classe base. | Remova `override` e escreva `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | A classe herda de `MonoBehaviour`, cujo adaptador não tem um construtor sem parâmetros. O validador também mostra `CVR0006`. O erro também aparece em um tipo com `[WasmSerialized]` cujo único construtor recebe parâmetros, porque o código gerado chama `new T()`. | Faça a classe herdar de `WasmBehaviour` ou adicione um construtor público sem parâmetros ao tipo serializado. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | Um construtor privado sem parâmetros em um tipo com `[WasmSerialized]`. O validador também mostra `WASM0001`. | Torne o construtor público. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | O gerador de código-fonte do CCK emite esse erro quando o construtor sem parâmetros de um tipo `WasmBehaviour` ou com `[WasmSerialized]` não está acessível. O jogo cria comportamentos com `new T()`. | Remova o construtor ou torne-o público. Coloque o código de inicialização em `Awake` ou `Start`. |

Avisos como `CS0169` (um campo nunca é usado) não interrompem a build. `WASM0001` é o único ID de diagnóstico que o módulo WASM 0.0.86 do CCK define para o gerador.

## Erros de build no Unity

Quando você gera uma build ou envia conteúdo, o CCK coleta os scripts, instala o conjunto de ferramentas de compilação se necessário e executa `dotnet publish`. [Pipeline de build](build-pipeline.md) explica as etapas e o projeto gerado. Aqui você encontra as mensagens que aparecem quando alguma etapa falha.

A barra de progresso indica a etapa atual. "Installing .NET SDK", "Installing WASI SDK" e "Installing CCK Wasm Module" indicam downloads que só precisam ser feitos uma vez. Os arquivos ficam em `ChilloutVR/CVRBuildTools/`, na sua pasta local de dados de aplicativos. "Compiling Wasm" com "Compiling Scripts" indica que a compilação está em andamento, e "Importing Compiled Wasm Module" indica que ela terminou.

`WasmBuildUtility` em `Assembly-CSharp-Editor.dll` lê a saída padrão e a saída de erro padrão do compilador linha por linha. Uma linha que contém `: warning ` entra no log como aviso. Uma linha que contém `: error ` entra como erro, qualquer que seja o ID. Isso vale para `error CS`, `error NETSDK` e `error WASM0001` do gerador de código-fonte. A build falha se aparecer uma linha de erro ou se `dotnet publish` terminar com um código diferente de 0. O CCK então lança `WasmCompilationException` com o código de saída e todas as linhas de saída que não são avisos. Em seguida, abre a caixa de diálogo "Script Compilation Failed" com a mensagem "Check logs for more info." A causa aparece nas linhas vermelhas do Console e no texto da exceção.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Procure o ID nas tabelas acima ou cole o script no validador, que mostra o mesmo erro com o número da linha e da coluna.

As linhas de saída que não são avisos nem erros só aparecem no Console se você ativar "Verbose Wasm Build" na aba Settings do painel do CCK. Mesmo com a opção desativada, essas linhas entram no texto da exceção quando a build falha. Se a compilação terminar, mas `Assets/WasmModule.wasm` estiver ausente ou falhar na importação, a build para com uma `FileNotFoundException` que indica o arquivo.

Antes do CCK 4.0.3-Preview.2-WASM, o CCK só tratava como erro as linhas com `error CS` ou `error NETSDK` e ignorava o código de saída. Com um erro `WASM0001`, a build seguia usando o `Assets/WasmModule.wasm` que já estivesse lá. Por isso, o conteúdo gerado com um CCK antigo pode chegar ao jogo com um módulo desatualizado ou sem módulo. Se uma alteração no script não fizer diferença no jogo ou se aparecer `No WasmModuleAsset found` no log, gere outra build com o CCK atual.

Problemas de download aparecem como `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` ou `Failed to install latest CCK Wasm Module`, seguidos da exceção (geralmente um erro de rede durante o download) e da mesma caixa de diálogo. Confira se o editor consegue acessar `dot.net`, `github.com` e `files.chilloutvr.net`, e gere outra build. O CCK verifica o código de saída do script de instalação do .NET e do comando `tar` que extrai o WASI SDK. Se um deles falhar, o CCK lança uma exceção com o comando, o código de saída e a saída do comando. Se a instalação ainda deixar arquivos incompletos, exclua a pasta `local-dotnet` dentro de `CVRBuildTools` e gere outra build. Faça o mesmo com `wasi-sdk` ou `CCKWasmModule` se o problema estiver nessas pastas. O CCK só instala essas ferramentas no editor do Windows ou do Linux. Se a primeira build travar ou aparecer `NETSDK1005`, veja a [seção sobre build em Solução de problemas](troubleshooting.md#build-time).

Durante a build, o CCK também registra uma linha `[RewireUnityEvents]` para cada chamada persistente de UnityEvent que tem um script como alvo, como `Door.Open() -> TriggerScriptEvent`. Se um botão não fizer nada, procure o alvo dele no log. Uma linha que termina em `-> no-op (disabled)` ou um aviso `Unhandled argument mode` explica a causa. Veja como isso funciona em [Redirecionamento de eventos do Unity](unity-events-rewiring.md).

No modo de teste do CCK, o módulo roda dentro do editor e a saída de `Debug.Log` aparece no Console do Unity. Use esse modo para verificações rápidas e confirme o resultado no jogo. As regras de propriedade e as verificações de acesso são diferentes no jogo, principalmente para scripts de avatar (veja [Permissões](permissions.md)).

## Depuração em tempo de execução no jogo

Quando o conteúdo já está no jogo, tudo o que o host e seu script registram vai para o log do player do Unity. [Logs do jogo](/logs/) explica o log em geral. Aqui você encontra o que os scripts WASM registram nele.

### Onde fica o log

A build atual do jogo grava `Player.log` no caminho de dados persistentes do Unity. No ChilloutVR, é a pasta `ChilloutVR\ChilloutVR` dentro de `AppData\LocalLow`. As mensagens de erro do próprio jogo usam o caminho `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Sistema | Pasta |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux com Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` na biblioteca Steam onde o jogo está instalado |

Toda vez que o jogo abre, o Unity cria um novo `Player.log` e renomeia o anterior para `Player-prev.log`. Pegue o log antes de reiniciar. Se você já reiniciou uma vez, o log da sessão com o problema está em `Player-prev.log`. Se reiniciar de novo, você perde esse log.

### Como abrir a pasta de logs

O menu principal tem um botão para abrir a pasta. Abra Settings, escolha a categoria Support e pressione "Open Logs Folder". No Windows, o Explorador de Arquivos abre com `Player.log` selecionado. No Proton, o botão chama o Explorer do próprio Wine, que pode não abrir o gerenciador de arquivos do seu ambiente gráfico. Nesse caso, é mais fácil ir direto à pasta indicada acima.

### Como ler o log

As linhas que o jogo registra trazem a data, a hora e o método que gerou a mensagem, como `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` As linhas da classe `Debug` do Unity não trazem data nem hora e muitas vezes vêm seguidas de algumas linhas de rastreamento de pilha.

`Debug.Log`, `Debug.LogWarning` e `Debug.LogError` têm bindings em todos os tipos de conteúdo e repassam seu texto sem alterações para `Debug.Log`, `LogWarning` e `LogError` do Unity. A linha não identifica o script que escreveu a mensagem, então comece cada uma com uma tag que você consiga buscar, como `[Door]`. Uma mensagem como "cheguei aqui" diz pouco. Registre também os valores dos quais seu script depende, como o contexto de proprietário, os IDs dos jogadores e o resultado de `WorldPermissions.CurrentPermissions`.

Quando um binding lança uma exceção, o host registra `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` com a exceção completa e depois a repassa ao script, onde você pode capturá-la. O nome da importação, como `FileStorage_fn_FileExists_1`, indica qual API falhou. Se o script não capturar a exceção, a mensagem costuma aparecer de novo logo depois, com um endereço hexadecimal no início.

### Linhas para buscar no log

| O que buscar | Significado | O que fazer |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | O módulo do mundo está sendo inicializado. | Se a linha não aparecer em um mundo com scripts, o mundo está sem `WasmVMAnchor`. Gere outra build. |
| `Registering wasm for` | Um prop ou avatar com módulo está sendo inicializado. | Se a linha não aparecer, o prop ou avatar foi enviado sem módulo. |
| `No WasmModuleAsset found on` | O conteúdo tem um `WasmVMAnchor`, mas não tem módulo. Nenhum script desse conteúdo é executado. | Gere outra build com o CCK atual e corrija todos os erros que ele apontar (veja acima). |
| `World processing was done late, WASM will not be available for this world.` | O host pulou a inicialização do WASM para o mundo inteiro. | A falha ocorreu durante a preparação do mundo. Entre no mundo de novo. |
| `requires Self scope, the target object is ExternalContent` | A exceção `WasmAccessDeniedException` indica que o script tentou modificar um objeto fora da raiz do próprio conteúdo. | Modifique apenas objetos abaixo da raiz do seu conteúdo. Veja [Permissões](permissions.md). |
| `requires Self owner context, this script runs as Other` | A chamada só funciona no cliente do proprietário, como o de quem colocou o prop na cena. | Verifique primeiro `WasmUtils.GetOwnerContext()` ou envie uma mensagem de rede ao proprietário. |
| `this script runs as None` | Um script de avatar passou por uma verificação de acesso. Na build atual do jogo, todas essas verificações falham. | Limite a lógica do avatar a chamadas sem verificação de acesso ou mova essa lógica para um prop ou mundo. |
| `File Storage API is currently not permitted.` | Um mundo chamou `FileStorage` antes de o usuário conceder a permissão. | Solicite a permissão com `WorldPermissions.Request` e aguarde `OnWorldPermissionsChanged`. Veja [Permissões do mundo](world-permissions.md). |
| `only https protocol is allowed in http api` | Uma solicitação de permissões do mundo incluiu um endereço que não usa HTTPS. | Use apenas endereços `https://`. |
| `WasmVM threw a trap exception:` | Uma interrupção do WASM ao criar ou carregar um comportamento. A VM é marcada como travada e deixa de receber eventos. | Leia a mensagem. Mantenha `Awake`, `Start` e os inicializadores de campos curtos e capture as exceções nesses pontos. |
| `TrapException` | Uma interrupção do WASM durante um evento. A chamada ultrapassou o [limite de processamento](limits.md#compute-budget) ou o módulo encontrou uma exceção não tratada ou um acesso inválido à memória. A VM continua rodando, então a falha pode se repetir. | Distribua o trabalho pesado por vários quadros e capture as exceções esperadas. |
| `WasmInvalidHandleException` com `is stale` | O script usou um objeto que já foi destruído. | Confira `obj.IsDestroyed()` antes de usar uma referência guardada. |
| `InvalidOperationException` com `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` ou `Global shader properties must use an id` | Uma proteção rejeitou os argumentos. | Use argumentos aceitos pelas [proteções](limits.md#guards). |
| `NotImplementedException` | O binding existe, mas a implementação está ausente nesta build. | Use outra abordagem. Veja [Funções do host do CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | O script chamou `WasmUtils.CrashVM()`. | Essa mensagem é esperada se a chamada foi intencional. |
| `No WasmBehaviour Exists With Id:` | O conteúdo pediu um comportamento que o módulo não contém. Isso costuma acontecer quando o módulo é mais antigo que a cena. | Gere outra build para que o módulo corresponda ao conteúdo. |
| `Destroying the wrapper.` | A instanciação de um objeto com scripts falhou e o host o removeu. | Leia a exceção que vem logo depois. |
| `Failed to stub unresolved import` | O módulo importa uma função para a qual o host não conseguiu fornecer uma implementação vazia. | Gere outra build com o CCK atual. |
| `Failed to load cached Wasm module` ou `Failed to cache Wasm module for asset` | O cache do módulo falhou, então o módulo é compilado a partir do bundle. | Por si só, essa falha não causa problemas. |
| `[Outbound] Dropped` | O envio de um lote de mensagens de rede lançou uma exceção e as mensagens foram perdidas. | Envie menos mensagens e consulte [Rede](networking.md). |

Algumas falhas não deixam rastro no log. Uma chamada exclusiva de mundos fica sem efeito em um prop ou avatar. Uma mensagem de rede com mais de 8113 bytes ou que ultrapassa o limite de 256 KB da fila é descartada sem aviso. Um UnityEvent nunca chama um método sem `[ExternallyVisible]`. Nesses casos, o validador e as mensagens com tags que você registra via `Debug.Log` são as únicas pistas.

## Para assistentes de IA

Se você é um assistente de IA escrevendo scripts para alguém usar no ChilloutVR, siga estes passos sempre.

1. Pergunte ou determine qual é o tipo de conteúdo do script (mundo, prop ou avatar). Isso define quais APIs funcionam.
2. Use apenas as APIs documentadas. Confira cada membro do CVR e do Unity no explorador de [Bindings disponíveis](api/bindings-surface.mdx), em [Funções do host do CVR](api/cvr-bindings.md) ou no validador. Não invente APIs, sobrecargas ou métodos auxiliares.
3. Se você conseguir acessar a cvr.wiki, valide o script. Chame a ferramenta `validate_script` no servidor MCP em `https://cvr.wiki/api/mcp` ou faça um `POST https://cvr.wiki/api/validate` com um `User-Agent` que identifique seu cliente e o campo `target` definido para o tipo de conteúdo. Envie juntos, em `files`, os scripts que fazem referência uns aos outros. Corrija todos os diagnósticos com severidade de erro e valide de novo até que `success` seja verdadeiro. Se `compiler` for `unavailable`, informe que não foi possível verificar a compilação do C#.
4. Se você não conseguir acessar a cvr.wiki, evite repetir a tentativa. Muitas sandboxes de IA só permitem acesso a uma lista fixa de sites, então a requisição falha antes de sair do ambiente. Entregue o script à pessoa e peça que ela cole o código no [Validador de scripts](validator.mdx) e envie os erros que aparecerem. No claude.ai, ela também pode adicionar `cvr.wiki` à lista de domínios permitidos nas configurações ou adicionar `https://cvr.wiki/api/mcp` como conector personalizado.
5. Leia também os avisos. `CVR0101`, `CVR0102` e `CVR0103` indicam que o script compila, mas fica sem efeito ou falha em algum tipo de conteúdo. `CVR0018` e `CVR0021` apontam a falta de `[ExternallyVisible]`.
6. Use o campo `summary` para informar em quais tipos de conteúdo o script funciona e o que a pessoa precisa configurar no Inspector (conexões de UnityEvents, `includedScripts`, permissões do mundo).

Quando a pessoa disser que o script compila, mas não funciona no jogo, peça o log para investigar a causa.

1. Pergunte qual é o tipo de conteúdo (mundo, prop ou avatar), se a pessoa é proprietária dele (se colocou o prop na cena ou enviou o mundo), o que ela esperava e o que aconteceu.
2. Envie as instruções abaixo para a pessoa coletar o log.
3. Procure no log as linhas da [tabela acima](#log-lines-to-search-for), as tags das suas mensagens de `Debug.Log` e os nomes das suas classes e métodos.
4. Se o log não mostrar nada, adicione mensagens de `Debug.Log` com tags antes e depois do trecho com problema, valide o script de novo e peça um novo log.

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

Confirme o comportamento no jogo antes de dizer que o script funciona. O validador verifica a compilação, mas não vê a cena, as conexões no Inspector nem os outros jogadores. Só recomende APIs que você encontrou no explorador de bindings disponíveis ou no validador. Ao responder sobre o log, cite apenas as linhas relevantes.

## Veja também

A página do [Validador de scripts](validator.mdx) tem o editor e a referência da API. [Solução de problemas](troubleshooting.md) reúne falhas comuns por sintoma, e [Pipeline de build](build-pipeline.md) explica a build. As regras de execução que explicam as mensagens do log estão em [Limites](limits.md), [Permissões](permissions.md), [Ciclo de vida em tempo de execução](runtime-lifecycle.md) e [Rede](networking.md). Veja as orientações para ferramentas de IA em [Criação de scripts com IA](ai-assisted-authoring.md).
