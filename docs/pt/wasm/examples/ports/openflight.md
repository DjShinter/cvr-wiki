---
title: Adaptação do OpenFlight
description: Adaptação do OpenFlight de Mattshark89 (VRChat Udon) para CVR WASM, com a lógica dos modos de voo preservada e sem o modelo de voo por bater de asas baseado na velocidade das mãos.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "30be34ef9dd5"
---

No OpenFlight, a sustentação depende da variação da posição das mãos. O script detecta o movimento de bater as asas e aplica um impulso para cima proporcional à velocidade das mãos. Como o CVR WASM não expõe os transforms das mãos aos scripts, não é possível reproduzir esse modelo de voo. A adaptação mantém a lógica que determina quem pode voar e quando (a máquina de estados `FlightMode`, a verificação da lista de permissões de avatares e os pontos de extensão `CanFly` / `CannotFly`) e acrescenta `SimpleHoverFlight` como alternativa, controlada pelos eixos de `CVRInput`.

## Compatibilidade dos recursos [#what-ports-and-what-doesnt]

| Parte | Compatibilidade | Observações |
| --- | --- | --- |
| Enum `FlightMode` e máquina de estados | Sim | Funcionam da mesma forma. |
| Lista de permissões de `AvatarDetection` | Sim | Usa `Player.GetWornAvatar().GetContentId()` em vez do ID de avatar do VRChat. |
| `SwitchFlight(bool)` para alternar um GameObject filho | Sim | Usa `SetActive(bool)` da mesma forma. |
| Sustentação por bater de asas de `WingFlightPlusGlide` | Não | Depende da velocidade das mãos, que não está disponível. |
| Voo exclusivo de VR | Parcial | Não há equivalente direto a `IsUserInVR()`, mas `LocalPlayer.GetPlaySpaceOffset()` sempre retorna `Vector3.zero` no modo desktop (em VR, o deslocamento da área de jogo é diferente de zero). Use esse valor como aproximação. Há uma exceção: se o jogador em VR estiver exatamente no centro do rastreamento, o valor também será zero até ele se mover. |
| Lista de permissões de avatares em JSON baixada em tempo de execução | Não | As permissões de mundo incluem a opção HTTPS Requests, mas o módulo atual do CCK não oferece uma API para os scripts fazerem as solicitações. |

## Estratégia de adaptação [#port-strategy]

O original inclui três scripts necessários em tempo de execução (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`) e vários outros scripts auxiliares de interface, integração e registro no log. A adaptação também tem três scripts. `OpenFlight` mantém a estrutura da máquina de estados e as conexões entre componentes. `AvatarDetection` preserva o método público `ReevaluateFlight()`, com a lista de permissões definida no Inspector em um `string[]` estático. `SimpleHoverFlight` substitui `WingFlightPlusGlide`. Ele lê `CVRInput.Movement` e os botões `Jump` / `Sprint`, aplica a velocidade por meio de `LocalPlayer.CharacterController.SetVelocity()` e usa a rotação retornada por `LocalPlayer.CharacterController.GetRotation()` para orientar o movimento.

Os demais scripts (`PoolController`, `PlayerInfoStore`, o conjunto de componentes de interface e a integração com `CyanPlayerObjectPool`) ficaram de fora. Eles existem para sincronizar os pools de jogadores do VRChat e não têm equivalente direto no CVR.

## Configuração [#wiring]

1. Adicione `OpenFlight` a um GameObject raiz vazio (a escala no espaço do mundo precisa ser 1).
2. Adicione `SimpleHoverFlight` a um GameObject filho e atribua esse objeto a `OpenFlight.wingedFlight`.
3. Adicione `AvatarDetection` a outro GameObject, vincule-o a `OpenFlight.avatarDetection`, preencha `flightWhitelist` com os IDs de conteúdo dos avatares permitidos e arraste o objeto `OpenFlight` para o campo Open Flight de `AvatarDetection`, pois `ReevaluateFlight` não tem efeito enquanto o campo estiver vazio.
4. Chame `avatarDetection.ReevaluateFlight()` quando o jogador trocar de avatar. Os scripts não recebem um evento de troca de avatar, portanto acione o método por um botão, um temporizador ou `OnPlayerRespawned`.

## Teste [#test-it]

OpenFlight é um script de mundo e permite o voo apenas em VR. Ao iniciar, interpreta um deslocamento zero da área de jogo como modo desktop e muda para Off. Nesse estado, `ReevaluateFlight` não altera nada. Para testar no modo desktop com Build & Test, marque primeiro Ignore VR Check em `OpenFlight`. Use um avatar cujo ID de conteúdo esteja em `flightWhitelist` e chame `ReevaluateFlight` (por exemplo, com um botão). O voo é ativado. Os botões de pular e correr permitem subir e descer, enquanto as teclas de movimento controlam a direção. Troque para um avatar fora da lista e chame `ReevaluateFlight` novamente. O voo é desativado.

## Código-fonte [#source]

Os scripts da adaptação estão em [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) e [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
