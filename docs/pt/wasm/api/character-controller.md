---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController consulta e ajusta o movimento do jogador local, incluindo velocidades, atrito, saltos, gravidade, forças, teletransportes e imobilização, com todas as assinaturas e os valores que Reset() restaura."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "1618d0a92b50"
---

`CVR.LocalPlayer.CharacterController` altera o movimento do jogador no computador local. Permite criar zonas de baixa gravidade, plataformas de salto, bônus de velocidade, teletransportes e ajustes de natação e voo. É uma classe estática com 138 membros e atua sempre sobre o jogador local do cliente que executa a chamada.

## Disponibilidade e jogadores afetados [#where-it-works-and-whom-it-moves]

Todos os métodos de consulta (`Get*`, `Is*`, `Was*`, `Has*`, além de `ConstrainVectorToPlane` e `ConstrainDirectionToPlane`) funcionam em scripts de mundos, props e avatares. Os métodos que alteram algum estado (métodos de escrita, forças, teletransportes, `PauseGroundConstraint`, `Reset`) funcionam em scripts de mundos e props e lançam exceção em scripts de avatares na build atual do jogo.

As chamadas alteram apenas o jogador local, mas os scripts de mundos são executados em todos os clientes, e os de props em todos os clientes que permitem sua execução. Assim, uma chamada incondicional a `SetMaxWalkSpeed(6f)` em um prop altera todos os jogadores cujo cliente executa o script do prop, cada um no próprio cliente. O jogo não restringe essas chamadas ao mundo ou a quem colocou o prop na cena. Limite o efeito no script. Em um evento de gatilho, compare `player == LocalPlayer.PlayerObject`. Em um prop que deve afetar apenas quem o colocou na cena, verifique `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (em um mundo, essa chamada retorna `Any`, e não `Self`).

Quando o jogador sai do mundo, o jogo chama `Reset()`, portanto os ajustes não passam para o próximo mundo. No mundo atual, os ajustes persistem até que o script os reverta, chame `Reset()` ou seja executado um método de escrita de `CVRWorld` (veja a seguir). Assim como no restante do Unity, as distâncias são medidas em metros, as velocidades em metros por segundo e os tempos em segundos.

## Configurações de movimento do mundo [#the-worlds-movement-settings]

O componente `CVRWorld` do mundo grava alguns desses mesmos valores (consulte [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). Com Advanced Settings ativado, Base Movement Speed define as velocidades de caminhada, natação e voo, e Jump Height define o impulso do salto, calculado como a raiz quadrada de 36 vezes a altura. A altura padrão de 1 resulta em 6, e a altura de 2 resulta em aproximadamente 8,5. Sem Advanced Settings, o componente grava 2 e 6. Ele grava os valores quando o mundo é carregado e a cada vez que um UnityEvent chama `ApplyMovementSettings` ou um método de escrita de `CVRWorld`, como `SetBaseMovementSpeed`, `SetJumpHeight` ou `SetGravity`, substituindo os quatro valores que o script tiver definido.

`Reset()` não restaura os valores de `CVRWorld`. O método grava os valores padrão do jogo indicados nas tabelas abaixo. Em um mundo com configurações próprias de movimento, consulte os valores por meio dos métodos de consulta antes de alterá-los e restaure-os no próprio script.

As velocidades são valores base. Enquanto o jogador corre, o Sprint Multiplier do mundo (2 por padrão) multiplica as velocidades de caminhada e de natação. Ao se agachar ou deitar, aplicam-se Crouch Multiplier e Prone Multiplier (0,5 e 0,3), respectivamente, exceto com rastreamento de corpo inteiro. Strafe Multiplier e In-Air Movement Multiplier se aplicam durante o movimento lateral ou no ar. O Fly Multiplier (5 por padrão, aplicado em VR apenas enquanto o jogador mantém o comando de salto acionado, a menos que VR Fast Flight esteja ativado) multiplica a velocidade de voo, com um fator adicional de 2,5 durante a corrida. Assim, `SetMaxFlySpeed(10f)` permite que um jogador no modo desktop voe a 50 m/s ou a 125 m/s durante a corrida, com os multiplicadores padrão. Se o jogador ativar Scale Movement Speed with Avatar Scale nas configurações do jogo, todas as velocidades também são multiplicadas por `LocalPlayer.GetPlaySpaceScale()`, limitado ao intervalo de 0,05 a 1, de modo que o jogador se move mais devagar com um avatar pequeno.

## Collider e contato com o chão [#collider-and-ground]

| Configuração | Leitura | Escrita | Valor definido por `Reset()` |
| --- | --- | --- | --- |
| Centro do collider | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| Dimensões do collider | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| Centro de movimento | `Vector3 GetWorldCenter()` | | |
| Cápsula de movimento | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | não restaura |
| Limite de inclinação em graus | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Substituição do limite de inclinação | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Altura do degrau | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Deslocamento para apoio na borda | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Altura adicional para apoio na borda | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Camadas com as quais o jogador colide | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | não restaura |
| Manter o jogador no chão | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| Estado do contato com o chão (somente leitura) | Significado |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Em contato com o chão no momento atual ou no passo de movimento anterior |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Em contato com o chão dentro do limite de inclinação |
| `bool IsGrounded()`, `bool WasGrounded()` | Apoiado no chão com inclinação que permite caminhar |
| `Vector3 GetLandedVelocity()` | Velocidade na última aterrissagem |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | Estado da restrição ao chão |

`void PauseGroundConstraint(float seconds = 0.1f)` permite que o jogador saia do chão pelo tempo indicado. Chame o método imediatamente antes de lançar ou empurrar o jogador para cima, pois, caso contrário, o controlador mantém o jogador no chão.

| Restrição a um plano | Significado |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Restringe o movimento ao plano com essa normal, por exemplo, `Vector3.forward` para uma vista lateral |
| `void ResetPlaneConstraint()` | Remove a restrição. `Reset()` também a remove |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | Restrição atual |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Projetam os vetores do script sobre esse plano |

## Plataformas e objetos sujeitos à física [#platforms-and-physics-objects]

| Configuração | Leitura | Escrita | Valor definido por `Reset()` |
| --- | --- | --- | --- |
| Acompanhar o movimento da plataforma sob os pés | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Girar junto com a plataforma | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Manter a velocidade da plataforma ao sair dela | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Empurrar corpos rígidos | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Intensidade do empurrão | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

`void IgnoreCollision(Collider collider, bool ignore)` faz o jogador atravessar um collider específico ou voltar a colidir com ele.

## Velocidades e atrito [#speeds-and-friction]

| Configuração | Leitura | Escrita | Valor definido por `Reset()` |
| --- | --- | --- | --- |
| Velocidade de caminhada | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Velocidade mínima de caminhada com o analógico | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Aceleração | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Frenagem durante a caminhada | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Atrito com o chão | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Limite de velocidade de queda | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Frenagem durante a queda | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Atrito lateral durante a queda | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Controle no ar | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Velocidade de voo | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Frenagem durante o voo | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Atrito durante o voo | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Velocidade de natação | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Frenagem durante a natação | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Atrito durante a natação | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Flutuabilidade | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Usar um atrito de frenagem separado | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Atrito de frenagem | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Usar uma desaceleração de frenagem separada | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Desaceleração de frenagem | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Aplicar força para baixo sobre a superfície de apoio do jogador | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Intensidade dessa força | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

É possível consultar o movimento atual com `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` e `float GetFallingTime()`.

## Saltos [#jumping]

| Configuração | Leitura | Escrita | Valor definido por `Reset()` |
| --- | --- | --- | --- |
| Permitir saltos | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Saltos antes de aterrissar | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Impulso do salto | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Tempo máximo de acionamento que aumenta a altura do salto | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Antecedência máxima do acionamento do salto antes de aterrissar | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Atraso máximo do acionamento do salto após sair do chão | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` e `int GetJumpCurrentCount()` informam o estado do salto em andamento. Para permitir um salto duplo, chame `SetJumpMaxCount(2)`.

