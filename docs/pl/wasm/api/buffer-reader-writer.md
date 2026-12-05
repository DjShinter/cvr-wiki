---
title: BufferReader i BufferWriter
description: "WasmScripting.BufferWriter i BufferReader zapisują wartości jako bajty i odczytują je z powrotem, na przykład w wiadomościach sieciowych i plikach zapisu."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Gdy wysyłasz wiadomość sieciową lub tworzysz plik zapisu, potrzebujesz danych w postaci bajtów. `WasmScripting.BufferWriter` to klasa, która pobiera tablicę z puli i zapisuje w buforze bajtów wartości typów niezarządzanych, tablice i ciągi znaków. W razie potrzeby powiększa bufor. `WasmScripting.BufferReader` to `ref struct`, który odczytuje te dane w kolejności zapisu. Oba typy działają w całości wewnątrz modułu i nie wywołują funkcji hosta. `Networking.SendMessage` ma przeciążenie, które przyjmuje bezpośrednio `BufferWriter`. Dawny typ `BufferReaderWriter`, który łączył obie funkcje, został usunięty.

## Publiczne składowe

Poniżej znajdziesz publiczne składowe typów `WasmScripting.BufferWriter` i `WasmScripting.BufferReader`.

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

Gdy przekazujesz zapisane bajty dalej, użyj `writer.Span`. `writer.Buffer` i `writer.Length` odnoszą się do całej tablicy z puli. `Buffer` jest zwykle dłuższy niż zapisane dane.

## Format binarny

Przy odczycie zastosuj dokładnie te same typy i tę samą kolejność co przy zapisie. Oba typy korzystają z poniższego układu danych.

| Zapisywana wartość | Bajty |
| --- | --- |
| `T` (typ niezarządzany) | `sizeof(T)` surowych bajtów w kolejności bajtów hosta (little-endian w WASM) |
| `T?` | Flaga obecności wartości typu `bool`, a jeśli wartość istnieje, także `T` |
| `ReadOnlySpan<T>` | Liczba bajtów typu `int`, a po niej surowe bajty |
| `T[]?` | Flaga obecności wartości typu `bool`, a po niej dane w formacie zakresu elementów |
| `string?` | Flaga obecności wartości typu `bool`, liczba bajtów typu `int` i zakodowane bajty (domyślnie UTF-8) |
| `string[]?` | Flaga obecności wartości typu `bool`, liczba elementów typu `int`, a następnie każdy ciąg znaków |
| `WriteRaw` | Same bajty, bez prefiksu |

Zapis tablicy zawiera flagę obecności wartości. W zapisie zakresu elementów tej flagi brakuje. Jeśli zapiszesz `ReadOnlySpan<T>`, odczytaj go jako `ReadOnlySpan<T>`. Odczyt jako `T[]` używa innego układu bajtów.

Próba odczytu poza końcem danych zgłasza wyjątek `IndexOutOfRangeException` z bieżącą pozycją i liczbą pozostałych bajtów.

## Zapisywanie i wysyłanie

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

`SendMessage(BufferWriter, ...)` przekazuje `writer.Span`, a host kopiuje bajty z pamięci gościa w trakcie wywołania. Możesz więc od razu zwolnić bufor zapisu. `Dispose` zwraca tablicę do `ArrayPool<byte>.Shared`. Po tym wywołaniu przestań korzystać z obiektu zapisującego.

## Odczyt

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

`BufferReader` to `ref struct`, więc nie możesz przechowywać go w polu, poddać boxingowi ani używać po wznowieniu wykonania po `await` lub `yield`. Utwórz go w funkcji obsługi zdarzenia i zakończ odczyt w tej samej funkcji. Jeśli dane przydadzą ci się później, skopiuj odczytane wartości do zwykłych pól.

## Powiększanie bufora i jego pojemność

Na początku obiekt zapisujący pobiera z puli tablicę o rozmiarze `initialSize` bajtów. Gdy zapis sięgnąłby końca bufora, pobiera tablicę dwukrotnie większą od potrzebnego rozmiaru, kopiuje do niej dotychczasową zawartość i oddaje starą tablicę do puli. Ustaw `initialSize` na rozmiar typowej wiadomości, żeby uniknąć kopiowania.

Wysyłaj małe wiadomości. Host odrzuca każdą wiadomość powyżej 8113 bajtów i ogranicza kolejkę każdej maszyny wirtualnej do 262144 bajtów. Zobacz [Komunikacja sieciowa](../networking.md).

## Przechowywanie plików

`FileStorage.WriteFile(string, Span<byte>)` przyjmuje ten sam zakres bajtów, więc obiektu zapisującego możesz w ten sam sposób użyć do zapisu danych w pliku.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Uprawnienia i limity opisano na stronie [Przechowywanie plików](../file-storage.md).

## Zobacz też

Zobacz [Komunikacja sieciowa](../networking.md) i [Przechowywanie plików](../file-storage.md). Strona [Serializacja](../serialization.md) opisuje osobny mechanizm serializacji pól widocznych w panelu Inspector.
