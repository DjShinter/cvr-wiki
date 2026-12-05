---
title: Rede
description: Como scripts WASM do CVR enviam mensagens em bytes a outros jogadores e como o jogo agrupa, limita e descarta essas mensagens.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Com `Networking.SendMessage`, seu script se comunica com as cópias dele em outros clientes. A chamada põe um pacote de dados na fila para todos os outros jogadores ou para uma lista de IDs de rede. A cada ciclo de rede, o CVR agrupa a fila de cada VM em mensagens de rede do mod. Cada VM tem uma taxa sustentada de 8 KB/s, um limite de 32 KB por pico de envio e uma fila de 256 KB. Uma única mensagem comporta até 8113 bytes.

A API está nos dois linkers, então você pode usá-la em mundos, props e avatares. Na build atual do jogo, as mensagens enviadas pela cópia no cliente de quem usa o avatar nunca chegam às outras cópias (veja [Agrupamento e envio da fila](#batching-and-flushing)).

## API do módulo

No módulo, a API fica em `WasmScripting.Networking` (`WasmScripting.Networking`).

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

Em geral, você usa [BufferWriter e BufferReader](api/buffer-reader-writer.md) para empacotar os dados.

## Importações do host

Todas ficam no módulo `CVR` e vêm de `NetworkingBindings`. Nenhuma chama `CheckAccess`.

| Importação | Assinatura | Observações |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` é um array de IDs de rede do tipo `short`. Se o comprimento for 0, envia a todos. |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Veja [Limites de tamanho](#size-budget). |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | Nesta build, é uma implementação provisória que retorna o identificador interno bruto `0`. O módulo recebe um wrapper `Player` sem jogador associado. Veja [Modelos de autoridade](#authority-patterns) para escolher outra forma de identificar a autoridade. |
| `Networking_get_Ping_1` | `() -> i32` | Ping da conexão com o servidor do jogo, em ms. |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | Retorna 0 nesta build. |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Horário Unix atual em ms menos o horário de início. Nesta build, o resultado é o próprio horário atual. |

A opção `loopback` é tratada dentro do módulo WASM, sem passar pelo host.

## Modos de entrega

Os modos vêm do enum `SendType`.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

O host distingue dois modos de entrega. Com `Reliable`, a entrega é confiável. Nos outros dois modos, a entrega não é garantida. Use `Reliable` para eventos pontuais, como a conclusão de uma volta ou o pressionamento de um botão. Use `Unreliable` para atualizações frequentes em que só o valor mais recente importa. Se a ordem importar nesse modo, inclua seu próprio número de sequência.

## Envio

`WasmNetworkManager.SendMessage` descarta a mensagem sem avisar em quatro casos. Isso ocorre se o cliente estiver impedido de enviar (`TempNetworkManager.CanSendMessage()` retorna falso), se o pacote de dados mais os 15 bytes de cabeçalho ultrapassar 8128 bytes, se a fila da VM ultrapassar 262144 bytes ou se você passar uma lista de destinatários sem nenhum ID de jogador remoto conhecido.

Seu próprio ID de cliente é removido da lista de destinatários. Se a lista tiver mais de 28 jogadores, o jogo a divide e põe várias cópias da mensagem na fila.

## Agrupamento e envio da fila

`FlushMessages` roda na fase `Initialization` do ciclo de execução do Unity. Para cada VM, o método segue estas etapas.

1. Reduz o contador de bytes enviados à taxa de 8192 bytes por segundo.
2. Espera até o próximo envio da fila, `1 / MetaPort.SystemTickRate` segundos após o anterior.
3. Limpa toda a fila se o cliente não puder enviar.
4. Agrupa em um lote as mensagens consecutivas da fila com a mesma garantia de entrega e os mesmos destinatários. O lote comporta até 8128 bytes, incluindo 11 bytes de cabeçalho do lote e 4 bytes por mensagem.
5. Se o lote fizer o contador ultrapassar 32768 bytes contabilizados, adia o envio e encerra o processamento neste ciclo.

Cada lote leva o `NetworkId` da VM e só é entregue à VM com o mesmo ID nos outros clientes. O ID é um hash do nome do objeto raiz do conteúdo (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` em `Assembly-CSharp.dll`). Em mundos e props, o nome da raiz é igual em todos os clientes, então as cópias têm o mesmo ID.

Na build atual do jogo, esse ID varia entre as cópias de um avatar. A raiz do avatar é o objeto do jogador sob o qual ele fica na hierarquia. Nos outros clientes, esse objeto recebe o ID de usuário de quem usa o avatar como nome. No cliente de quem usa o avatar, o objeto se chama `_PLAYERLOCAL`. Quando o avatar carrega, a tag já mudou de `Player` para `LocalPlayer`, então o trecho de código que usa o ID de usuário nunca roda. A cópia de quem usa o avatar acaba com um ID diferente do de todas as outras. Os outros clientes descartam as mensagens enviadas por essa cópia ou as entregam ao script do próprio avatar de quem recebe, se houver um. Mensagens destinadas à cópia de quem usa o avatar nunca chegam. Já as cópias nos clientes de dois outros jogadores compartilham um ID e conseguem trocar mensagens. Se você precisar de lógica em rede para um avatar, coloque-a em um prop encaixado nele, como no exemplo de [alternância de acessórios](/wasm/examples/avatar/accessory-toggle/).

## Recebimento

No cliente que recebe a mensagem, o jogo procura a VM pelo `NetworkId`, identifica o remetente como um `Player` e chama a função exportada pelo módulo `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` uma vez por mensagem. Essa função dispara `Networking.OnReceiveMessage` no módulo.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

O cliente que recebe ignora mensagens de jogadores que ainda não conhece.

## Limites de tamanho

A tabela mostra as constantes de `WasmNetworkManager`.

| Constante | Valor | Significado |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Taxa sustentada por VM |
| `MaxBytesSendSpike` | 32768 | Limite do contador de bytes enviados para picos de envio |
| `MaxBytesQueued` | 262144 | Limite da fila por VM |
| `MaxBatchBytes` | 8128 | Tamanho máximo do lote. Um pacote de dados individual pode ter até 8113 bytes. |

`WillMessageBeDropped(size)` retorna verdadeiro se a fila for estourar ou se `size + 15 > 8128`. Para acompanhar o contador de pico, consulte `NetworkCloggedPercentage()` e reduza o ritmo de envio enquanto o valor estiver alto. O valor pode passar de 1.

Envie atualizações frequentes em mensagens pequenas, sem garantia de entrega. Se precisar enviar algo com mais de cerca de 8 KB, divida os dados em partes com marcadores para que o destinatário possa remontá-los. Pule as atualizações dispensáveis enquanto `NetworkCloggedPercentage()` estiver subindo.

## Endereçamento

Para endereçar as mensagens, use o ID de rede do tipo `short` que `Player.GetNetworkId()` retorna. Você pode listar os jogadores com `Player.GetAllPlayers()` ou `Player.GetRemotePlayers()`. Uma lista de IDs vazia ou nula envia a mensagem a todos os outros jogadores na instância. Para o remetente também receber a própria mensagem, passe `loopback: true`.

## Modelos de autoridade

No modelo mais simples, um único jogador tem autoridade para alterar o estado compartilhado. Os demais só leem esse estado. Em um mundo, o proprietário da instância seria o candidato natural, mas `Networking.GetInstanceOwner()` é uma implementação provisória na build atual do jogo. A função do host em `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) retorna o identificador interno bruto `0`. Assim, o módulo recebe um wrapper `Player` sem jogador associado, e `GetInstanceOwner() == LocalPlayer.PlayerObject` nunca é verdadeiro em nenhum cliente. `OnInstanceOwnerChange` só dispara quando o proprietário muda. Até esse momento, o script fica sem saber quem é o proprietário.

Você pode fazer cada cliente escolher a mesma autoridade por conta própria. `Player.GetAllPlayers()` lista os jogadores remotos e o jogador local. Como o servidor atribui os IDs de rede, eles são iguais em todos os clientes. Escolha o jogador com o menor ID de rede e todos os clientes chegam ao mesmo resultado sem trocar mensagens.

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

Antes de qualquer alteração local, verifique `IsAuthority()`. Ao receber uma atualização, aceite o estado apenas quando `sender == GetAuthority()`. Em `OnPlayerJoined`, a autoridade envia o estado atual a quem acabou de entrar. Em `OnPlayerLeft`, o jogador que está saindo ainda pode aparecer em `GetAllPlayers()`, então passe-o como `ignore`. Se ele era a autoridade, o jogador com o próximo menor ID passa na verificação de imediato e reenvia a todos o estado que tem, mantendo todos sincronizados. `GetAllPlayers()` devolve os jogadores em uma ordem diferente em cada cliente. Para distribuir equipes ou definir a ordem dos turnos, ordene ou compare os IDs de rede. Os exemplos [Contador em rede](examples/06-networked-counter.md), [Jogo por turnos](examples/world/turn-based.md) e [RPG em rede](examples/world/networked-rpg.md) implementam esse modelo completo.

Em um prop, quem o colocou na cena é o proprietário natural. Verifique isso com `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` e, ao receber a mensagem, compare o remetente com `Prop.GetCurrentProp().GetSpawner()`.

No segundo modelo, cada jogador só altera o próprio estado. Isso custa pouco, mas as atualizações podem chegar fora de ordem. Inclua um carimbo de tempo ou número de sequência. No terceiro modelo, você envia ações pontuais com entrega confiável e cada cliente aplica essas ações por conta própria.

Em qualquer modelo, scripts de props e avatares rodam em todos os clientes que carregaram o conteúdo. Em um prop, verifique `WasmUtils.GetOwnerContext()` se apenas quem o colocou na cena deve enviar mensagens. Em um avatar, essa chamada retorna `None` na build atual do jogo. Compare `Avatar.GetCurrentAvatar().GetWearer()` com `LocalPlayer.PlayerObject`.

## Props

Na build atual do jogo, a VM de um prop usa o mesmo código de rede de uma VM de mundo, em `WasmScripting.WasmNetworkManager`, com as mesmas constantes. Como nenhuma das importações verifica o acesso, tanto a cópia de quem colocou o prop na cena quanto as cópias dos demais clientes podem enviar mensagens.

| Pergunta | Resposta na build atual do jogo |
| --- | --- |
| Limites | São por VM, ou seja, por instância carregada do prop. A taxa sustentada é de 8192 bytes por segundo, com 32768 bytes por pico de envio, 262144 bytes na fila e 8113 bytes por mensagem. |
| Quem recebe | As cópias da mesma instância do prop nos outros clientes. O lote carrega o `NetworkId` da VM, um hash do nome da raiz do conteúdo. |
| Quem chega depois | O host não mantém um histórico para retransmissão. Uma cópia que carrega mais tarde só recebe as mensagens enviadas a partir daí. Em `Start`, peça o estado a quem colocou o prop na cena. |
| Como o movimento do prop é sincronizado | O jogo tem um sistema próprio de sincronização de props, independente de `WasmNetworkManager` e dos limites acima. Ainda falta confirmar se esse sistema detecta quando só o script move a raiz. Criadores relatam que o movimento é sincronizado quando o prop também roda um `CVRParameterStream` no cliente de quem o colocou na cena. Teste antes de depender disso. |
| Descarte sem aviso | `SendMessage` retorna sem erro se o cliente não puder enviar, se a mensagem passar de 8113 bytes, se a fila ultrapassar 262144 bytes ou se a lista contiver apenas seu ID ou IDs desconhecidos. Se a conexão cair, o jogo limpa a fila. |

Como qualquer cópia pode enviar mensagens, use `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` para garantir que só a autoridade envie as atualizações de estado. Ao receber uma mensagem, compare o remetente com `Prop.GetCurrentProp().GetSpawner()`. O exemplo [Prop de dado](examples/prop/dice-roller.md) faz as duas verificações.

## Código de referência

| Código | O que contém |
| --- | --- |
| `NetworkingBindings` | Importações do host |
| `WasmNetworkManager` | Fila, agrupamento em lotes, limites e processamento das mensagens recebidas |
| `SendType` | Modos de entrega |
| `WasmScripting.Networking` | API do módulo |

## Veja também

[BufferWriter e BufferReader](api/buffer-reader-writer.md) explica como empacotar os dados. [Eventos](events.md) descreve `OnPlayerJoined` e `OnPlayerLeft`, que controlam a transferência de autoridade. [Limites](limits.md) reúne todos os limites.
