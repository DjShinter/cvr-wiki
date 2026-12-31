---
title: RPG em rede
description: RPG multijogador para mundos em que o jogador com o menor ID de rede coordena o grupo. Os membros ganham XP, sobem de nível e consultam os atributos uns dos outros por meio de uma cópia sincronizada do estado.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "597ec4b47e64"
---

Esta é a versão multijogador do [RPG](rpg.md), com um grupo de até 64 jogadores no mesmo mundo. Um dos jogadores, a autoridade, mantém o estado de referência (`List<PartyMember>`) e processa todas as ações. Os demais enviam solicitações `MSG_ATTACK`, `MSG_REST` ou `MSG_JOIN_REQUEST`, que a autoridade valida e aplica antes de enviar uma cópia completa do estado a todos. A autoridade é o jogador com o menor ID de rede, e cada cliente determina quem é esse jogador com `Player.GetAllPlayers()`. O estado fica apenas na memória, de modo que se conserva enquanto alguém com a última cópia estiver na instância e se perde quando todos saem. Para conservar o estado por mais tempo, implemente a persistência com `FileStorage`. O script usa `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` e `Networking` e foi desenvolvido para mundos.

## Configuração da cena [#scene-setup]

Adicione dois rótulos do TMP, `partyLabel` para listar os atributos de cada membro do grupo e `statusLabel` para exibir o resultado das ações. Adicione também dois botões, Attack e Rest, e associe-os aos métodos com o atributo `[ExternallyVisible]`, `OnAttackClicked` e `OnRestClicked`, respectivamente. Coloque um componente `NetworkedRpg` em um GameObject do mundo e arraste os dois rótulos para os campos correspondentes.

## Modelo de autoridade [#authority-model]

A escolha natural para a autoridade seria o jogador retornado por `Networking.GetInstanceOwner()`, mas na build atual do jogo esse método é uma implementação vazia que não retorna um jogador real. Por isso, uma condição como `GetInstanceOwner() == LocalPlayer.PlayerObject` nunca é verdadeira em nenhum cliente. O próprio script escolhe a autoridade. `GetAuthority()` retorna o jogador com o menor ID de rede da lista de `Player.GetAllPlayers()`. Como o servidor atribui os IDs e todos os clientes veem os mesmos valores, a escolha recai sobre o mesmo jogador em cada cliente. Não use a ordem de `GetAllPlayers()` para isso, pois ela varia entre clientes.

```mermaid
sequenceDiagram
  participant P as Player who is not the authority
  participant O as Authority (lowest network id)
  participant E as Everyone else
  P->>O: MSG_ATTACK or MSG_REST
  Note over O: DoAttackLocally(sender) or DoRestLocally(sender)
  O->>E: BroadcastState()
  Note over O: The authority's own actions run DoAttackLocally(me), then BroadcastState()
  Note over E: Check sender == GetAuthority(),<br/>replace party[] with the payload, refresh the UI
```

## Protocolo de mensagens [#message-protocol]

| Marcador | Nome | Origem → destino | Dados da mensagem |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | qualquer jogador → autoridade | (nenhum) |
| 2 | `MSG_STATE` | autoridade → todos | contagem de membros em um `int` + 18 bytes por membro |
| 3 | `MSG_ATTACK` | qualquer jogador → autoridade | (nenhum) |
| 4 | `MSG_REST` | qualquer jogador → autoridade | (nenhum) |

Cada membro ocupa 18 bytes.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Uma cópia do estado com quatro jogadores ocupa 77 bytes, sendo 1 byte para o marcador, 4 para a contagem e 4 × 18 para os dados dos membros. O script cria o `BufferWriter` com essa capacidade exata (`5 + party.Count * 18`), que aumenta se necessário.

## Decisões de implementação [#design-notes]

Armazene o estado do grupo em uma estrutura compacta (`PartyMember`) com apenas os campos que precisam ser replicados. Mantenha referências a objetos, como `Player` ou `Transform`, fora do estado replicado, pois elas só têm significado no cliente que as possui. Envie `netId` e, quando precisar localizar o jogador, consulte `Player.GetAllPlayers()` no cliente local. Para identificar um jogador, use `GetNetworkId()` (válido por sessão) ou `GetUserId()` (persistente, exige `AccessUserIdentity`). Nunca use `GetUsername()`, pois os nomes de usuário podem mudar.

O grupo é preservado quando a autoridade muda. Quando um jogador sai, `OnPlayerLeft` chama `IsAuthority(player)` para ignorar esse jogador, pois ele ainda pode constar na lista enquanto o evento está sendo processado. Se quem saiu detinha a autoridade, o jogador com o próximo menor ID de rede passa a satisfazer essa condição. Como a nova autoridade já tem a última cópia do estado que recebeu, ela inclui a si mesma no grupo caso ainda não esteja nele, remove quem saiu e envia o estado novamente a todos. Uma cópia do estado pode sobrescrever outra. Se o `MSG_JOIN_REQUEST` de um jogador que acabou de entrar cruzar com um `MSG_STATE` em trânsito, o cliente recebe dois estados em rápida sequência e passa a usar o segundo.

