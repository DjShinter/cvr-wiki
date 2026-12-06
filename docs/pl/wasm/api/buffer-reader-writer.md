---
title: BufferReader i BufferWriter
description: "Zapis wartości w postaci bajtów i ich odczyt za pomocą typów WasmScripting.BufferWriter i BufferReader w wiadomościach sieciowych i plikach zapisu."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Do wysłania wiadomości sieciowej lub utworzenia pliku zapisu potrzebne są dane w postaci bajtów. Klasa `WasmScripting.BufferWriter` zapisuje wartości typów niezarządzanych, tablice i ciągi znaków w buforze bajtów. Tablicę bufora pobiera z puli, a w razie potrzeby zwiększa jego pojemność. `WasmScripting.BufferReader` ma postać `ref struct` i odczytuje dane w kolejności zapisu. Oba typy działają w całości wewnątrz modułu WASM, bez wywołań hosta, a jedno z przeciążeń `Networking.SendMessage` przyjmuje bezpośrednio `BufferWriter`. Dawny typ `BufferReaderWriter`, który służył zarówno do odczytu, jak i zapisu, został usunięty.

## Publiczne składowe [#shape]

Poniższe deklaracje obejmują publiczne składowe typów `WasmScripting.BufferWriter` i `WasmScripting.BufferReader`.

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

Do przekazania zapisanych bajtów użyj `writer.Span`. Właściwości `writer.Buffer` i `writer.Length` odnoszą się do całej tablicy z puli, a tablica zwracana przez `Buffer` zazwyczaj mieści więcej bajtów, niż zapisano.

## Format binarny wiadomości [#wire-format]

Zapis i odczyt korzystają z poniższego układu bajtów, dlatego typy i kolejność wartości muszą się zgadzać po obu stronach.

| Zapisywana wartość | Bajty |
| --- | --- |
| `T` (typ niezarządzany) | `sizeof(T)` bajtów bez dodatkowego kodowania, w kolejności bajtów hosta (little-endian w WASM) |
| `T?` | Flaga obecności wartości typu `bool`, po której następuje `T`, jeśli wartość jest obecna |
| `ReadOnlySpan<T>` | Liczba bajtów zapisana jako `int`, a następnie same bajty |
| `T[]?` | Flaga obecności wartości typu `bool`, po której następuje zapis w formacie zakresu elementów |
| `string?` | Flaga obecności wartości typu `bool`, liczba bajtów zapisana jako `int`, a następnie treść zakodowana domyślnie w UTF-8 |
| `string[]?` | Flaga obecności wartości typu `bool`, liczba elementów zapisana jako `int`, a następnie zapis kolejnych ciągów znaków |
| `WriteRaw` | Bajty bez prefiksu |

Zapis tablicy zawiera flagę obecności wartości, której nie ma w formacie zakresu elementów. Dane zapisane jako `ReadOnlySpan<T>` odczytaj więc jako `ReadOnlySpan<T>`, ponieważ odczyt w postaci `T[]` zakłada inny układ bajtów.

Przy próbie odczytu poza końcem danych metoda zgłasza wyjątek `IndexOutOfRangeException`, podając bieżącą pozycję i liczbę bajtów pozostałych do odczytu.

## Zapis i wysyłanie [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` przekazuje `writer.Span`, a ponieważ host kopiuje bajty z pamięci modułu WASM jeszcze w trakcie wywołania, obiekt zapisujący można zwolnić zaraz po jego zakończeniu. Po wywołaniu `Dispose` nie wolno już korzystać z tego obiektu, ponieważ tablica wraca do `ArrayPool<byte>.Shared`.

## Odczyt [#reading]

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

Ponieważ `BufferReader` jest strukturą typu `ref struct`, nie można przechowywać go w polu, poddawać boxingowi ani zachować do chwili wznowienia wykonania po `await` lub `yield`. Utwórz go w funkcji obsługi zdarzenia i w niej zakończ odczyt. Jeśli dane będą potrzebne później, skopiuj odczytane wartości do zwykłych pól.

## Pojemność i powiększanie bufora [#growth-and-capacity]

Obiekt zapisujący pobiera na początek z puli tablicę o rozmiarze `initialSize` bajtów. Jeśli kolejny zapis sięgnąłby końca bufora, obiekt pobiera z puli tablicę o pojemności równej dwukrotności wymaganego rozmiaru, kopiuje do niej dotychczasową zawartość i zwraca poprzednią tablicę do puli. Aby uniknąć kopiowania, ustaw `initialSize` na rozmiar typowej wiadomości.

Wysyłaj krótkie wiadomości, ponieważ host odrzuca każdą wiadomość przekraczającą 8113 bajtów, a kolejka każdej maszyny wirtualnej mieści najwyżej 262144 bajty. Szczegóły opisuje strona [Komunikacja sieciowa](../networking.md).

## Przechowywanie plików [#file-storage]

`FileStorage.WriteFile(string, Span<byte>)` przyjmuje ten sam zakres bajtów, więc dane z bufora można w ten sam sposób zapisać w pliku.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Informacje o uprawnieniach i limitach zawiera strona [Przechowywanie plików](../file-storage.md).

## Powiązane tematy [#related]

Informacje o zastosowaniach bufora uzupełniają strony [Komunikacja sieciowa](../networking.md) i [Przechowywanie plików](../file-storage.md). Strona [Serializacja](../serialization.md) opisuje odrębny mechanizm serializacji pól widocznych w panelu Inspector.
