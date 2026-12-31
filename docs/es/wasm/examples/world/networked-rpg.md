---
title: RPG sincronizado en red
description: "RPG multijugador para mundos: el jugador con menor ID de red dirige el grupo. Sus integrantes ganan XP, suben de nivel y ven las estadísticas de los demás."
tags: [wasm, examples, world, game, rpg, networking]
source: docs/examples/world/NetworkedRpg.cs
sourceHash: "24d9ba3af489"
---

En esta versión multijugador del [RPG](rpg.md), hasta 64 jugadores de un mundo forman un grupo. Un jugador tiene la autoridad, mantiene el estado de referencia (`List<PartyMember>`) y procesa todas las acciones. Los demás envían solicitudes `MSG_ATTACK`, `MSG_REST` o `MSG_JOIN_REQUEST`, que el jugador con autoridad valida y aplica antes de difundir una instantánea completa. La autoridad corresponde al jugador con el ID de red más bajo, que cada cliente identifica por su cuenta mediante `Player.GetAllPlayers()`. El estado se conserva únicamente en memoria, mientras quede en la instancia alguien que tenga la última instantánea, y se pierde cuando todos salen. Si se necesita conservarlo durante más tiempo, se puede incorporar el guardado persistente con `FileStorage`. El script utiliza `LocalPlayer.PlayerObject`, `Player.GetAllPlayers()` y `Networking`, y está diseñado para mundos.

## Configuración de la escena [#scene-setup]

Se añaden dos etiquetas de TMP, `partyLabel` para listar las estadísticas de todos los integrantes y `statusLabel` para mostrar el resultado de las acciones. Se añaden también dos botones, Atacar y Descansar, conectados a los métodos con el atributo `[ExternallyVisible]` `OnAttackClicked` y `OnRestClicked`, respectivamente. El componente `NetworkedRpg` se coloca en un GameObject del mundo y se arrastran ambas etiquetas a sus campos.

## Modelo de autoridad [#authority-model]

Lo habitual sería asignar la autoridad al jugador que devuelve `Networking.GetInstanceOwner()`, pero en la versión actual del juego es una implementación provisional que no devuelve ningún jugador real. Por ello, una comparación como `GetInstanceOwner() == LocalPlayer.PlayerObject` nunca da verdadero en ningún cliente. El propio script selecciona al jugador con autoridad. `GetAuthority()` devuelve al jugador con el ID de red más bajo de `Player.GetAllPlayers()`. Como los ID de red los asigna el servidor y todos los clientes ven los mismos, todos coinciden en la elección. El orden de `GetAllPlayers()` no sirve como criterio, porque difiere entre clientes.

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
| 2 | `MSG_STATE` | jugador con autoridad → todos los jugadores | Número de integrantes en un `int`, más 18 bytes por integrante |
| 3 | `MSG_ATTACK` | cualquier jugador → jugador con autoridad | Sin datos |
| 4 | `MSG_REST` | cualquier jugador → jugador con autoridad | Sin datos |

Cada integrante ocupa 18 bytes.

```text
[2 bytes] netId (short)
[4 bytes] hp (int)
[4 bytes] maxHp (int)
[4 bytes] level (int)
[4 bytes] xp (int)
```

Una instantánea de cuatro jugadores ocupa 77 bytes, con un byte de etiqueta, cuatro bytes para el número de integrantes y 4 × 18 bytes para los datos de los integrantes. El `BufferWriter` se crea con esa capacidad exacta (`5 + party.Count * 18`) y aumenta de tamaño si es necesario.

## Notas de diseño [#design-notes]

El estado del grupo se guarda en una estructura compacta (`PartyMember`) con solo los campos que se replican. Las referencias a objetos como `Player` o `Transform` deben quedar fuera del estado replicado, ya que solo tienen sentido en el cliente que las posee. Cuando hace falta acceder al jugador, se envía `netId` y se localiza al jugador en cada cliente mediante `Player.GetAllPlayers()`. Para identificar a un jugador se usa `GetNetworkId()` (por sesión) o `GetUserId()` (persistente, requiere `AccessUserIdentity`). Nunca se debe usar `GetUsername()` para este fin, porque los nombres de usuario pueden cambiar.

