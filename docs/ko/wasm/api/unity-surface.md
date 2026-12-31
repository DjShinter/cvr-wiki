---
title: UnityEngine 바인딩 목록
description: "ChilloutVR WASM의 Unity API: 월드 전용 멤버, 텍스처, 셰이더, 물리, 오디오 안전 제한 및 Unity 2022 이름."
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

스크립트에서는 일반 Unity API인 `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems`를 사용합니다. 대부분의 API는 Unity에서와 동일하게 동작합니다. 이 문서에서는 변경할 수 있는 오브젝트의 소유 범위, 월드 전용 API, 게임이 일부 호출에 적용하는 제한과 사용해야 하는 이전 Unity 이름을 설명합니다. [바인딩 목록](bindings-surface.mdx)에는 바인딩된 모든 멤버가 나와 있으며, 각 타입의 문서는 [타입 레퍼런스](/wasm/api/types/)에서 확인할 수 있습니다.

## 오브젝트 읽기와 변경 [#reading-and-changing-objects]

값을 읽는 멤버(읽기 접근자와 값을 반환하기만 하는 메서드)는 스크립트가 속한 콘텐츠와 씬의 다른 콘텐츠 모두에서 사용할 수 있습니다. 값을 바꾸는 멤버(설정자나 `SetActive`, `AddForce`, `Play` 같은 메서드)는 스크립트가 속한 콘텐츠에서만 사용할 수 있습니다. 인수로 넘기는 오브젝트에도 같은 검사가 적용되므로 `renderer.sharedMaterial = material`에서 렌더러와 머티리얼이 모두 스크립트가 속한 콘텐츠에 있어야 합니다. `Physics.Raycast`, `Time.time`, `Camera.main` 같은 정적 멤버는 대상 오브젝트가 없으므로 모든 월드와 프롭 스크립트에서 동작합니다. 어떤 오브젝트가 스크립트가 속한 콘텐츠로 간주되는지는 [API 레퍼런스](index.md#your-own-content)에 나와 있습니다.

스크립트의 필드에서 참조하는 에셋(머티리얼, 메시, 텍스처, 오디오 클립)은 스크립트가 속한 콘텐츠로 간주됩니다. 다른 오브젝트에서 읽은 에셋은 해당 오브젝트와 같은 콘텐츠에 속합니다. 예를 들어 다른 프롭의 렌더러에서 읽은 머티리얼은 다른 콘텐츠에 속하므로 속성을 읽을 수는 있지만 변경하거나 스크립트가 속한 콘텐츠의 렌더러에 대입할 수는 없습니다.

호출이 거부되면 `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` 같은 메시지와 함께 예외가 발생합니다. 현재 게임 빌드에서는 아바타 스크립트의 경우 값을 읽기만 해도 접근 검사가 있는 모든 멤버에서 예외가 발생하며, `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString`, `Object.GetHashCode`만 실행됩니다.

### 레이캐스트 및 겹침 검사에서 반환되는 오브젝트 [#objects-returned-by-raycasts-and-overlaps]

`Physics.Raycast`, `OverlapSphere` 등의 쿼리는 플레이어, 아바타, 다른 프롭, 게임 자체의 콜라이더를 반환할 수 있습니다. 콜라이더가 어디에 속하든 `transform`, `gameObject`, `parent`, `position`을 읽을 수 있습니다. 다른 콘텐츠에 속한 콜라이더를 변경하거나 쿼리 이후 파괴된 오브젝트를 호출하면 예외가 발생합니다. 검출한 오브젝트를 변경하기 전에 `WasmUtils.GetScopeContext(hit.collider)`를 확인합니다. 실제 레이캐스트 예제는 [프롭 스크립팅 가이드](../prop-scripting.md)에 나와 있습니다.

## 월드 전용 타입 [#world-only-types]

다음 타입의 멤버는 월드 스크립트에서만 동작합니다. 프롭과 아바타에서는 컴파일되지만 아무 동작도 하지 않습니다.

| 타입 | 기능 |
| --- | --- |
| `Input` | 키보드, 마우스, 버튼 입력 읽기([입력](#input) 참조) |
| `ComputeBuffer`, `ComputeShader`, `GraphicsBuffer` | GPU 버퍼 및 연산 디스패치. `GraphicsBuffer.SetData`와 `GetData` 포함 |
| `AvatarBuilder` | `BuildHumanAvatar`와 `BuildGenericAvatar` |
| `Graphics` | 직접 그리기 및 `Blit`. `DrawMeshInstanced`의 12개 인수를 받는 오버로드 하나는 공통으로 제공되며, 마지막 세 인수는 `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`입니다. 프롭에서 호출할 때 메시, 머티리얼, 속성 블록, 카메라, 프로브 볼륨이 모두 스크립트가 속한 콘텐츠에 있거나 `null`이어야 합니다. |
| `RenderParams` | 프롭에서도 사용할 수 있는 `lightProbeProxyVolume`을 제외한 모든 생성자와 속성 |

## 월드 전용 멤버 [#world-only-members]

공통으로 제공되는 타입 중 다음 멤버는 월드 스크립트에서만 동작합니다. 오브젝트 생성, 인스턴스 전체가 공유하는 상태 변경, 직접 렌더링에 해당합니다. 프롭과 아바타에서는 컴파일되지만 아무 동작도 하지 않습니다.

| 분류 | 멤버 |
| --- | --- |
| 오브젝트 생성 | `Object.Instantiate`(모든 오버로드)와 `GameObject.AddComponent` |
| 오브젝트 생성 | `GameObject`, `Material`, `Mesh`, `Texture2D`(`Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`을 제외한 모든 오버로드), `Texture2DArray`, `Texture3D`, `Cubemap`, `CubemapArray`, `RenderTexture`, `CustomRenderTexture`, `AnimationClip`, `AnimatorOverrideController`, `AvatarMask`, `Font`, `TextAsset`, `ComputeBuffer`, `GraphicsBuffer`, `RenderParams`의 생성자 |
| 오브젝트 생성 | `Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary`와 `ReleaseTemporary`, `Texture2D.PackTextures`, `Collider2D.CreateMesh` |
| 공유 상태 | `RenderSettings`의 모든 설정자(안개, 환경광, 스카이박스, 태양, 반사) |
| 공유 상태 | `Shader.SetGlobal*` |
| 공유 상태 | `Physics.gravity`, `Physics2D.gravity`, `Physics2D.SetLayerCollisionMask` |
| 공유 상태 | `Time.timeScale`, `Random.InitState` |
| 공유 상태 | `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split` |
| 공유 상태 | `NavMesh.AddNavMeshData`, `AddLink`, `RemoveNavMeshData`, `RemoveLink`, `RemoveAllNavMeshData`, `CreateSettings`, `RemoveSettings`, `SetAreaCost`, `CalculateTriangulation` 및 `avoidancePredictionTime` 설정자 |
| 공유 상태 | `NavMeshSurface.BuildNavMesh`, `UpdateNavMesh`, `AddData`, `RemoveData` |
| 공유 상태 | `Canvas.ForceUpdateCanvases`, `ParticleSystem.SetMaximumPreMappedBufferCounts` |
| 직접 렌더링 | `Camera.Render`, `RenderWithShader`, `RenderToCubemap`, `RenderDontRestore`, `SetTargetBuffers`, `SetupCurrent`, `CopyFrom`, `AddCommandBuffer`, `AddCommandBufferAsync`, `RemoveCommandBuffer`, `RemoveCommandBuffers`, `GetCommandBuffers` |
| 직접 렌더링 | `ReflectionProbe.RenderProbe`, `BlendCubemap`, `UpdateCachedState` |
| 직접 렌더링 | `Texture2D.ReadPixels` |
| 오디오 설정 | `AudioSource.priority`와 `AudioSource.spatialize`의 설정자 |

`RenderSettings.fogColor`, `Time.timeScale`, `AudioSource.priority` 등의 속성을 읽는 것은 프롭에서도 가능하며, 값 쓰기에만 월드 전용 제한이 적용됩니다. 이전 Unity 2022 이름을 사용하는 두 멤버는 월드 전용 분류에 속하더라도 프롭에서 동작합니다. `new PhysicMaterial(...)`과 인수 8개를 받는 `Texture2D` 생성자입니다. `new MaterialPropertyBlock()`, `new Gradient()`, `new Keyframe(...)` 같은 값 생성자도 프롭에서 동작합니다.

`AudioSource.SetSpatializerFloat`는 모든 콘텐츠 유형에서 아무 동작도 하지 않고 `false`를 반환합니다([노출되지 않은 API](not-exposed.md#in-the-module-but-not-callable) 참조).

## 제한과 안전 규칙 [#limits-and-safety-rules]

게임은 일부 호출에서 값을 검사하거나 허용 범위로 제한합니다. 한도를 벗어난 값을 사용하면 표에 나온 메시지와 함께 예외가 발생하고(게임 로그에는 `InvalidOperationException`으로 기록), 또는 별도의 메시지 없이 값이 허용 범위로 조정됩니다.

| 영역 | 규칙 | 규칙을 어겼을 때의 동작 |
| --- | --- | --- |
| 텍스처 크기 | 너비, 높이, 깊이는 1~16384, 텍스처 또는 렌더 텍스처 하나당 최대 1 GiB(밉 체인 포함) | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` 또는 렌더 텍스처의 경우 `RenderTexture size is too large: ...` 예외 발생 |
| 초기화되지 않은 텍스처 | `createUninitialized: true`는 허용되지 않음 | `Uninitialized texture creation is not allowed ...` 예외 발생 |
| 전역 셰이더 속성 | `Shader.SetGlobal*`은 `Shader.PropertyToID`로 얻은 ID만 받으며, 속성 이름은 `_CCK`, `_AudioTexture`, `_Udon` 중 하나로 시작해야 합니다. ID를 받는 오버로드만 제공됩니다. | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` 예외 발생 |
| 중력 | `Physics.gravity`와 `Physics2D.gravity`는 유한한 값이어야 하며 벡터의 크기는 최대 1000입니다. | `Physics.gravity magnitude is capped at 1000.` 또는 `Physics.gravity must be a finite number.` 예외 발생(`Physics2D.gravity magnitude is capped at 1000.` 및 `Physics2D.gravity must be a finite number.`는 `Physics2D.gravity`의 경우에 해당) |
| 그림자 | `QualitySettings.shadowDistance`는 0~10000, 캐스케이드 분할값은 0~1로 제한됩니다. | 허용 범위로 조정 |
| 레이어와 영역 | `Physics2D.SetLayerCollisionMask`의 레이어와 `NavMesh.SetAreaCost`의 영역은 0~31 | `Layer index must be 0..31.` 또는 `Area index must be 0..31.` 예외 발생 |
| NavMesh | `NavMesh.avoidancePredictionTime`은 0~60으로 제한됩니다. `NavMesh.RemoveSettings`는 해당 월드에서 생성한 에이전트 설정만 제거합니다. | 허용 범위로 조정하거나 `Only agent settings created by this world's scripts can be removed.` 예외 발생 |
| 조명 | `Light.cullingMask`에서 게임이 예약한 레이어 13, 14, 15를 제외합니다. | 해당 비트 해제 |
| 오디오 클립 | `AudioClip.Create`에는 1~8개 채널, 1000~192000 Hz, 전체 채널 합계 최대 48,000,000개 샘플이 필요합니다. | `AudioClip.Create: invalid length/channels/frequency.` 또는 `... clip is too large to be created at runtime.` 예외 발생 |

`AudioSource.PlayClipAtPoint`는 완전한 3D 사운드로 클립을 재생하며 음량은 0~1로 제한됩니다. 월드 효과음 출력으로 소리가 전달되고, 게임은 재생한 스크립트 유형에 따라 자체 월드 또는 프롭 오디오와 동일하게 우선순위와 공간화를 설정합니다. `AudioSource`를 월드 스크립트에서 `AddComponent`로 추가하면 이 컴포넌트도 월드 효과음 출력에 연결됩니다.

다음 월드 스크립트는 월드의 모든 머티리얼에서 `_CCKPulse`로 읽을 수 있는 전역 셰이더 속성 값을 바꿉니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## 월드 언로드 시 초기화되는 값 [#what-resets-when-the-world-unloads]

플레이어가 월드를 나가면 다음 월드에 영향을 주지 않도록 게임이 공유 상태를 원래대로 되돌립니다. `Time.timeScale`은 1로, 3D와 2D의 중력은 `(0, -9.81, 0)`으로, 모든 2D 레이어 충돌 마스크는 전체 레이어로 초기화되고, 그림자 거리는 50, 캐스케이드는 4개와 기본 분할값으로 돌아갑니다. 스크립트가 설정했던 전역 셰이더 속성은 초기화되고 해제하지 않은 임시 렌더 텍스처는 해제되며, 스크립트가 추가한 NavMesh 데이터, 링크, 에이전트 설정은 제거됩니다. 로컬 플레이어의 이동 설정도 초기화됩니다([LocalPlayer.CharacterController](character-controller.md) 참조). 같은 월드 안에서는 자동으로 초기화되지 않으므로 스크립트로 구현한 연출이 끝나면 직접 값을 복원합니다.

## 입력 [#input]

`UnityEngine.Input`(`GetKey`, `GetKeyDown`, `GetAxis`, `GetButton`, `GetMouseButton`, `anyKey`, `inputString` 등)은 월드 스크립트에서만 동작합니다. 현재 게임 빌드에서는 읽는 입력값을 차단하지 않으므로 메뉴를 사용하는 중에 플레이어가 누른 키도 스크립트에 전달됩니다. 문제가 된다면 스크립트에서 구현한 UI를 사용하지 않을 때는 키 입력을 직접 무시합니다. `Input`으로는 VR 컨트롤러에 대한 유용한 정보를 얻을 수 없고 프롭과 아바타에서는 아예 사용할 수 없으므로 대체로 [CVR 입력](cvr-input.md)을 사용하는 편이 좋습니다.

## Unity 2022 이름 [#unity-2022-names]

CCK WASM 모듈은 Unity 2022를 기반으로 제작되었지만 게임은 Unity 6에서 실행되며, Unity 6에서는 일부 멤버 이름이 변경되었습니다. 스크립트에서는 Unity 2022 이름을 사용해야 하며 게임이 해당 Unity 6 멤버를 호출합니다. 월드와 프롭에서는 일반적인 콘텐츠 소유권 규칙에 따라 동작하며, 아바타에서는 접근 검사가 있는 모든 멤버와 마찬가지로 예외가 발생합니다.

| 스크립트에 작성할 이름 | 게임에서 사용하는 멤버 |
| --- | --- |
| `Rigidbody.velocity`, `ArticulationBody.velocity`, `Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag`, `angularDrag` 및 `Rigidbody2D`, `AreaEffector2D`, `PointEffector2D`의 동일한 멤버 | `linearDamping`, `angularDamping` |
| `PhysicMaterial`, 해당 생성자와 모든 속성 | `PhysicsMaterial` |
| `Physics2D.velocityThreshold`(읽기 전용) | `Physics2D.bounceThreshold` |

다음 항목도 Unity 2022 형태로 동작합니다. `Object.GetInstanceID`, `RaycastHit.colliderInstanceID`, `ColliderHit.instanceID`, `Rigidbody.SetDensity`, `Rigidbody2D.isKinematic`, `Collider2D.usedByComposite`, `ContactFilter2D.NoFilter`, `Light.shape`와 `cookieSize`, `ParticleSystem.SetTrails`, `Sprite.GetPhysicsShapeCount`와 `GetPhysicsShapePointCount`, `Physics.BakeMesh`, `Physics`와 `Physics2D`의 `autoSyncTransforms` 읽기 접근자, `Physics2D`의 캐스트 메서드 `BoxCastNonAlloc`, `CapsuleCastNonAlloc`, `CircleCastNonAlloc`, `LinecastNonAlloc`, `RaycastNonAlloc`, `GetRayIntersectionNonAlloc`, `OffMeshLink`, `OffMeshLinkData.offMeshLink`, `NavMeshLinkInstance.Remove`, `owner`와 `valid`, `NavMeshLink.costModifier`(스크립트에서는 `int`), `GlobalKeyword` 생성자와 `Create`, `name`, `ToString`, 이 타입을 인수로 받는 `CommandBuffer`의 키워드 메서드, `TMP_Text`, `TMP_Asset`, `TMP_FontAsset`, `TMP_SpriteAsset`, `TMP_CharacterInfo`의 멤버(`TMP_Text.enableWordWrapping`, `enableKerning` 등), 그리고 `TMP_Text.SetText(string, bool)`, `TMP_Dropdown.OptionData(string, Sprite)`, `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`, `BaseMeshEffect.ModifyMesh(Mesh)` 오버로드가 해당합니다.

| 상황 | 동작 |
| --- | --- |
| `linearVelocity`, `linearDamping`, `textWrappingMode`, `PhysicsMaterial` 같은 Unity 6 이름 사용 | 모듈에 해당 멤버가 없으므로 빌드 실패 |
| 다른 콘텐츠에서 `Object.GetInstanceID`, `TMP_Asset`의 `hashCode`, `instanceID`, `materialHashCode` 읽기 접근자, `TMP_FontAsset.version` 또는 `TMP_SpriteAsset.version` 사용 | 스크립트가 속한 콘텐츠에서만 읽을 수 있으므로 예외가 발생합니다. 대신 `==`로 오브젝트를 비교하거나 `GetHashCode()`를 사용합니다. |
| `TMP_TextInfo.Clear` 또는 `ClearLineInfo` | 실행되지만 아무것도 지우지 않음 |

## 관련 문서 [#related]

바인딩된 모든 타입과 멤버는 [바인딩 목록](bindings-surface.mdx)에, 누락된 API는 [노출되지 않은 API](not-exposed.md)에, ChilloutVR의 타입은 [CVR API](cvr-bindings.md)에 나와 있습니다.
