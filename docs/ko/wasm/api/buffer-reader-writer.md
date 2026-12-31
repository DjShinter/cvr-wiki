---
title: BufferReader와 BufferWriter
description: "WasmScripting.BufferWriter와 BufferReader로 네트워크 메시지와 저장 파일에 쓸 값을 바이트로 기록하고 다시 읽는 방법과 정확한 바이트 배치, 발생하는 오류를 설명합니다."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "e1973bff8162"
---

네트워크 메시지를 보내거나 파일을 저장하려면 데이터가 바이트로 되어 있어야 합니다. `WasmScripting.BufferWriter`는 숫자, 벡터, 배열, 문자열을 크기를 늘릴 수 있는 바이트 버퍼에 기록하고, `WasmScripting.BufferReader`는 기록한 순서대로 값을 읽습니다. 둘 다 게임을 호출하지 않고 스크립트 안에서 동작하므로 월드, 프롭, 아바타 스크립트에서 사용할 수 있습니다. `Networking.SendMessage`에는 `BufferWriter`를 직접 받는 오버로드도 있습니다.

## 멤버 [#members]

```csharp
public class BufferWriter : IDisposable
{
    public BufferWriter(int initialSize = 64);
    public byte[] Buffer { get; }      // the rented array, usually longer than what you wrote
    public Span<byte> Span { get; }    // bytes 0..Position, what you send or save
    public int Length { get; }         // size of Buffer, not the bytes written
    public int Position { get; set; }

    public void Write<T>(T value) where T : unmanaged;
    public void Write<T>(T? value) where T : unmanaged;
    public void Write<T>(ReadOnlySpan<T> value) where T : unmanaged;
    public void Write<T>(T[]? value) where T : unmanaged;
    public void Write(string? value, Encoding? encoding = null);
    public void Write(string[]? value, Encoding? encoding = null);
    public void WriteRaw(ReadOnlySpan<byte> value);
    public void Advance(int byteCount);
    public void Dispose();
}

public ref struct BufferReader
{
    public BufferReader(byte[] data);
    public BufferReader(ReadOnlySpan<byte> data);
    public BufferReader(ReadOnlyMemory<byte> data);
    public ReadOnlySpan<byte> Span { get; }
    public int Length { get; }
    public int Position { get; }
    public int Remaining { get; }
    public bool EndOfMessage { get; }

    public void Read<T>(out T value) where T : unmanaged;
    public void Read<T>(out T? value) where T : unmanaged;
    public void Read<T>(out ReadOnlySpan<T> value) where T : unmanaged;
    public void Read<T>(out T[]? value) where T : unmanaged;
    public void Read(out string? value, Encoding? encoding = null);
    public void Read(out string[]? value, Encoding? encoding = null);
    public void Advance(int byteCount);
}
```

`T`는 비관리 타입이어야 합니다. 숫자, `bool`, `char`, 열거형과 `Vector3`, `Quaternion`, `Color` 같은 단순한 구조체를 사용할 수 있습니다. `Player`나 `GameObject` 같은 오브젝트 참조는 쓸 수 없으며, 기록하더라도 다른 클라이언트에서는 의미가 없습니다. 대신 `Player.GetNetworkId()`처럼 오브젝트를 식별할 수 있는 값을 기록합니다.

바이트를 전달할 때는 반드시 `writer.Span`을 사용합니다. `writer.Buffer`와 `writer.Length`는 사용하지 않습니다. 공유 풀에서 빌린 버퍼는 대개 기록한 데이터보다 길기 때문입니다.

## 바이트 배치 [#byte-layout]

바이트 자체에는 어떤 타입인지 나타내는 정보가 없으므로 보내는 코드와 읽는 코드는 같은 타입을 같은 순서로 사용해야 합니다.

| 기록하는 값 | 바이트 배치 |
| --- | --- |
| `T` (비관리 타입) | `sizeof(T)`바이트를 리틀 엔디언 순서로 기록. `bool`은 1바이트 |
| `T?` | 값 유무를 나타내는 `bool` 플래그에 이어, 값이 있으면 `T` 기록 |
| `ReadOnlySpan<T>` | 바이트 수를 `int`로 기록한 뒤 바이트 기록 |
| `T[]?` | 값 유무를 나타내는 `bool` 플래그에 이어 스팬 형식으로 기록 |
| `string?` | 값 유무를 나타내는 `bool` 플래그, 바이트 수를 나타내는 `int`, 인코딩한 바이트 순으로 기록(다른 인코딩을 넘기지 않으면 UTF-8) |
| `string[]?` | 값 유무를 나타내는 `bool` 플래그, 요소 수를 나타내는 `int`, 각 요소를 `string?` 형식으로 기록 |
| `WriteRaw` | 플래그나 길이 없이 바이트만 기록 |

배열에만 값 유무 플래그가 붙으므로 스팬과 배열을 바꾸어 사용할 수 없습니다. `ReadOnlySpan<T>`로 기록했다면 `ReadOnlySpan<T>`로 읽으며, `T[]`로 읽지 않습니다.

