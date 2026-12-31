---
title: Exemplos de UdonSharp adaptados para CVR WASM
description: "Seis exemplos curtos em UdonSharp da documentação do VRChat e suas adaptações para CVR WASM, de um cubo giratório à comunicação entre comportamentos."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

Estes seis trechos de UdonSharp são comuns no início do aprendizado de criação de scripts para mundos do VRChat. Cada um aparece ao lado da versão adaptada para o CVR WASM, com uma explicação das mudanças.

## 1. Rotação de um cubo [#1-spinning-cube]

O cubo gira em torno do eixo Y a 90°/s. É a adaptação mais simples do conjunto, pois só muda a classe base. Versão original em UdonSharp:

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

Versão para o CVR WASM:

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

A classe base `UdonSharpBehaviour` passa a ser `WasmBehaviour`, e a classe precisa ser declarada como `partial`, pois o CCK gera a outra parte da classe durante a build.

Código-fonte: [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Configurações do jogador [#2-player-settings]

Hoje é possível adaptar este exemplo quase diretamente. Os scripts de mundo do VRChat ajustam o movimento com `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` e `SetGravityStrength` de `VRCPlayerApi`. O CVR disponibiliza o controlador de personagem local em `LocalPlayer.CharacterController`, com os métodos `SetJumpImpulse`, `SetMaxWalkSpeed` e `SetOverrideGravity`, mas sem um método específico para definir a velocidade de corrida. A adaptação também restaura o controlador em `OnDestroy`. Para referência, seguem as chamadas em UdonSharp:

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Equivalente mais próximo no CVR WASM:

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

O método `SetOverrideGravity` recebe o modo de alinhamento como `int`: `0` corresponde a Auto, `1` a Disabled, `2` a Instantly e `3` a Custom. O último argumento é a velocidade de alinhamento usada no modo Custom. Essas configurações do jogador funcionam em scripts de mundos e props. Chame `LocalPlayer.CharacterController.Reset()` ao encerrar a atividade para restaurar a movimentação normal do jogador.

Código-fonte: [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Interação [#3-interact]

Ao clicar em um GameObject, ele é desativado. Em UdonSharp:

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Em CVR WASM:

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

O CVR não oferece a possibilidade de sobrescrever `Interact()`. Adicione ao objeto um `CVRInteractable` do CCK com uma ação `OnInteractDown` e uma operação `MethodCall` cujo UnityEvent chame `OnInteracted`. O método precisa ser `public` e ter o atributo `[ExternallyVisible]`. A página [Redirecionamento de eventos do Unity](../../unity-events-rewiring.md) explica como os eventos configurados no Inspector chamam os métodos do script.

Código-fonte: [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Teletransporte do jogador [#4-teleport-player]

Um clique teletransporta o jogador local até um transform. Em UdonSharp:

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

Em CVR WASM:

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

A chamada `Networking.LocalPlayer.TeleportTo(...)` passa a ser `LocalPlayer.CharacterController.TeleportTo(...)`. O CVR não tem um argumento para a orientação no ponto de entrada. Os argumentos permitem escolher se o teletransporte interpola o movimento, restabelece o contato com o chão e mantém a velocidade atual. Configure a chamada por meio de um `CVRInteractable`, da mesma forma que no exemplo de interação.

Código-fonte: [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Lista de jogadores [#5-get-players]

Este exemplo lista todos os jogadores da instância. Em UdonSharp:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Em CVR WASM:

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

Diferenças entre as versões:

| UdonSharp | CVR WASM |
| --- | --- |
| O código que faz a chamada aloca um array com o tamanho máximo | `Player.GetAllPlayers()` retorna um novo `Player[]` com o tamanho exato |
| Propriedade `.displayName` | Método `.GetUsername()` |
| O código precisa ignorar manualmente as entradas nulas | Não há posições vazias, mas uma verificação de nulos tem baixo custo |

Para obter todos os jogadores exceto o jogador local, use `Player.GetRemotePlayers()`.

Código-fonte: [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Comunicação entre comportamentos [#6-cross-behaviour-communication]

O exemplo em Udon mostra quatro formas de comunicação: ler um campo de outro comportamento, chamar um método dele, enviar uma mensagem a todos e enviar uma mensagem ao proprietário (no CVR, o jogador que o script escolhe como autoridade). No WASM, as duas primeiras usam a sintaxe comum de C#, enquanto o envio pela rede continua explícito.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (acesso direto ao campo, pois os dois comportamentos estão no mesmo módulo WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + um byte de marcador |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

A adaptação coloca dois comportamentos (`CommsExample`, `AnotherExample`) no mesmo arquivo. Cada um se inscreve no evento `Networking.OnReceiveMessage` e usa o primeiro byte da mensagem como marcador para selecionar o método a executar. `CommsExample.DoStuff()` envia `MSG_NETWORK_EVENT_STUFF` a todos. No recebimento, `NetworkEventStuff()` altera `other.publicBoolean`, chama `other.RunMethod()` e envia `MSG_DO_OWNER_STUFF` ao jogador com autoridade. O CVR não tem um proprietário por objeto, e `Networking.GetInstanceOwner()` não retorna um jogador real na build atual do jogo. Por isso, `GetAuthority()` seleciona o jogador com o menor ID de rede entre os retornados por `Player.GetAllPlayers()`, de modo que todos os clientes escolham o mesmo jogador (a página [Rede](/wasm/networking#authority-patterns) explica esse padrão).

É necessário escrever mais código do que na versão em Udon. Como o módulo não oferece reflexão por padrão, o código de recepção pela rede associa um byte de marcador ao método correspondente sem buscar o método pelo nome. As mensagens são montadas com `BufferWriter` e lidas com `BufferReader`.

Código-fonte: [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Teste dos exemplos [#testing-the-snippets]

Cada trecho é um script de mundo. Adicione-o a um GameObject em um mundo de teste, configure o `CVR Interactable` ou os campos necessários e use Build & Test no painel de build do CCK. Os exemplos de rotação, configurações do jogador, interação e teletransporte mostram o efeito imediatamente. O exemplo de lista de jogadores escreve no log do jogo ([Logs do jogo](/logs/)). A parte de rede do exemplo de comunicação entre comportamentos só pode ser observada com um segundo cliente na mesma instância. Envie o mundo para testar esse exemplo.
