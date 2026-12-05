---
title: BufferReader와 BufferWriter
description: "WasmScripting.BufferWriter와 BufferReader로 값을 바이트로 변환하고 다시 읽어 네트워크 메시지나 파일 저장소에 쓸 수 있습니다."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

네트워크 메시지를 보내거나 저장 파일을 쓰려면 데이터를 바이트로 변환해야 합니다. `WasmScripting.BufferWriter`는 풀에서 빌린 버퍼에 비관리 값, 배열, 문자열을 기록하며 필요에 따라 버퍼를 늘립니다. `WasmScripting.BufferReader`는 기록한 순서대로 값을 읽는 `ref struct`입니다. 둘 다 호스트를 호출하지 않고 모듈 안에서 동작합니다. `Networking.SendMessage`에는 `BufferWriter`를 바로 받는 오버로드가 있습니다. 두 기능을 합친 이전 타입인 `BufferReaderWriter`는 제거됐습니다.

## 공개 멤버

`WasmScripting.BufferWriter`와 `WasmScripting.BufferReader`의 공개 멤버입니다.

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

바이트를 넘길 때는 실제로 기록한 구간인 `writer.Span`을 사용하세요. `writer.Buffer`와 `writer.Length`는 배정된 배열과 그 용량을 나타냅니다. 풀에서 빌린 배열인 `Buffer`는 대개 기록한 데이터보다 깁니다.

## 바이트 형식

읽기와 쓰기에는 아래 형식을 사용합니다. 보내는 쪽과 받는 쪽에서 타입과 순서를 정확히 맞추세요.

| 기록한 값 | 바이트 구성 |
| --- | --- |
| `T` (비관리 타입) | 호스트 바이트 순서의 원시 바이트 `sizeof(T)`개(WASM에서는 리틀 엔디언) |
| `T?` | 값 유무를 나타내는 `bool` 플래그, 값이 있으면 `T` |
| `ReadOnlySpan<T>` | 바이트 수를 나타내는 `int`, 이어서 원시 바이트 |
| `T[]?` | 값 유무를 나타내는 `bool` 플래그, 이어서 스팬과 같은 형식의 데이터 |
| `string?` | 값 유무를 나타내는 `bool` 플래그, 바이트 수를 나타내는 `int`, 인코딩된 바이트(기본값은 UTF-8) |
| `string[]?` | 값 유무를 나타내는 `bool` 플래그, 요소 수를 나타내는 `int`, 이어서 각 문자열 |
| `WriteRaw` | 접두 정보 없이 바이트만 기록 |

배열에는 값 유무 플래그가 있고 스팬에는 없으므로 두 형식을 구분해야 합니다. `ReadOnlySpan<T>`로 쓴 데이터는 `ReadOnlySpan<T>`로 읽으세요. `T[]`로 읽으면 바이트 배치가 맞지 않습니다.

버퍼 끝을 넘어 읽으면 현재 위치와 남은 바이트 수를 담은 `IndexOutOfRangeException`이 발생합니다.

## 쓰기와 전송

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

`SendMessage(BufferWriter, ...)`는 `writer.Span`을 넘기고, 호스트는 호출 중에 게스트 메모리에서 바이트를 복사합니다. 호출이 끝나면 바로 쓰기 객체를 해제해도 됩니다. `Dispose`가 배열을 `ArrayPool<byte>.Shared`에 반환하므로 해제한 뒤에는 쓰기 객체를 다시 사용하지 마세요.

## 읽기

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

`BufferReader`는 `ref struct`이므로 필드에 저장하거나 박싱할 수 없고, `await`나 `yield`를 거쳐 계속 사용할 수도 없습니다. 핸들러 안에서 생성하고 읽기를 끝내세요. 나중에도 데이터가 필요하다면 읽은 값을 일반 필드에 복사해 두세요.

## 버퍼 확장과 용량

쓰기 객체는 처음에 `initialSize`바이트를 빌립니다. 쓰다가 버퍼 끝에 도달할 경우 필요한 크기의 두 배에 해당하는 배열을 빌려 데이터를 복사한 뒤 기존 배열을 반환합니다. `initialSize`를 평소 메시지 크기에 맞추면 복사를 피할 수 있습니다.

네트워크 메시지는 작게 유지하세요. 호스트는 8113바이트를 넘는 개별 메시지를 버리며, VM별 큐의 크기는 262144바이트로 제한합니다. 자세한 내용은 [네트워킹](../networking.md)을 참고하세요.

## 파일 저장소

`FileStorage.WriteFile(string, Span<byte>)`도 같은 스팬을 받으므로 저장 파일을 쓸 때도 이 방식으로 쓰기 객체를 사용할 수 있습니다.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

권한과 용량 한도는 [파일 저장소](../file-storage.md)를 참고하세요.

## 관련 문서

[네트워킹](../networking.md)과 [파일 저장소](../file-storage.md)도 참고하세요. [직렬화](../serialization.md)에서는 별도로 동작하는 Inspector 필드 직렬화를 다룹니다.
