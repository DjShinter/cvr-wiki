---
title: BufferReader와 BufferWriter
description: "WasmScripting.BufferWriter와 BufferReader로 네트워크 메시지와 파일 저장소에 쓸 데이터를 바이트로 기록하고 다시 읽는 방법입니다."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

네트워크 메시지로 보내거나 저장 파일에 쓸 데이터는 먼저 바이트로 변환해야 합니다. `WasmScripting.BufferWriter`는 풀에서 빌린 버퍼에 비관리 타입의 값과 배열, 문자열을 기록하는 클래스로, 공간이 부족하면 버퍼를 늘립니다. `WasmScripting.BufferReader`는 그 값을 기록한 순서대로 읽는 `ref struct`입니다. 두 타입은 모두 호스트를 호출하지 않고 모듈 안에서만 동작하며, `Networking.SendMessage`에는 `BufferWriter`를 직접 받는 오버로드가 있습니다. 읽기와 쓰기를 하나로 묶었던 이전 타입 `BufferReaderWriter`는 제거되었습니다.

## 공개 멤버 [#shape]

`WasmScripting.BufferWriter`와 `WasmScripting.BufferReader`에서 사용할 수 있는 공개 멤버의 시그니처는 다음과 같습니다.

```csharp
public class BufferWriter : IDisposable
{
    public BufferWriter(int initialSize = 64);
    public byte[] Buffer { get; }      // the rented array, larger than what you wrote
    public Span<byte> Span { get; }    // bytes 0..Position, what you send
    public int Length { get; }         // capacity of Buffer, not bytes written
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

바이트를 전달할 때는 실제로 기록한 구간만 참조하는 `writer.Span`을 사용합니다. `writer.Buffer`와 `writer.Length`는 각각 배열 전체와 그 용량을 나타냅니다. 풀에서 빌린 배열인 `Buffer`에는 대개 데이터를 쓰고 남은 공간이 있습니다.

## 바이트 형식 [#wire-format]

읽기와 쓰기에 같은 형식을 쓰므로 보내는 코드와 받는 코드에서 데이터의 타입과 순서를 정확히 맞춰야 합니다.

| 기록하는 값 | 바이트 배치 |
| --- | --- |
| `T` (비관리 타입) | 원시 바이트 `sizeof(T)`개를 호스트의 바이트 순서로 기록(WASM은 리틀 엔디언) |
| `T?` | `bool` 플래그로 값 유무를 표시한 뒤, 값이 있으면 `T` 기록 |
| `ReadOnlySpan<T>` | 바이트 수를 `int`로 기록한 뒤 원시 바이트 기록 |
| `T[]?` | `bool` 플래그로 값 유무를 표시한 뒤 스팬 형식으로 기록 |
| `string?` | 값 유무를 나타내는 `bool` 플래그와 바이트 수를 담은 `int`에 이어 인코딩한 바이트 기록(기본 인코딩은 UTF-8) |
| `string[]?` | 값 유무를 나타내는 `bool` 플래그와 요소 수를 담은 `int`에 이어 각 문자열 기록 |
| `WriteRaw` | 앞에 별도 정보를 붙이지 않고 바이트만 기록 |

배열에만 값 유무 플래그가 붙으므로 스팬과 배열은 서로 바꿔 읽을 수 없습니다. `ReadOnlySpan<T>`로 쓴 데이터는 `ReadOnlySpan<T>`로 읽어야 하며, `T[]`로 읽으면 바이트 배치가 맞지 않습니다.

버퍼의 끝을 넘어 읽으려 하면 `IndexOutOfRangeException`이 발생하며, 예외에는 현재 읽기 위치와 남은 바이트 수가 표시됩니다.

## 쓰기와 전송 [#writing-and-sending]

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PositionSync : WasmBehaviour
{
    void SendState(Vector3 position, string status)
    {
        using var w = new BufferWriter(64);
        w.Write((byte)1);                 // message tag
        w.Write(position);                // Vector3 is unmanaged
        w.Write(status);                  // bool + length + UTF-8
        Networking.SendMessage(w, null, SendType.Unreliable);
    }
}
```

`SendMessage(BufferWriter, ...)`가 `writer.Span`을 넘기면 호스트가 호출이 끝나기 전에 게스트 메모리에서 바이트를 복사하므로, 호출 직후 쓰기 객체를 해제해도 됩니다. `Dispose`를 호출하면 배열이 `ArrayPool<byte>.Shared`로 돌아가므로 해제한 객체는 다시 사용하지 않습니다.

## 읽기 [#reading]

```csharp
void Start()
{
    Networking.OnReceiveMessage += OnMessage;
}

void OnMessage(Player sender, Span<byte> bytes)
{
    var r = new BufferReader(bytes);
    r.Read(out byte tag);
    if (tag != 1) return;
    r.Read(out Vector3 position);
    r.Read(out string? status);
    // apply ...
}
```

`BufferReader`는 `ref struct`이므로 필드에 저장하거나 박싱할 수 없으며, `await`나 `yield` 이후까지 유지할 수도 없습니다. 핸들러 안에서 생성해 그 안에서 읽기를 마치고, 나중에도 데이터가 필요하면 읽은 값을 일반 필드에 복사해 둡니다.

## 버퍼 확장과 용량 [#growth-and-capacity]

쓰기 객체는 처음에 풀에서 `initialSize`바이트를 담을 배열을 빌립니다. 데이터를 더 쓰면 버퍼 끝에 닿을 경우, 필요한 크기의 두 배에 해당하는 배열을 빌려 기존 데이터를 옮긴 뒤 이전 배열을 풀에 돌려줍니다. `initialSize`를 보통 보내는 메시지의 크기에 맞추면 버퍼를 늘리느라 데이터를 복사하는 일을 피할 수 있습니다.

호스트는 8113바이트를 넘는 메시지를 버리고 VM별 전송 대기열도 262144바이트로 제한하므로, 네트워크 메시지는 되도록 작게 유지합니다. 전송 한도는 [네트워킹](../networking.md)에 나와 있습니다.

## 파일 저장소 [#file-storage]

`FileStorage.WriteFile(string, Span<byte>)`도 같은 스팬을 받으므로 쓰기 객체로 기록한 바이트를 그대로 저장 파일에 쓸 수 있습니다.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

저장에 필요한 권한과 할당량은 [파일 저장소](../file-storage.md)에 나와 있습니다.

## 관련 문서 [#related]

기록한 바이트를 전송하거나 저장하는 방법은 [네트워킹](../networking.md)과 [파일 저장소](../file-storage.md)에 나와 있습니다. [직렬화](../serialization.md)에서는 이와 별개로 동작하는 Inspector 필드 직렬화를 설명합니다.
