---
title: Adaptação de OpenFlight
description: Adaptação de OpenFlight, de Mattshark89 (VRChat Udon), para CVR WASM. Mantém a lógica dos modos de voo e deixa de fora o bater de asas baseado na velocidade das mãos.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/OpenFlight/OpenFlight.cs
sourceHash: "fce75bdfb1be"
---

No OpenFlight, a sustentação vem das diferenças de posição das mãos entre quadros. O script detecta o movimento de bater as asas e aplica um impulso para cima proporcional à velocidade das mãos. Como CVR WASM não expõe os transforms das mãos aos scripts, esse modelo de voo fica de fora. A adaptação mantém a lógica que decide quem pode voar e quando (a máquina de estados `FlightMode`, a verificação da lista de permissões de avatares e os pontos de extensão `CanFly` / `CannotFly`) e usa `SimpleHoverFlight` para oferecer voo controlado pelos eixos de `CVRInput`.

## O que pode ser adaptado

| Parte | Compatibilidade | Observações |
| --- | --- | --- |
| Enum `FlightMode` e máquina de estados | Sim | Funcionam da mesma forma. |
| Lista de permissões de `AvatarDetection` | Sim | Usa `Player.GetWornAvatar().GetContentId()` no lugar do ID de avatar do VRChat. |
| `SwitchFlight(bool)` para alternar um GameObject filho | Sim | Usa `SetActive(bool)` da mesma forma. |
| Sustentação ao bater as asas em `WingFlightPlusGlide` | Não | Depende da velocidade das mãos, que a API não expõe. |
| Voo exclusivo de VR | Parcial | Não há um equivalente direto a `IsUserInVR()`. Use `LocalPlayer.GetPlaySpaceOffset()` como aproximação. No modo desktop, a chamada sempre retorna `Vector3.zero`. Em VR, o deslocamento da área de jogo é diferente de zero, exceto se o jogador estiver exatamente no centro do rastreamento. Nesse caso, o valor fica em zero até o jogador se mover. |
| Lista de permissões de avatares em JSON baixada em tempo de execução | Não | As permissões de mundo incluem um sinalizador de HTTP (`HttpApiAllowed`). A implementação do download fica a cargo de quem adaptar o script. |

## Estratégia de adaptação

O original tem três scripts necessários em tempo de execução (`OpenFlight.cs`, `AvatarDetection.cs`, `WingFlightPlusGlide.cs`), além de código auxiliar de interface, integração e log. A adaptação também tem três scripts. `OpenFlight` mantém a estrutura da máquina de estados e das conexões entre componentes. `AvatarDetection` mantém o método público `ReevaluateFlight()`, com a lista de permissões em um `string[]` estático no Inspector. `SimpleHoverFlight` substitui `WingFlightPlusGlide`. Ele lê `CVRInput.Movement` e os botões `Jump` / `Sprint`, ajusta a velocidade com `LocalPlayer.CharacterController.SetVelocity()` e usa `LocalPlayer.CharacterController.GetRotation()` para orientar o movimento.

O restante (`PoolController`, `PlayerInfoStore`, as camadas da interface e a integração com `CyanPlayerObjectPool`) ficou de fora. Esses scripts sincronizam os pools de jogadores do VRChat e não têm equivalente direto no CVR.

## Configuração

1. Adicione `OpenFlight` a um objeto raiz vazio. A escala no espaço do mundo deve ser 1.
2. Adicione `SimpleHoverFlight` a um GameObject filho e atribua esse filho a `OpenFlight.wingedFlight`.
3. Adicione `AvatarDetection` a outro GameObject, atribua-o a `OpenFlight.avatarDetection` e preencha `flightWhitelist` com os IDs de conteúdo dos avatares permitidos.
4. Chame `avatarDetection.ReevaluateFlight()` quando o jogador trocar de avatar. Como os scripts não recebem um evento de troca de avatar, faça a chamada com um botão, um temporizador ou a partir de `OnPlayerRespawned`.

## Código-fonte

Os scripts da adaptação são [`examples/ports/OpenFlight/OpenFlight.cs`](/assets/examples/ports/OpenFlight/OpenFlight.cs), [`examples/ports/OpenFlight/AvatarDetection.cs`](/assets/examples/ports/OpenFlight/AvatarDetection.cs) e [`examples/ports/OpenFlight/SimpleHoverFlight.cs`](/assets/examples/ports/OpenFlight/SimpleHoverFlight.cs).
