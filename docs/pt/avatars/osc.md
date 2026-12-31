---
title: "OSC e OSCQuery"
description: "Endereços OSC que o ChilloutVR recebe e envia: parâmetros e troca de avatar, entrada, ChatBox e rastreamento facial, além de portas e OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "6c745cd2124d"
---

O ChilloutVR executa um pequeno servidor OSC que permite a aplicativos no computador controlar os parâmetros do avatar, trocar de avatar, movimentar o jogador e digitar no ChatBox. O jogo também informa a esses aplicativos os valores dos parâmetros do avatar. Esta referência é útil para preparar avatares para ferramentas OSC (rastreamento facial, frequência cardíaca, visualizadores de música e aplicativos de controle) ou desenvolver ferramentas desse tipo. A página [Rastreamento facial via OSC](/avatars/osc-face-tracking/) detalha os nomes dos parâmetros de rastreamento facial e o bloco de dados faciais.

## Ativação do OSC [#turning-osc-on]

A opção Settings > Implementation > OSC > Enable OSC (configuração `ImplementationOSCServerEnabled`) vem ativada por padrão. Alterar essa opção inicia ou interrompe o servidor imediatamente, sem precisar reiniciar o jogo. A inicialização do jogo com `--safe-mode` desativa a opção e a salva nesse estado. Reative-a após uma sessão no modo seguro. Quando ocorre a desativação, o log registra `OSC has been disabled in the settings, this happens when starting the game in safe mode.`.

