---
title: Rede
description: Envio de mensagens em bytes entre jogadores em scripts WASM do CVR, com as regras de agrupamento, os limites de envio e as condições de descarte.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Um script usa `Networking.SendMessage` para se comunicar com as cópias que estão em execução em outros clientes. A chamada põe os dados em bytes na fila de envio, com destino a todos os outros jogadores ou apenas aos IDs de rede informados. A cada ciclo de rede, o CVR agrupa as mensagens da fila de cada VM em mensagens de rede do mod. Por VM, a taxa sustentada é de 8 KB/s, o limite para picos de envio é de 32 KB e a fila comporta até 256 KB. O limite por mensagem é de 8113 bytes.

Como a API está disponível nos dois linkers, scripts de mundos, props e avatares podem usá-la. Na build atual do jogo, porém, as mensagens enviadas pelo script do avatar no cliente de quem o usa nunca chegam às demais cópias desse avatar (veja [Agrupamento e envio da fila](#batching-and-flushing)).

## API do módulo [#guest-api]

No módulo, `WasmScripting.Networking` expõe o evento de recebimento. As chamadas de envio e consulta também fazem parte de `WasmScripting.Networking`.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static Player GetInstanceOwner();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
```

[BufferWriter e BufferReader](api/buffer-reader-writer.md) são os tipos normalmente usados para empacotar e ler os dados da mensagem.

## Importações do host [#host-imports]

O módulo `CVR` recebe de `NetworkingBindings` todas as importações abaixo, sem chamadas a `CheckAccess`.

| Importação | Assinatura | Observações |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` é um array de IDs de rede do tipo `short`. Se o comprimento for 0, envia a todos. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Veja [Limites de tamanho](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Nesta build, é uma implementação provisória que retorna o identificador interno bruto `0`. O módulo recebe um wrapper `Player` sem jogador associado. Veja [Modelos de autoridade](#authority-patterns) para escolher outra forma de identificar a autoridade. |
| `Networking_get_Ping_1` | `() -> i32` | Ping da conexão com o servidor do jogo, em ms. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Retorna 0 nesta build. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Horário Unix atual em ms menos o horário de início. Nesta build, o resultado é o próprio horário atual. |

O próprio módulo WASM trata o sinalizador `loopback`, que nunca chega ao host.

## Modos de entrega [#delivery-modes]

O enum `SendType` define os modos disponíveis.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

O host distingue os modos pela garantia de entrega. O modo `Reliable` usa entrega confiável, enquanto os outros dois usam entrega sem garantia. Use `Reliable` para eventos pontuais, como concluir uma volta ou pressionar um botão, e `Unreliable` para atualizações frequentes em que só importa o valor mais recente. Se a ordem das atualizações sem garantia de entrega for relevante, inclua na mensagem um número de sequência definido pelo script.

## Envio [#sending]

`WasmNetworkManager.SendMessage` descarta a mensagem sem aviso se o cliente não puder enviá-la naquele momento (`TempNetworkManager.CanSendMessage()` retorna falso), se os dados da mensagem somados aos 15 bytes de cabeçalho excederem 8128 bytes, se a inclusão da mensagem fizer a fila da VM passar de 262144 bytes ou se nenhum ID da lista de destinatários informada corresponder a um jogador remoto conhecido.

O jogo retira o ID do cliente remetente da lista de destinatários e, quando a lista tem mais de 28 jogadores, divide-a e enfileira uma cópia da mensagem para cada parte.

## Agrupamento e envio da fila [#batching-and-flushing]

`FlushMessages` processa a fila de cada VM na fase `Initialization` do ciclo de execução do Unity, seguindo a ordem abaixo.

1. Desconta do contador de bytes enviados o equivalente a 8192 bytes por segundo.
2. Aguarda o próximo momento de envio, que ocorre `1 / MetaPort.SystemTickRate` segundos após o anterior.
3. Esvazia a fila inteira quando o cliente está impedido de enviar mensagens.
4. Reúne em um lote as mensagens consecutivas que tenham os mesmos destinatários e a mesma garantia de entrega. O limite de 8128 bytes inclui 11 bytes de cabeçalho do lote e 4 bytes por mensagem.
5. Adia o envio do lote e encerra o processamento do ciclo se o lote fizer o contador ultrapassar 32768 bytes contabilizados.

O jogo inclui o `NetworkId` da VM em cada lote para entregá-lo apenas à VM com o mesmo ID nos outros clientes. Esse ID vem de um hash do nome do objeto raiz do conteúdo, calculado por `ABI_RC.Systems.WasmScripting.WasmScriptingBridge` em `Assembly-CSharp.dll`. Como a raiz de um mundo ou prop tem o mesmo nome em todos os clientes, as cópias recebem o mesmo ID.

Na build atual do jogo, é fácil deixar passar uma diferença entre os IDs das cópias de um avatar. A raiz do avatar é o objeto do jogador ao qual ele está subordinado na hierarquia. Nos clientes dos outros jogadores, esse objeto tem como nome o ID de usuário de quem usa o avatar. No cliente dessa pessoa, o objeto se chama `_PLAYERLOCAL` e, quando o avatar é carregado, a tag já passou de `Player` para `LocalPlayer`, de modo que o código nunca executa o ramo que usa o ID de usuário. Assim, a cópia no cliente de quem usa o avatar fica com um ID diferente do de todas as demais. Os outros clientes descartam as mensagens enviadas por essa cópia ou as encaminham ao script do próprio avatar do destinatário, se houver um. No sentido inverso, as mensagens nunca chegam à cópia de quem usa o avatar. Já as cópias nos clientes de dois outros jogadores têm o mesmo ID e podem trocar mensagens entre si. Para implementar lógica em rede para um avatar, coloque-a em um prop encaixado nele, como no exemplo de [alternância de acessórios](/wasm/examples/avatar/accessory-toggle/).

## Recebimento [#receiving]

No cliente destinatário, o jogo localiza a VM pelo `NetworkId`, obtém o `Player` correspondente ao remetente e chama, uma vez por mensagem, a função exportada pelo módulo `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`, que dispara o evento `Networking.OnReceiveMessage` no módulo.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

O cliente destinatário ignora as mensagens de jogadores que ainda não reconhece.

## Limites de tamanho [#size-budget]

As constantes de `WasmNetworkManager` definem os limites de envio por VM.

| Constante | Valor | Significado |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Taxa sustentada por VM |
| `MaxBytesSendSpike` | 32768 | Limite do contador de bytes enviados para picos de envio |
| `MaxBytesQueued` | 262144 | Limite da fila por VM |
| `MaxBatchBytes` | 8128 | Tamanho máximo do lote. Um pacote de dados individual pode ter até 8113 bytes. |

`WillMessageBeDropped(size)` retorna verdadeiro se a mensagem fizer a fila ultrapassar a capacidade ou se `size + 15 > 8128`, sem consultar o contador que limita os picos de envio. Acompanhe esse contador com `NetworkCloggedPercentage()` e reduza o ritmo de envio enquanto o valor estiver alto. Como o resultado não tem teto de 1, ele pode ultrapassar esse valor.

Envie atualizações frequentes em mensagens pequenas, sem garantia de entrega. Se os dados a enviar passarem de cerca de 8 KB, divida-os em partes com marcadores para que o destinatário possa remontar a mensagem. Enquanto `NetworkCloggedPercentage()` estiver aumentando, suspenda o envio de atualizações dispensáveis.

## Endereçamento [#addressing]

Cada destinatário é identificado pelo ID de rede do tipo `short` que `Player.GetNetworkId()` retorna. Para listar os jogadores, use `Player.GetAllPlayers()` ou `Player.GetRemotePlayers()`. Com uma lista de IDs vazia ou nula, a mensagem segue para todos os outros jogadores da instância. Para que também chegue ao remetente, passe `loopback: true`.

## Modelos de autoridade [#authority-patterns]

No modelo mais simples, um único jogador tem autoridade para alterar o estado compartilhado, que os demais apenas consultam. Em um mundo, a escolha mais direta seria o proprietário da instância, mas `Networking.GetInstanceOwner()` ainda tem uma implementação provisória na build atual do jogo. A função do host em `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) retorna o identificador interno bruto `0`, por isso o módulo recebe um wrapper `Player` sem jogador associado, e a comparação `GetInstanceOwner() == LocalPlayer.PlayerObject` dá falso em todos os clientes. O evento `OnInstanceOwnerChange` só é disparado quando muda o proprietário, portanto o script não recebe essa informação antes da troca.

Cada cliente pode identificar por conta própria o mesmo jogador como autoridade. A lista de `Player.GetAllPlayers()` inclui tanto os jogadores remotos quanto o jogador local e, como o servidor atribui os IDs de rede, esses IDs são iguais em todos os clientes. Use o menor ID para identificar o jogador com autoridade, de modo que todos os clientes cheguem à mesma escolha sem trocar mensagens.

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }
```

Permita alterações locais somente se `IsAuthority()` retornar verdadeiro e, no cliente destinatário, só aceite o estado quando `sender == GetAuthority()`. Em `OnPlayerJoined`, o cliente com autoridade envia o estado atual a quem acabou de entrar. Já em `OnPlayerLeft`, o jogador que está saindo ainda pode constar na lista de `GetAllPlayers()`, por isso passe esse jogador como `ignore`. Se ele tinha a autoridade, quem tem o menor ID entre os jogadores restantes passa na verificação de imediato e reenvia a todos o estado de que dispõe, mantendo os clientes sincronizados. Como `GetAllPlayers()` lista os jogadores em uma ordem diferente em cada cliente, ordene ou compare os IDs de rede ao distribuir equipes ou definir a ordem dos turnos, sem usar a posição na lista. Os exemplos [Contador em rede](examples/06-networked-counter.md), [Jogo por turnos](examples/world/turn-based.md) e [RPG em rede](examples/world/networked-rpg.md) implementam o modelo completo.

Para um prop, essa escolha de autoridade é dispensável, pois quem coloca o prop na cena já é o proprietário. Confirme o contexto de proprietário com `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` e, ao receber uma mensagem, compare o remetente com `Prop.GetCurrentProp().GetSpawner()`.

No segundo modelo, cada jogador altera apenas o próprio estado. O custo é baixo, mas as atualizações podem chegar fora de ordem, por isso inclua um carimbo de tempo ou um número de sequência. No terceiro modelo, as mensagens descrevem ações pontuais e usam entrega confiável, para que cada cliente possa aplicar as ações por conta própria.

Em qualquer modelo, os scripts de props e avatares são executados em todos os clientes em que o conteúdo está carregado. Se apenas quem colocou o prop na cena deve enviar mensagens, consulte `WasmUtils.GetOwnerContext()` para identificar o cliente dessa pessoa. Em avatares, essa chamada retorna `None` na build atual do jogo, portanto compare `Avatar.GetCurrentAvatar().GetWearer()` com `LocalPlayer.PlayerObject`.

## Props [#props]

Na build atual do jogo, as VMs de props e de mundos processam as mensagens com o mesmo código e as mesmas constantes de `WasmScripting.WasmNetworkManager`. Como nenhuma dessas importações verifica o acesso, tanto a cópia no cliente de quem colocou o prop na cena quanto as cópias nos demais clientes podem enviar mensagens.

| Pergunta | Resposta na build atual do jogo |
| --- | --- |
| Limites | São por VM, ou seja, por instância carregada do prop. A taxa sustentada é de 8192 bytes por segundo, com 32768 bytes por pico de envio, 262144 bytes na fila e 8113 bytes por mensagem. |
| Quem recebe | As cópias da mesma instância do prop nos outros clientes. O lote carrega o `NetworkId` da VM, um hash do nome da raiz do conteúdo. |
| Quem chega depois | O host não mantém um histórico para retransmissão. Uma cópia que carrega mais tarde só recebe as mensagens enviadas a partir daí. Em `Start`, peça o estado a quem colocou o prop na cena. |
| Como o movimento do prop é sincronizado | O jogo tem um sistema próprio de sincronização de props, independente de `WasmNetworkManager` e dos limites acima. Ainda falta confirmar se esse sistema detecta quando só o script move a raiz. Criadores relatam que o movimento é sincronizado quando o prop também roda um `CVRParameterStream` no cliente de quem o colocou na cena. Teste antes de depender disso. |
| Descarte sem aviso | `SendMessage` retorna sem erro se o cliente não puder enviar, se a mensagem passar de 8113 bytes, se a fila ultrapassar 262144 bytes ou se a lista contiver apenas seu ID ou IDs desconhecidos. Se a conexão cair, o jogo limpa a fila. |

Como qualquer cópia pode enviar mensagens, condicione o envio de mensagens que definem o estado compartilhado a `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` e, no recebimento, compare o remetente com `Prop.GetCurrentProp().GetSpawner()`. O exemplo [Prop de dado](examples/prop/dice-roller.md) reúne as duas verificações.

## Código de referência [#source]

| Código | O que contém |
| --- | --- |
| `NetworkingBindings` | Importações do host |
| `WasmNetworkManager` | Fila, agrupamento em lotes, limites e processamento das mensagens recebidas |
| `SendType` | Modos de entrega |
| `WasmScripting.Networking` | API do módulo |

## Tópicos relacionados [#related]

A página [BufferWriter e BufferReader](api/buffer-reader-writer.md) explica como empacotar os dados das mensagens, e [Eventos](events.md) descreve `OnPlayerJoined` e `OnPlayerLeft`, que orientam a transferência de autoridade. A página [Limites](limits.md) reúne todos os limites em um só lugar.
