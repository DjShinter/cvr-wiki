---
title: Erros de compilação e depuração
description: Erros que podem ocorrer em scripts WASM do ChilloutVR, dos IDs do validador às falhas de build no Unity e às mensagens no log do jogo, e como investigar cada caso.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a4d470851bbd"
---

Um script WASM pode falhar em três etapas. O validador da cvr.wiki informa os IDs de diagnóstico do compilador C# (`CS` e `WASM`) e do ChilloutVR (`CVR`). O Console do Unity mostra as falhas ocorridas quando o CCK gera o módulo, e o `Player.log` do jogo registra o que acontece em tempo de execução. Corrija todos os erros apontados pelo validador antes de consultar o Console do Unity para investigar falhas de build. Se o script compilar, mas não funcionar, salve o `Player.log` antes de reiniciar o jogo.

## Origem dos erros [#where-errors-come-from]

Da validação à execução no jogo, o script passa por três verificações. Cada uma informa os problemas em um local diferente.

| Etapa | Onde consultar | IDs ou marcadores | Problemas detectados |
| --- | --- | --- | --- |
| 1. Validador | [Validador de scripts](validator.mdx), `POST https://cvr.wiki/api/validate` ou a ferramenta MCP `validate_script` | `CS####`, `WASM####` (origem `roslyn`) e `CVR####` (origem `cvr`) | Erros de C# detectados em uma compilação real com o módulo WASM 0.0.86 do CCK e seu gerador de código-fonte, além de problemas relacionados às regras do ChilloutVR, como APIs sem binding, chamadas exclusivas de mundos em props e avatares, componentes removidos e ausência de `partial` ou `[ExternallyVisible]`. |
| 2. Build do CCK no Unity | Console do Unity, seguido da caixa de diálogo "Script Compilation Failed" | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | Os mesmos erros de compilação, considerando todos os scripts coletados para a build, além de problemas no download e na instalação do conjunto de ferramentas de compilação. |
| 3. Execução no jogo | `Player.log` na pasta de dados do jogo | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` e outros | Chamadas recusadas pelo jogo, limite de processamento excedido, proteções, módulos ausentes, permissões de mundo, falhas de rede e mensagens registradas pelo próprio script com `Debug.Log`. |

Siga essa ordem. Um erro `CS` ou `WASM` do validador também impede a build do CCK, pois as duas verificações usam a mesma compilação (a menos que tenha ficado de fora um script usado pelos demais, veja `CS0246` abaixo). As verificações do `CVR` são mais rigorosas que as da build. Uma chamada exclusiva de mundos que o validador analisa no contexto de um prop compila, mas fica sem efeito. O uso de `System.IO.Path` gera `CVR0003`, embora compile. Mesmo depois de passar pela build, o script pode ficar sem efeito em tempo de execução. Se as duas primeiras etapas não apontarem problemas, resta consultar o log do jogo.

## Diagnósticos do ChilloutVR (IDs CVR) [#chilloutvr-checks-cvr-ids]

O validador emite esses IDs com `source: "cvr"`, e o significado de cada ID é fixo. No modo automático, vale a primeira severidade indicada para cada verificação. Ao selecionar um tipo de conteúdo (`world`, `prop` ou `avatar`), passa a valer a segunda severidade nas verificações específicas do tipo de conteúdo (`CVR0101` a `CVR0104`).

| ID | Severidade | Significado | Correção |
| --- | --- | --- | --- |
| `CVR0001` | Erro | Há um delimitador sem par (`{` `(` `[`) ou falta fechar uma string, uma string interpolada, um literal de caractere ou um comentário de bloco. | Feche o delimitador ou literal indicado na mensagem. É comum que os erros seguintes desapareçam depois dessa correção. |
| `CVR0002` | Erro | Uma diretiva `using` referencia um namespace indisponível na sandbox, como `System.IO`, `System.Net` ou `System.Runtime.InteropServices`. | Remova o `using` e o código que depende dele. Consulte [APIs não expostas](api/not-exposed.md) para encontrar alternativas. |
| `CVR0003` | Erro | O script usa um tipo que não está disponível na sandbox, como `UnityEngine.Application` ou `System.IO.File`. | Use uma alternativa com binding, como `FileStorage` no contexto de um mundo em vez de `File`. |
| `CVR0004` | Erro | Uso de `[DllImport]`. O módulo não pode carregar bibliotecas nativas. | Remova o atributo. O módulo não oferece interoperabilidade com código nativo. |
| `CVR0005` | Aviso | Uso de reflexão com `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` ou `dynamic`. A build padrão define `IlcDisableReflection`. | Substitua o trecho por um `switch` ou uma tabela de delegates, ou ative `enableReflection` no `CCKWasmProjectDescriptor`, considerando que o módulo ficará maior. |
| `CVR0006` | Erro | Uma classe deriva de `MonoBehaviour`. | Use `WasmScripting.WasmBehaviour` como classe base. |
| `CVR0007` | Aviso | Nenhuma classe do arquivo deriva de `WasmBehaviour`, por isso a coleta de scripts para a build não encontra comportamentos para executar. | O aviso é esperado em arquivos auxiliares. Nos demais casos, faça a classe do script derivar de `WasmBehaviour`. |
| `CVR0008` | Aviso | A declaração de uma classe `WasmBehaviour` ou de um tipo com `[WasmSerialized]` está sem o modificador `partial`. | Use `public partial class` na declaração. Para uma classe `WasmBehaviour`, a compilação também falha com `CS0260`. |
| `CVR0009` | Aviso | Um evento do Unity que o WASM nunca dispara, como `OnGUI` ou `OnApplicationQuit`. O método tem implementação vazia em `WasmBehaviour`. | Transfira a lógica para um evento que o WASM dispare. Consulte [Eventos](events.md). |
| `CVR0010` | Informação | Lista os eventos do Unity implementados pelo script. | Nenhuma correção necessária. Confira se todos os eventos esperados constam na lista, pois nomes digitados incorretamente ficam de fora. |
| `CVR0011` | Informação | Lista os eventos do jogo implementados pelo script. | Siga a orientação de `CVR0010`. |
| `CVR0012` | Erro | O script chama um membro de um tipo da API do CVR que não consta nas implementações vazias do CCK. O diagnóstico lista os métodos existentes e indica o mais próximo. | Use um dos métodos indicados. Não invente métodos auxiliares. |
| `CVR0013` | Aviso | O tipo do Unity está disponível para scripts, mas o jogo não oferece o membro usado. O diagnóstico sugere o membro mais próximo. | Corrija o nome ou escolha um membro com binding na lista de [Bindings disponíveis](api/bindings-surface.mdx). |
| `CVR0014` | Aviso | Uma variável local tem um tipo que não tem binding, não consta no CCK nem está declarado no script. | Adicione o `using` que falta ou verifique o tipo com todos os scripts reunidos (veja `CS0246` abaixo). |
| `CVR0015` | Aviso | O mesmo problema ocorre com o tipo de um campo. | Siga a orientação de `CVR0014`. |
| `CVR0016` | Informação | Um campo privado não tem `[SerializeField]` nem `[WasmSerialized]`, por isso não recebe valores do editor. No jogo, começa com o valor definido pelo inicializador do campo. | Para configurar o campo no Inspector, adicione `[SerializeField]`. Campos que armazenam apenas o estado em tempo de execução não precisam do atributo. Consulte [Serialização](serialization.md). |
| `CVR0017` | Aviso | O script faz referência a `UnityEngine.UI.Button`. O módulo WASM do CCK não contém o tipo `Button`, por isso declarar um campo ou uma variável do tipo `Button` também causa uma falha na build do CCK com `CS0246`. | No Inspector, conecte o evento On Click do botão a um método com `[ExternallyVisible]`. Para alterar `interactable` pelo script, declare o campo como `Selectable` e arraste o botão para o campo. |
| `CVR0018` | Informação | Um método público de instância, com retorno `void` e no máximo um argumento, que não trata um evento. Se um UnityEvent chamar o método, ele precisa de `[ExternallyVisible]`. | Adicione `[ExternallyVisible]` a todos os métodos chamados por um botão, Toggle ou `CVRInteractable`. |
| `CVR0019` | Aviso | O atributo `[ExternallyVisible]` está em um método que não é público. | Declare o método como `public`. |
| `CVR0020` | Aviso | O método com `[ExternallyVisible]` recebe mais de um argumento, mas as chamadas persistentes passam zero ou um. | Faça o método receber um único argumento do tipo `int`, `float`, `string`, `bool` ou `Object`. |
| `CVR0021` | Aviso | Um método indicado em `TriggerScriptEvent("Name")` ou `SendCustomEvent("Name")` está sem o atributo `[ExternallyVisible]`, por isso a chamada pelo nome não consegue encontrá-lo. | Adicione `[ExternallyVisible]`. |
| `CVR0101` | Aviso, erro | Uso de uma API exclusiva de mundos em um prop ou avatar. O script carrega, mas a chamada fica sem efeito e retorna os valores padrão. | Envolva a chamada em um bloco `#if CVR_SCRIPTING_CONTEXT_WORLD` ou transfira a lógica para um mundo. |
| `CVR0102` | Aviso, erro | O jogo remove esse tipo de componente do conteúdo, por isso `GetComponent` nunca encontra uma instância. | Escolha um componente que conste na lista de permissões desse tipo de conteúdo. |
| `CVR0103` | Informação, erro | A API lança uma exceção nesse tipo de conteúdo. Na build atual do jogo, isso ocorre com qualquer membro que exija uma verificação de acesso em um script de avatar. | Evite a chamada nesse tipo de conteúdo. Consulte [Permissões](permissions.md). |
| `CVR0104` | Informação, aviso | Parte de uma API funciona nesse tipo de conteúdo. O jogo pode manter um componente apenas no avatar do jogador local, ou oferecer somente algumas sobrecargas de um membro para props e avatares (em um prop, só funciona o construtor `new Texture2D(...)` com oito argumentos). | Use a sobrecarga indicada na mensagem ou considere que o componente estará ausente nas cópias dos outros jogadores. |

O campo `success` da resposta é falso assim que há um diagnóstico com severidade de erro, independentemente da origem. Como as verificações do CVR analisam um arquivo por vez, uma referência a um tipo declarado em outro script gera `CVR0014` ou `CVR0015` se todos os arquivos não forem enviados juntos em `files`.

## Erros do compilador C# [#c-compiler-errors]

Os diagnósticos de `roslyn` resultam da compilação do script com o módulo WASM do CCK, por isso correspondem aos erros que o Unity exibe durante a build do CCK. A tabela reúne os mais comuns entre criadores, com as mensagens reais do validador e a causa de cada erro no ChilloutVR.

| ID | Mensagem (abreviada) | Causa no ChilloutVR | Correção |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | O gerador de código-fonte do CCK acrescenta uma segunda declaração `partial` a cada `WasmBehaviour` para cuidar da serialização e do disparo de eventos. | Declare a classe com `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | Erro de digitação ou uso de um membro ausente do módulo WASM do CCK. O validador também emite `CVR0013` com uma sugestão. | Use o membro sugerido ou consulte a lista de [Bindings disponíveis](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | O tipo da API do CVR não oferece o membro estático indicado. O validador também emite `CVR0012` com a lista dos métodos existentes. | Escolha um método da lista. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | Falta uma diretiva `using` ou a compilação deixou de fora outro script em que o tipo foi declarado. | Adicione o `using`. No validador, envie todos os scripts em `files`. No Unity, confira se o outro script está em um `WasmBehaviour` na hierarquia ou se consta em `includedScripts` no `CCKWasmProjectDescriptor`. Classes auxiliares que não são comportamentos precisam constar nessa lista. |
| `CS0103` | The name 'Application' does not exist in the current context | Uma variável não foi declarada ou o adaptador não contém um tipo do Unity. Nesse último caso, a compilação do editor do Unity aceita o tipo, mas a compilação WASM falha. O validador também emite `CVR0003` para tipos indisponíveis na sandbox. | Declare a variável ou substitua o tipo por outro com binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | Incompatibilidade de tipos, muitas vezes causada por uma suposição incorreta sobre o tipo de retorno de um método do CVR. | Confira a assinatura na página [API do CVR](api/cvr-bindings.md) e faça a conversão explícita. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | Os métodos de `WasmBehaviour` que tratam eventos do Unity são identificados pelo nome, sem sobrescrever métodos da classe base. | Remova o modificador `override` e declare o método como `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | A classe deriva de `MonoBehaviour`, cujo adaptador não oferece construtor sem parâmetros. O validador também emite `CVR0006`. O erro também ocorre quando o único construtor de um tipo com `[WasmSerialized]` exige parâmetros, pois o código gerado chama `new T()`. | Use `WasmBehaviour` como classe base ou adicione um construtor público sem parâmetros ao tipo serializado. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | O construtor sem parâmetros de um tipo com `[WasmSerialized]` é privado. O validador também emite `WASM0001`. | Torne o construtor público. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | O gerador de código-fonte do CCK emite o diagnóstico quando não consegue acessar o construtor sem parâmetros de um tipo `WasmBehaviour` ou de um tipo com `[WasmSerialized]`. O jogo cria os comportamentos com `new T()`. | Remova o construtor ou torne-o público. Coloque o código de inicialização em `Awake` ou `Start`, fora do construtor. |

Avisos como `CS0169` (um campo nunca é usado) não interrompem a build. O módulo WASM 0.0.86 do CCK define apenas `WASM0001` como ID de diagnóstico do gerador.

## Falhas de build no Unity [#build-errors-in-unity]

Ao gerar uma build ou enviar conteúdo, o CCK coleta os scripts, instala o conjunto de ferramentas de compilação se necessário e executa `dotnet publish`. A página [Pipeline de build](build-pipeline.md) descreve as etapas e o projeto gerado. As mensagens a seguir ajudam a identificar onde ocorreu uma falha.

A barra de progresso indica a etapa atual. "Installing .NET SDK", "Installing WASI SDK" e "Installing CCK Wasm Module" correspondem a downloads feitos uma única vez para `ChilloutVR/CVRBuildTools/`, na pasta local de dados de aplicativos. "Compiling Wasm" junto de "Compiling Scripts" indica que a compilação está em andamento. Quando aparece "Importing Compiled Wasm Module", a compilação já terminou.

O CCK lê a saída padrão e a saída de erro padrão do compilador linha por linha. Uma linha que contém `: warning ` é registrada como aviso. Uma linha que contém `: error ` é registrada como erro, qualquer que seja o ID. Isso inclui `error CS`, `error NETSDK` e `error WASM0001` do gerador de código-fonte. A build falha quando há uma linha de erro ou quando `dotnet publish` termina com código de saída diferente de 0. O CCK lança então uma `WasmCompilationException` com o código de saída e todas as linhas de saída que não são avisos, seguida de uma caixa de diálogo com o título "Script Compilation Failed" e a mensagem "Check logs for more info." A causa da falha fica nas linhas vermelhas do Console e no texto da exceção, pois a caixa de diálogo nunca informa o motivo.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Procure o ID nas tabelas anteriores ou cole o script no validador, que informa o mesmo erro com a linha e a coluna correspondentes.

As linhas de saída que não são avisos nem erros só aparecem no Console quando a opção "Verbose Wasm Build" está ativa na aba Settings do painel de controle do CCK. Quando a build falha, o texto da exceção inclui essas linhas mesmo com a opção desativada. Se a compilação terminar com sucesso, mas o arquivo `Assets/WasmModule.wasm` estiver ausente ou não puder ser importado, a build é interrompida com uma `FileNotFoundException` que identifica o arquivo.

Antes da versão 4.0.3-Preview.2-WASM do CCK, apenas as linhas com `error CS` ou `error NETSDK` eram consideradas erros, e o código de saída era ignorado. Um erro `WASM0001` permitia, portanto, que a build prosseguisse com o arquivo `Assets/WasmModule.wasm` já presente. Conteúdos gerados com versões antigas do CCK podem chegar ao jogo com um módulo desatualizado ou sem módulo. Se uma alteração no script não surtir efeito no jogo ou se o log contiver `No WasmModuleAsset found`, gere uma nova build com o CCK atual.

Problemas de download aparecem como `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` ou `Failed to install latest CCK Wasm Module`, seguidos da exceção (geralmente um erro de rede durante o download) e da mesma caixa de diálogo. Verifique se o editor consegue acessar `dot.net`, `github.com` e `files.chilloutvr.net` e gere uma nova build. O CCK verifica o código de saída do script de instalação do .NET e do comando `tar` que extrai o WASI SDK. Se um deles falhar, a exceção informa o comando, o código de saída e a saída produzida. Se a instalação ainda deixar uma pasta inutilizável, exclua a pasta `local-dotnet` de dentro de `CVRBuildTools` e gere uma nova build. Faça o mesmo com `wasi-sdk` ou `CCKWasmModule` se o problema estiver nessas pastas. O CCK só instala o conjunto de ferramentas nas versões do editor para Windows e Linux. Se a primeira build travar ou aparecer `NETSDK1005`, consulte a [seção sobre falhas durante a build em Solução de problemas](troubleshooting.md#build-time).

Durante a build, o CCK também registra uma linha `[RewireUnityEvents]` para cada chamada persistente de UnityEvent que tem um script como destino, como `Door.Open() -> TriggerScriptEvent`. Se um botão não responder, procure o destino da chamada no log. Uma linha terminada em `-> no-op (disabled)` ou um aviso `Unhandled argument mode` explica o motivo. A página [Redirecionamento de eventos do Unity](unity-events-rewiring.md) explica esse processo.

No modo de teste do CCK, o módulo é executado dentro do editor e as mensagens de `Debug.Log` aparecem no Console do Unity. Use esse modo para verificações rápidas e confirme o comportamento no jogo, pois as regras de propriedade e as verificações de acesso são diferentes, especialmente em scripts de avatar (veja [Permissões](permissions.md)). O armazenamento de arquivos também usa código mais recente que o do jogo (veja [Armazenamento de arquivos](file-storage.md#differences-in-the-current-game-build)).

## Depuração em tempo de execução no jogo [#runtime-debugging-in-the-game]

Quando o conteúdo está no jogo, todas as mensagens do jogo e do script vão para o log de execução do Unity. A página [Logs do jogo](/logs/) explica o log em geral. Esta seção trata dos registros produzidos por scripts WASM.

### Localização do log [#where-the-log-is]

Na build atual do jogo, o Unity grava `Player.log` no caminho de dados persistentes, que no ChilloutVR corresponde à pasta `ChilloutVR\ChilloutVR` dentro de `AppData\LocalLow`. As mensagens de erro do próprio jogo fazem referência ao log pelo caminho `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| Sistema | Pasta |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux com Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` na biblioteca do Steam em que o jogo está instalado |

A cada inicialização, o Unity cria um novo `Player.log` e renomeia o anterior para `Player-prev.log`. Por isso, salve o log antes de reiniciar o jogo. Se o jogo já foi reiniciado uma vez, o log da sessão com problema estará em `Player-prev.log`. Na segunda reinicialização, esse registro é perdido.

### Acesso à pasta de logs [#opening-the-logs-folder]

Há um botão no menu principal para abrir essa pasta. Abra Settings, selecione a categoria Support e pressione "Open Logs Folder". No Windows, o Explorador de Arquivos abre com `Player.log` selecionado. Com o Proton, o botão executa o Explorer do próprio Wine, que pode não abrir o gerenciador de arquivos do ambiente gráfico. Por isso, é mais fácil acessar diretamente a pasta indicada acima.

### Formato das mensagens no log [#what-the-log-looks-like]

As linhas registradas pelo próprio jogo incluem a data, a hora e o método que emitiu a mensagem, como em `2026-12-08 21:44:10 (WasmScriptingBridge.Initialize:36 | Info) Scene loaded, setting up Wasm scripting for all objects.` As linhas da classe `Debug` do Unity não têm data nem hora e costumam ser seguidas de algumas linhas do rastreamento de pilha.

`Debug.Log`, `Debug.LogWarning` e `Debug.LogError` têm bindings em todos os tipos de conteúdo e encaminham o texto sem alterações aos métodos `Debug.Log`, `LogWarning` e `LogError` do Unity. Como a linha não identifica o script que a gerou, comece cada mensagem com uma tag de log fácil de localizar, como `[Door]`. Registre também os valores de que o código depende (contexto de proprietário, IDs de jogadores e resultado de `WorldPermissions.CurrentPermissions`), pois uma mensagem como "cheguei aqui" só informa que o código chegou àquele ponto.

Quando o jogo recusa uma chamada ou ocorre uma falha na execução dela, o log recebe uma linha `threw ... dispatching to the wasm module to handle.` e o jogo repassa a exceção ao script. A seção [Exceções no script](#exceptions-in-your-script) mostra como isso aparece no log e como capturar a exceção.

### Exceções no script [#exceptions-in-your-script]

Quando uma chamada ao Unity ou ao CVR falha ou é recusada pelo jogo, o log recebe uma linha com o nome da chamada e o tipo da exceção, seguida da própria exceção. O nome que aparece é o nome interno que o jogo usa para a chamada: `FileStorage_fn_FileExists_1` corresponde a `FileStorage.FileExists`, e `Transform_set_position_1` é o acessor de escrita de `transform.position`.

```text
FileStorage_fn_FileExists_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
WasmScripting.WasmAccessDeniedException: File Storage API is currently not permitted.
You must request permissions from the user and the user must accept.
```

Em seguida, a chamada lança uma exceção no script. O que o `catch` recebe depende de como o CCK gerou o módulo.

| Build | O que o `catch` recebe |
| --- | --- |
| Release: Build & Test e envios, a menos que Enable Debugging esteja ativo | Para qualquer exceção lançada pelo jogo, uma `WasmScripting.WasmRemoteException` com a mensagem do jogo, independentemente do tipo indicado no log. As exceções lançadas pelo próprio código do script mantêm seus tipos. |
| Debug: modo de teste do CCK no Unity ou Enable Debugging no `CCKWasmProjectDescriptor` | Um wrapper para cada exceção lançada dentro do código do script, com a exceção real em `InnerException`. A propriedade `Message` do próprio wrapper não traz informações úteis, e um `catch` de um tipo específico nunca corresponde à exceção recebida. |

Capture, portanto, `Exception` e consulte `e.GetBaseException()`, que fornece a exceção real nos dois tipos de build.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeMove : WasmBehaviour
{
    public Transform target;

    public void MoveTarget(Vector3 position)
    {
        try
        {
            target.position = position;
        }
        catch (Exception e)
        {
            // GetBaseException() is the real exception in Debug and Release builds.
            // For a call the game refused, its message is the game's own text.
            Debug.LogWarning("[SafeMove] " + e.GetBaseException().Message);
        }
    }
}
```

Não use `WasmRemoteException` nem `WasmAccessDeniedException` em um `catch`. O Unity também compila os scripts com a cópia da API incluída no CCK, mas essa cópia não contém `WasmRemoteException`, o que causa uma falha na compilação do Unity. Na build WASM, `WasmAccessDeniedException` não faz parte do namespace `WasmScripting`, por isso a build do CCK falha com `CS0246`.

A build Debug também ajuda a investigar exceções que não foram capturadas. A mensagem de erro no log identifica a exceção original e lista as instruções do código pelas quais a execução passou, com o arquivo e a linha de cada uma. Ative Enable Debugging durante a investigação de um bug e desative a opção antes de enviar o conteúdo, pois a build Debug não é otimizada e executa operações adicionais em cada instrução.

Se nenhuma parte do código capturar uma exceção, o ambiente de execução do script a captura ao final do evento, registra um erro e mantém o conteúdo em execução. Nos eventos executados a cada quadro, isso afeta mais de um comportamento. Todos os comportamentos ativos recebem `Update` (assim como `LateUpdate`, `FixedUpdate` e as fases posteriores) em uma única passagem, um após o outro, em uma ordem que o criador não pode controlar (veja [Ordem de execução](events.md#execution-order)). Uma exceção em um deles encerra essa passagem, e os comportamentos que ainda não foram chamados perdem aquele quadro. Capture as exceções nas chamadas ao jogo feitas em código executado a cada quadro. Há dois casos especiais. Uma exceção de `OnWorldPermissionsChanged` não é capturada automaticamente, por isso o evento para no script que a lançou e o log mostra uma `TrapException` no lugar da exceção original (veja [Permissões de mundo](world-permissions.md#when-your-script-learns-the-answer)). Uma exceção em `OnAfterDeserialize`, em um construtor ou em um inicializador de campo interrompe o módulo inteiro (veja [Execução de scripts](architecture.md#when-your-script-throws)).

### Mensagens para localizar no log [#log-lines-to-search-for]

| Mensagem a buscar | Significado | Ação |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Registrada para cada mundo durante o carregamento, antes de os scripts começarem a ser executados. | Se aparecer `World processing was done late` em vez dessa mensagem, consulte a linha correspondente. |
| `Registering wasm for` | Um prop ou avatar com scripts está sendo preparado. | Se a mensagem estiver ausente, o prop ou avatar foi enviado sem scripts. |
| `No WasmModuleAsset found on` | A build do conteúdo incluiu scripts, mas não o módulo compilado, por isso nenhum script é executado. | Gere uma nova build com o CCK atual e corrija todos os erros apontados (veja as orientações acima). |
| `World processing was done late, WASM will not be available for this world.` | O jogo pulou a preparação dos scripts do mundo inteiro. | A falha não foi causada pelo script. Entre novamente no mundo. |
| `requires Self scope, the target object is ExternalContent` | `WasmAccessDeniedException`: o script tentou modificar um objeto fora do mundo, prop ou avatar ao qual pertence. | Modifique apenas objetos do mesmo conteúdo que o script. Consulte [Permissões](permissions.md). |
| `requires Self owner context, this script runs as Other` | A chamada só funciona no cliente do proprietário, como o de quem colocou o prop na cena. | Verifique `WasmUtils.GetOwnerContext()` antes da chamada ou envie uma mensagem de rede ao proprietário. |
| `this script runs as None` | Um script de avatar acionou uma verificação de acesso. Na build atual do jogo, todas essas verificações falham. | Restrinja a lógica do avatar a chamadas sem verificação de acesso ou transfira essa lógica para um prop ou mundo. |
| `File Storage API is currently not permitted.` | Um script de mundo chamou `FileStorage` antes de o usuário conceder a permissão. | Solicite a permissão com `WorldPermissions.Request` e aguarde `OnWorldPermissionsChanged`. Consulte [Permissões de mundo](world-permissions.md). |
| `only https protocol is allowed in http api` | Uma solicitação de permissão de mundo incluiu um endereço que não usa HTTPS. | Use apenas endereços `https://`. |
| `WasmVM threw a trap exception:` | Uma chamada foi interrompida durante a criação dos comportamentos do conteúdo e a restauração de seus campos. Os scripts do conteúdo ficam marcados como encerrados por falha e não recebem mais eventos. | Leia a mensagem. Mantenha curtos os construtores e os inicializadores de campos. |
| `TrapException` | Uma chamada foi interrompida porque excedeu o [limite de processamento](limits.md#compute-budget), porque o script encontrou um erro fatal ou porque uma exceção não foi capturada em `OnWorldPermissionsChanged`. Quando o código é interrompido por exceder o limite de processamento, a execução não se recupera. Cada chamada posterior a esse conteúdo registra outra interrupção até que o conteúdo seja carregado novamente. | Distribua o processamento mais pesado por vários quadros e capture as exceções em `OnWorldPermissionsChanged`. |
| `threw NullReferenceException` | O script chamou um membro de um objeto que já foi destruído. | Verifique `obj == null` (ou `obj.IsDestroyed()`) antes de usar uma referência armazenada. |
| `InvalidOperationException` com `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` ou `Global shader properties must use an id` | Uma proteção rejeitou os argumentos. | Respeite as restrições das [proteções](limits.md#guards). |
| `NotImplementedException` | A chamada existe, mas ainda não está implementada nesta build, como nos casos de `World.Name` e `Player.SetOriginPosition`. | Adote outra abordagem. Consulte a [API do CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | O script chamou `CVRUtils.CrashVM()`, que interrompe os scripts do conteúdo. | A mensagem é esperada se a chamada foi intencional. |
| `No WasmBehaviour Exists With Id:` | O conteúdo solicitou um comportamento ausente do módulo, geralmente porque o módulo é mais antigo que a cena. | Gere uma nova build para que o módulo corresponda ao conteúdo. |
| `Destroying the wrapper.` | A instanciação de um objeto com scripts falhou, e o jogo removeu o objeto. | Leia a exceção registrada em seguida. |
| `Failed to stub unresolved import` | O jogo não conseguiu preparar uma das chamadas usadas pelo módulo. | Gere uma nova build com o CCK atual. |
| `Failed to load cached Wasm module` ou `Failed to cache Wasm module for asset` | A falha ocorreu apenas no cache do módulo. O módulo é compilado a partir do bundle. | Isoladamente, a falha é inofensiva. |
| `[Outbound] Dropped` | O envio de um lote de mensagens de rede lançou uma exceção, e as mensagens foram perdidas. | Reduza o volume de mensagens enviadas e consulte [Rede](networking.md). |

Algumas falhas não deixam registros no log. Uma chamada exclusiva de mundos feita em um prop ou avatar fica sem efeito. Uma mensagem de rede com mais de 8113 bytes ou que ultrapasse o limite de 256 KB da fila é descartada sem registro. Um UnityEvent nunca chama um método sem `[ExternallyVisible]`, e não há nenhum registro quando o jogador ignora uma solicitação de permissão. Nesses casos, só é possível investigar a partir do validador e das mensagens com tag registradas pelo script via `Debug.Log`.

## Orientações para assistentes de IA [#for-ai-assistants]

Ao criar scripts de ChilloutVR para outra pessoa, siga estas etapas em todos os casos.

1. Pergunte a que tipo de conteúdo o script se destina ou identifique isso pelo contexto. A escolha entre mundo, prop e avatar determina quais APIs funcionam.
2. Escreva o script usando apenas as APIs documentadas. Confira cada membro do CVR e do Unity no explorador de [Bindings disponíveis](api/bindings-surface.mdx), na [API do CVR](api/cvr-bindings.md) ou no validador. Não invente APIs, sobrecargas nem métodos auxiliares.
3. Se houver acesso à cvr.wiki, valide o script. Chame a ferramenta `validate_script` no servidor MCP em `https://cvr.wiki/api/mcp` ou faça um `POST https://cvr.wiki/api/validate` com um cabeçalho `User-Agent` que identifique o cliente e com `target` definido para o tipo de conteúdo. Envie juntos em `files` os scripts que se referenciam entre si. Corrija todos os diagnósticos com severidade de erro e repita a validação até que `success` seja verdadeiro. Se `compiler` retornar `unavailable`, informe que não foi possível verificar a compilação do C#.
4. Se a cvr.wiki estiver inacessível, não insista. Muitas sandboxes de IA só permitem acesso a uma lista fixa de sites, por isso a requisição falha antes de sair do ambiente. Entregue o script à pessoa e peça que cole o código no [Validador de scripts](validator.mdx) e encaminhe os erros apontados. No claude.ai, a pessoa também pode adicionar `cvr.wiki` aos domínios permitidos nas configurações ou adicionar `https://cvr.wiki/api/mcp` como conector personalizado.
5. Confira também os avisos. Os diagnósticos `CVR0101`, `CVR0102` e `CVR0103` indicam que o script compila, mas fica sem efeito ou falha em algum tipo de conteúdo. Já `CVR0018` e `CVR0021` indicam a ausência de `[ExternallyVisible]`.
6. Com base no campo `summary`, informe à pessoa em quais tipos de conteúdo o script funciona e o que precisa ser configurado no Inspector (conexões de UnityEvents, `includedScripts` e permissões de mundo).

Quando a pessoa relatar que o script compila, mas não funciona no jogo, peça o log antes de levantar hipóteses.

1. Pergunte em que tipo de conteúdo o script está (mundo, prop ou avatar), se a pessoa é proprietária do conteúdo (se colocou o prop na cena ou enviou o mundo), qual era o resultado esperado e o que aconteceu de fato.
2. Use a mensagem abaixo para orientar a pessoa na coleta do log.
3. Procure no log as mensagens da [tabela acima](#log-lines-to-search-for), as tags das mensagens de `Debug.Log` adicionadas ao script e os nomes das classes e dos métodos.
4. Se o log não fornecer pistas, adicione mensagens de `Debug.Log` com tags antes e depois do trecho com problema, valide novamente o script e peça um novo log.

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

O validador verifica se o script compila, mas não tem acesso à cena, às conexões no Inspector nem aos outros jogadores. Por isso, a compilação bem-sucedida não basta para afirmar que o script funciona. Recomende apenas APIs encontradas no explorador de bindings disponíveis ou no validador. Ao responder à pessoa, cite somente as linhas relevantes do log.

## Tópicos relacionados [#related]

A página do [Validador de scripts](validator.mdx) reúne o editor e a referência da API. A página [Solução de problemas](troubleshooting.md) organiza as falhas mais comuns por sintoma. [Pipeline de build](build-pipeline.md) explica a geração da build. As regras de execução que explicam as mensagens do log estão nas páginas [Limites](limits.md), [Permissões](permissions.md), [Ciclo de vida em tempo de execução](runtime-lifecycle.md) e [Rede](networking.md). As orientações para ferramentas de IA estão em [Criação de scripts com assistência de IA](ai-assisted-authoring.md).
