---
title: WASM 스크립트 실행 방식
description: "ChilloutVR WASM의 실행 환경, 스크립트 간 공유 대상, 오브젝트 참조가 핸들인 이유, 호출별 시간 한도와 예외를 설명합니다."
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

월드, 프롭, 아바타를 빌드하면 CCK는 해당 콘텐츠의 모든 스크립트를 하나의 WebAssembly 모듈로 컴파일하고, 게임은 콘텐츠와 함께 모듈을 샌드박스에서 실행합니다. 스크립트 간에 무엇을 공유하고 어디까지 접근할 수 있는지, 오브젝트 참조가 일반 Unity와 어떻게 다른지, 호출에 허용되는 시간과 예외 발생 시 게임의 동작을 설명합니다.

## 콘텐츠별 모듈 [#one-module-per-content]

월드, 프롭, 아바타의 각 인스턴스를 로드할 때마다 독립된 모듈 인스턴스가 실행됩니다.

| 콘텐츠 | 실행되는 모듈 |
| --- | --- |
| 월드 | 각 클라이언트에서 월드가 로드되어 있는 동안 하나씩 실행됩니다. |
| 프롭 | 프롭을 로드하고 스크립트 실행을 허용하는 각 클라이언트에서 소환된 프롭마다 하나씩 실행됩니다. 같은 프롭을 두 번 소환해도 서로 공유하는 데이터는 없습니다. |
| 아바타 | 플레이어의 아바타를 로드하고 스크립트 실행을 허용하는 각 클라이언트에서 해당 아바타를 착용한 플레이어마다 하나씩 실행됩니다. |

한 콘텐츠에 속한 모든 스크립트는 모듈을 공유합니다. 서로의 참조를 필드에 저장하거나 `GetComponent<T>()`로 찾고, 서로의 공개 메서드를 호출하며 `static` 필드를 공유할 수 있습니다. 이런 호출은 모듈 내부에서 처리되므로 일반 C# 호출과 비용이 같습니다. 다른 콘텐츠의 스크립트에는 접근할 수 없습니다. 프롭에서 월드 스크립트를 호출할 수 없으며, 스크립트 타입을 대상으로 한 `GetComponent<T>()`는 같은 콘텐츠에 속한 스크립트만 찾습니다.

