---
title: Erros de compilação e depuração de scripts WASM
description: Guia para investigar erros em scripts WASM do ChilloutVR a partir dos IDs do validador, das falhas de build no Unity e das mensagens no log do jogo.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "6f0f56cc9bef"
---

Os erros de um script WASM podem aparecer em três etapas. O validador da cvr.wiki informa os IDs de diagnóstico do compilador C# (`CS` e `WASM`) e do ChilloutVR (`CVR`). O Console do Unity mostra as falhas que ocorrem quando o CCK compila o módulo, enquanto o `Player.log` registra o que acontece em tempo de execução no jogo. Corrija primeiro todos os erros do validador e depois procure as falhas de build no Console do Unity. Se o script compilar, mas não funcionar, salve uma cópia do `Player.log` antes de reiniciar o jogo.

## Etapas de verificação [#where-errors-come-from]

O script passa por três verificações, da validação à execução no jogo. Cada etapa informa os problemas em um local diferente.

| Etapa | Onde consultar | IDs ou marcadores | Problemas detectados |
| --- | --- | --- | --- |
| 1. Validador | [Validador de scripts](validator.mdx), `POST https://cvr.wiki/api/validate` ou a ferramenta MCP `validate_script` | `CS####`, `WASM####` (origem `roslyn`) e `CVR####` (origem `cvr`) | Erros de C# detectados ao compilar o script com o módulo WASM 0.0.86 do CCK e o gerador de código-fonte que o acompanha, além de problemas detectados pelas regras do ChilloutVR, como APIs sem binding, chamadas exclusivas de mundos em props e avatares, componentes removidos e ausência de `partial` ou `[ExternallyVisible]`. |
| 2. Build do CCK no Unity | Console do Unity, com a caixa de diálogo "Script Compilation Failed" em seguida | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Os mesmos erros de compilação, considerando todos os scripts coletados para a build, além de falhas ao baixar ou instalar o conjunto de ferramentas de compilação. |
| 3. Execução no jogo | `Player.log` na pasta de dados do jogo | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` e outros | Verificações de acesso, chamadas que excedem o limite de processamento, proteções, módulos ausentes, permissões de mundo e falhas de rede, além das mensagens do próprio script registradas com `Debug.Log`. |

Siga a ordem da tabela, pois um script que falha na validação também falha na build do CCK. Mesmo com as duas primeiras etapas concluídas sem erros, o script pode ficar sem efeito em tempo de execução. Nesse caso, só o log do jogo permite investigar o que aconteceu.

## Diagnósticos do ChilloutVR (IDs CVR) [#chilloutvr-checks-cvr-ids]

O validador identifica esses diagnósticos com `source: "cvr"`, e o significado de cada ID permanece o mesmo. No modo automático, vale a primeira severidade indicada para cada verificação. Com um tipo de conteúdo selecionado (`world`, `prop` ou `avatar`), o validador usa a segunda severidade nas verificações que dependem dessa escolha (`CVR0101` a `CVR0104`).

| ID | Severidade | Significado | Correção |
| --- | --- | --- | --- |
| `CVR0001` | Erro | Há um delimitador sem par (`{` `(` `[`) ou falta fechar uma string, uma string interpolada, um literal de caractere ou um comentário de bloco. | Feche o delimitador ou o literal apontado na mensagem. Isso costuma resolver também os erros que aparecem depois. |
| `CVR0002` | Erro | Uma diretiva `using` referencia um namespace indisponível na sandbox, como `System.IO`, `System.Net` ou `System.Runtime.InteropServices`. | Remova o `using` e o código que depende dele. Consulte [APIs não expostas](api/not-exposed.md) para encontrar alternativas. |
| `CVR0003` | Erro | O script usa um tipo indisponível na sandbox, como `UnityEngine.Application` ou `System.IO.File`. | Use uma alternativa com binding, como `FileStorage` no lugar de `File` em um script de mundo. |
| `CVR0004` | Erro | O uso de `[DllImport]` exige o carregamento de bibliotecas nativas, recurso indisponível no módulo. | Remova o atributo, pois o módulo não oferece interoperabilidade com código nativo. |
| `CVR0005` | Aviso | O código recorre à reflexão com `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` ou `dynamic`, mas a build padrão define `IlcDisableReflection`. | Substitua o trecho por um `switch` ou uma tabela de delegates, ou ative `enableReflection` no `CCKWasmProjectDescriptor` se o aumento no tamanho do módulo for aceitável. |
| `CVR0006` | Erro | Uma classe tem `MonoBehaviour` como classe base. | Altere a classe base para `WasmScripting.WasmBehaviour`. |
| `CVR0007` | Aviso | Como nenhuma classe do arquivo deriva de `WasmBehaviour`, a coleta de scripts da build não encontra nenhum comportamento para executar. | Em arquivos auxiliares, esse aviso pode ser ignorado. Nos demais, faça a classe do script derivar de `WasmBehaviour`. |
| `CVR0008` | Aviso | A declaração de uma classe `WasmBehaviour` ou de um tipo com `[WasmSerialized]` está sem o modificador `partial`. | Use `public partial class` na declaração. No caso de uma classe `WasmBehaviour`, a compilação também falha com `CS0260`. |
| `CVR0009` | Aviso | O WASM nunca dispara certos eventos do Unity, como `OnGUI` e `OnApplicationQuit`, que têm implementação vazia em `WasmBehaviour`. | Passe a lógica para um evento que o WASM dispare. Consulte [Eventos](events.md). |
| `CVR0010` | Informação | O diagnóstico lista os eventos do Unity implementados pelo script. | Nenhuma correção é necessária. Confira se a lista inclui todos os eventos esperados, pois um nome digitado incorretamente fica de fora. |
| `CVR0011` | Informação | O diagnóstico lista os eventos do jogo implementados pelo script. | Siga a orientação de `CVR0010`. |
| `CVR0012` | Erro | O script chama um membro de um tipo da API do CVR que não consta nas implementações vazias do CCK. O diagnóstico lista os métodos disponíveis e sugere o mais próximo. | Restrinja a chamada aos métodos da lista, sem presumir que existam métodos auxiliares. |
| `CVR0013` | Aviso | O tipo do Unity tem binding, mas a classe que registra os bindings no jogo não expõe o membro usado no script. O diagnóstico sugere o membro mais próximo. | Corrija o nome do membro ou selecione um que tenha binding na lista de [Bindings disponíveis](api/bindings-surface.mdx). |
| `CVR0014` | Aviso | O tipo de uma variável local não tem binding, não consta no CCK nem está declarado no script. | Adicione o `using` que falta ou verifique o tipo com todos os scripts reunidos (consulte `CS0246` abaixo). |
| `CVR0015` | Aviso | A mesma verificação encontrou um tipo de campo com esse problema. | Siga a orientação de `CVR0014`. |
| `CVR0016` | Informação | A serialização descarta o valor de um campo privado sem `[WasmSerialized]`. | Se for necessário preservar o valor, adicione `[WasmSerialized]`. Caso contrário, ignore o diagnóstico. Consulte [Serialização](serialization.md). |
| `CVR0017` | Aviso | Um tipo de interface, como `UnityEngine.UI.Button` ou `TMP_InputField`, não tem classe própria para registrar bindings. | No Inspector, conecte a interface ao script por meio de UnityEvents persistentes e deixe as chamadas aos métodos do componente fora do script. |
| `CVR0018` | Informação | O diagnóstico identifica um método público de instância, com retorno `void` e no máximo um argumento, que não trata um evento. Se um UnityEvent chamar o método, o atributo `[ExternallyVisible]` é obrigatório. | Adicione `[ExternallyVisible]` a todos os métodos que um botão, um Toggle ou um `CVRInteractable` chamam. |
| `CVR0019` | Aviso | O atributo `[ExternallyVisible]` está em um método que não é público. | Declare o método como `public`. |
| `CVR0020` | Aviso | O método com `[ExternallyVisible]` recebe mais de um argumento, embora as chamadas persistentes passem zero ou um. | Defina o método para receber um único argumento do tipo `int`, `float`, `string`, `bool` ou `Object`. |
| `CVR0021` | Aviso | A chamada por nome não encontra o método indicado em `TriggerScriptEvent("Name")` ou `SendCustomEvent("Name")` porque falta o atributo `[ExternallyVisible]`. | Adicione o atributo `[ExternallyVisible]`. |
| `CVR0101` | Aviso, erro | O script de um prop ou avatar carrega mesmo usando uma API exclusiva de mundos, mas a chamada fica sem efeito e retorna os valores padrão. | Envolva a chamada em um bloco `#if CVR_SCRIPTING_CONTEXT_WORLD` ou transfira a lógica para um mundo. |
| `CVR0102` | Aviso, erro | O jogo remove o tipo de componente desse tipo de conteúdo, por isso `GetComponent` nunca encontra uma instância. | Escolha um componente que conste na lista de permissões desse tipo de conteúdo. |
| `CVR0103` | Informação, erro | A API lança uma exceção nesse tipo de conteúdo. Na build atual do jogo, isso vale para qualquer membro chamado por um script de avatar que exija verificação de acesso. | Evite fazer a chamada nesse tipo de conteúdo. Consulte [Permissões](permissions.md). |
| `CVR0104` | Informação, aviso | O jogo mantém o componente apenas no avatar local. | Considere que as cópias do avatar nos clientes dos outros jogadores ficam sem o componente. |
| `CVR0105` | Informação, aviso | Apenas algumas sobrecargas de um membro têm binding para props e avatares. Como nenhum membro tem essa restrição na build atual do jogo, não se espera que o diagnóstico apareça. | Use a sobrecarga indicada na página do tipo ou transfira a chamada para um script de mundo. |

O campo `success` da resposta assume o valor falso se houver pelo menos um diagnóstico com severidade de erro, qualquer que seja a origem. Como as verificações do CVR analisam um arquivo por vez, uma referência a um tipo declarado em outro script gera `CVR0014` ou `CVR0015` se os arquivos não forem enviados juntos em `files`.

## Erros do compilador C# [#c-compiler-errors]

Como os diagnósticos de `roslyn` vêm da compilação do script com o módulo WASM do CCK, correspondem aos erros que o Unity exibe durante a build do CCK. A tabela reúne os erros mais comuns entre criadores, com as mensagens reais do validador e a causa de cada uma no ChilloutVR.

| ID | Mensagem (abreviada) | Causa no ChilloutVR | Correção |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | Para serializar os dados e disparar eventos, o gerador de código-fonte do CCK acrescenta uma segunda declaração `partial` a cada `WasmBehaviour`. | Declare a classe com `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | O nome do membro está incorreto ou o membro não consta nos assemblies adaptadores. O validador também emite `CVR0013` e sugere um membro. | Use o membro sugerido ou consulte a lista de [Bindings disponíveis](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | O tipo da API do CVR não oferece o membro estático indicado, e o validador também emite `CVR0012` com a lista dos métodos disponíveis. | Selecione um dos métodos indicados. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Falta uma diretiva `using` ou a compilação deixou de fora outro script em que o tipo está declarado. | Adicione o `using`. No validador, envie todos os scripts em `files`. No Unity, confira se o outro script está associado a um `WasmBehaviour` na janela Hierarchy ou se consta em `includedScripts` no `CCKWasmProjectDescriptor`. Inclua nessa lista todas as classes auxiliares que não são comportamentos WASM. |
| `CS0103` | The name 'Application' does not exist in the current context | Falta declarar uma variável ou o adaptador não oferece um tipo do Unity. Nesse segundo caso, a compilação do editor do Unity aceita o tipo, mas a compilação WASM falha. Se o tipo não estiver disponível na sandbox, o validador também emite `CVR0003`. | Declare a variável ou substitua o tipo por outro que tenha binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Há uma incompatibilidade de tipos, muitas vezes por presumir o tipo de retorno de um método do CVR. | Confira a assinatura em [Funções do host do CVR](api/cvr-bindings.md) e converta o valor explicitamente. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | O WASM identifica pelo nome os métodos de `WasmBehaviour` que tratam eventos do Unity, sem exigir que sobrescrevam métodos da classe base. | Remova o modificador `override` e declare o método como `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | A classe deriva de `MonoBehaviour`, cujo adaptador não oferece um construtor sem parâmetros, e o validador também emite `CVR0006`. O erro também ocorre quando o único construtor de um tipo com `[WasmSerialized]` exige parâmetros, pois o código gerado chama `new T()`. | Altere a classe base para `WasmBehaviour` ou adicione um construtor público sem parâmetros ao tipo serializado. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | O construtor sem parâmetros de um tipo com `[WasmSerialized]` é privado, o que também gera `WASM0001`. | Dê acesso público ao construtor. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | O gerador de código-fonte do CCK emite esse diagnóstico quando não consegue acessar o construtor sem parâmetros de um tipo `WasmBehaviour` ou de um tipo com `[WasmSerialized]`. O jogo instancia os comportamentos com `new T()`. | Remova o construtor ou torne-o público e deixe o código de inicialização em `Awake` ou `Start`, fora do construtor. |

A build prossegue mesmo com avisos como `CS0169`, que indica que um campo nunca é usado. O módulo WASM 0.0.86 do CCK define apenas `WASM0001` como ID de diagnóstico do gerador de código-fonte.

## Falhas de build no Unity [#build-errors-in-unity]

No início da build ou do envio de conteúdo, o CCK coleta os scripts, instala o conjunto de ferramentas de compilação se necessário e executa `dotnet publish`. A página [Pipeline de build](build-pipeline.md) descreve as etapas e o projeto gerado. As mensagens a seguir permitem identificar em que ponto a build falhou.

A barra de progresso indica a etapa em andamento. "Installing .NET SDK", "Installing WASI SDK" e "Installing CCK Wasm Module" correspondem a downloads feitos uma única vez para a pasta `ChilloutVR/CVRBuildTools/`, dentro da pasta local de dados de aplicativos. Quando a barra mostra "Compiling Wasm" junto de "Compiling Scripts", a compilação está em andamento. A mensagem "Importing Compiled Wasm Module" indica que ela terminou.

`WasmBuildUtility`, em `Assembly-CSharp-Editor.dll`, lê, linha por linha, a saída padrão e a saída de erro padrão do compilador. O CCK registra como aviso qualquer linha que contenha `: warning ` e como erro qualquer linha que contenha `: error `, independentemente do ID. Isso inclui `error CS`, `error NETSDK` e `error WASM0001`, emitido pelo gerador de código-fonte. Se houver uma linha de erro ou se `dotnet publish` retornar um código diferente de 0, a build falha. O CCK então lança `WasmCompilationException` com o código de saída e todas as linhas de saída que não são avisos, e abre a caixa de diálogo "Script Compilation Failed" com a mensagem "Check logs for more info." A caixa de diálogo não informa a causa, que aparece nas linhas vermelhas do Console e no texto da exceção.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Localize o ID nas tabelas anteriores ou cole o script no validador, que indica o mesmo erro com a linha e a coluna em que ele ocorre.

As linhas de saída que não são avisos nem erros só aparecem no Console quando a opção "Verbose Wasm Build" está ativa na aba Settings do painel do CCK. Se a build falhar, o texto da exceção inclui essas linhas mesmo com a opção desativada. Se a compilação for bem-sucedida, mas o arquivo `Assets/WasmModule.wasm` estiver ausente ou o CCK não conseguir importá-lo, a build é interrompida com uma `FileNotFoundException` que identifica o arquivo.

Antes da versão 4.0.3-Preview.2-WASM, o CCK ignorava o código de saída e reconhecia como erros apenas as linhas com `error CS` ou `error NETSDK`. Assim, mesmo diante de um erro `WASM0001`, a build prosseguia com o arquivo `Assets/WasmModule.wasm` que já estivesse presente. Por isso, o conteúdo gerado com uma versão antiga do CCK pode chegar ao jogo com um módulo desatualizado ou sem módulo. Se uma alteração no script não surtir efeito no jogo ou se o log registrar `No WasmModuleAsset found`, gere uma nova build com o CCK atual.

Quando um download falha, o CCK registra `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` ou `Failed to install latest CCK Wasm Module`, seguido da exceção, que em geral aponta um erro de rede durante o download. Em seguida, o CCK exibe a mesma caixa de diálogo. Verifique se o editor consegue acessar `dot.net`, `github.com` e `files.chilloutvr.net` e gere uma nova build. O CCK verifica o código de saída do script de instalação do .NET e do comando `tar` que extrai o WASI SDK. Se um deles falhar, a exceção indica o comando e o código de saída, além de reproduzir a saída do comando. Se a instalação ainda deixar uma pasta inutilizável, exclua `local-dotnet` de dentro de `CVRBuildTools` e gere uma nova build. Repita o procedimento para `wasi-sdk` ou `CCKWasmModule` caso a pasta com problema seja uma delas. O CCK só instala o conjunto de ferramentas nas versões do editor para Windows e Linux. Se a primeira build travar ou se aparecer `NETSDK1005`, consulte a [seção sobre falhas durante a build](troubleshooting.md#build-time).

Durante a build, o CCK registra uma linha `[RewireUnityEvents]` para cada chamada persistente de UnityEvent que tem um script como destino, como `Door.Open() -> TriggerScriptEvent`. Se um botão não responder, procure no log o destino da chamada. Uma linha que termina em `-> no-op (disabled)` ou um aviso `Unhandled argument mode` explica o motivo. O mecanismo é descrito em [Redirecionamento de eventos do Unity](unity-events-rewiring.md).

No modo de teste do CCK, o módulo é executado no editor e as mensagens de `Debug.Log` aparecem no Console do Unity. Use esse modo para verificações rápidas e confirme o resultado no jogo, onde a propriedade e as verificações de acesso seguem regras diferentes, sobretudo em scripts de avatar (consulte [Permissões](permissions.md)).

## Depuração em tempo de execução no jogo [#runtime-debugging-in-the-game]

Depois que o conteúdo está no jogo, as mensagens do host e do script vão para o log de execução do Unity. A página [Logs do jogo](/logs/) descreve o log em geral. As seções a seguir tratam das mensagens relacionadas a scripts WASM.

### Localização do log [#where-the-log-is]

Na build atual do jogo, o Unity grava `Player.log` na pasta de dados persistentes, que no ChilloutVR corresponde a `ChilloutVR\ChilloutVR` dentro de `AppData\LocalLow`. As mensagens de erro do jogo indicam o caminho `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Sistema | Pasta do log |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux com Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` na biblioteca do Steam em que o jogo está instalado |

Salve o log antes de reiniciar o jogo, pois a cada inicialização o Unity cria um novo `Player.log` e renomeia o anterior para `Player-prev.log`. Se o jogo já tiver sido reiniciado uma vez, o log da sessão com problema estará em `Player-prev.log`. Na segunda reinicialização, esse arquivo é sobrescrito.

### Acesso à pasta de logs [#opening-the-logs-folder]

Para acessar a pasta pelo menu principal do jogo, abra Settings, selecione a categoria Support e pressione "Open Logs Folder". No Windows, o Explorador de Arquivos abre com `Player.log` selecionado. Com o Proton, o botão chama o Explorer do Wine, que pode não abrir o gerenciador de arquivos do ambiente gráfico em uso. Nesse caso, acesse diretamente a pasta indicada na tabela.

### Formato das mensagens no log [#what-the-log-looks-like]

Cada linha registrada pelo próprio jogo inclui a data, a hora e o método que emitiu a mensagem, como em `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` Já as linhas da classe `Debug` do Unity não incluem data nem hora e costumam vir seguidas de algumas linhas do rastreamento de pilha.

Todos os tipos de conteúdo têm bindings para `Debug.Log`, `Debug.LogWarning` e `Debug.LogError`, que encaminham o texto sem alterações aos métodos `Debug.Log`, `LogWarning` e `LogError` do Unity. Como a linha não identifica o script de origem, comece cada mensagem com uma tag de log fácil de buscar, como `[Door]`. Registre também os valores de que o script depende, como o contexto de proprietário, os IDs dos jogadores e o resultado de `WorldPermissions.CurrentPermissions`, pois uma mensagem como "cheguei aqui" só indica que o código chegou àquele ponto.

Quando um binding lança uma exceção, o host registra `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` com a exceção completa e a repassa ao script, onde ela pode ser capturada. O nome da importação, como `FileStorage_fn_FileExists_1`, identifica a API que falhou. Se o script não capturar a exceção, a mensagem costuma aparecer novamente logo depois, precedida de um endereço hexadecimal.

### Mensagens para localizar no log [#log-lines-to-search-for]

| Mensagem a buscar | Significado | Ação |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | O host está inicializando o módulo do mundo. | Se a mensagem estiver ausente em um mundo com scripts, o mundo está sem `WasmVMAnchor`. Gere uma nova build. |
| `Registering wasm for` | O host está inicializando um prop ou avatar que tem módulo. | A ausência dessa linha indica que o prop ou avatar foi enviado sem módulo. |
| `No WasmModuleAsset found on` | O conteúdo tem um `WasmVMAnchor`, mas está sem módulo, por isso nenhum dos scripts é executado. | Gere uma nova build com o CCK atual e corrija todos os erros que ele apontar, conforme as orientações anteriores. |
| `World processing was done late, WASM will not be available for this world.` | O host deixou de inicializar o WASM para o mundo inteiro. | A falha ocorreu na preparação do mundo, sem relação com o script. Entre novamente no mundo. |
| `requires Self scope, the target object is ExternalContent` | A exceção `WasmAccessDeniedException` indica uma tentativa de modificar um objeto fora da raiz do conteúdo ao qual o script pertence. | Modifique apenas objetos sob a raiz desse conteúdo. Consulte [Permissões](permissions.md). |
| `requires Self owner context, this script runs as Other` | A chamada exige o cliente do proprietário, como o de quem colocou o prop na cena. | Antes da chamada, verifique `WasmUtils.GetOwnerContext()` ou envie uma mensagem de rede ao proprietário. |
| `this script runs as None` | Uma chamada em um script de avatar acionou uma verificação de acesso. Na build atual do jogo, todas essas verificações falham nesse contexto. | Restrinja a lógica do avatar a chamadas que dispensam verificações de acesso ou transfira essa lógica para um prop ou mundo. |
| `File Storage API is currently not permitted.` | Um script de mundo chamou `FileStorage` antes de o usuário conceder a permissão. | Solicite a permissão com `WorldPermissions.Request` e aguarde `OnWorldPermissionsChanged`. Consulte [Permissões de mundo](world-permissions.md). |
| `only https protocol is allowed in http api` | Um endereço incluído em uma solicitação de permissão de mundo usa um protocolo diferente de HTTPS. | Use somente endereços `https://`. |
| `WasmVM threw a trap exception:` | Houve uma interrupção do WASM durante a criação ou o carregamento de um comportamento. O host marca a máquina virtual como encerrada por falha, e ela deixa de receber eventos. | Leia a mensagem. Mantenha curtos os trechos executados em `Awake`, `Start` e nos inicializadores de campos, e capture as exceções nesses pontos. |
| `TrapException` | Houve uma interrupção do WASM durante um evento porque a chamada excedeu o [limite de processamento](limits.md#compute-budget) ou porque o módulo encontrou uma exceção sem tratamento ou fez um acesso inválido à memória. A máquina virtual continua em execução, de modo que a falha pode se repetir. | Distribua o processamento mais pesado por vários quadros e capture as exceções esperadas. |
| `WasmInvalidHandleException` com `is stale` | O script tentou usar um objeto que já havia sido destruído. | Verifique `obj.IsDestroyed()` antes de usar uma referência armazenada. |
| `InvalidOperationException` com `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` ou `Global shader properties must use an id` | Uma das proteções rejeitou os argumentos da chamada. | Use argumentos que respeitem as restrições das [proteções](limits.md#guards). |
| `NotImplementedException` | O binding está presente, mas ainda está sem implementação nesta build. | Adote outra abordagem. Consulte [Funções do host do CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Houve uma chamada a `WasmUtils.CrashVM()` no script. | Se a chamada foi intencional, a mensagem é esperada. |
| `No WasmBehaviour Exists With Id:` | O conteúdo solicitou um comportamento que não está no módulo, geralmente porque o módulo é mais antigo que a cena. | Gere uma nova build para que o módulo corresponda ao conteúdo. |
| `Destroying the wrapper.` | O host removeu um objeto com scripts depois que a instanciação falhou. | Leia a exceção registrada logo depois. |
| `Failed to stub unresolved import` | O host não conseguiu fornecer uma implementação vazia para uma função importada pelo módulo. | Gere uma nova build com a versão atual do CCK. |
| `Failed to load cached Wasm module` ou `Failed to cache Wasm module for asset` | A falha se limita ao cache do módulo, que é compilado a partir do bundle. | Isoladamente, a falha é inofensiva. |
| `[Outbound] Dropped` | O envio de um lote de mensagens de rede lançou uma exceção, e as mensagens do lote foram descartadas. | Reduza a quantidade de mensagens enviadas e consulte [Rede](networking.md). |

Há falhas que passam sem registro no log, como uma chamada exclusiva de mundos que fica sem efeito em um prop ou avatar. O jogo descarta sem aviso mensagens de rede com mais de 8113 bytes ou que excedam o limite de 256 KB da fila. Um UnityEvent também nunca chama um método sem `[ExternallyVisible]`. Nesses casos, as únicas pistas vêm do validador e das mensagens com tag registradas pelo script via `Debug.Log`.

## Orientações para assistentes de IA [#for-ai-assistants]

Ao escrever um script de ChilloutVR para outra pessoa, siga estas etapas em todos os casos.

1. Pergunte a que tipo de conteúdo o script se destina ou determine isso pelo contexto. A escolha entre mundo, prop e avatar define quais APIs funcionam.
2. Use apenas as APIs documentadas. Confira cada membro do CVR e do Unity no explorador de [Bindings disponíveis](api/bindings-surface.mdx), em [Funções do host do CVR](api/cvr-bindings.md) ou no validador. Não invente APIs, sobrecargas nem métodos auxiliares.
3. Se a cvr.wiki estiver acessível, valide o script com a ferramenta `validate_script` do servidor MCP em `https://cvr.wiki/api/mcp` ou faça um `POST https://cvr.wiki/api/validate` com um cabeçalho `User-Agent` que identifique o cliente e com `target` definido para o tipo de conteúdo. Reúna em `files` os scripts que se referenciam entre si. Corrija todos os diagnósticos com severidade de erro e repita a validação até que `success` seja verdadeiro. Se `compiler` vier como `unavailable`, informe que não foi possível verificar a compilação do C#.
4. Se a cvr.wiki estiver inacessível, não insista. Muitas sandboxes de IA restringem o acesso a uma lista fixa de sites, por isso a requisição falha antes mesmo de sair da sandbox. Entregue o script à pessoa e peça que cole o código no [Validador de scripts](validator.mdx) e encaminhe os erros apontados. No claude.ai, a pessoa também pode incluir `cvr.wiki` entre os domínios permitidos nas configurações ou adicionar `https://cvr.wiki/api/mcp` como conector personalizado.
5. Confira também os avisos. Os diagnósticos `CVR0101`, `CVR0102` e `CVR0103` indicam que, embora o script compile, ele pode ficar sem efeito ou falhar em algum tipo de conteúdo. Já `CVR0018` e `CVR0021` sinalizam a ausência de `[ExternallyVisible]`.
6. Com base no campo `summary`, informe à pessoa em quais tipos de conteúdo o script funciona e quais configurações são necessárias no Inspector, como as conexões de UnityEvents, a lista `includedScripts` e as permissões de mundo.

Se a pessoa relatar que o script compila, mas não funciona no jogo, peça o log antes de levantar hipóteses sobre a causa.

1. Pergunte em que tipo de conteúdo o script está (mundo, prop ou avatar), se a pessoa é proprietária do conteúdo (se colocou o prop na cena ou enviou o mundo), qual era o resultado esperado e o que aconteceu de fato.
2. Use a mensagem abaixo para orientar a pessoa na coleta do log.
3. Busque no log as mensagens da [tabela acima](#log-lines-to-search-for), as tags das mensagens de `Debug.Log` adicionadas ao script e os nomes das classes e dos métodos.
4. Se o log não der pistas, acrescente mensagens de `Debug.Log` com tags antes e depois do trecho com problema, valide novamente o script e peça um novo log.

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

Antes de afirmar que o script funciona, confirme o comportamento no jogo, pois o validador verifica a compilação sem ter acesso à cena, às conexões no Inspector ou aos outros jogadores. Recomende apenas APIs localizadas no explorador de bindings disponíveis ou no validador. Ao responder sobre o log, cite apenas as linhas relevantes.

## Tópicos relacionados [#related]

A página do [Validador de scripts](validator.mdx) reúne o editor e a referência da API. A página [Solução de problemas](troubleshooting.md) organiza as falhas mais comuns por sintoma, e [Pipeline de build](build-pipeline.md) descreve como a build é gerada. As regras de execução que explicam as mensagens do log estão nas páginas [Limites](limits.md), [Permissões](permissions.md), [Ciclo de vida em tempo de execução](runtime-lifecycle.md) e [Rede](networking.md). As orientações para ferramentas de IA estão em [Criação de scripts com assistência de IA](ai-assisted-authoring.md).
