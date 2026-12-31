---
title: BufferReader i BufferWriter
description: "BufferWriter i BufferReader zapisują wartości w bajtach i odczytują je w wiadomościach sieciowych i plikach zapisu: dokładny układ bajtów i błędy."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "43a646d50921"
---

Wysyłanie wiadomości sieciowych i zapisywanie plików wymaga danych w postaci bajtów. `WasmScripting.BufferWriter` zapisuje liczby, wektory, tablice i ciągi znaków w buforze bajtów o zmiennej pojemności, a `WasmScripting.BufferReader` odczytuje je w tej samej kolejności. Oba typy działają wewnątrz skryptu bez wywoływania funkcji gry, więc są dostępne w skryptach światów, propów i avatarów. Jedno z przeciążeń `Networking.SendMessage` przyjmuje bezpośrednio `BufferWriter`.

## Składowe [#members]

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

Parametr `T` musi być typem niezarządzanym. Może to być typ liczbowy, `bool`, `char`, typ wyliczeniowy lub prosta struktura, taka jak `Vector3`, `Quaternion` i `Color`. Referencji do obiektów takich jak `Player` lub `GameObject` nie można zapisywać, a na innym kliencie i tak nie wskazywałyby właściwego obiektu. Zapisz wartość identyfikującą obiekt, na przykład `Player.GetNetworkId()`.

Do przekazywania bajtów używaj wyłącznie `writer.Span`. Nie używaj `writer.Buffer` ani `writer.Length`, ponieważ bufor pochodzi ze wspólnej puli i zazwyczaj jest dłuższy od zapisanych danych.

## Układ bajtów [#byte-layout]

Kod wysyłający i odczytujący dane musi korzystać z tych samych typów w tej samej kolejności, ponieważ same bajty nie zawierają informacji o typach.

| Zapisywana wartość | Bajty |
| --- | --- |
| `T` (typ niezarządzany) | `sizeof(T)` bajtów w kolejności little-endian. Wartość typu `bool` zajmuje 1 bajt |
| `T?` | Flaga obecności wartości typu `bool`, a następnie `T`, jeśli wartość jest obecna |
| `ReadOnlySpan<T>` | Liczba bajtów zapisana jako `int`, a następnie same bajty |
| `T[]?` | Flaga obecności wartości typu `bool`, a następnie zapis w formacie zakresu elementów |
| `string?` | Flaga obecności wartości typu `bool`, liczba bajtów zapisana jako `int`, a następnie zakodowane bajty (w UTF-8, chyba że przekazano inne kodowanie) |
| `string[]?` | Flaga obecności wartości typu `bool`, liczba elementów zapisana jako `int`, a następnie każdy element w formacie `string?` |
| `WriteRaw` | Same bajty, bez flagi i długości |

Zakresów elementów i tablic nie można stosować zamiennie, ponieważ tylko format tablicy zawiera flagę obecności wartości. Dane zapisane jako `ReadOnlySpan<T>` odczytaj jako `ReadOnlySpan<T>`, a nie jako `T[]`.

Próba odczytu poza końcem danych zgłasza wyjątek `IndexOutOfRangeException` z komunikatem `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (z wartościami odpowiadającymi danym). Wiadomość od innego klienta może być krótsza, niż zakłada kod, na przykład po zmianie formatu. Sprawdź więc `Remaining` przed odczytem lub umieść operacje odczytu w bloku `try` i przechwyć `Exception` (w buildzie debugowania `catch (IndexOutOfRangeException)` nigdy nie przechwytuje tego wyjątku, zobacz [Wyjątki możliwe do przechwycenia](index.md#errors-you-can-catch)).

## Wysyłanie i odbieranie [#sending-and-receiving]

Poniższy skrypt działa w światach, propach i avatarach. Wysyła wiadomość o stanie ze znacznikiem i odczytuje ją na pozostałych klientach:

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

`SendMessage(BufferWriter, ...)` wysyła `writer.Span`, a gra kopiuje bajty w trakcie wywołania, więc zaraz po nim można zwolnić obiekt zapisujący. Metoda `Dispose` oddaje tablicę do wspólnej puli i usuwa referencję do niej z obiektu zapisującego. Po jej wywołaniu nie korzystaj już z tego obiektu.

`BufferReader` jest strukturą typu `ref struct`, więc nie można przechowywać go w polu, poddawać boxingowi ani zachować do wznowienia wykonania po `await`. Utwórz go w funkcji obsługi zdarzenia, zakończ w niej odczyt i skopiuj potrzebne dane do zwykłych pól. Sam zakres bajtów wiadomości również jest ważny tylko podczas wykonywania tej funkcji.

## Powiększanie bufora, cofanie pozycji i rezerwowanie miejsca [#growing-rewinding-and-reserving]

Obiekt zapisujący otrzymuje na początek tablicę o rozmiarze co najmniej `initialSize` bajtów. Gdy kolejny zapis sięgnąłby końca bufora, obiekt pobiera z puli tablicę dwukrotnie większą od wymaganej, kopiuje do niej dotychczasową zawartość i zwraca poprzednią tablicę do puli. Ustawienie `initialSize` na rozmiar typowej wiadomości pozwala uniknąć tego kopiowania.

Ustawienie `Position` zmienia miejsce następnego zapisu, a `Span` zawsze kończy się na `Position`, więc cofnięcie pozycji skraca wysyłane dane. Metoda `Advance(int byteCount)` pomija bajty bez ich zerowania. Tablica pobrana z puli może zawierać stare dane, dlatego uzupełnij pominięte bajty, na przykład wpisując w tym miejscu długość po jej ustaleniu.

Wysyłaj krótkie wiadomości. Gra bez zgłaszania błędu odrzuca każdą pojedynczą wiadomość przekraczającą 8113 bajtów oraz każdą wiadomość, która zwiększyłaby rozmiar kolejki wysyłania powyżej 262144 bajtów (zobacz [Komunikacja sieciowa](../networking.md)).

## Zapisywanie plików [#saving-files]

Metoda `FileStorage.WriteFile(string, Span<byte>)` przyjmuje ten sam zakres bajtów, więc obiekt zapisujący nadaje się także do tworzenia plików zapisu w świecie:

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

Zapisz najpierw numer wersji, tak jak powyżej, aby późniejsza wersja świata nadal mogła odczytywać starsze zapisy. Gracz musi wcześniej udzielić uprawnienia do przechowywania plików, a w bieżącym buildzie gry pierwsze wywołanie `WriteFile` dla nowej nazwy wymaga również `FileStorageReadRawFiles`. Uprawnienia i limity opisuje strona [Przechowywanie plików](../file-storage.md).

## Powiązane tematy [#related]

Zobacz [Komunikacja sieciowa](../networking.md) i [Przechowywanie plików](../file-storage.md). Strona [Serializacja](../serialization.md) opisuje odrębny mechanizm obsługi pól w panelu Inspector.
