---
title: Adaptação do OpenFlight
description: Adaptação para CVR WASM do OpenFlight, de Mattshark89 (VRChat Udon), que mantém a lógica dos modos de voo e deixa de fora o modelo de voo que usa a velocidade das mãos para simular o bater de asas.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

No OpenFlight, o script calcula a sustentação a partir da variação da posição das mãos entre quadros. Quando detecta um movimento de bater asas, aplica um impulso para cima proporcional à velocidade das mãos. Como o CVR WASM não expõe os transforms das mãos aos scripts, a adaptação não pode reproduzir esse modelo de voo. Ela mantém a lógica que determina quem pode voar e em que condições, incluindo a máquina de estados `FlightMode`, a verificação da lista de permissões de avatares e os pontos de extensão `CanFly` / `CannotFly`. No lugar do voo com bater de asas, usa `SimpleHoverFlight`, controlado pelos eixos de `CVRInput`.

## Compatibilidade dos recursos [#what-ports-and-what-doesnt]

| Parte | Compatibilidade | Observações |
| --- | --- | --- |
| Enum `FlightMode` e máquina de estados | Sim | Funcionam da mesma forma. |
| Lista de permissões de `AvatarDetection` | Sim | Usa `Player.GetWornAvatar().GetContentId()` no lugar do ID de avatar do VRChat. |
| `SwitchFlight(bool)` para alternar um GameObject filho | Sim | Usa `SetActive(bool)` da mesma forma. |
| Sustentação ao bater as asas em `WingFlightPlusGlide` | Não | Depende da velocidade das mãos, que a API não expõe. |
| Voo exclusivo de VR | Parcial | Não há um equivalente direto a `IsUserInVR()`. Use `LocalPlayer.GetPlaySpaceOffset()` como aproximação. No modo desktop, a chamada sempre retorna `Vector3.zero`. Em VR, o deslocamento da área de jogo é diferente de zero, exceto se o jogador estiver exatamente no centro do rastreamento. Nesse caso, o valor fica em zero até o jogador se mover. |
| Lista de permissões de avatares em JSON baixada em tempo de execução | Não | As permissões de mundo incluem um sinalizador de HTTP (`HttpApiAllowed`). A implementação do download fica a cargo de quem adaptar o script. |

## Estratégia de adaptação [#port-strategy]

O pacote original inclui três scripts necessários em tempo de execução (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), além de código auxiliar de interface, integração e registro no log. Na adaptação, que também tem três scripts, `OpenFlight` mantém a estrutura da máquina de estados e as conexões entre os componentes, e `AvatarDetection` preserva o método público `ReevaluateFlight()`, com a lista de permissões definida no Inspector em um `string[]` estático. `SimpleHoverFlight` substitui `WingFlightPlusGlide` e determina a velocidade a partir de `CVRInput.Movement` e dos botões `Jump` / `Sprint`. O script aplica a velocidade com `LocalPlayer.CharacterController.SetVelocity()`, usando a rotação de `LocalPlayer.CharacterController.GetRotation()` para orientar o movimento.

A adaptação deixa de fora `PoolController`, `PlayerInfoStore`, o conjunto de componentes de interface e a integração com `CyanPlayerObjectPool`, pois esse código sincroniza os pools de jogadores do VRChat e não tem equivalente direto no CVR.

## Configuração [#wiring]

1. Adicione `OpenFlight` a um GameObject raiz vazio com escala 1 no espaço do mundo.
2. Em um GameObject filho, adicione `SimpleHoverFlight` e atribua o GameObject ao campo `OpenFlight.wingedFlight`.
3. Adicione `AvatarDetection` a outro GameObject e vincule o componente a `OpenFlight.avatarDetection`. Em `flightWhitelist`, informe os IDs de conteúdo dos avatares permitidos.
4. Chame `avatarDetection.ReevaluateFlight()` quando o jogador trocar de avatar. Como os scripts não recebem um evento de troca de avatar, acione o método por meio de um botão, de um temporizador ou de `OnPlayerRespawned`.

## Código-fonte [#source]

O código-fonte da adaptação está nos arquivos [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) e [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
