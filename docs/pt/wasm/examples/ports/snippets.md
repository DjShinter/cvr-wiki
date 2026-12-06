---
title: Exemplos de UdonSharp adaptados para CVR WASM
description: "Seis exemplos curtos da documentação do VRChat em UdonSharp e em CVR WASM, da rotação de um cubo à comunicação entre comportamentos."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Estes seis trechos de UdonSharp costumam aparecer nos primeiros exemplos de criação de scripts para mundos do VRChat. Cada trecho vem acompanhado da adaptação para o CVR WASM e de uma explicação das mudanças.

## 1. Rotação de um cubo [#1-spinning-cube]

O cubo gira em torno do eixo Y a 90°/s. Este é o exemplo mais simples de adaptar, pois basta trocar a classe base da versão original em UdonSharp.

```csharp
using UnityEngine;
using UdonSharp;

public class RotatingCubeBehaviour : UdonSharpBehaviour
{
    private void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

Versão para o CVR WASM

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinningCube : WasmBehaviour
{
    void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

A versão em CVR WASM substitui `UdonSharpBehaviour` por `WasmBehaviour` e declara a classe como `partial`, pois a classe que registra os bindings gera a outra parte da definição.

O arquivo [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs) contém o código-fonte da adaptação.

## 2. Configurações do jogador [#2-player-settings]

Hoje, este exemplo pode ser adaptado com poucas mudanças. No VRChat, os scripts de mundo usam `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` e `SetGravityStrength` de `VRCPlayerApi` para ajustar o movimento do jogador. No CVR, `LocalPlayer.CharacterController` dá acesso ao controlador de personagem do jogador local e oferece `SetJumpImpulse`, `SetMaxWalkSpeed` e `SetOverrideGravity`, sem um método específico para ajustar a velocidade de corrida. A adaptação também restaura as configurações do controlador em `OnDestroy`. O primeiro trecho mostra as chamadas em UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Equivalente mais próximo no CVR WASM

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode 0 = Auto, matching the game's PlayerAlignmentMode.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

O método `SetOverrideGravity` recebe o modo de alinhamento como `int`. No jogo, `GravitySystem.PlayerAlignmentMode` define os valores `Auto` (0), `Disabled` (1), `Instantly` (2) e `Custom` (3).

O arquivo [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs) contém o código-fonte da adaptação.

## 3. Interação [#3-interact]

O script em UdonSharp desativa o GameObject quando o jogador clica nele.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Versão para o CVR WASM

```csharp
public partial class ClickMe : WasmBehaviour
{
    [ExternallyVisible]
    public void OnInteracted()
    {
        gameObject.SetActive(false);
    }
}
```

Como o CVR não permite sobrescrever `Interact()`, adicione ao GameObject um `CVRInteractable` do CCK com uma ação `OnInteractDown` e uma operação `MethodCall`. Configure o UnityEvent da operação para chamar `OnInteracted`, que precisa ser `public` e ter o atributo `[ExternallyVisible]`. A página [Redirecionamento de eventos do Unity](../../unity-events-rewiring.md) explica como as chamadas persistentes chegam ao módulo WASM.

O arquivo [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs) contém o código-fonte da adaptação.

## 4. Teletransporte do jogador [#4-teleport-player]

Na versão em UdonSharp, um clique teletransporta o jogador local para o destino indicado por um transform.

```csharp
public override void Interact()
{
    Networking.LocalPlayer.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        VRC_SceneDescriptor.SpawnOrientation.Default,
        false);
}
```

Versão para o CVR WASM

```csharp
[ExternallyVisible]
public void OnInteracted()
{
    if (targetPosition == null) return;
    LocalPlayer.CharacterController.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        interpolate: false,
        updateGround: true,
        preserveVelocity: false);
}
```

A chamada `Networking.LocalPlayer.TeleportTo(...)` passa a ser `LocalPlayer.CharacterController.TeleportTo(...)`. A API do CVR não oferece um argumento para a orientação no ponto de entrada. Os argumentos disponíveis permitem escolher se o teletransporte interpola o movimento, restabelece o contato com o chão e preserva a velocidade atual. Vincule a chamada a um `CVRInteractable`, como no exemplo de interação.

O arquivo [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs) contém o código-fonte da adaptação.

## 5. Lista de jogadores [#5-get-players]

A versão em UdonSharp lista todos os jogadores da instância.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Versão para o CVR WASM

```csharp
Player[] players = Player.GetAllPlayers();
if (players == null) return;
for (int i = 0; i < players.Length; i++)
{
    Player p = players[i];
    if (p == null) continue;
    Debug.Log(p.GetUsername());
}
```

As duas APIs diferem na alocação do array, na leitura do nome e no tratamento de entradas nulas.

| UdonSharp | CVR WASM |
| --- | --- |
| Quem faz a chamada aloca um array com o tamanho máximo | `Player.GetAllPlayers()` retorna um novo `Player[]` com o tamanho exato |
| Propriedade `.displayName` | Método `.GetUsername()` |
| Você precisa pular entradas nulas | O array vem sem posições vazias, mas uma verificação de nulos tem baixo custo |

Para listar apenas os jogadores remotos, use `Player.GetRemotePlayers()`.

O arquivo [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs) contém o código-fonte da adaptação.

## 6. Comunicação entre comportamentos [#6-cross-behaviour-communication]

No exemplo em Udon, o script lê um campo de outro comportamento, chama um método desse comportamento, envia uma mensagem a todos e envia outra ao proprietário, papel que, no CVR, cabe ao jogador escolhido pelo script como autoridade. No WASM, a leitura do campo e a chamada do método usam a sintaxe comum de C#, enquanto os envios continuam sendo chamadas explícitas à API de rede.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (acesso direto ao campo, pois os dois comportamentos estão no mesmo módulo WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + um byte de marcador |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

A adaptação reúne dois comportamentos (`CommsExample`, `AnotherExample`) no mesmo arquivo. Ambos escutam o evento `Networking.OnReceiveMessage` e usam o primeiro byte da mensagem como marcador para selecionar o método a chamar. `CommsExample.DoStuff()` envia `MSG_NETWORK_EVENT_STUFF` a todos e, no recebimento, `NetworkEventStuff()` altera `other.publicBoolean`, chama `other.RunMethod()` e envia `MSG_DO_OWNER_STUFF` à autoridade. Como o CVR não atribui um proprietário a cada objeto e `Networking.GetInstanceOwner()` não retorna um jogador real na build atual do jogo, `GetAuthority()` seleciona o jogador com o menor ID de rede na lista de `Player.GetAllPlayers()`. Esse critério faz com que todos os clientes selecionem o mesmo jogador, conforme explica a página [Rede](/wasm/networking#authority-patterns).

A adaptação precisa de mais código que a versão em Udon porque a reflexão vem desativada no módulo. Assim, o código que recebe as mensagens de rede precisa associar o byte do marcador ao método correspondente, sem buscar o método pelo nome. O script monta as mensagens com `BufferWriter` e as lê com `BufferReader`.

O arquivo [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs) contém o código-fonte da adaptação.
