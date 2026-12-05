---
title: Trechos adaptados de UdonSharp
description: "Seis exemplos curtos de UdonSharp da documentação do VRChat e suas adaptações para CVR WASM, de um cubo giratório à comunicação entre comportamentos."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Estes são seis trechos de UdonSharp que você costuma encontrar ao começar a criar scripts para mundos do VRChat. Cada trecho aparece ao lado da versão para CVR WASM, com uma explicação do que mudou.

## 1. Cubo giratório

O cubo gira em torno do eixo Y a 90°/s. Esta é a adaptação mais simples do conjunto, pois só muda a classe base. Veja a versão original em UdonSharp.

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

Veja a versão para CVR WASM.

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

`UdonSharpBehaviour` vira `WasmBehaviour`. A classe precisa ser `partial` porque o código que registra os bindings gera a outra parte da classe.

O código-fonte está em [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Configurações do jogador

Este trecho agora pode ser adaptado quase sem alterações. No VRChat, os scripts de mundo ajustam o jogador com `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` e `SetGravityStrength` de `VRCPlayerApi`. O CVR expõe o controlador de personagem local como `LocalPlayer.CharacterController`, com `SetJumpImpulse`, `SetMaxWalkSpeed` e `SetOverrideGravity`. A API não oferece um método separado para ajustar a velocidade de corrida. A adaptação também restaura o controlador em `OnDestroy`. Veja as chamadas em UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Este é o equivalente mais próximo em CVR WASM.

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

`SetOverrideGravity` recebe o modo de alinhamento como `int`. Os valores de `GravitySystem.PlayerAlignmentMode` no jogo são `Auto` (0), `Disabled` (1), `Instantly` (2) e `Custom` (3).

O código-fonte está em [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interação

Ao clicar em um GameObject, você o desativa. Veja como fazer isso em UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Veja a versão para CVR WASM.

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

O CVR não oferece uma sobrescrita de `Interact()`. Adicione ao objeto um `CVRInteractable` do CCK com uma ação `OnInteractDown` e uma operação `MethodCall` cujo UnityEvent aponte para `OnInteracted`. O método precisa ser `public` e ter o atributo `[ExternallyVisible]`. A página [Redirecionamento de eventos do Unity](../../unity-events-rewiring.md) explica como as chamadas persistentes chegam ao módulo WASM.

O código-fonte está em [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teletransportar o jogador

Um clique teletransporta o jogador local até um transform. Veja como fazer isso em UdonSharp.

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

Veja a versão para CVR WASM.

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

`Networking.LocalPlayer.TeleportTo(...)` vira `LocalPlayer.CharacterController.TeleportTo(...)`. O CVR não tem um argumento para a orientação no destino. Você escolhe se quer interpolar o movimento, refazer a aderência ao chão e manter a velocidade atual. Conecte a chamada a um `CVRInteractable` como no exemplo de interação.

O código-fonte está em [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Listar jogadores

Este trecho lista todos os jogadores da instância. Veja a versão em UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Veja a versão para CVR WASM.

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

A tabela compara as duas versões.

| UdonSharp | CVR WASM |
| --- | --- |
| Quem faz a chamada aloca um array com o tamanho máximo | `Player.GetAllPlayers()` retorna um novo `Player[]` com o tamanho exato |
| Propriedade `.displayName` | Método `.GetUsername()` |
| Você precisa pular entradas nulas | O array vem sem posições vazias, mas uma verificação de nulos tem baixo custo |

Se você quiser listar todos os outros jogadores, use `Player.GetRemotePlayers()`.

O código-fonte está em [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Comunicação entre comportamentos

O exemplo em Udon mostra quatro operações comuns. Ele lê um campo de outro comportamento, chama um método desse comportamento, envia uma mensagem a todos e envia outra ao proprietário (no CVR, a autoridade que seu script escolhe). No WASM, as duas primeiras operações usam C# comum e as operações de rede continuam explícitas.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (acesso direto ao campo, pois os dois comportamentos estão no mesmo módulo WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + um byte de marcador |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

A adaptação coloca dois comportamentos (`CommsExample`, `AnotherExample`) no mesmo arquivo. Cada um escuta `Networking.OnReceiveMessage` e usa o primeiro byte da mensagem para decidir que método chamar. `CommsExample.DoStuff()` envia `MSG_NETWORK_EVENT_STUFF` a todos. Ao receber a mensagem, `NetworkEventStuff()` altera `other.publicBoolean`, chama `other.RunMethod()` e envia `MSG_DO_OWNER_STUFF` à autoridade. O CVR não tem um proprietário por objeto e `Networking.GetInstanceOwner()` não retorna um jogador real na build atual do jogo. Por isso, `GetAuthority()` escolhe o jogador com o menor ID de rede em `Player.GetAllPlayers()`. Assim, todos os clientes escolhem o mesmo jogador. A página [Rede](/wasm/networking#authority-patterns) explica esse padrão.

Essa adaptação exige mais código porque o módulo vem com a reflexão desativada. Para processar uma mensagem de rede, seu código associa o byte de marcador a um método sem precisar buscar pelo nome. Monte as mensagens com `BufferWriter` e leia com `BufferReader`.

O código-fonte está em [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