## Forças e velocidade [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Passe em `forceMode` um valor de `UnityEngine.ForceMode` convertido para `int`. `(int)ForceMode.Force` vale 0, `Impulse` vale 1, `VelocityChange` vale 2 e `Acceleration` vale 5. `LaunchCharacter` soma `launchVelocity` à velocidade do jogador. Cada sinalizador permite substituir o respectivo componente da velocidade (vertical ou lateral) em vez de somá-lo.

Esta plataforma de salto usa um script de mundo em um collider configurado como gatilho e lança quem pisa nela no cliente do próprio jogador:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class JumpPad : WasmBehaviour
{
    public float launchSpeed = 12f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject) return;
        // Let go of the ground first, or the controller snaps the player back down.
        LocalPlayer.CharacterController.PauseGroundConstraint(0.2f);
        LocalPlayer.CharacterController.LaunchCharacter(transform.up * launchSpeed, true, false);
    }
}
```

## Posição, rotação e teletransporte [#position-rotation-and-teleport]

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void MoveTo(Vector3 position);
public static void OffsetBy(Vector3 offset);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

`GetPosition()` é a posição do jogador, correspondente ao objeto do jogador no modo desktop e ao ponto no chão abaixo do headset em VR. `GetRotation()` corresponde à rotação do objeto do jogador no modo desktop e à orientação do headset em VR.

| Chamada | O que faz |
| --- | --- |
| `TeleportTo` | Coloca o jogador na posição `position`, limpa as forças e a referência à plataforma em que estava apoiado e zera a velocidade, a menos que `preserveVelocity` seja verdadeiro. `updateGround` localiza o chão na nova posição. Com `interpolate: false`, os outros jogadores veem o deslocamento instantâneo. Com `true`, a sobrecarga sem rotação permite que os outros jogadores vejam o movimento suavizado, enquanto a sobrecarga com rotação sempre produz um deslocamento instantâneo |
| `MoveTo`, `OffsetBy` | Mudam a posição do jogador para `position` ou pelo deslocamento `offset`, mantendo a velocidade |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Alteram o controlador diretamente, sem a correção de VR feita por `TeleportTo` e `MoveTo`. Em VR, a posição final do jogador fica deslocada pelo deslocamento da área de jogo |
| `SignalDiscontinuity()` | Informa aos clientes dos outros jogadores que não devem suavizar um deslocamento instantâneo produzido por outros meios pelo script |

`TeleportTo`, `MoveTo` e `OffsetBy` rejeitam um destino a mais de 50.000 m da origem do mundo ou com um valor que não seja um número. Em vez de mover o jogador, registram `Attempted to teleport further than the maximum allowed bounds.` ou `Attempted to move player further than the maximum allowed bounds.` no log.

## Gravidade e imobilização [#gravity-and-immobilize]

```csharp
public static bool HasOverrideGravity();
public static Vector3 GetOverrideGravity();
public static int GetOverrideGravityAlignmentMode();
public static void SetOverrideGravity(Vector3 gravity, int alignmentMode, float customAlignmentSpeed);
public static void ResetOverrideGravity();
public static int GetImmobilize();
public static void SetImmobilized(bool isImmobilized);
public static void Reset();
```

`SetOverrideGravity` substitui a gravidade que atua sobre o jogador, inclusive a das zonas de gravidade, até que `ResetOverrideGravity()` seja chamado. `alignmentMode` define como o jogador gira para se alinhar à gravidade, sendo `0` automaticamente, `1` nunca, `2` instantaneamente e `3` à velocidade definida em `customAlignmentSpeed`.

`SetImmobilized(true)` mantém o jogador no lugar por meio de um bloqueio que coexiste com os bloqueios de imobilização do próprio jogo, sem sobrescrevê-los. Todos os scripts do cliente compartilham esse único bloqueio, tanto os do mundo quanto os de todos os props carregados. Uma chamada a `SetImmobilized(false)` ou a `Reset()` de qualquer um deles libera o bloqueio, portanto um prop pode liberar um jogador imobilizado pelo mundo. `GetImmobilize()` retorna `1` enquanto esse bloqueio está ativo, `2` quando apenas outro bloqueio mantém o jogador imobilizado e `0` quando não há nenhum bloqueio. Se o mundo precisar manter o jogador imobilizado, consulte `GetImmobilize()` e ative o bloqueio novamente.

`Reset()` grava os valores das tabelas acima, cancela a substituição da gravidade e a restrição a um plano e libera o bloqueio de imobilização compartilhado pelos scripts. O método não altera a cápsula de movimento nem as camadas de colisão.

## Exemplo [#example]

Esta zona de baixa gravidade usa um script de mundo em um collider configurado como gatilho. O script altera o salto e a gravidade de quem entra na zona, no cliente do próprio jogador, e restaura os ajustes quando o jogador sai:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;
    public Vector3 gravity = new Vector3(0f, -3f, 0f);

    float savedJumpImpulse;
    bool inside;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || inside) return;   // each client only changes its own player
        inside = true;
        savedJumpImpulse = LocalPlayer.CharacterController.GetJumpImpulse();   // what CVRWorld or another script set
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(gravity, 0, 0f);   // 0 = Auto alignment
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !inside) return;
        inside = false;
        LocalPlayer.CharacterController.SetJumpImpulse(savedJumpImpulse);   // put back the value from before
        LocalPlayer.CharacterController.ResetOverrideGravity();
    }
}
```

Teste a zona com Build & Test. Um mundo aberto por Build & Test coloca o jogador sozinho em uma instância de teste local. Para verificar se um segundo jogador só é afetado ao entrar na zona, envie o mundo e entre na mesma instância a partir de um segundo cliente.

## Tópicos relacionados [#related]

A [API do CVR](cvr-bindings.md#localplayer) aborda os demais membros de `LocalPlayer`, incluindo `Respawn()`. [Entrada do CVR](cvr-input.md) permite controlar o movimento por meio dos comandos de entrada em vez de usar o controlador, e [Eventos](../events.md) lista os eventos de gatilho.
