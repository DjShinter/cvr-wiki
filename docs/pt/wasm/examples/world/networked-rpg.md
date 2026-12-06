---
title: RPG em rede
description: RPG multijogador para mundos em que o jogador com o menor ID de rede coordena o grupo. Os membros ganham XP, sobem de nível e consultam os atributos uns dos outros em uma cópia sincronizada do estado do grupo.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

A versão multijogador do [RPG](rpg.md) reúne até 64 jogadores em um grupo no mesmo mundo. O jogador que assume a autoridade mantém o estado de referência do grupo (`List<PartyMember>`) e processa todas as ações. Quando os demais enviam solicitações `MSG_ATTACK`, `MSG_REST` ou `MSG_JOIN_REQUEST`, a autoridade as valida e aplica antes de enviar uma cópia completa do estado a todos. Cada cliente consulta `Player.GetAllPlayers()` para determinar quem tem o menor ID de rede e, portanto, detém a autoridade. Como o estado fica apenas na memória, só é preservado enquanto alguém com a última cópia permanecer na instância e se perde quando todos saem. Para preservá-lo por mais tempo, use `FileStorage`. O script usa `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` e `Networking`.

## Configuração da cena [#scene-setup]

Adicione dois rótulos do TMP, `partyLabel` para listar os atributos de cada membro e `statusLabel` para mostrar o resultado das ações. Adicione os botões Attack e Rest e vincule-os aos respectivos métodos com o atributo `[ExternallyVisible]` (`OnAttackClicked` e `OnRestClicked`). Coloque o componente `NetworkedRpg` no GameObject raiz do mundo.

## Modelo de autoridade [#authority-model]

O proprietário da instância seria a escolha natural para assumir a autoridade, mas, na build atual do jogo, `Networking.GetInstanceOwner()` é uma implementação vazia que não retorna um jogador real. Assim, a condição `GetInstanceOwner() == LocalPlayer.PlayerObject` nunca é verdadeira em nenhum cliente. O script escolhe a autoridade com `GetAuthority()`, que retorna o jogador com o menor ID de rede na lista de `Player.GetAllPlayers()`. Como os IDs são atribuídos pelo servidor e têm os mesmos valores em todos os clientes, a escolha sempre recai sobre o mesmo jogador. Desconsidere a ordem de `GetAllPlayers()`, pois ela varia de um cliente para outro.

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

| Marcador | Nome | Origem → Destino | Pacote de dados |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | qualquer jogador → autoridade | (vazio) |
| 2 | `MSG_STATE` | autoridade → todos | total de membros em um `int` + 18 bytes por membro |
| 3 | `MSG_ATTACK` | qualquer jogador → autoridade | (vazio) |
| 4 | `MSG_REST` | qualquer jogador → autoridade | (vazio) |

A mensagem reserva 18 bytes para os dados de cada membro.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Com quatro jogadores, a cópia do estado ocupa 77 bytes, dos quais 1 corresponde ao marcador, 4 à contagem de membros e 4 × 18 aos dados dos membros. O script cria o `BufferWriter` com a capacidade exata para esses dados (`5 + party.Count * 18`), e o buffer cresce conforme necessário.

## Decisões de implementação [#design-notes]

Guarde o estado do grupo em uma estrutura compacta (`PartyMember`) que contenha apenas os campos a replicar. Mantenha referências do Unity, como `Player` ou `Transform`, fora desse estado. Envie `netId` e, quando for preciso localizar o jogador, consulte `Player.GetAllPlayers()` no cliente local. Para identificar o jogador, use `GetNetworkId()` se bastar um ID válido na sessão ou `GetUserId()` se for necessário um ID persistente, que exige `AccessUserIdentity`. Nunca use `GetUsername()` para esse fim, pois o nome de usuário pode mudar.

O grupo se mantém quando há uma transferência de autoridade. Quando um jogador sai, `OnPlayerLeft` passa esse jogador a `IsAuthority(player)` para excluí-lo da verificação, pois ele ainda pode constar na lista durante o processamento do evento. Se quem saiu detinha a autoridade, a verificação passa a reconhecer o jogador com o menor ID de rede entre os que ficaram. A partir da última cópia do estado que recebeu, a nova autoridade inclui a si mesma no grupo se ainda não fizer parte dele, remove quem saiu e reenvia o estado a todos. Uma cópia recebida pode sobrescrever a anterior. Se o `MSG_JOIN_REQUEST` de quem entrou depois cruzar com um `MSG_STATE` em trânsito, o cliente recebe duas cópias em rápida sequência e passa a usar a segunda.

Aceite `MSG_STATE` apenas da autoridade atual. Ao receber a mensagem, confira `sender == GetAuthority()` antes de alterar o estado e valide os limites do array. Como um remetente mal-intencionado pode declarar `count = 2147483647`, imponha um limite razoável, de 64 neste exemplo, antes de alocar memória.

Envie o estado a todos somente quando houver uma mudança, seja por um ataque que atinge o alvo, pela entrada ou saída de um jogador ou pela transferência de autoridade. Nessa escala, uma cópia completa do estado ocupa pouco espaço e é mais simples de enviar do que atualizações incrementais por atributo. As atualizações incrementais começam a compensar quando há centenas de membros ou quando os dados de posição são mais detalhados.

Antes de gravar `party` em `FileStorage`, considere como o estado passa para a próxima autoridade quando a atual deixa a instância, pois a persistência de dados torna essa transferência mais complexa. Só implemente a persistência se o jogo precisar dela e, nesse caso, planeje a transferência primeiro.

## Validador [#validator]

Cole `NetworkedRpg.cs` no [validador](../../validator.mdx) com o contexto **World** selecionado. O script define os eventos do jogo `OnPlayerJoined` e `OnPlayerLeft`.

Como `PartyMember` é uma estrutura com campos de tipos primitivos e o atributo `[Serializable]`, é possível marcar `List<PartyMember>` com `[WasmSerialized]`. Assim como os demais tipos serializáveis personalizados, a estrutura é declarada como `partial` para que o gerador de código-fonte do CCK possa estendê-la.

## Extensões do exemplo [#extending-it]

| Extensão | Ideia |
| --- | --- |
| Grupo persistente entre sessões | A autoridade grava `party` em `FileStorage` sempre que envia o estado a todos. Quando outra autoridade assume, ela carrega o estado com `Load()`. Decida se o estado pertence ao mundo ou a usuários específicos. |
| NPCs inimigos | Simule os NPCs no cliente da autoridade. Eles fazem parte de `party` e usam o bit de sinal de um `netId` negativo como sinalizador. As ações dos clientes não podem ter esses NPCs como alvo. |
| Inventário e itens deixados por inimigos | Guarde os itens em um array separado para cada membro, pois um campo do tipo array faria `PartyMember` deixar de ser uma estrutura simples. Envie só a alteração quando um item cair. |
| Chat do grupo | Use um marcador `MSG_CHAT` com uma string gravada por `BufferWriter.Write(string)`. A autoridade reenvia a mensagem a todos e pode filtrar spam. |

## Código-fonte completo [#full-source]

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

A página [Rede](../../networking.md) trata de SendType, endereçamento e MTU, e a seção [Eventos de rede](../../events.md#networking-events) lista `OnPlayerJoined` e `OnPlayerLeft`, que acionam a transferência de autoridade. Para um exemplo mais simples de máquina de estados com uma única autoridade, consulte [Jogo por turnos](turn-based.md).