Aceite `MSG_STATE` somente da autoridade atual, verificando `sender == GetAuthority()` antes de alterar qualquer dado, e valide os limites do array ao receber a mensagem. Um remetente mal-intencionado pode declarar `count = 2147483647`, então imponha um limite razoável (64 neste exemplo) antes de alocar memória.

Envie o estado a todos somente quando ele realmente mudar (um ataque atinge o alvo, um jogador entra ou sai, ou há uma transferência de autoridade), nunca a cada quadro. Uma cópia completa do estado é mais simples do que atualizações incrementais separadas por atributo e ocupa pouco espaço nessa escala. Protocolos com atualizações incrementais começam a compensar quando há centenas de membros ou dados de posição mais detalhados.

Antes de salvar `party` em `FileStorage`, considere como o estado será transferido quando a autoridade sair. A persistência de dados complica essa transferência. Implemente-a somente se as regras do jogo exigirem e planeje antes como a transferência ocorrerá.

## Teste do exemplo [#test-it]

Envie o mundo e entre na mesma instância com dois ou mais clientes (outros jogadores ou contas secundárias). Build & Test carrega o mundo apenas no cliente local.

1. Confira se o rótulo do grupo de cada cliente lista todos os membros por ID de rede.
2. Pressione Attack em um cliente que não detém a autoridade. O XP desse jogador aumenta em todos os clientes depois que a autoridade aplica a ação.
3. Peça a um novo jogador que entre na instância. Ele aparece no grupo no nível 1.
4. Faça o jogador que detém a autoridade sair. O jogador com o próximo menor ID de rede assume a autoridade, mantém o grupo e remove quem saiu.

## Validador [#validator]

Cole `NetworkedRpg.cs` no [validador](../../validator.mdx) com o contexto **World** selecionado. O script define os eventos do jogo `OnPlayerJoined` e `OnPlayerLeft`.

`PartyMember` é uma estrutura de tipos primitivos com o atributo `[Serializable]`, o que permite marcar `List<PartyMember>` com `[WasmSerialized]`. Como todo tipo serializável personalizado, a estrutura é declarada como `partial` para que o CCK possa gerar o código que a salva.

## Extensões do exemplo [#extending-it]

| Extensão | Ideia |
| --- | --- |
| Grupo persistente entre sessões | A autoridade grava `party` em `FileStorage` toda vez que envia o estado a todos, e uma autoridade posterior carrega os dados com `Load()` ao assumir. Decida se o estado pertence ao mundo ou a usuários específicos. |
| NPCs inimigos | Simule os NPCs no cliente da autoridade. Os NPCs fazem parte de `party` e usam como sinalizador o bit de sinal de um `netId` negativo. Nenhuma ação dos clientes pode ter esses NPCs como alvo. |
| Inventário e itens deixados por inimigos | Mantenha os itens em um array separado para cada membro (um campo do tipo array faria `PartyMember` deixar de ser uma estrutura simples) e envie uma atualização incremental quando um item for deixado. |
| Chat do grupo | Use um marcador `MSG_CHAT` com uma string, gravada por `BufferWriter.Write(string)`. A autoridade reenvia a mensagem a todos, o que permite filtrar spam. |

## Código-fonte completo [#full-source]

