---
title: LocalPlayer.CharacterController
description: "A classe CVR.LocalPlayer.CharacterController permite consultar e ajustar o movimento, o salto, a gravidade e a posição do jogador local em scripts WASM."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

A classe estática `CVR.LocalPlayer.CharacterController` permite ajustar o movimento do jogador local, por exemplo, para criar áreas de baixa gravidade, plataformas de salto, teletransportes ou bônus de velocidade. As 138 funções do host permitem configurar a forma do collider e o contato com o chão, ajustar a caminhada, a queda, o voo e a natação, controlar saltos, forças e teletransportes e substituir a gravidade.

Tanto scripts de mundos quanto de props podem usar esses bindings. Como os métodos de consulta dispensam a verificação de acesso e os que alteram o estado verificam apenas o proprietário `Any`, nesta build qualquer script de prop pode alterar o movimento do jogador local. Os ajustes voltam aos valores padrão quando o mundo é descarregado.

## Tipos por camada [#where-it-lives]

| Camada | Tipo |
| --- | --- |
| API C# usada na compilação | `CVR.LocalPlayer` |
| Bindings do host no CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Bindings do host no jogo | `LocalPlayerCharacterControllerBindings` |
| Wrapper do jogo chamado pelos bindings | `CVRCharacterController` |

Os nomes das importações do módulo `CVR` seguem o padrão `CharacterController_fn_<Method>_<n>`. No caso de `TeleportTo`, as duas sobrecargas correspondem a `CharacterController_fn_TeleportTo_1` e `CharacterController_fn_TeleportTo_2`.

## Acesso [#access]

| Tipo | Proprietário | Escopo | Efeito |
| --- | --- | --- | --- |
| Métodos de consulta (`Get*`, `Is*`, `Was*`, `Has*`) e `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | none | none | Funcionam em qualquer script |
| Demais métodos (alterações de valores, forças, teletransportes e `Reset`) | Any | Any | Funcionam em scripts de mundos e de props em todos os clientes. A build atual bloqueia essas chamadas em scripts de avatar |

Os dois linkers registram a classe inteira por meio de `BindingManager.BindManualShared`. A build atual permite que scripts de mundos e de props alterem o estado, inclusive nos clientes dos jogadores que não colocaram o prop na cena. Isso importa especialmente para props. Se um script de prop chamar `SetMaxWalkSpeed`, por exemplo, a chamada será executada em todos os clientes que carregaram o prop e alterará o controlador local de cada jogador. Para limitar o efeito a quem colocou o prop na cena, condicione a chamada no script a uma verificação como `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Ao descarregar o mundo, `WorldManager.OnWorldUnloaded` chama `CVRCharacterController.Reset()` e restaura também outros estados globais, de modo que os ajustes não passam para o próximo mundo. O próprio script também pode chamar `Reset()`.

## Collider e contato com o chão [#collider-and-grounding]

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

## Plataformas e interação com a física [#platforms-and-physics-interaction]

| Membros |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Velocidades e atrito [#speeds-and-friction]

| Modo | Membros |
| --- | --- |
| Caminhada | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Queda | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Voo | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Natação | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Ajustes específicos de frenagem | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Força para baixo ao ficar em pé | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Consulta de velocidade | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Saltos [#jumping]

| Membros |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Forças e velocidade [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Informe em `forceMode` o valor inteiro correspondente em `UnityEngine.ForceMode`.

## Posição, rotação e teletransporte [#position-rotation-and-teleport]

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

`SignalDiscontinuity()` incrementa a versão de continuidade do jogador local para que outros sistemas não façam a interpolação entre a posição anterior e a nova após um deslocamento brusco aplicado diretamente pelo script. Já `TeleportTo` usa o mecanismo de teletransporte do próprio controlador.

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

Informe em `alignmentMode` o valor inteiro que corresponde ao modo de alinhamento em `GravitySystem.PlayerAlignmentMode` no jogo. As opções são `0` (Auto), `1` (Disabled), `2` (Instantly) e `3` (Custom, que usa `customAlignmentSpeed`).

`SetImmobilized` usa um bloqueio identificado por nome no controlador, o que permite imobilizar o jogador sem sobrescrever os bloqueios de outros sistemas.

Além de restaurar os valores padrão de inclinação, degrau, apoio na borda, velocidade, atrito e salto, `Reset()` cancela a substituição da gravidade e libera o bloqueio de imobilização.

## Exemplo [#example]

Ao entrar na área de baixa gravidade, o jogador tem o salto e a gravidade alterados apenas no cliente local. Ao sair, os valores voltam ao padrão.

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

## Tópicos relacionados [#related]

As demais funções do módulo `CVR` estão em [Funções do host do CVR](cvr-bindings.md). Consulte [Entrada do CVR](cvr-input.md) para controlar o movimento pela entrada do jogador em vez de usar o controlador, e [Permissões](../permissions.md) para as regras de acesso.