버퍼 끝을 넘어 읽으려 하면 `IndexOutOfRangeException`이 발생하며, 메시지에 `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.`처럼 실제 수치가 표시됩니다. 예를 들어 메시지 형식을 변경한 뒤에는 다른 클라이언트에서 기대한 것보다 짧은 메시지가 올 수 있습니다. 읽기 전에 `Remaining`을 확인하거나 읽기 코드를 `try`로 감싸고 `Exception`을 처리합니다(디버그 빌드에서는 `catch (IndexOutOfRangeException)`에 해당하는 예외가 잡히지 않습니다. [처리할 수 있는 오류](index.md#errors-you-can-catch) 참고).

## 송신과 수신 [#sending-and-receiving]

다음 스크립트는 월드, 프롭, 아바타에서 동작하며, 태그를 붙여 상태 메시지를 보내고 다른 클라이언트에서 이를 읽습니다.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PositionSync : WasmBehaviour
{
    const byte StateTag = 1;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void SendState(Vector3 position, string status)
    {
        using var w = new BufferWriter(64);
        w.Write(StateTag);            // message tag
        w.Write(position);            // Vector3 is unmanaged
        w.Write(status);              // bool + length + UTF-8
        Networking.SendMessage(w, null, SendType.Unreliable);
    }

    void OnMessage(Player sender, Span<byte> bytes)
    {
        var r = new BufferReader(bytes);
        r.Read(out byte tag);
        if (tag != StateTag) return;
        r.Read(out Vector3 position);
        r.Read(out string status);
        // Copy what you need into fields here: the bytes are only valid during this call.
    }
}
```

`SendMessage(BufferWriter, ...)`는 `writer.Span`을 전송합니다. 게임은 호출 중에 바이트를 복사하므로 호출 직후 쓰기 객체를 해제해도 됩니다. `Dispose`는 배열을 공유 풀에 돌려주고 쓰기 객체의 배열 참조를 제거하므로 그 이후에는 쓰기 객체를 사용하지 않습니다.

`BufferReader`는 `ref struct`이므로 필드에 저장하거나 박싱할 수 없으며, `await` 전후에 걸쳐 유지할 수도 없습니다. 핸들러 안에서 생성해 그 안에서 읽기를 마치고, 필요한 값은 일반 필드에 복사합니다. 메시지 스팬 자체도 핸들러가 실행되는 동안에만 유효합니다.

## 버퍼 확장, 위치 되돌리기 및 공간 확보 [#growing-rewinding-and-reserving]

쓰기 객체는 최소 `initialSize`바이트의 배열로 시작합니다. 데이터를 쓰다가 배열 끝에 닿게 되면 필요한 크기의 두 배인 배열을 빌려 기존 내용을 복사한 뒤 이전 배열을 반환합니다. 따라서 `initialSize`를 평소 메시지 크기에 맞추면 이런 복사를 줄일 수 있습니다.

`Position`을 설정하면 다음에 쓸 위치가 바뀝니다. `Span`은 항상 `Position`에서 끝나므로 위치를 앞으로 되돌리면 전송하는 데이터가 짧아집니다. `Advance(int byteCount)`는 바이트를 지우지 않고 건너뜁니다. 풀에서 빌린 배열에는 이전 데이터가 남아 있을 수 있으므로 건너뛴 바이트는 직접 채웁니다. 예를 들어 길이가 확정된 뒤 해당 위치에 길이를 기록할 수 있습니다.

네트워크 메시지는 작게 유지합니다. 게임은 메시지 하나가 8113바이트를 넘거나 해당 메시지를 추가했을 때 전송 대기열이 262144바이트를 넘으면 오류 없이 메시지를 버립니다([네트워킹](../networking.md) 참고).

## 파일 저장 [#saving-files]

`FileStorage.WriteFile(string, Span<byte>)`도 같은 스팬을 받으므로 월드의 저장 파일에도 쓰기 객체를 사용할 수 있습니다.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SaveGame : WasmBehaviour
{
    const int SaveVersion = 1;
    public int[] highScores = new int[10];

    void Save()
    {
        using var w = new BufferWriter(256);
        w.Write(SaveVersion);
        w.Write(highScores);                      // int[]: has-value flag, byte count, bytes
        FileStorage.WriteFile("save.bin", w.Span);
    }

    void Load()
    {
        if (!FileStorage.FileExists("save.bin")) return;
        CVRFile file = FileStorage.ReadFile("save.bin");
        var r = new BufferReader(file.Bytes);
        r.Read(out int version);
        if (version != SaveVersion) return;
        r.Read(out int[] scores);
        if (scores != null) highScores = scores;
    }
}
```

위 예제처럼 버전 번호를 먼저 기록하면 이후 버전의 월드에서도 기존 저장 데이터를 읽을 수 있습니다. 이 기능을 사용하려면 플레이어가 파일 저장소 사용을 허용해야 합니다. 현재 게임 빌드에서 새 이름으로 처음 `WriteFile`을 호출할 때는 `FileStorageReadRawFiles` 권한도 필요합니다. 권한과 할당량은 [파일 저장소](../file-storage.md)에서 설명합니다.

## 관련 문서 [#related]

[네트워킹](../networking.md)과 [파일 저장소](../file-storage.md)를 참고합니다. [직렬화](../serialization.md)에서는 별도의 시스템으로 동작하는 Inspector 필드 직렬화를 설명합니다.
