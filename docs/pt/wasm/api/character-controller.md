---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController permite que um script WASM consulte e ajuste o movimento, o salto, a gravidade e a posição do jogador local."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Use `CVR.LocalPlayer.CharacterController` para mudar como o jogador local se move, por exemplo em áreas de baixa gravidade, plataformas de salto, teletransportes e bônus de velocidade. A classe estática oferece 138 funções do host para configurar o formato do collider, o contato com o chão, a caminhada, a queda, o voo e a natação, além de controlar saltos, forças, teletransportes e a substituição da gravidade.

Os bindings estão disponíveis para scripts de mundos e de props. Os métodos de consulta dispensam a verificação de acesso, e os que alteram o estado verificam apenas o proprietário `Any`. Nesta build, isso permite que qualquer script de prop altere o movimento do jogador local. Os valores padrão voltam quando o mundo é descarregado.

## Onde a classe é definida

| Camada | Tipo |
| --- | --- |
| API C# usada na compilação | `CVR.LocalPlayer` |
| Bindings do host no CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Bindings do host no jogo | `LocalPlayerCharacterControllerBindings` |
| Wrapper do jogo chamado pelos bindings | `CVRCharacterController` |

As importações ficam no módulo `CVR` e seguem o padrão `CharacterController_fn_<Method>_<n>`. As duas sobrecargas de `TeleportTo` são `CharacterController_fn_TeleportTo_1` e `CharacterController_fn_TeleportTo_2`.

## Acesso

| Tipo | Proprietário | Escopo | Efeito |
| --- | --- | --- | --- |
| Métodos de consulta (`Get*`, `Is*`, `Was*`, `Has*`) e `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | none | none | Funcionam em qualquer script |
| Demais métodos (alterações de valores, forças, teletransportes e `Reset`) | Any | Any | Funcionam em scripts de mundos e de props em todos os clientes. A build atual bloqueia essas chamadas em scripts de avatar |

Os dois linkers disponibilizam a classe inteira (`BindingManager.BindManualShared`). Nesta build, os métodos que alteram o estado funcionam em scripts de mundos e de props, inclusive nos clientes de quem não colocou o prop na cena. Por exemplo, se um script de prop chamar `SetMaxWalkSpeed`, ele roda em todos os clientes que carregaram o prop e altera o controlador local de cada um. Para afetar apenas quem colocou o prop na cena, condicione a chamada no próprio script, por exemplo com `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

`WorldManager.OnWorldUnloaded` chama `CVRCharacterController.Reset()` e restaura outros estados globais, então os seus ajustes ficam restritos ao mundo atual. Você também pode chamar `Reset()` pelo script.

## Collider e contato com o chão

| Membros | Observações |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | De somente leitura |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` restaura o limite de inclinação para 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` restaura o valor 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` restaura os valores 0,5 e 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Pause a restrição ao chão antes de lançar o jogador para cima |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` consulta o passo anterior da simulação |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Restringem o movimento a um plano |

## Plataformas e interação com a física

| Membros |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Velocidades e atrito

| Modo | Membros |
| --- | --- |
| Caminhada | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Queda | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Voo | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Natação | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Ajustes específicos de frenagem | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Força para baixo ao ficar em pé | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Consulta de velocidade | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Saltos

| Membros |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Forças e velocidade

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Passe em `forceMode` o valor inteiro de `UnityEngine.ForceMode`.

## Posição, rotação e teletransporte

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void OffsetBy(Vector3 offset);
public static void MoveTo(Vector3 position);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

`SignalDiscontinuity()` incrementa a versão de continuidade do jogador local para impedir que outros sistemas façam a interpolação entre as posições depois de uma mudança brusca que você aplicou manualmente. `TeleportTo` usa o mecanismo de teletransporte do próprio controlador.

## Gravidade e imobilização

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

Passe em `alignmentMode` o valor inteiro de `GravitySystem.PlayerAlignmentMode` do jogo. Os valores disponíveis são `0` (Auto), `1` (Disabled), `2` (Instantly) e `3` (Custom, que usa `customAlignmentSpeed`).

`SetImmobilized` aplica um bloqueio identificado por nome no controlador. Assim, ele funciona junto com outros sistemas que também podem imobilizar o jogador, preservando os bloqueios deles.

`Reset()` restaura os valores padrão de inclinação, degrau, apoio na borda, velocidade, atrito e salto. Também limpa a substituição da gravidade e libera o bloqueio de imobilização.

## Exemplo

Esta área de baixa gravidade muda o salto e a gravidade de quem entra, apenas no cliente desse jogador. Os valores voltam ao padrão quando ele sai.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(new Vector3(0f, -3f, 0f), 0, 0f);
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.Reset(); // also clears the gravity override
    }
}
```

## Veja também

[Funções do host do CVR](cvr-bindings.md) descreve o restante do módulo `CVR`. [Entrada do CVR](cvr-input.md) mostra como controlar o movimento pela entrada do jogador. Consulte também [Permissões](../permissions.md).
