---
title: "OSC e OSCQuery"
description: "Endereços OSC que o ChilloutVR recebe ou envia na build atual, com parâmetros, troca de avatar e perfil, altura dos olhos, entrada, ChatBox, rastreamento facial, portas, argumentos de inicialização e OSCQuery."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

O servidor OSC do ChilloutVR permite que aplicativos do computador controlem parâmetros do avatar, troquem de avatar, enviem comandos de movimento e escrevam no ChatBox. O jogo retorna a esses aplicativos os valores dos parâmetros do avatar. A referência serve para desenvolver ferramentas OSC ou preparar avatares para ferramentas de rastreamento facial, frequência cardíaca, visualização de música ou controle. A página [Rastreamento facial via OSC](/avatars/osc-face-tracking/) detalha os nomes dos parâmetros faciais e o blob de rastreamento.

## Ativação do OSC [#turning-osc-on]

A opção **Settings > Implementation > OSC > Enable OSC** (configuração `ImplementationOSCServerEnabled`) vem ativada por padrão e inicia ou interrompe o servidor imediatamente, sem reiniciar o jogo. A opção de inicialização `--safe-mode` desativa o servidor e salva a configuração desativada. Reative a opção após uma sessão no modo seguro.

Na mesma seção, a opção **Enable Verbose Logging** (`ImplementationOSCVerboseLoggingEnabled`) vem desativada por padrão. Quando ativa, o log registra todas as mensagens recebidas e enviadas, as mensagens que nenhum módulo aceitou e o motivo de cada valor rejeitado. Ative essa opção primeiro para investigar uma ferramenta que parece não responder.

## Portas, host e argumentos de inicialização [#ports-host-and-launch-arguments]

O jogo escuta tráfego UDP em todas as interfaces de rede e usa o mesmo socket para enviar dados. Assim, as respostas saem pela porta de escuta.

| Configuração | Padrão | Argumento de inicialização | Valores aceitos |
| --- | --- | --- | --- |
| Porta de escuta (recebimento pelo jogo) | `9000` | `--osc-listener-port=<port>` | `1` a `65535` |
| Endereço de envio | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | Endereço IP ou nome de host resolvido uma vez na inicialização, usando o primeiro endereço retornado |
| Porta de envio | `9001` | `--osc-sender-port=<port>` | `1` a `65535` |
| Prefixo do nome do serviço OSCQuery | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | Qualquer texto não vazio |

O jogo registra valores inválidos ou fora da faixa no log e mantém o padrão. Se outro aplicativo já estiver usando a porta 9000, o servidor não inicia e o log indica como escolher outra porta com `--osc-listener-port=`. Na Steam, adicione os argumentos em **Properties > General > Launch Options** nas propriedades do jogo, por exemplo `--osc-listener-port=9010 --osc-sender-port=9011`.

## OSCQuery [#oscquery]

Quando o servidor OSC inicia, o jogo também inicia um serviço OSCQuery (`ABI_RC.Systems.OSC.OSCQuery.OscQueryServer` em `OSCQuery.dll`). O nome reúne o prefixo, um hífen e seis dígitos hexadecimais aleatórios, como em `ChilloutVR-GameClient-3FA91C`, e muda sempre que o servidor inicia. `--osc-query-prefix=` substitui apenas o prefixo, e o sufixo aleatório é sempre acrescentado. Alterar o prefixo ajuda quando um aplicativo OSC procura um nome de serviço específico e não reconhece o ChilloutVR.

O jogo anuncia dois serviços por mDNS, `_oscjson._tcp` (servidor HTTP) e `_osc._udp` (porta de escuta OSC), ambos em `127.0.0.1`. A descoberta se destina a aplicativos no mesmo computador. Na inicialização, o jogo escolhe uma porta TCP livre para HTTP e a registra no log na linha que começa com `Starting OSCQuery Server on`.