El grupo se mantiene cuando cambia la autoridad. Al salir un jugador, `OnPlayerLeft` llama a `IsAuthority(player)` con el jugador saliente como excepción, ya que todavía puede figurar en la lista durante el evento. Si quien salió tenía la autoridad, el jugador con el siguiente ID de red más bajo supera la comprobación. Como ya dispone de la última instantánea recibida, se añade al grupo si falta, elimina al integrante saliente y vuelve a difundir el estado. Las instantáneas pueden sustituirse entre sí. Si el mensaje `MSG_JOIN_REQUEST` de un jugador que entra más tarde se cruza con un `MSG_STATE` en tránsito, recibe dos estados casi seguidos y prevalece el segundo.

Solo se aceptan mensajes `MSG_STATE` del jugador con autoridad actual. Antes de modificar el estado, se comprueba `sender == GetAuthority()` y, al recibir los datos, se validan los límites de los arreglos. Un remitente malintencionado podría indicar `count = 2147483647`, por lo que se establece un máximo razonable (64 en este ejemplo) antes de reservar memoria.

El estado se difunde únicamente cuando cambia (al acertar un ataque, al entrar o salir un jugador o al transferirse la autoridad), nunca en cada fotograma. Una instantánea completa es más sencilla que enviar por separado los cambios de cada estadística y ocupa poco espacio a esta escala. Los protocolos que envían solo los cambios empiezan a compensar cuando hay cientos de integrantes o se sincronizan posiciones con gran nivel de detalle.

Conviene evaluar antes de guardar `party` de forma persistente con `FileStorage`, ya que el guardado complica la transferencia del estado cuando sale el jugador con autoridad. Solo se incorpora si el diseño del juego lo requiere, teniendo en cuenta desde el principio cómo se gestionará esa situación.

## Pruebas [#test-it]

Para probar el script, se sube el mundo y se entra a la misma instancia desde dos o más clientes (otros jugadores o cuentas secundarias). Build & Test solo carga el mundo en el cliente local.

1. La etiqueta del grupo de cada cliente muestra a todos los integrantes por ID de red.
2. Pulsar Atacar en un cliente sin autoridad. Los XP de ese jugador aumentan en todos los clientes después de que el jugador con autoridad aplique el cambio.
3. Hacer que entre otro jugador. Aparece en el grupo con nivel 1.
4. Hacer que salga el jugador con autoridad. Quien tiene el siguiente ID de red más bajo asume la autoridad, conserva el grupo y elimina al jugador saliente.

## Validador de scripts [#validator]

Para comprobar el ejemplo, se pega `NetworkedRpg.cs` en el [validador de scripts](../../validator.mdx) con el contexto **World**. El script define los eventos del juego `OnPlayerJoined` y `OnPlayerLeft`.

`PartyMember` es una estructura `[Serializable]` de tipos primitivos, lo que permite declarar `List<PartyMember>` con `[WasmSerialized]`. Como cualquier tipo serializable personalizado, se declara `partial` para que el CCK pueda generar el código que la guarda.

## Ampliaciones del ejemplo [#extending-it]

| Ampliación | Idea |
| --- | --- |
| Persistencia del grupo entre sesiones | El jugador con autoridad escribe `party` en `FileStorage` cada vez que difunde el estado, y un jugador que asuma posteriormente la autoridad lo recupera con `Load()`. Hay que determinar si el estado pertenece al mundo o a usuarios concretos. |
| PNJ enemigos | Se simulan en el cliente con autoridad. Los PNJ forman parte de `party` y se identifican mediante el bit de signo de un `netId` negativo. Ninguna acción de los clientes puede tenerlos como objetivo. |
| Inventario y botín | Los objetos de cada integrante se guardan en un arreglo independiente (un campo de tipo arreglo haría que `PartyMember` dejara de ser una estructura simple) y se envía solo el cambio cuando aparece botín. |
| Chat de grupo | Una etiqueta `MSG_CHAT` lleva una cadena escrita con `BufferWriter.Write(string)`. El jugador con autoridad vuelve a difundir el mensaje, lo que permite filtrar el spam. |

## Código fuente completo [#full-source]

El archivo también se puede descargar desde [/assets/examples/world/NetworkedRpg.cs](/assets/examples/world/NetworkedRpg.cs).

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

[Red](../../networking.md) explica SendType, el direccionamiento y los límites de tamaño de los mensajes. En la sección de [eventos de jugador](../../events.md#player-events) figuran `OnPlayerJoined` y `OnPlayerLeft`, que permiten transferir la autoridad. El [juego por turnos](turn-based.md) muestra una máquina de estados más sencilla con un único jugador con autoridad.
