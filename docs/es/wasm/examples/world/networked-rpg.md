---
title: RPG sincronizado en red
description: RPG multijugador para mundos en el que el jugador con el ID de red más bajo dirige el grupo y sus integrantes ganan XP, suben de nivel y consultan las estadísticas de los demás a partir de una instantánea sincronizada.
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "6dbf374bdd64"
---

En la versión multijugador del [RPG](rpg.md), hasta 64 jugadores pueden formar un grupo en el mismo mundo. El jugador con autoridad conserva el estado de referencia (`List<PartyMember>`) y procesa todas las acciones. Cuando los demás jugadores envían una solicitud `MSG_ATTACK`, `MSG_REST` o `MSG_JOIN_REQUEST`, el jugador con autoridad la valida, la aplica y difunde una instantánea completa. Cada cliente consulta `Player.GetAllPlayers()` para identificar por su cuenta al jugador con el ID de red más bajo, que es quien tiene la autoridad.

El estado solo se guarda en memoria, por lo que dura mientras quede en la instancia alguien que tenga la última instantánea y se pierde al salir todos los jugadores. Para conservarlo durante más tiempo, se puede incorporar el guardado con `FileStorage`. El script se apoya en `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` y `Networking`.

## Configuración de la escena [#scene-setup]

La escena lleva dos etiquetas de TMP, `partyLabel` para mostrar las estadísticas de cada integrante del grupo y `statusLabel` para indicar el resultado de las acciones. Los botones «Atacar» y «Descansar» se conectan, respectivamente, a los métodos con el atributo `[ExternallyVisible]` `OnAttackClicked` y `OnRestClicked`. El componente `NetworkedRpg` se añade a la raíz del mundo.

## Modelo de autoridad [#authority-model]

En principio, la autoridad le correspondería al jugador que devuelve `Networking.GetInstanceOwner()`, pero en la versión actual del juego ese método tiene una implementación provisional y no devuelve ningún jugador real. Por eso una comparación como `GetInstanceOwner() == LocalPlayer.PlayerObject` da falso en todos los clientes.

El propio script asigna la autoridad mediante `GetAuthority()`, que identifica al jugador con el ID de red más bajo en la lista de `Player.GetAllPlayers()`. Como el servidor asigna los ID de red y todos los clientes reciben los mismos, todos coinciden en la elección. El orden de `GetAllPlayers()` se descarta como criterio porque puede variar de un cliente a otro.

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

## Protocolo de mensajes [#message-protocol]

| Etiqueta | Nombre | Remitente → Destinatario | Datos del mensaje |
| --- | --- | --- | --- |
| 1 | `MSG_JOIN_REQUEST` | cualquier jugador → jugador con autoridad | Sin datos |
| 2 | `MSG_STATE` | jugador con autoridad → todos los jugadores | Número de integrantes en un `int`, seguido de 18 bytes por integrante |
| 3 | `MSG_ATTACK` | cualquier jugador → jugador con autoridad | Sin datos |
| 4 | `MSG_REST` | cualquier jugador → jugador con autoridad | Sin datos |

Los datos de cada integrante se empaquetan en 18 bytes.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

La instantánea de un grupo de cuatro jugadores ocupa 77 bytes, de los cuales 1 corresponde a la etiqueta, 4 al número de integrantes y 4 × 18 a los datos de los cuatro integrantes. El script crea el `BufferWriter` con esa capacidad exacta (`5 + party.Count * 18`) y el búfer puede crecer si es necesario.

## Notas de diseño [#design-notes]

El estado del grupo se guarda en una estructura compacta (`PartyMember`) que solo contiene los campos que se replican. Las referencias de Unity, como `Player` o `Transform`, quedan fuera de ese estado. En su lugar se envía `netId` y, cuando hace falta acceder al jugador, el cliente lo busca localmente con `Player.GetAllPlayers()`. Para identificar al jugador se usa `GetNetworkId()` dentro de una sesión o `GetUserId()` si la identidad debe persistir entre sesiones (requiere `AccessUserIdentity`). Los nombres de usuario pueden cambiar, por lo que se descarta `GetUsername()` como identificador.