| Solicitação HTTP | Retorno |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP` (`127.0.0.1`), `OSC_PORT` (porta de escuta), `OSC_TRANSPORT` (`UDP`) e extensões compatíveis (`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | Árvore completa de endereços, com os nós `avatar`, `input` e `chatbox` |
| `GET /avatar` e qualquer nó abaixo dele | O nó solicitado, como `/avatar/parameters/<name>` ou `/avatar/eyeheight` |
| `GET /input` e `/input/<name>` | O nó de entrada ou uma entrada específica |

Cada nó tem `FULL_PATH`, `ACCESS` (`0` sem acesso, `1` somente leitura, `2` somente escrita, `3` leitura e escrita), `TYPE` (`f`, `i`, `T` ou `s`), `VALUE` e, em alguns casos, `DESCRIPTION` e `RANGE`. O jogo reconstrói o nó do avatar a cada carregamento de avatar. `VALUE` contém o valor atual do parâmetro e `ACCESS` é `1` para parâmetros que o jogo protege contra escrita.

O jogo também procura aplicativos que anunciam `_oscjson._tcp`. Para cada um, lê `?HOST_INFO` e a árvore a partir da raiz e passa a enviar as mensagens ao `OSC_IP` e ao `OSC_PORT` do aplicativo, além do endereço normal de envio. Mensagens sob `/avatar` só seguem para aplicativos com um nó `avatar` na árvore. Quando um aplicativo deixa de ser anunciado por mDNS, o jogo para de enviar mensagens a ele.

## Tipos de valor [#value-types]

| Tipo OSC | Tag | Uso no jogo |
| --- | --- | --- |
| Ponto flutuante de 32 bits | `f` | Parâmetros de ponto flutuante, eixos e altura dos olhos |
| Inteiro de 32 bits | `i` | Parâmetros inteiros, emotes e estados de alternância |
| Booleano | `T` ou `F` | Parâmetros booleanos, botões e sinalizadores do ChatBox |
| String | `s` | ID de avatar, nome de perfil, texto do ChatBox e nome do avatar |
| Blob | `b` | Blob de rastreamento facial |
| Sem argumento | | `/avatar/parameters/<name>` sem argumento grava `1` |

O jogo aceita bundles e extrai as mensagens de cada um. A comparação de prefixos como `/avatar/parameters/` e `/input/` ignora diferenças entre maiúsculas e minúsculas. A thread de rede enfileira as mensagens e a principal as aplica uma vez por quadro. Quando uma fila chega ao limite de 8192 mensagens por tipo de parâmetro ou 1024 por tipo de entrada, as mensagens excedentes são descartadas.

## Endereços de avatar [#avatar-addresses]

O módulo `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` processa esses endereços, que afetam apenas o avatar local.

### Endereços de recebimento [#received]