Também é possível baixar o código em [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class NetworkedRpg : WasmBehaviour
{
    [Serializable]
    public partial struct PartyMember
    {
        public short netId;
        public int hp;
        public int maxHp;
        public int level;
        public int xp;
    }

    public TextMeshProUGUI partyLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private List<PartyMember> party = new();

    private const byte MSG_JOIN_REQUEST = 1;
    private const byte MSG_STATE        = 2;
    private const byte MSG_ATTACK       = 3;
    private const byte MSG_REST         = 4;

    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
        if (IsAuthority()) EnsureSelfInParty();
        else SendJoinRequest();
        Refresh();
    }
    void OnDestroy() { Networking.OnReceiveMessage -= HandleMessage; }

    public void OnPlayerJoined(Player player)
    {
        if (!IsAuthority()) return;
        BroadcastState();
    }
    public void OnPlayerLeft(Player player)
    {
        // If the authority left, the next lowest network id takes over here.
        if (player == null || !IsAuthority(player)) return;
        EnsureSelfInParty();
        RemoveMember(player.GetNetworkId());
        BroadcastState();
    }

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        if (IsAuthority())
        {
            DoAttackLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_ATTACK);
        }
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        if (IsAuthority())
        {
            DoRestLocally(LocalPlayer.PlayerObject);
            BroadcastState();
        }
        else
        {
            SendTag(MSG_REST);
        }
    }

    // --- owner-side logic ---

    private void DoAttackLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        int xpGain = UnityEngine.Random.Range(10, 26);
        pm.xp += xpGain;
        while (pm.xp >= 100 + (pm.level - 1) * 50)
        {
            pm.xp -= 100 + (pm.level - 1) * 50;
            pm.level++;
            pm.maxHp += 10;
            pm.hp = pm.maxHp;
        }
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} +{xpGain} xp");
    }

    private void DoRestLocally(Player actor)
    {
        if (actor == null) return;
        int idx = FindIndex(actor.GetNetworkId());
        if (idx < 0) return;
        PartyMember pm = party[idx];
        pm.hp = pm.maxHp;
        party[idx] = pm;
        SetStatus($"{actor.GetUsername()} rested");
    }

    private void EnsureSelfInParty()
    {
        Player me = LocalPlayer.PlayerObject;
        if (me == null) return;
        EnsureMember(me.GetNetworkId());
    }

    private void EnsureMember(short netId)
    {
        if (FindIndex(netId) >= 0) return;
        party.Add(new PartyMember { netId = netId, hp = 100, maxHp = 100, level = 1, xp = 0 });
    }

    private void RemoveMember(short netId)
    {
        int idx = FindIndex(netId);
        if (idx >= 0) party.RemoveAt(idx);
    }

    private int FindIndex(short netId)
    {
        for (int i = 0; i < party.Count; i++) if (party[i].netId == netId) return i;
        return -1;
    }

    // --- networking ---

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MSG_JOIN_REQUEST:
                if (!IsAuthority()) return;
                EnsureMember(sender.GetNetworkId());
                BroadcastState();
                break;

            case MSG_ATTACK:
                if (!IsAuthority()) return;
                DoAttackLocally(sender);
                BroadcastState();
                break;

            case MSG_REST:
                if (!IsAuthority()) return;
                DoRestLocally(sender);
                BroadcastState();
                break;

            case MSG_STATE:
                if (IsAuthority()) return;
                Player owner = GetAuthority();
                if (owner == null || sender != owner) return;
                r.Read(out int count);
                if (count < 0 || count > 64) return;
                party.Clear();
                for (int i = 0; i < count; i++)
                {
                    r.Read(out short nid);
                    r.Read(out int hp);
                    r.Read(out int maxHp);
                    r.Read(out int lvl);
                    r.Read(out int xp);
                    party.Add(new PartyMember { netId = nid, hp = hp, maxHp = maxHp, level = lvl, xp = xp });
                }
                Refresh();
                break;
        }
    }

    private void SendTag(byte tag)
    {
        Player owner = GetAuthority();
        if (owner == null) return;
        using var w = new BufferWriter(4);
        w.Write(tag);
        Networking.SendMessage(w,
            new short[] { owner.GetNetworkId() }, SendType.Reliable);
    }

    private void SendJoinRequest() => SendTag(MSG_JOIN_REQUEST);

    private void BroadcastState()
    {
        using var w = new BufferWriter(5 + party.Count * 18);
        w.Write(MSG_STATE);
        w.Write(party.Count);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            w.Write(pm.netId);
            w.Write(pm.hp);
            w.Write(pm.maxHp);
            w.Write(pm.level);
            w.Write(pm.xp);
        }
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    // Networking.GetInstanceOwner() returns no player in the current game build, so every
    // client picks the same authority itself: the player with the lowest network id.
    // Pass the player who is leaving as ignore, because they can still be listed in OnPlayerLeft.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    // --- UI ---

    private void Refresh()
    {
        if (partyLabel == null) return;
        var sb = new System.Text.StringBuilder(party.Count * 48);
        for (int i = 0; i < party.Count; i++)
        {
            PartyMember pm = party[i];
            sb.Append('#').Append(pm.netId)
              .Append("  Lvl ").Append(pm.level)
              .Append("  HP ").Append(pm.hp).Append('/').Append(pm.maxHp)
              .Append("  XP ").Append(pm.xp)
              .Append('\n');
        }
        partyLabel.text = sb.ToString();
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Tópicos relacionados [#related]

A página [Rede](../../networking.md) trata de SendType, endereçamento e limites de tamanho das mensagens, e a seção [Eventos de jogadores](../../events.md#player-events) lista `OnPlayerJoined` e `OnPlayerLeft`, que acionam a transferência de autoridade. Para um exemplo mais simples de máquina de estados com uma única autoridade, consulte [Jogo por turnos](turn-based.md).
