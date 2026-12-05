---
title: RPG sincronizado en red
description: RPG multijugador para mundos en el que el jugador con el ID de red más bajo gestiona el grupo. Sus integrantes ganan XP, suben de nivel y consultan las estadísticas de los demás mediante una instantánea sincronizada.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

Esta es la versión multijugador del [RPG](rpg.md). Hasta 64 jugadores pueden formar un grupo en un mismo mundo. Un jugador tiene la autoridad, conserva el estado de referencia (`List<PartyMember>`) y procesa todas las acciones. Los demás jugadores envían solicitudes `MSG_ATTACK`, `MSG_REST` o `MSG_JOIN_REQUEST`. El jugador con autoridad las valida, las aplica y difunde una instantánea completa. Cada cliente consulta `Player.GetAllPlayers()` para determinar quién tiene la autoridad, que corresponde al jugador con el ID de red más bajo. El estado solo se guarda en memoria. Se conserva mientras siga en la instancia alguien que tenga la última instantánea y se pierde cuando todos salen. Si quieres conservarlo durante más tiempo, guárdalo con `FileStorage`. El script usa `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` y `Networking`.

## Configuración de la escena

Agrega dos etiquetas de TMP. Usa `partyLabel` para mostrar las estadísticas de cada integrante y `statusLabel` para indicar el resultado de las acciones. Agrega los botones Attack y Rest y conéctalos a los métodos `[ExternallyVisible]` `OnAttackClicked` y `OnRestClicked`, respectivamente. Coloca un componente `NetworkedRpg` en la raíz del mundo.

## Modelo de autoridad

En principio, la autoridad correspondería al jugador que devuelve `Networking.GetInstanceOwner()`. En la versión actual del juego, el método es provisional y no devuelve un jugador real, por lo que una comprobación como `GetInstanceOwner() == LocalPlayer.PlayerObject` siempre da falso en todos los clientes. El script elige por su cuenta quién tiene la autoridad. `GetAuthority()` devuelve el jugador con el ID de red más bajo de `Player.GetAllPlayers()`. Como el servidor asigna los ID de red y todos los clientes ven los mismos, todos eligen al mismo jugador. Evita basarte en el orden de `GetAllPlayers()`, ya que varía de un cliente a otro.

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

## Protocolo de mensajes

| Etiqueta | Nombre | Origen → Destino | Datos del mensaje |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | cualquier jugador → jugador con autoridad | (sin datos) |
| 2 | `MSG_STATE` | jugador con autoridad → todos | número de integrantes como `int` + 18 bytes por integrante |
| 3 | `MSG_ATTACK` | cualquier jugador → jugador con autoridad | (sin datos) |
| 4 | `MSG_REST` | cualquier jugador → jugador con autoridad | (sin datos) |

Cada integrante ocupa 18 bytes.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Una instantánea de 4 jugadores ocupa 77 bytes. La etiqueta ocupa 1 byte, el número de integrantes ocupa 4 y los datos de los integrantes ocupan 4 × 18. El script crea el `BufferWriter` con esa capacidad exacta (`5 + party.Count * 18`) y el búfer crece si hace falta.

## Notas de diseño

Guarda el estado del grupo en una estructura compacta (`PartyMember`) con solo los campos que replicas. Para mantener las referencias de Unity, como `Player` o `Transform`, fuera del estado replicado, envía `netId` y busca al jugador localmente con `Player.GetAllPlayers()` cuando lo necesites. Para identificar a un jugador, usa `GetNetworkId()` durante la sesión o `GetUserId()` si necesitas un identificador persistente (requiere `AccessUserIdentity`). Evita `GetUsername()`, porque los nombres de usuario pueden cambiar.

El grupo se mantiene cuando cambia el jugador con autoridad. Cuando alguien sale, `OnPlayerLeft` llama a `IsAuthority(player)` para excluir a ese jugador, ya que todavía puede aparecer en la lista mientras se ejecuta el evento. Si quien salió tenía la autoridad, el jugador con el siguiente ID de red más bajo pasa la comprobación. Como ya tiene la última instantánea que recibió, se agrega al grupo si aún no figura, quita a quien salió y vuelve a difundir el estado. Cada instantánea puede sobrescribir la anterior. Si el `MSG_JOIN_REQUEST` de un jugador que acaba de entrar se cruza con un `MSG_STATE` en tránsito, ese jugador recibe dos estados casi seguidos y se queda con el segundo.

Acepta `MSG_STATE` solo del jugador que tiene la autoridad en ese momento. Comprueba `sender == GetAuthority()` antes de cambiar nada y valida los límites del arreglo al recibir el mensaje. Un remitente malintencionado podría indicar `count = 2147483647`. Limita ese valor a una cifra razonable (64 en este ejemplo) antes de reservar memoria.

Difunde el estado solo cuando cambie, por ejemplo, cuando acierte un ataque, entre o salga un jugador o se transfiera la autoridad. Evita difundirlo en cada fotograma. A esta escala, una instantánea completa ocupa poco y es más sencilla que enviar los cambios de cada estadística por separado. Los protocolos que envían solo los cambios empiezan a compensar con cientos de integrantes o cuando se sincronizan posiciones con mucho detalle.

Antes de guardar `party` con `FileStorage`, ten en cuenta qué ocurre cuando sale el jugador con autoridad y hay que transferir el estado. Define primero cómo funcionará esa transferencia e incorpora el guardado persistente solo si el diseño del juego lo requiere.

## Validador de scripts

Pega `NetworkedRpg.cs` en el [validador de scripts](../../validator.mdx) y selecciona el contexto **World**. El script define los eventos del juego `OnPlayerJoined` y `OnPlayerLeft`.

`PartyMember` es una estructura `[Serializable]` con campos de tipos primitivos, así que puedes declarar `List<PartyMember>` con el atributo `[WasmSerialized]`. Como todo tipo serializable personalizado, se declara `partial` para que el generador de código fuente del CCK pueda ampliarlo.

## Cómo ampliar el ejemplo

| Ampliación | Idea |
| --- | --- |
| Grupo persistente entre sesiones | El jugador con autoridad escribe `party` en `FileStorage` cada vez que difunde el estado. Quien asuma la autoridad más adelante lo carga con `Load()`. Decide si el estado pertenece al mundo o a usuarios concretos. |
| PNJ enemigos | Simúlalos en el cliente del jugador con autoridad. Los PNJ forman parte de `party` y se distinguen por el bit de signo de un `netId` negativo. Las acciones de los clientes no pueden tenerlos como objetivo. |
| Inventario y botín | Guarda los objetos en un arreglo separado por integrante (un campo de tipo arreglo haría que `PartyMember` dejara de ser una estructura simple). Envía solo el cambio cuando aparezca botín. |
| Chat de grupo | Usa la etiqueta `MSG_CHAT` para un mensaje con una cadena escrita mediante `BufferWriter.Write(string)`. El jugador con autoridad vuelve a difundir el mensaje y así puede filtrar el spam. |

## Código fuente completo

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

## Páginas relacionadas

En [Red](../../networking.md) se describen SendType, el direccionamiento y la MTU. La sección de [eventos de red](../../events.md#networking-events) recoge `OnPlayerJoined` y `OnPlayerLeft`, que gestionan la transferencia de autoridad. Si buscas una máquina de estados más sencilla con un solo jugador con autoridad, consulta el [juego por turnos](turn-based.md).