플레이어의 Scripts 콘텐츠 필터에 따라 해당 클라이언트에서 아바타나 프롭의 스크립트가 실행되는지가 결정됩니다. 기본적으로 자신의 아바타와 프롭, 친구의 아바타와 프롭에서만 스크립트가 실행됩니다([스크립트 실행 대상](runtime-lifecycle.md#who-runs-your-code) 참조). 월드 스크립트는 항상 실행됩니다.

각 클라이언트에서 독립된 모듈을 실행하므로 `Start`는 클라이언트마다 한 번 실행되고, 난수는 클라이언트마다 다르며, 필드 값을 바꿔도 코드를 실행한 클라이언트에만 반영됩니다. 어느 클라이언트가 처리 권한을 가질지 정하고([스크립트 생명 주기](runtime-lifecycle.md#who-runs-your-code) 참조), [네트워킹](networking.md)으로 다른 클라이언트에 알립니다.

## 스크립트의 접근 범위 [#what-a-script-can-reach]

호출의 성공 여부는 세 가지 규칙에 따라 결정됩니다.

콘텐츠 유형에 따라 사용할 수 있는 API가 결정됩니다. 월드 스크립트는 모든 API를 사용할 수 있습니다. 프롭과 아바타 스크립트에서는 아래에 나오는 오브젝트 생성, 전역 설정, 입력, 월드 서비스 관련 API가 제외됩니다. 프롭이나 아바타에서 이런 API를 호출하면 컴파일과 로드는 성공하지만 아무 동작도 하지 않습니다.

소유권 규칙에 따라 변경할 수 있는 오브젝트가 결정됩니다. 대부분의 읽기 접근자는 참조를 얻을 수 있는 모든 오브젝트에서 동작하지만, 설정자와 값을 변경하는 메서드는 스크립트가 속한 콘텐츠 안의 오브젝트에서만 동작합니다. 상세 규칙과 이를 어겼을 때 발생하는 예외는 [스크립트의 접근 범위](permissions.md)에 나와 있습니다.

현재 게임 빌드에서는 아바타 스크립트에 예외적인 규칙이 적용됩니다. 소유권 검사를 하는 모든 멤버에서 예외가 발생하며, 거의 모든 Unity 멤버가 이에 해당합니다. [아바타 스크립트](permissions.md#avatar-scripts)를 참조합니다.

### 월드 스크립트 전용 호출 [#what-only-world-scripts-can-call]

| 분류 | 멤버 |
| --- | --- |
| 입력 및 GPU 작업 | `Input`, `Graphics`(`Graphics.DrawMeshInstanced`의 12개 인수를 받는 오버로드는 프롭에서도 사용 가능, 마지막 세 인수는 `Camera`, `LightProbeUsage`, `LightProbeProxyVolume`), `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`. |
| 오브젝트 생성 | `Object.Instantiate`, Unity 컴포넌트용 `GameObject.AddComponent`, `new GameObject`, `new Material`, `new Mesh`, `new RenderTexture` 등의 생성자, 대부분의 `new Texture2D` 오버로드, `RenderTexture.GetTemporary`, `Sprite.Create`, `AudioClip.Create`. |
| 전역 설정 | `RenderSettings` 설정자, `Shader.SetGlobal*`, `Physics.gravity`, `Physics2D.gravity`, `Time.timeScale`, `QualitySettings`의 그림자 설정, `Random.InitState`, NavMesh 데이터와 링크, `NavMeshSurface.BuildNavMesh`. |
| 필요 시 렌더링 | `Camera.Render` 및 관련 메서드, 카메라 커맨드 버퍼, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels`, `GraphicsBuffer.SetData`와 `GetData`. |
| CVR 서비스 | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage`. |

현재 게임 빌드에서 직접 작성한 스크립트를 `gameObject.AddComponent<MyScript>()`로 추가하면 월드와 프롭 스크립트에서 예외가 발생하고, 로그에 `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.`이 남습니다. Unity에서 오브젝트에 스크립트를 미리 연결하고 필요하면 비활성화해 둔 뒤 코드에서 활성화합니다. 타입별 세부 사항은 [바인딩 목록](api/bindings-surface.mdx)에 나와 있습니다.

프롭이나 아바타에서 월드 전용 API를 호출하면 `0`, `false`, 영벡터, `null` 등의 기본값을 반환합니다. 오브젝트를 반환하는 호출에서는 `null`이 아니지만 유효한 대상을 가리키지 않는 오브젝트 참조를 받습니다. 이 참조를 사용해 처음 호출할 때 실패하거나 엉뚱한 오브젝트에 동작이 적용됩니다. 반환값을 검사하는 대신 `#if CVR_SCRIPTING_CONTEXT_WORLD`로 프롭과 아바타 빌드에서 해당 호출을 제외합니다([WASM 스크립트 작성](authoring.md#compile-defines) 참조).

## 오브젝트 참조와 핸들 [#object-references-are-handles]

스크립트의 `GameObject`, `Transform`, `Player` 등의 게임 오브젝트는 게임이 호출할 때마다 조회하는 작은 핸들로 표현됩니다. 여기에는 세 가지 주의할 점이 있습니다.

`obj == null`과 `if (obj)`는 게임에 오브젝트가 아직 존재하는지 확인하므로 Unity에서와 마찬가지로 오브젝트가 파괴된 뒤에는 `obj == null`이 참이고 `if (obj)`는 거짓입니다. `obj is null`, `obj?.Member`, `obj ?? other`는 C# 참조만 확인하므로 오브젝트의 파괴 여부를 알 수 없습니다. 게임 오브젝트에 `== null`을 사용할 때마다 게임을 호출하므로 프레임마다 수천 번씩 검사하지 않습니다.

같은 오브젝트의 참조 두 개는 서로 다른 호출에서 얻었더라도 `==`로 비교하면 동일하다고 판정됩니다. 이 비교에는 `ReferenceEquals`를 사용할 수 없습니다.

핸들은 이를 받은 모듈이 실행되는 동안 해당 모듈 내부에서만 의미가 있습니다. 다른 클라이언트나 콘텐츠를 다시 로드한 동일 클라이언트에서는 핸들이 달라지므로 핸들 자체를 `FileStorage`에 저장하거나 네트워크 메시지로 보내지 않습니다. 대신 `player.GetNetworkId()`나 자식 오브젝트의 인덱스, 배열 필드의 인덱스처럼 일정한 값을 전송합니다.

다음 프롭 또는 월드 스크립트는 실행 중에 `Player`를 참조하고 플레이어의 네트워크 ID만 전송합니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## 단일 스레드와 순차 호출 [#one-thread-one-call-at-a-time]

게임은 Unity의 메인 스레드에서 모듈을 한 번에 하나씩 호출하며 모듈 자체에는 스레드가 없습니다. 잠금이 필요하지 않지만 호출 도중 대기할 수도 없습니다. `StartCoroutine`, `Invoke`, `InvokeRepeating`은 제공되지 않아 컴파일되지 않습니다. 게임은 이벤트를 전달할 때만 모듈을 실행하므로 `async` 메서드가 `await`에서 대기하면 이후 실행을 재개할 수단이 없습니다. 직접 타이머를 구현해 `Update`에서 작업을 여러 프레임으로 나누어 처리합니다.

모든 바인딩 호출은 메인 스레드에서 실행되는지 검사합니다. 다른 스레드에서 호출하면 `InvalidOperationException`이 발생하며 메시지는 `<member> must be called from the main thread.`입니다. 일반적인 이벤트 코드에서는 이 예외가 발생하지 않습니다.

## 연산 한도 [#the-time-budget]

모든 스크립트의 `Update` 한 번이나 트리거 이벤트 한 번처럼 모듈에 대한 각 호출에는 시간 제한이 있습니다. 시간이 지나면서 충전되는 연산 예산에 따라 호출별 한도가 정해집니다.

| | 월드 | 프롭 또는 아바타 |
| --- | --- | --- |
| 단일 호출의 최대 시간 | 200 ms | 50 ms |
| 연산 예산이 소진되었을 때의 최소 한도 | 10 ms | 2 ms |
| 연산 예산 충전량 | 초당 200 ms | 초당 50 ms |
| 연산 예산의 최대치 | 10 s | 0.5 s |

따라서 평균적으로 월드 스크립트는 실제 시간의 20%, 프롭이나 아바타 스크립트는 5%를 사용할 수 있습니다. 콘텐츠의 첫 프레임이 실행되기 전에는 한 번의 호출에 연산 예산 전체를 사용할 수 있어 로드와 첫 `Start` 호출에 더 많은 시간을 할당할 수 있습니다. 게임이 모듈에 진입한 시점부터 반환될 때까지 시간을 재므로 게임을 호출하는 데 걸린 시간도 포함됩니다. 자세한 수치는 [제한](limits.md#compute-budget)에 나와 있습니다.

호출이 한도를 넘으면 게임은 그 자리에서 실행을 중단합니다. 이후에는 `catch`나 `finally`도 실행되지 않으며, 해당 호출에서 아직 실행 순서가 돌아오지 않은 스크립트도 실행되지 않습니다. 게임은 `TrapException`을 로그에 남긴 뒤 계속 이벤트를 전달하지만 코드 실행 도중 중단된 모듈은 복구되지 않습니다. 이후 해당 콘텐츠에 대한 모든 호출에서도 즉시 `TrapException`이 발생하므로 콘텐츠를 다시 로드할 때까지 소속 스크립트가 하나도 실행되지 않습니다. 단순히 한 프레임을 건너뛰는 상황으로 생각하지 말고 반드시 지켜야 하는 상한으로 취급합니다. 게임이 스크립트를 생성하고 Inspector 값을 적용하는 동안 한도를 초과하면 이벤트 전달도 중단됩니다(아래 참조).

## 스크립트 예외 발생 시 동작 [#when-your-script-throws]

스크립트에서 처리하지 않은 예외의 동작은 발생 위치에 따라 달라집니다.

| 예외 발생 위치 | 동작 |
| --- | --- |
| `Start`, `OnTriggerEnter` 같은 개별 이벤트 또는 버튼이 호출하는 메서드 | 호출이 끝나고 모듈이 예외를 오류로 기록하며 스크립트는 계속 실행됩니다. |
| `Update`, `LateUpdate`, `FixedUpdate`, `Post` 이벤트와 같은 프레임 이벤트 또는 `OnPlayerJoined`, `OnPropSpawned`, `OnInputReady`처럼 모든 스크립트에 한 번에 전달되는 이벤트 | 모든 스크립트의 호출이 동시에 끝납니다. 아직 실행 순서가 돌아오지 않은 스크립트는 해당 프레임의 이벤트를 놓칩니다([실행 순서](events.md#execution-order) 참조). 다음 호출에서는 모두 다시 실행됩니다. |
| 생성자, 필드 초기화 코드 또는 `OnAfterDeserialize` | 모듈 전체가 중단됩니다. 로그에 `WasmVM threw a trap exception:`이 기록되고 콘텐츠를 다시 로드할 때까지 해당 콘텐츠의 모든 스크립트에 이벤트가 전달되지 않습니다. |

어느 경우든 컴포넌트는 활성화 상태를 유지하며 플레이어에게는 아무것도 표시되지 않습니다. 예외가 발생할 수 있는 코드를 직접 `try`와 `catch`로 감싸고 생성자와 필드 초기화 코드는 단순하게 유지합니다. 초기 설정 작업은 `Awake`나 `Start`에서 처리합니다.

스크립트가 속하지 않은 콘텐츠의 오브젝트에 값을 쓰는 등 게임 호출이 실패하면 게임은 `<member> threw <ExceptionType>, dispatching to the wasm module to handle.`을 로그에 남기고 스크립트에 예외를 발생시킵니다. 현재 게임 빌드에서는 게임에서 어떤 예외가 발생하든 스크립트에 전달되는 예외가 항상 `WasmScripting.WasmRemoteException`이므로 `catch (WasmAccessDeniedException)`으로는 잡을 수 없으며 빌드조차 되지 않습니다. WASM 빌드에서 해당 클래스가 `WasmScripting` 네임스페이스에 없으므로 CCK 빌드 시 `CS0246` 오류가 발생합니다. `WasmRemoteException`은 모듈에만 존재하므로 코드에서 이름을 직접 사용하면 Unity 자체 컴파일에 실패합니다. `Exception`을 잡아 `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`처럼 게임이 전달한 메시지를 읽습니다. Debug 빌드에서는 `try` 블록 안에서 발생한 모든 예외가 다른 예외에 감싸진 형태로 `catch`에 전달되므로([빌드](build-pipeline.md#debug-and-release-builds) 참조), 두 빌드에서 동일한 예외를 반환하는 `e.GetBaseException()`을 읽습니다.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

모듈을 의도적으로 중단하려면 `CVR.CVRUtils.CrashVM()`을 호출합니다. 게임은 `Purposely crashing the WasmVM.`을 로그에 남기고 해당 콘텐츠에 이벤트를 더 이상 전달하지 않습니다. 클래스는 모듈에만 존재하고 Unity 에디터에는 없으므로 호출을 `#if CVR_SCRIPTING_ENVIRONMENT` 안에 넣습니다.

## 리플렉션 비활성화 [#reflection-is-off]

CCK는 모듈 크기를 줄이기 위해 리플렉션 메타데이터를 제거한 상태로 빌드합니다. `Type.GetType`, `GetMethod`, `Activator.CreateInstance`처럼 런타임에 이름으로 타입이나 멤버를 찾는 코드는 동작하지 않습니다. 대신 `switch`나 델리게이트 테이블을 사용합니다. 또는 프로젝트 디스크립터에서 Enable Reflection을 켤 수 있지만 모듈 크기가 크게 늘어납니다([빌드](build-pipeline.md#project-descriptor) 참조).

## 관련 문서 [#related]

스크립트의 각 부분이 언제 실행되는지는 [스크립트 생명 주기](runtime-lifecycle.md)에, 소유권 규칙은 [스크립트의 접근 범위](permissions.md)에, 수신할 수 있는 모든 이벤트는 [이벤트](events.md)에, 시간, 저장소, 네트워킹의 제한 수치는 [제한](limits.md)에 나와 있습니다.