El grupo se conserva aunque cambie el jugador con autoridad. Cuando alguien sale de la instancia, `OnPlayerLeft` llama a `IsAuthority(player)` con el jugador saliente para excluirlo de la elección, ya que aún puede figurar en la lista mientras se ejecuta el evento. Si ese jugador tenía la autoridad, quien tiene el siguiente ID de red más bajo supera la comprobación. A partir de la última instantánea que recibió, el nuevo jugador con autoridad se incorpora al grupo si aún no figura, elimina a quien salió y vuelve a difundir el estado. Las instantáneas pueden reemplazarse entre sí, de modo que si el `MSG_JOIN_REQUEST` de un jugador que entra más tarde se cruza con un `MSG_STATE` en tránsito, ese jugador recibe dos estados casi seguidos y el segundo sustituye al primero.

Solo se aceptan los mensajes `MSG_STATE` del jugador que tiene la autoridad en ese momento. Al recibir el mensaje, se comprueban tanto `sender == GetAuthority()` como los límites del arreglo antes de modificar el estado. Como un remitente malintencionado podría indicar `count = 2147483647`, se aplica un límite razonable (64 en este ejemplo) antes de reservar memoria.

El estado se difunde únicamente cuando cambia, por ejemplo, cuando un ataque acierta, cuando entra o sale un jugador o cuando se transfiere la autoridad. Así se evita el envío en cada fotograma. Con un grupo de este tamaño, una instantánea completa es lo bastante pequeña y simplifica el envío frente a un protocolo que transmite los cambios de cada estadística por separado. Enviar solo los cambios empieza a compensar con cientos de integrantes o cuando se sincronizan posiciones con gran nivel de detalle.

Guardar `party` con `FileStorage` complica la transferencia del estado cuando sale el jugador con autoridad. Por eso conviene resolver primero cómo se hará esa transferencia e incorporar el guardado persistente solo si el diseño del juego lo requiere.

## Validador de scripts [#validator]

Para validar el script, se pega el contenido de `NetworkedRpg.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. El código define los eventos del juego `OnPlayerJoined` y `OnPlayerLeft`.

Como `PartyMember` es una estructura `[Serializable]` cuyos campos son de tipos primitivos, se puede declarar `List<PartyMember>` con el atributo `[WasmSerialized]`. Al igual que cualquier tipo serializable personalizado, la estructura se declara `partial` para que el generador de código fuente del CCK pueda ampliarla.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Idea |
| --- | --- |
| Persistencia del grupo entre sesiones | Cada vez que difunde el estado, el jugador con autoridad escribe `party` en `FileStorage`. El siguiente jugador con autoridad lo recupera mediante `Load()` al asumir esa función. El diseño debe definir si el estado pertenece al mundo o a usuarios concretos. |
| PNJ enemigos | Los PNJ se simulan en el cliente del jugador con autoridad y se incluyen en `party`, donde se distinguen por el bit de signo de un `netId` negativo. Las acciones de los clientes no pueden tenerlos como objetivo. |
| Inventario y botín | Los objetos de cada integrante se guardan en un arreglo independiente, ya que un campo de ese tipo haría que `PartyMember` dejara de ser una estructura simple. Cuando aparece botín, se envía solo el cambio. |
| Chat de grupo | Un mensaje con la etiqueta `MSG_CHAT` lleva una cadena escrita mediante `BufferWriter.Write(string)`. El jugador con autoridad vuelve a difundir los mensajes, lo que le permite filtrar el spam. |

## Código fuente completo [#full-source]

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

## Páginas relacionadas [#related]

La página de [Red](../../networking.md) explica SendType, el direccionamiento y la MTU, y la sección de [eventos de red](../../events.md#networking-events) recoge `OnPlayerJoined` y `OnPlayerLeft`, en los que se apoya la transferencia de autoridad. El [juego por turnos](turn-based.md) muestra una máquina de estados más sencilla con un solo jugador con autoridad.