A mesma seção contém a opção Enable Verbose Logging (`ImplementationOSCVerboseLoggingEnabled`, desativada por padrão). Quando ativa, o log do jogo registra cada mensagem recebida e enviada, cada mensagem que nenhuma parte do servidor aceitou e o motivo da rejeição de um valor. Ative essa opção primeiro quando uma ferramenta parecer não produzir efeito. A seção [Teste da configuração](#testing-your-setup) lista as linhas que devem aparecer no log.

## Portas, host e argumentos de inicialização [#ports-host-and-launch-arguments]

O jogo recebe tráfego UDP em todas as interfaces de rede e usa o mesmo socket para enviar dados. Por isso, as respostas saem pela porta de escuta.

| Configuração | Padrão | Argumento de inicialização | Valores aceitos |
| --- | --- | --- | --- |
| Porta de escuta (recebimento pelo jogo) | `9000` | `--osc-listener-port=<port>` | `1` a `65535` |
| Endereço de envio (envio pelo jogo) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | Endereço IP ou nome de host resolvido uma única vez na inicialização (o primeiro endereço retornado é usado) |
| Porta de envio | `9001` | `--osc-sender-port=<port>` | `1` a `65535` |
| Prefixo do nome do serviço OSCQuery | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Qualquer texto não vazio |

O jogo registra valores inválidos ou fora do intervalo no log, ignora esses valores e mantém o padrão. Se outro programa já estiver usando a porta 9000, o servidor não inicia e o log orienta a escolher outra porta com `--osc-listener-port=`. Na Steam, adicione os argumentos em Propriedades > Geral > Opções de inicialização do jogo, por exemplo, `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Ao iniciar o servidor, o jogo também inicia um serviço OSCQuery. O nome do serviço é composto pelo prefixo, um hífen e seis dígitos hexadecimais aleatórios, como em `ChilloutVR-GameClient-3FA91C`, e muda a cada inicialização do servidor. `--osc-query-prefix=` substitui apenas o prefixo. O sufixo aleatório sempre é acrescentado. Alterar o prefixo ajuda quando aplicativos OSC procuram um nome de serviço específico e não reconhecem o ChilloutVR.

O jogo anuncia dois serviços por mDNS, `_oscjson._tcp` (o servidor HTTP) e `_osc._udp` (a porta de escuta do OSC), ambos em `127.0.0.1`. A descoberta se destina, portanto, a aplicativos no mesmo computador. Na inicialização, o jogo escolhe uma porta TCP livre para HTTP e a registra no log na linha que começa com `Starting OSCQuery Server on`.

| Solicitação HTTP | Retorno |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (porta de escuta), `OSC_TRANSPORT` (`UDP`) e as extensões compatíveis (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Árvore completa de endereços, com os nós `avatar`, `input` e `chatbox` |
| `GET /avatar` e qualquer nó abaixo dele | O nó solicitado, por exemplo, `/avatar/parameters/<name>` ou `/avatar/eyeheight` |
| `GET /input` e `/input/<name>` | O nó de entrada ou uma entrada específica |

Cada nó tem `FULL_PATH`, `ACCESS` (`0` sem acesso, `1` somente leitura, `2` somente escrita, `3` leitura e escrita), `TYPE` (`f`, `i`, `T` ou `s`), `VALUE` e, em alguns casos, `DESCRIPTION` e `RANGE`. O jogo reconstrói o nó do avatar a cada carregamento de avatar. Assim, `VALUE` contém os valores atuais dos parâmetros e `ACCESS` é `1` para parâmetros que o jogo protege contra escrita. `/avatar/profile/change` lista os nomes dos perfis do avatar atual em `RANGE`.

O jogo também procura outros aplicativos que anunciam `_oscjson._tcp`. Para cada um, lê `?HOST_INFO` e a árvore a partir da raiz e, em seguida, envia todas as mensagens de saída ao `OSC_IP` e à `OSC_PORT` do aplicativo, além do endereço normal de envio. Mensagens sob `/avatar` só são enviadas a aplicativos com um nó `avatar` na árvore. Quando o aplicativo deixa de ser anunciado por mDNS, o jogo para de enviar mensagens a ele.

O jogo ignora serviços cujo nome começa com `ChilloutVR-GameClient` (sem distinguir maiúsculas de minúsculas), pois correspondem a outros clientes do ChilloutVR, como um segundo cliente no mesmo computador. O jogo não envia mensagens a esses serviços e registra `Ignoring the service <name> because it's another ChilloutVR client` no log. Um cliente iniciado com outro valor em `--osc-query-prefix=` não se enquadra nesse critério e recebe o mesmo tratamento que qualquer outro aplicativo.

## Tipos de valor [#value-types]

| Tipo OSC | Tag | Uso no jogo |
| --- | --- | --- |
| Ponto flutuante de 32 bits | `f` | Parâmetros de ponto flutuante, eixos e altura dos olhos |
| Inteiro de 32 bits | `i` | Parâmetros inteiros, valores de emotes e alternâncias |
| Booleano | `T` ou `F` | Parâmetros booleanos, botões e sinalizadores do ChatBox |
| String | `s` | ID do avatar, nome do perfil, texto do ChatBox e nome do avatar |
| Bloco de dados binários | `b` | Bloco de dados faciais |
| Sem argumento | | `/avatar/parameters/<name>` sem argumento grava `1` |

O jogo aceita bundles e extrai as mensagens de cada um. A comparação de prefixos de endereços, como `/avatar/parameters/` e `/input/`, ignora diferenças entre maiúsculas e minúsculas. O jogo aplica as mensagens recebidas uma vez por quadro, um tipo de cada vez. As mensagens de um mesmo tipo (por exemplo, escritas de parâmetros de ponto flutuante) são aplicadas na ordem de chegada, mas cada tipo é processado em um lote distinto. Por isso, evite depender da ordem entre uma escrita de inteiro e uma de ponto flutuante no mesmo quadro. Quando chegam mais de 8192 mensagens de um mesmo tipo de parâmetro (ou 1024 de um mesmo tipo de entrada) em um quadro, o jogo descarta o excedente. Apenas os primeiros 128 valores de ponto flutuante de cada quadro também são encaminhados ao rastreamento facial.

## Endereços de avatar [#avatar-addresses]

Esses endereços afetam exclusivamente o avatar local.

### Endereços de recebimento [#received]

| Endereço | Argumentos | Efeito |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Um `f`, `i` ou `T`/`F`, ou nenhum argumento | Grava o parâmetro `<name>`, conforme descrito abaixo. |
| `/avatar/change` | ID do avatar em `s` (um GUID) | Troca para o avatar indicado e registra `Received OSC command to change avatar to <id>. Changing...` no log. O jogo ignora o comando durante os 3 segundos seguintes à última troca via OSC (o log avisa que o intervalo entre acionamentos ainda não terminou) ou se o texto não for um GUID. |
| `/avatar/profile/change` | Nome do perfil em `s` | Carrega o perfil de Advanced Avatar Settings indicado. `default` carrega os valores padrão. O jogo ignora nomes desconhecidos e lista no log os nomes dos perfis do avatar atual. |
| `/avatar/eyeheight` | Altura em metros em `f` | Define a altura dos olhos. Consulte [Escala](#scaling). |

### Endereços de envio [#sent]

| Endereço | Tipo | Momento do envio |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` ou `T`/`F`, conforme o parâmetro | Sempre que o parâmetro recebe um novo valor, conforme descrito abaixo. |
| `/avatar/change` | `s` | Quando um avatar termina de carregar ou muda o módulo ativo de rastreamento ocular ou da boca. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Logo após cada `/avatar/change`. |
| `/avatar/profile/change` | `s` | Ao carregar o avatar e a cada troca de perfil. Envia `default` quando não há perfil ativo. |
| `/avatar/eyeheight` | `f` | Ao carregar o avatar e quando a altura dos olhos muda. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Ao carregar o avatar e ao sair de um mundo. Sempre informam `0.2` e `5`, os limites do controle deslizante no jogo, pois os mundos não podem definir limites próprios na build atual. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Nos mesmos casos da linha anterior. Sempre `true` na build atual. |

### Endereços exclusivos do OSCQuery [#oscquery-only]

`/avatar/name` é uma string de somente leitura com o nome do avatar atual. O jogo nunca envia esse valor como mensagem. Consulte-o pelo OSCQuery, que o atualiza quando o nó do avatar é reconstruído. `/avatar/avatarfullfacetracking` também pode ser lido por esse serviço.

### Parâmetros [#parameters]

O texto após `/avatar/parameters/` corresponde ao nome exato do parâmetro do Animator, inclusive as barras (`/avatar/parameters/v2/JawOpen` se refere a um parâmetro chamado `v2/JawOpen`) e a distinção entre maiúsculas e minúsculas. O jogo procura o nome no Animator do avatar local. Se o avatar não declarar o parâmetro, o jogo descarta a mensagem sem erro, mesmo com o log detalhado ativado. Ainda assim, os valores de ponto flutuante são encaminhados aos módulos de rastreamento facial, o que permite o rastreamento via OSC em avatares que não declaram todas as formas de expressão facial (consulte [Rastreamento facial via OSC](/avatars/osc-face-tracking/)). O jogo rejeita mensagens com mais de um argumento ou com um argumento do tipo string.

O jogo converte o valor para o tipo declarado do parâmetro:

| Tipo de parâmetro | Valor gravado por OSC |
| --- | --- |
| Float | O próprio número. `T` equivale a `1` e `F` a `0` |
| Int | Número arredondado para o inteiro mais próximo |
| Bool | `true` quando o valor é igual ou superior a `0.5` |
| Trigger | Dispara quando o valor é igual ou superior a `0.5` e é redefinido com valores menores |

A escrita via OSC passa pelo mesmo mecanismo de escrita de parâmetros que o menu de Advanced Avatar Settings, por isso os menus também são atualizados (consulte os detalhes em [Escrita de parâmetros](/avatars/parameter-setters/)). A sincronização da alteração com os outros jogadores depende do parâmetro:

| Parâmetro | Escrita via OSC | Visível para os outros jogadores |
| --- | --- | --- |
| Nome comum em um avatar com Advanced Avatar Settings ativadas, dentro do limite de sincronização | aplicada | sim |
| Nome que começa com `#` | aplicada | não, apenas local |
| Trigger | aplicada | não, triggers nunca são sincronizados |
| Acima do limite de sincronização ou avatar com Advanced Avatar Settings desativadas | aplicada | não |
| Um dos parâmetros principais (`GestureLeft`, `Grounded` e outros) ou um parâmetro controlado por uma curva de animação | ignorada | |

A tabela segue as regras descritas em [Parâmetros do Animator](/avatars/animator-parameters/) e [Sincronização e perfis do AAS](/avatars/aas-bookkeeping/). Valores gravados via OSC nunca são salvos automaticamente em um perfil. O perfil armazena os valores das entradas do menu no momento em que é salvo.

O jogo informa o valor de um parâmetro declarado sempre que ele muda de fato por meio do mecanismo de escrita de parâmetros do próprio jogo. Isso inclui parâmetros principais como `GestureLeft` ou `MovementY`, alterações pelo menu, drivers do Animator, fluxos de parâmetros, triggers, Lua e os valores gravados via OSC que o jogo envia de volta. Uma escrita que apenas repete o último valor não é informada, assim como qualquer operação que defina valores diretamente no `Animator` do Unity. O jogo só envia um parâmetro quando o valor difere do último enviado e limpa esse registro ao trocar de avatar. Assim, após uma troca, o jogo volta a informar cada valor à medida que é gravado.

## Escala [#scaling]

`/avatar/eyeheight` solicita uma altura dos olhos em metros. O jogo ignora a solicitação se o número não for finito. Caso contrário, limita o valor ao intervalo de `0.01` a `10000` metros. Esse intervalo é maior que o de `0.2` a `5` metros permitido pelo controle deslizante no jogo, que corresponde aos valores informados por `/avatar/eyeheightmin` e `/avatar/eyeheightmax`. Na build atual, os mundos não podem restringir nenhum dos dois intervalos (consulte [Intervalo](/avatars/scaling-and-culling/#range)). A página [Escala e culling](/avatars/scaling-and-culling/) explica como a altura determina a escala do avatar.

## Rastreamento facial [#face-tracking]

`/tracking/face/v1` aceita um único argumento do tipo bloco de dados binários de exatamente 102 bytes, um byte por forma de Unified Expressions. O jogo ignora mensagens nesse endereço com qualquer outro formato e usa apenas o bloco mais recente em cada quadro. Os módulos OSC de rastreamento ocular e da boca leem esses dados. Os valores de ponto flutuante usados no rastreamento facial também podem chegar por `/avatar/parameters/`.

O jogo envia `/avatar/avatarfullfacetracking` como `true` quando o avatar atual tem um componente [CVR Face Tracking](/cck/components/cvr-face-tracking), nenhum parâmetro sincronizado tem um nome com prefixo `v2/` (ou contém `/v2/`) e um dos módulos OSC de rastreamento ocular ou da boca está em execução. O aplicativo que envia os dados pode consultar esse sinalizador para escolher entre o bloco de dados faciais e os parâmetros individuais. A ordem dos bytes do bloco, os nomes dos parâmetros e as entradas adicionais com prefixo `v2/` listadas pelo OSCQuery estão em [Rastreamento facial via OSC](/avatars/osc-face-tracking/).

## Endereços de entrada [#input-addresses]

`/input/<name>` alimenta uma fonte de entrada que funciona em conjunto com o teclado e os controles. Os nomes são reconhecidos independentemente de maiúsculas e minúsculas. Cada valor permanece ativo até o envio de um novo valor. Assim, um botão continua pressionado até receber `F` ou `0`.

### Eixos [#axes]

Um eixo aceita um valor de ponto flutuante, um inteiro ou uma string numérica, limitado ao intervalo de `-1` a `1`.

| Nome | Efeito |
| --- | --- |
| `Horizontal` | Move para a esquerda (valor negativo) e para a direita (valor positivo). |
| `Vertical` | Move para trás (valor negativo) e para a frente (valor positivo). Também alimenta as entradas de aceleração e frenagem. |
| `LookHorizontal` | Vira para a esquerda e para a direita. Só funciona no modo desktop. |
| `LookVertical` | Move o olhar para baixo e para cima. Só funciona no modo desktop. O movimento é ajustado conforme a sensibilidade do mouse. |
| `MoveHoldFB` | Valor de rolagem usado para empurrar e puxar objetos segurados. |
| `GripLeftValue`, `GripRightValue` | Empunhadura analógica, limitada novamente ao intervalo de `0` a `1`. |

### Botões [#buttons]

Um botão aceita `T`/`F`, um inteiro `0` ou `1`, um valor de ponto flutuante `0` ou `1`, ou as strings `0`, `1`, `true` ou `false`. O jogo rejeita qualquer outro valor. A maioria dos botões atua no momento do acionamento (a passagem de solto para pressionado).

| Nome | Efeito |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Move enquanto pressionado, somando o comando aos eixos. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Vira enquanto pressionado. Só funciona no modo desktop. |
| `Jump` | Salta enquanto pressionado. No modo de voo, também faz subir. |
| `Run` | Corre enquanto pressionado. |
| `Crouch`, `Prone` | Alterna a posição agachada ou deitada ao pressionar. No modo de voo, `Crouch` também faz descer enquanto pressionado. |
| `UseLeft`, `UseRight` | Interage com a mão correspondente por meio do gatilho. |
| `GrabLeft`, `GrabRight` | Aciona a empunhadura da mão correspondente. `GrabLeft` só funciona em VR. |
| `DropLeft`, `DropRight` | Força a soltura do objeto que o jogador está segurando. No modo desktop, ambos soltam o único objeto segurado. |
| `QuickMenuToggleLeft` | Abre ou fecha o Quick Menu. |
| `QuickMenuToggleRight` | Abre ou fecha o Main Menu. |
| `Voice` | Funciona como a tecla de voz. O jogo recebe tanto o acionamento quanto o estado pressionado, permitindo manter a tecla pressionada para falar ou alternar o microfone. |
| `IndependentHeadTurn` | Permite girar a cabeça de forma independente enquanto pressionado. Pressione duas vezes rapidamente para alternar esse modo. |
| `Zoom` | Aplica zoom enquanto pressionado. |
| `Reload` | Recarrega os menus e o HUD. |
| `ToggleNameplates`, `ToggleHUD` | Alterna a exibição das placas de identificação ou do HUD. |
| `SwitchMode` | O jogo aceita o comando, mas a build atual não executa nenhuma ação. |
| `ToggleFlightMode` | Ativa ou desativa o voo. |
| `Respawn` | Faz o jogador reaparecer. |
| `ToggleCamera` | Ativa ou desativa a câmera portátil. |
| `ToggleSeated` | Ativa ou desativa o modo de jogo sentado. |
| `PanicButton` | Oculta os avatares dos demais jogadores e remove todos os props. Pode ser necessário entrar novamente na instância para restaurá-los. |
| `QuitGame` | Encerra o jogo. |

### Valores [#values]

Um valor aceita um número de ponto flutuante, um inteiro ou uma string numérica. O jogo só o aplica quando ele difere do valor enviado anteriormente.

| Nome | Tipo no OSCQuery | Efeito |
| --- | --- | --- |
| `Emote` | `i` | Reproduz o emote indicado pelo número (o valor inicial é `-1`, por isso o primeiro `0` também conta como alteração). |
| `Toggle` | `i` | Define o estado de alternância. |
| `GestureLeft`, `GestureRight` | `f` | Define o valor do gesto da mão correspondente, na escala descrita em [Gestos das mãos](/avatars/hand-gestures/). |

Os 44 nomes de entrada aparecem no OSCQuery sob `/input` como nós de somente escrita.

## ChatBox [#chatbox]

O ChatBox tem dois endereços. Ambos exigem que o ChatBox e a opção Settings > Audio & Comms > ChatBox > Enable OSC Msgs (`ChatBoxOSCMessagesEnabled`, ativada por padrão) estejam ativos. Jogadores que desativam essa opção também deixam de ver as mensagens OSC de outras pessoas, a menos que configurem uma exceção por usuário.

| Endereço | Argumentos | Efeito |
| --- | --- | --- |
| `/chatbox/input` | Mensagem em `s`, envio imediato em `T`/`F`, seguido dos argumentos opcionais de notificação sonora em `T`/`F` (desativada por padrão), exibição no balão do ChatBox em `T`/`F` (ativada por padrão) e exibição na janela do histórico em `T`/`F` (desativada por padrão) | Com o envio imediato desativado, abre o teclado com o texto preenchido. Com o envio imediato ativado, envia a mensagem diretamente. |
| `/chatbox/typing` | Estado de digitação em `T`/`F`, seguido de notificação sonora opcional em `T`/`F` (desativada por padrão) | Mostra ou oculta o indicador de digitação acima do jogador. |

Os sinalizadores precisam ser valores booleanos. O jogo rejeita inteiros. Uma mensagem para o ChatBox com número ou tipo incorreto de argumentos gera um aviso no log que começa com `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping` ou `Attempted to set ChatBox typing notify value` e identifica o argumento inválido, mesmo com o log detalhado desativado. As mensagens enviadas dessa forma seguem os limites normais do ChatBox: até 256 caracteres, até 1300 bytes após a codificação (um caractere fora do conjunto ASCII ocupa até 4 bytes) e até 4 mensagens em qualquer intervalo de 10 segundos (o jogo descarta o excedente sem aviso). O jogo remove caracteres de controle, exceto quebras de linha e tabulações, e os outros jogadores veem as mensagens OSC em um balão verde-azulado.

## Exemplo de ferramenta simples [#a-minimal-tool]

Este exemplo em Python usa o pacote `python-osc`. Ele define um parâmetro de ponto flutuante e um booleano no avatar e envia uma mensagem pelo ChatBox. `HairColor-r` e `HatOn` representam parâmetros declarados pelo avatar.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

Para ler os dados que o jogo retorna, escute na porta de envio:

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## Teste da configuração [#testing-your-setup]

Abra o log do jogo (a página [Logs do jogo](/logs/) indica onde encontrá-lo) e procure as seguintes linhas.

| Linha do log | Significado |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (sic) | O servidor está iniciando com essas portas e esse nome de serviço. |
| `OSC Server started successfully` | O servidor está à escuta. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | Outro programa está usando a porta. Feche-o ou use `--osc-listener-port=`. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | O OSCQuery encontrou um aplicativo que passa a receber as mensagens de saída do jogo. |
| `Ignoring the service <name> because it's another ChilloutVR client` | O OSCQuery encontrou outro cliente do ChilloutVR e não envia mensagens a ele. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | Apenas com log detalhado. O jogo aceitou a mensagem. |
| `[Receiving] Failed to find a valid handler for <address> ...` | Apenas com log detalhado. Endereço incorreto ou número ou tipo de argumentos inválido. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | Apenas com log detalhado. O jogo informou um valor. |

Uma escrita aceita pelo jogo cujo parâmetro não foi declarado pelo avatar ainda gera a linha `[Receiving] Found handler`, mas nada acontece em seguida. Se uma escrita aceita em um parâmetro declarado não for seguida de uma linha `[Sending]` para o mesmo parâmetro, ele é de somente leitura (parâmetro principal ou controlado por curva) ou o valor não mudou. Para verificar o que os outros jogadores veem, observe o avatar a partir de um segundo cliente. Um segundo cliente no mesmo computador precisa de um valor próprio em `--osc-listener-port=`, pois o primeiro ocupa a porta 9000. Com o prefixo padrão do nome do serviço, o segundo cliente não recebe as mensagens OSC do primeiro por OSCQuery.
