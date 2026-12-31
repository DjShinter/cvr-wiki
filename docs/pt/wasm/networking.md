---
title: Rede
description: Envio de mensagens em bytes entre cópias de scripts de mundos, props ou avatares nos clientes de outros jogadores, destinatários, entrega confiável ou sem garantia, limites de tamanho e taxa de envio, escolha da autoridade, entrada tardia e validação das mensagens recebidas.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "435f8db0950c"
---

Cada jogador de uma instância executa uma cópia própria do script, e as alterações feitas por um script não são compartilhadas automaticamente. `Networking.SendMessage` envia bytes da cópia local para o mesmo script nos clientes de outros jogadores, e `Networking.OnReceiveMessage` entrega à cópia local o que os demais enviam. Cabe ao criador definir o que enviar, quem controla cada parte do estado e como atualizar quem entra depois. O funcionamento é o mesmo em mundos, props e avatares e não exige permissão, com uma ressalva para avatares descrita em [Scripts de avatar](#avatar-scripts).

## API [#the-api]

No jogo, os membros são estáticos em `CVR.Networking`, e `SendType` também pertence ao namespace `CVR`. Na cópia da API do CCK usada pelo Unity para compilar os scripts, ambos pertencem a `WasmScripting`. Por isso, inclua `using CVR;` e `using WasmScripting;` no início de todo script que usa a rede e nunca qualifique os nomes com o namespace completo.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| Membro | Função |
| --- | --- |
| `SendMessage` | Coloca os bytes na fila para envio às outras cópias. A sobrecarga que recebe um `BufferWriter` envia os dados escritos até aquele momento. Não retorna valor e nunca lança uma exceção pelo descarte de uma mensagem. |
| `OnReceiveMessage` | É chamado uma vez por mensagem recebida, com o jogador que a enviou. |
| `WillMessageBeDropped(size)` | Retorna `true` quando uma mensagem de `size` bytes é grande demais ou faria a fila ultrapassar a capacidade naquele momento. |
| `NetworkCloggedPercentage()` | Indica a fração da cota para picos de envio já utilizada, de 0 a 1. |
| `Ping` | Ping da conexão local com o servidor do jogo, em milissegundos. |
| `GetServerStartTime()` | Retorna 0 na build atual do jogo. |
| `GetServerUptime()` | Na build atual do jogo, retorna o horário Unix atual em milissegundos a partir do relógio do próprio jogador. Portanto, os clientes não compartilham um mesmo relógio. |
| `GetInstanceOwner()` | Implementação provisória na build atual do jogo. Retorna um objeto que não corresponde a um jogador real. Veja [Modelos de autoridade](#authority-patterns). |

Empacote e leia os dados das mensagens com [BufferWriter e BufferReader](api/buffer-reader-writer.md). `BufferWriter.Position` indica o número de bytes escritos. `Length` indica a capacidade do buffer subjacente, que costuma ser maior. Por isso, use `Position` para medir o tamanho da mensagem.

## Envio e recebimento [#sending-and-receiving]

Inscreva o manipulador em `Start`, cancele a inscrição em `OnDestroy` e inicie cada mensagem com um byte que sirva de marcador para que o destinatário saiba o que vem a seguir:

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

`OnReceiveMessage` é um canal único para todo o conteúdo. Cada comportamento de um mundo que se inscreve recebe todas as mensagens destinadas ao mundo, o que reforça a importância do byte usado como marcador de mensagem. Cada prop ou avatar tem um canal próprio, independente do canal do mundo.

O span `message` só é válido durante a execução do manipulador, pois a memória subjacente é liberada assim que o manipulador retorna. Leia os dados necessários de imediato ou mantenha uma cópia com `message.ToArray()`. Se o manipulador lançar uma exceção, o jogo a captura, registra no log e deixa de executar os demais manipuladores daquela mensagem. O cliente descarta mensagens de jogadores que ainda não reconhece antes de entregá-las ao script.

## Destinatários de uma mensagem [#who-receives-a-message]

A mensagem segue para o mesmo conteúdo nos outros clientes da instância. Em um mundo, o destinatário é o script do mundo. Em um prop, são as cópias daquele prop colocado na cena. Duas instâncias do mesmo prop colocadas na cena são independentes e não recebem as mensagens uma da outra.

| `playerIds` | Destinatários |
| --- | --- |
| `null` ou um array vazio | Todos os demais jogadores da instância que têm o conteúdo carregado e executam o script. |
| IDs de rede obtidos com `Player.GetNetworkId()` | Apenas os jogadores informados. O ID do jogador local e os IDs dos jogadores que não estão na instância são removidos primeiro. Se não restar nenhum, a mensagem é descartada. Com mais de 28 IDs, o jogo envia várias cópias da mensagem, e cada cópia consome parte da cota. |

Se o filtro de conteúdo Scripts de um cliente removeu o script de um avatar ou prop, não há uma cópia para receber a mensagem (veja [Quem executa o código](runtime-lifecycle.md#who-runs-your-code)). Prepare o prop ou avatar de modo que a aparência e o funcionamento continuem aceitáveis sem o script.

A cópia local só recebe a mensagem quando a chamada inclui `loopback: true`. O loopback chama o manipulador imediatamente, dentro de `SendMessage`, com `LocalPlayer.PlayerObject` como remetente. Isso ocorre mesmo quando a mensagem é descartada para todos os outros jogadores.

## Entrega confiável ou sem garantia [#reliable-or-unreliable]

| `SendType` | Entrega na build atual do jogo |
| --- | --- |
| `Reliable` | Usa a entrega confiável do jogo. Use para eventos e estados que precisam chegar ao destino, como o acionamento de um botão, o resultado de uma rodada ou o estado para quem acaba de entrar. |
| `Unreliable` | Entrega sem garantia, ou seja, a mensagem pode se perder. Use para atualizações frequentes em que cada novo valor substitui o anterior, como uma posição enviada várias vezes por segundo. |
| `UnreliableSequenced` | O envio funciona exatamente como em `Unreliable`, sem controle automático da ordem. |

Se a ordem dos dados enviados sem garantia de entrega for importante, inclua um contador em cada mensagem e ignore mensagens anteriores à última atualização recebida.

## Limites de tamanho e taxa de envio [#size-and-rate-limits]

A cota de rede pertence a cada cópia carregada de um conteúdo. O mundo, cada prop colocado na cena e cada avatar têm cotas próprias.

| Limite | Valor | Efeito ao ultrapassá-lo |
| --- | --- | --- |
| Tamanho da mensagem | 8113 bytes de dados da mensagem | A mensagem é descartada na chamada a `SendMessage`, sem erro e sem registro no log. |
| Taxa sustentada | 8 KB por segundo | As mensagens aguardam na fila até haver espaço para o envio. |
| Pico de envio | 32 KB | O envio também fica suspenso até a reposição da cota. |
| Fila | 256 KB | Novas mensagens são descartadas na chamada a `SendMessage`, sem aviso. |

As mensagens em espera mantêm a ordem da fila. Por isso, o acúmulo de atualizações frequentes também atrasa um evento de entrega confiável colocado na fila depois delas. `WillMessageBeDropped(size)` permite verificar de antemão os limites da primeira e da última linha da tabela, mas não o de pico de envio. Para acompanhar o pico, consulte `NetworkCloggedPercentage()` e deixe de enviar atualizações dispensáveis enquanto o valor estiver alto. O jogo também limpa a fila ao desconectar o cliente ou descarregar o conteúdo.

Envie atualizações frequentes em mensagens pequenas e sem garantia de entrega. Envie o estado quando mudar, em vez de enviá-lo a cada quadro, e divida os dados acima de cerca de 8 KB em partes numeradas para que o destinatário possa remontá-los.

## Agrupamento e envio da fila [#batching-and-flushing]

`SendMessage` apenas coloca a mensagem na fila. A cada ciclo de rede (40 vezes por segundo, a menos que a instância use outra frequência), o jogo envia as mensagens enfileiradas, reunindo as consecutivas com o mesmo modo de entrega e os mesmos destinatários em lotes de até cerca de 8 KB. Cada mensagem acrescenta 4 bytes, e cada lote, 11 bytes de cabeçalho, que também contam para a cota.

Cada lote é endereçado ao mesmo conteúdo nos demais clientes, identificado pelo nome do objeto raiz do conteúdo. Mundos e props têm a mesma raiz em todos os clientes, de modo que as cópias conseguem se comunicar.

### Scripts de avatar [#avatar-scripts]

Na build atual do jogo, as cópias de um avatar não se comunicam dessa maneira. Na hierarquia, o avatar está abaixo do objeto de jogador de quem o usa. Os outros clientes atribuem a esse objeto o nome correspondente ao ID de usuário de quem usa o avatar, enquanto o cliente local o chama de `_PLAYERLOCAL`. Assim, a cópia no cliente de quem usa o avatar tem um endereço diferente de todas as demais. As mensagens enviadas pelo avatar de quem o usa nunca chegam às outras cópias, e as mensagens destinadas à cópia de quem usa o avatar nunca chegam a ela. As cópias nos clientes de dois outros jogadores compartilham um endereço e conseguem trocar mensagens entre si.

Como cada cliente atribui esse mesmo nome ao próprio objeto de jogador, as mensagens da cópia de quem usa o avatar acabam chegando a outro destino. Em cada um dos outros clientes, elas seguem para o avatar usado pelo jogador daquele cliente, caso o avatar tenha scripts, mesmo que seja um avatar diferente. Um script de avatar inscrito em `OnReceiveMessage` pode, portanto, receber mensagens dos avatares de outras pessoas. Inicie cada mensagem de avatar com um marcador exclusivo daquele avatar, confira o comprimento e ignore o que o script não reconhecer. Para implementar lógica de avatar em rede, coloque-a em um prop que o avatar coloca na cena, como no exemplo de [alternância de acessórios](/wasm/examples/avatar/accessory-toggle/).

## Modelos de autoridade [#authority-patterns]

O modelo mais simples de estado compartilhado atribui a um único jogador a autoridade para alterá-lo, enquanto os demais apenas o consultam. Em um mundo, a escolha mais direta seria o proprietário da instância, mas `Networking.GetInstanceOwner()` retorna um objeto que não corresponde a um jogador real na build atual do jogo. Por isso, `GetInstanceOwner() == LocalPlayer.PlayerObject` resulta em falso em todos os clientes. `OnInstanceOwnerChange` também não resolve o problema, pois só é disparado quando o proprietário muda e o script não recebe essa informação antes da troca.

Uma forma que funciona é cada cliente escolher por conta própria o mesmo jogador como autoridade. `Player.GetAllPlayers()` lista todos os jogadores remotos e o jogador local. Como o servidor atribui os IDs de rede, eles são iguais em todos os clientes. Escolha o jogador com o menor ID de rede para que todos os clientes cheguem à mesma decisão sem enviar mensagens:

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

Permita cada alteração somente se `IsAuthority()` retornar verdadeiro. No recebimento, aceite o estado apenas quando `sender == GetAuthority()`. Em `OnPlayerLeft`, o jogador que está saindo ainda pode constar na lista. Passe-o como `ignore` para que, caso ele tenha a autoridade, o jogador com o menor ID entre os restantes passe imediatamente na verificação e envie o estado de que dispõe, mantendo todos sincronizados. A ordem de `GetAllPlayers()` varia entre clientes. Por isso, nunca distribua papéis, como equipes ou turnos, com base na posição na lista. Ordene ou compare os IDs de rede.

| Conteúdo | Quem deve ter a autoridade | Como verificar |
| --- | --- | --- |
| Mundo | O jogador com o menor ID de rede | Os métodos auxiliares acima. |
| Prop | Quem colocou o prop na cena | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` no cliente de quem colocou o prop na cena. No recebimento, compare `sender` com `Prop.GetCurrentProp().GetSpawner()`. |
| Avatar | Quem usa o avatar, considerando a ressalva acima | `WasmUtils.GetOwnerContext()` retorna `None` para avatares na build atual do jogo. Por isso, compare `Avatar.GetCurrentAvatar().GetWearer()` com `LocalPlayer.PlayerObject`. |

Dois outros modelos se adequam melhor a certos tipos de estado. Quando cada jogador altera apenas o próprio registro (a pontuação ou o assento, por exemplo), não é necessário definir uma autoridade. Cada jogador envia o próprio valor, e os destinatários só aceitam um registro do jogador ao qual ele pertence. Quando os jogadores enviam ações pontuais («adicionar um ponto»), envie-as à autoridade com entrega confiável, para que ela aplique as ações na ordem de chegada e devolva o resultado. O exemplo ao fim da página usa esse modelo.

## Entrada tardia [#late-joiners]

As mensagens anteriores não são retransmitidas. Um cliente que entra na instância ou uma cópia de um prop carregada depois só recebe mensagens enviadas após o carregamento. O jogo descarta mensagens destinadas a conteúdo que o cliente ainda não carregou. Por isso, alguém precisa enviar o estado atual quando um novo jogador entra.

Em um mundo, quem tem autoridade faz isso em `OnPlayerJoined`, que executa em todos os clientes que já estão na instância quando alguém entra, como mostra o método auxiliar acima. A cópia de um prop no cliente de quem acaba de entrar costuma carregar pouco depois da entrada, tarde demais para receber esse envio. Nesse caso, faça a cópia carregada depois solicitar o estado em `Start` a quem colocou o prop na cena, e faça a cópia dessa pessoa responder ao remetente. O exemplo de prop abaixo demonstra esse procedimento.

## Validação das mensagens recebidas [#checking-what-you-receive]

Qualquer jogador da instância que tenha o conteúdo carregado pode enviar a ele uma sequência arbitrária de bytes. Trate cada mensagem como dados de entrada que precisam ser validados.

| Verificação | Motivo |
| --- | --- |
| Remetente | Aceite o estado compartilhado apenas de quem tem autoridade ou de quem colocou o prop na cena, e o registro individual de um jogador apenas daquele jogador. |
| Comprimento e marcador | `BufferReader` lança `IndexOutOfRangeException` ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain.") quando a mensagem é mais curta do que o esperado. Confira `Remaining` antes da leitura ou envolva as leituras em `try`/`catch (Exception)`. |
| Cada valor | Restrinja os números ao intervalo utilizado e rejeite índices fora dos limites dos arrays. Ao alocar arrays ou strings com base em uma contagem recebida na mensagem, imponha um limite. |
| Ações permitidas à mensagem | Nunca permita que uma mensagem conceda algo que o remetente não teria direito a receber. |

## Testes [#testing]

Um mundo aberto com Build & Test funciona offline. O jogo desconecta o cliente antes de carregar o mundo e o coloca em uma instância de teste local (os detalhes da instância exibem "You are currently in a local test instance."). Assim, ninguém mais pode entrar e nenhuma mensagem enviada sai do cliente. Teste a comunicação pela rede no mundo após o envio.

Use dois clientes na mesma instância, com outra conta no segundo. Registre cada envio e recebimento com o ID de rede do remetente (`sender.GetNetworkId()`) e teste as situações que podem causar falhas nos scripts em rede, como a entrada de um jogador após uma mudança de estado, a saída de quem tem autoridade e um prop colocado na cena antes da chegada do segundo cliente. No caso dos scripts de avatar, verifique também se a cópia de quem usa o avatar participa da comunicação.

## Exemplos [#examples]

Este script de mundo mantém uma pontuação compartilhada. Qualquer jogador pode pressionar o botão. Quem tem autoridade aplica a alteração, envia a nova pontuação a todos, atualiza quem entra depois e transfere a autoridade ao sair.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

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
}
```

Este script de prop permite que a pessoa que colocou o prop na cena alterne entre objetos filhos. Apenas a cópia no cliente dessa pessoa altera o estado, e uma cópia carregada depois solicita o estado a ela.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

Os exemplos [Contador em rede](examples/06-networked-counter.md), [Jogo por turnos](examples/world/turn-based.md), [RPG em rede](examples/world/networked-rpg.md) e [Prop de dado](examples/prop/dice-roller.md) usam os mesmos modelos em scripts maiores.

## Tópicos relacionados [#related]

[BufferWriter e BufferReader](api/buffer-reader-writer.md) explica como empacotar os dados, [Eventos](events.md) lista `OnPlayerJoined` e `OnPlayerLeft`, [Guia de criação de scripts para props](prop-scripting.md) descreve quem colocou o prop na cena e as outras cópias do prop, e [Limites](limits.md) reúne todas as cotas.