| Endereço | Argumentos | Efeito |
| --- | --- | --- |
| `/avatar/parameters/<name>` | Um `f`, `i` ou `T`/`F`, ou nenhum argumento | Grava o parâmetro `<name>`, conforme descrito abaixo. |
| `/avatar/change` | ID do avatar em `s` (um GUID) | Troca para o avatar indicado. O jogo ignora o comando durante os 3 segundos seguintes à última troca via OSC ou se o texto não for um GUID. |
| `/avatar/profile/change` | Nome do perfil em `s` | Carrega o perfil de Advanced Avatar Settings indicado. `default` carrega os valores padrão. O jogo registra nomes desconhecidos no log e os ignora. |
| `/avatar/eyeheight` | Altura em metros em `f` | Define a altura dos olhos. Consulte [Escala](#scaling). |

### Endereços de envio [#sent]

| Endereço | Tipo | Momento do envio |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i` ou `T`/`F`, conforme o parâmetro | Quando o parâmetro recebe um novo valor, conforme descrito abaixo. |
| `/avatar/change` | `s` | Quando o avatar termina de carregar ou muda o módulo ativo de rastreamento ocular ou da boca. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | Logo após cada `/avatar/change`. |
| `/avatar/profile/change` | `s` | Ao carregar o avatar e a cada troca de perfil. Envia `default` quando não há perfil ativo. |
| `/avatar/eyeheight` | `f` | Ao carregar o avatar e quando a altura dos olhos muda. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | Ao carregar o avatar e quando mudam as regras de escala do mundo. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | Nos mesmos casos da linha anterior. |

### Endereços exclusivos do OSCQuery [#oscquery-only]

`/avatar/name` é uma string de somente leitura com o nome do avatar atual. O jogo nunca a envia como mensagem. Consulte o valor pelo OSCQuery, que o atualiza quando o nó do avatar é reconstruído. `/avatar/avatarfullfacetracking` também pode ser lido pelo OSCQuery.

### Parâmetros [#parameters]

O texto após `/avatar/parameters/` deve corresponder ao nome exato do parâmetro do Animator, inclusive barras e distinção entre maiúsculas e minúsculas. Por exemplo, `/avatar/parameters/v2/JawOpen` tem como alvo o parâmetro `v2/JawOpen`. O jogo procura o nome no Animator do avatar local. Se o parâmetro não estiver declarado, a mensagem é descartada sem erro, mesmo com log detalhado. Ainda assim, valores de ponto flutuante são encaminhados aos módulos de rastreamento facial. Isso permite o rastreamento via OSC em avatares que não declaram todas as formas. Consulte [Rastreamento facial via OSC](/avatars/osc-face-tracking/). O jogo rejeita mensagens com mais de um argumento ou com um argumento do tipo string.

O jogo converte o valor para o tipo declarado do parâmetro.

| Tipo de parâmetro | Valor gravado por OSC |
| --- | --- |
| Float | O próprio número. `T` equivale a `1`, e `F` a `0`. |
| Int | Número arredondado para o inteiro mais próximo. |
| Bool | `true` para valores a partir de `0.5`. |
| Trigger | Dispara com valor a partir de `0.5` e é redefinido com valores menores. |

Cada escrita passa por `PlayerSetup.ChangeAnimatorParam` com a origem `OSC`. Como esse também é o caminho usado pelo menu de Advanced Avatar Settings, os menus são atualizados. Consulte [Escrita de parâmetros](/avatars/parameter-setters/). A sincronização com outros jogadores depende do parâmetro.

| Parâmetro | Escrita por OSC | Visível para outros jogadores |
| --- | --- | --- |
| Nome comum em avatar com Advanced Avatar Settings ativo e dentro do limite de sincronização | aplicada | sim |
| Nome com prefixo `#` | aplicada | não, apenas localmente |
| Trigger | aplicada | não, parâmetros desse tipo nunca são sincronizados |
| Acima do limite de sincronização ou em avatar com Advanced Avatar Settings desativado | aplicada | não |
| Parâmetro principal (como `GestureLeft` ou `Grounded`) ou controlado por curva de animação | ignorada | |

As regras da tabela são descritas em [Parâmetros do Animator](/avatars/animator-parameters/) e [Sincronização e perfis do AAS](/avatars/aas-bookkeeping/). Valores gravados por OSC nunca são salvos em perfis.

As mensagens de saída vêm dos eventos de alteração do gerenciador do Animator. O jogo informa qualquer parâmetro declarado que receba um novo valor por esse caminho, incluindo parâmetros principais como `GestureLeft` ou `MovementY`, mudanças no menu, drivers de animação, fluxos de parâmetros, Lua e escritas do próprio OSC. Escritas que vão diretamente para o `Animator` do Unity, como as feitas por contatos, sensores e WASM, ficam fora desse envio. O jogo só envia um parâmetro quando seu valor difere do último transmitido. Ao trocar de avatar, o histórico é limpo, de modo que os valores do novo avatar são enviados à medida que são gravados.

## Escala [#scaling]

`/avatar/eyeheight` solicita uma altura dos olhos em metros por meio de `ABI_RC.Systems.AvatarScaling.UniversalScaling`, com origem `External`. O jogo ignora a solicitação quando `/avatar/eyeheightscalingallowed` é falso, o que indica que o mundo desativou o ajuste manual de escala, ou quando o número não é finito. Nos demais casos, o jogo restringe a altura aos limites definidos pelo mundo ou, na ausência deles, à faixa de `0.01` a `10000` m. Essa faixa é maior do que a de `0.2` a `5` m do controle deslizante do jogo, que é a faixa informada por `/avatar/eyeheightmin` e `/avatar/eyeheightmax` quando o mundo não define limites.

## Rastreamento facial [#face-tracking]

`/tracking/face/v1` aceita um único argumento blob de exatamente 102 bytes, um por forma de Unified Expressions. O jogo descarta outros formatos de mensagem e usa apenas o blob mais recente de cada quadro. Os módulos OSC de rastreamento ocular e da boca leem o blob. Valores faciais de ponto flutuante também podem chegar por `/avatar/parameters/`.

O jogo envia `/avatar/avatarfullfacetracking` como `true` quando o avatar atual tem rastreamento facial, nenhum nome de parâmetro sincronizado começa com `v2/` ou contém `/v2/` e um módulo OSC de rastreamento ocular ou da boca está em execução. O aplicativo de envio pode consultar esse sinalizador para escolher entre o blob e os parâmetros individuais. A página [Rastreamento facial via OSC](/avatars/osc-face-tracking/) descreve a ordem das formas, os nomes dos parâmetros e as entradas adicionais `v2/` do OSCQuery.

## Endereços de entrada [#input-addresses]

`/input/<name>` alimenta `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`, um módulo de entrada que funciona junto com o teclado e os controles. A comparação de nomes ignora diferenças entre maiúsculas e minúsculas. Cada valor permanece até chegar outro. Assim, um botão continua pressionado até o envio de `F` ou `0`.

### Eixos [#axes]

Cada eixo aceita um número de ponto flutuante, um inteiro ou uma string numérica, limitado à faixa de `-1` a `1`.

| Nome | Efeito |
| --- | --- |
| `Horizontal` | Move para a esquerda com valor negativo e para a direita com valor positivo. |
| `Vertical` | Move para trás com valor negativo e para a frente com valor positivo. Também alimenta as entradas de aceleração e freio. |
| `LookHorizontal` | Vira para a esquerda ou para a direita. Só funciona no modo desktop. |
| `LookVertical` | Move a visão para baixo ou para cima, conforme a sensibilidade do mouse. Só funciona no modo desktop. |
| `MoveHoldFB` | Valor de rolagem usado para empurrar ou puxar objetos segurados. |
| `GripLeftValue`, `GripRightValue` | Empunhadura analógica, limitada novamente à faixa de `0` a `1`. |

### Botões [#buttons]

Cada botão aceita `T`/`F`, os inteiros `0` ou `1`, os valores de ponto flutuante `0` ou `1` e as strings `0`, `1`, `true` ou `false`. O jogo rejeita outros valores. A maioria dos botões atua no momento em que passa de solto para pressionado.

| Nome | Efeito |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | Move enquanto pressionado, somando o comando aos eixos. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | Vira enquanto pressionado. Só funciona no modo desktop. |
| `Jump` | Salta enquanto pressionado. No modo de voo, também faz subir. |
| `Run` | Corre enquanto pressionado. |
| `Crouch`, `Prone` | Alterna entre a posição normal e a agachada ou deitada ao pressionar. No voo, manter `Crouch` pressionado também faz descer. |
| `UseLeft`, `UseRight` | Interage com a mão correspondente por meio do gatilho. |
| `GrabLeft`, `GrabRight` | Aciona a empunhadura da mão correspondente. `GrabLeft` só funciona em VR. |
| `DropLeft`, `DropRight` | Força a soltura do objeto segurado. No desktop, os dois comandos soltam o único objeto segurado. |
| `QuickMenuToggleLeft` | Abre ou fecha o Quick Menu. |
| `QuickMenuToggleRight` | Abre ou fecha o Main Menu. |
| `Voice` | Funciona como tecla de voz. O jogo recebe o acionamento e o estado pressionado, o que permite tanto manter a tecla pressionada para falar quanto alternar o microfone. |
| `IndependentHeadTurn` | Permite virar a cabeça de forma independente enquanto pressionado. Pressione duas vezes rapidamente para alternar esse modo. |
| `Zoom` | Aplica zoom enquanto pressionado. |
| `Reload` | Recarrega os menus e o HUD. |
| `ToggleNameplates`, `ToggleHUD` | Alterna a exibição das placas de identificação ou do HUD. |
| `SwitchMode` | O jogo aceita o comando, mas a build atual não executa nenhuma ação. |
| `ToggleFlightMode` | Ativa ou desativa o voo. |
| `Respawn` | Faz o jogador reaparecer. |
| `ToggleCamera` | Ativa ou desativa a câmera portátil. |
| `ToggleSeated` | Ativa ou desativa o modo de jogo sentado. |
| `PanicButton` | Oculta os avatares dos outros jogadores e remove todos os props. Pode ser necessário entrar novamente na instância para restaurá-los. |
| `QuitGame` | Encerra o jogo. |

### Valores [#values]

Cada valor aceita um número de ponto flutuante, um inteiro ou uma string numérica. O jogo só o aplica quando difere do valor enviado anteriormente.

| Nome | Tipo no OSCQuery | Efeito |
| --- | --- | --- |
| `Emote` | `i` | Reproduz o emote indicado pelo número. O valor inicial é `-1`, por isso o primeiro `0` também conta como alteração. |
| `Toggle` | `i` | Define o estado de alternância. |
| `GestureLeft`, `GestureRight` | `f` | Define o valor do gesto da mão correspondente na escala descrita em [Gestos das mãos](/avatars/hand-gestures/). |

Os 44 nomes de entrada aparecem no OSCQuery sob `/input` como nós de somente escrita.

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` processa dois endereços. Ambos exigem que o ChatBox e a opção **Settings > Audio & Comms > ChatBox > Enable OSC Msgs** (`ChatBoxOSCMessagesEnabled`, ativada por padrão) estejam ativos. Jogadores que desativam essa opção também deixam de ver as mensagens OSC de outras pessoas, a menos que configurem uma exceção por usuário.

| Endereço | Argumentos | Efeito |
| --- | --- | --- |
| `/chatbox/input` | Mensagem em `s`, envio imediato em `T`/`F` depois as opções de notificação sonora em `T`/`F` (desativada por padrão), exibição no balão do ChatBox em `T`/`F` (ativada por padrão) e exibição na janela do histórico em `T`/`F` (desativada por padrão) | Sem envio imediato, abre o teclado com o texto preenchido. Com envio imediato, envia a mensagem diretamente. |
| `/chatbox/typing` | Estado de digitação em `T`/`F`, seguido de notificação sonora opcional em `T`/`F` (desativada por padrão) | Mostra ou oculta o indicador de digitação acima do jogador. |

Os sinalizadores precisam ser valores booleanos. O jogo rejeita inteiros. As mensagens seguem os limites do ChatBox em `ABI_RC.Systems.ChatBox.ChatBoxNetwork`: até 256 caracteres, até 1300 bytes após a codificação e até 4 mensagens por intervalo de 10 segundos. O jogo descarta o excedente sem aviso, remove caracteres de controle exceto quebras de linha e tabulações e mostra mensagens OSC aos outros jogadores em um balão verde-azulado.
