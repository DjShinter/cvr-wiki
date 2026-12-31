---
title: BufferReader at BufferWriter
description: "Sa WasmScripting.BufferWriter, pinagsasama-sama ang mga value bilang mga byte para sa mga mensahe sa network at mga naka-save na file, at binabasa naman ang mga ito ng BufferReader. Kasama rito ang eksaktong ayos ng mga byte at mga error na inilalabas."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "e1973bff8162"
---

Kailangang nasa anyong byte ang data para makapagpadala ng mensahe sa network o makapag-save ng file. Pinagsasama-sama ng `WasmScripting.BufferWriter` ang mga numero, vector, array at string sa byte buffer na puwedeng palakihin, at binabasa naman ng `WasmScripting.BufferReader` ang mga ito sa parehong pagkakasunod-sunod. Parehong tumatakbo ang mga ito sa loob ng script nang hindi tumatawag sa laro, kaya gumagana sa mga script ng world, prop at avatar. May overload din ang `Networking.SendMessage` na direktang tumatanggap ng `BufferWriter`.

## Mga member [#members]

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

Kailangang unmanaged na type ang `T`, gaya ng mga numero, `bool`, `char`, enum at mga simpleng struct tulad ng `Vector3`, `Quaternion` at `Color`. Hindi maaaring isulat ang mga reference sa object gaya ng `Player` o `GameObject`, at wala rin silang kahulugan sa ibang client. Isulat ang value na nagpapakilala sa object, gaya ng `Player.GetNetworkId()`.

Sa pagpasa ng mga byte, gamitin lamang ang `writer.Span` at huwag ang `writer.Buffer` o `writer.Length`. Hiniram ang buffer mula sa shared na pool at karaniwang mas mahaba ito kaysa sa data na naisulat.

## Ayos ng mga byte [#byte-layout]

Kailangang pareho ang mga type at ang pagkakasunod-sunod ng mga ito sa code na nagpapadala at nagbabasa dahil walang impormasyon sa mga byte mismo kung ano ang mga type ng data.

| Isinulat na value | Mga byte |
| --- | --- |
| `T` (unmanaged) | `sizeof(T)` na byte, little-endian ang ayos. 1 byte ang `bool` |
| `T?` | `bool` na flag na nagsasaad kung may value, kasunod ang `T` kung may value |
| `ReadOnlySpan<T>` | `int` para sa bilang ng mga byte, kasunod ang mga byte |
| `T[]?` | `bool` na flag na nagsasaad kung may value, kasunod ang ayos ng mga byte para sa span |
| `string?` | `bool` na flag na nagsasaad kung may value, `int` para sa bilang ng mga byte, kasunod ang mga na-encode na byte (UTF-8 maliban kung may ipinasa na ibang encoding) |
| `string[]?` | `bool` na flag na nagsasaad kung may value, `int` para sa bilang ng mga elemento, kasunod ang bawat elemento ayon sa ayos ng `string?` |
| `WriteRaw` | Mga byte lamang, walang flag o haba |

Hindi maaaring magpalitan ang span at array dahil sa array lamang kasama ang flag na nagsasaad kung may value. Kung isinulat ang data bilang `ReadOnlySpan<T>`, basahin ito bilang `ReadOnlySpan<T>` at huwag bilang `T[]`.

Kapag lumampas sa dulo ang pagbasa, naglalabas ng `IndexOutOfRangeException` na may mensaheng `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (ayon sa aktuwal na mga numero). Maaaring mas maikli kaysa sa inaasahan ang mensahe mula sa ibang client, halimbawa, pagkatapos baguhin ang format. Kaya suriin ang `Remaining` bago magbasa, o ilagay ang mga pagbasa sa loob ng `try` at saluhin ang `Exception` (sa debug build, walang tumutugmang exception sa `catch (IndexOutOfRangeException)`, tingnan ang [Mga error na maaaring saluhin](index.md#errors-you-can-catch)).

## Pagpapadala at pagtanggap [#sending-and-receiving]

Ang script na ito, na gumagana sa mga world, prop at avatar, ay nagpapadala ng mensahe ng state na may tag at binabasa ito sa ibang mga client.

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

Ang `SendMessage(BufferWriter, ...)` ay nagpapadala ng `writer.Span`, at kinokopya ng laro ang mga byte habang isinasagawa ang tawag, kaya puwedeng i-dispose agad ang writer pagkatapos nito. Ibinabalik ng `Dispose` ang array sa shared na pool at inaalis ang reference ng writer dito, kaya huwag nang gamitin ang writer pagkatapos.

Ang `BufferReader` ay isang `ref struct`, kaya hindi ito maaaring gawing field, i-box o panatilihing magagamit pagkaraan ng `await`. Gumawa nito sa loob ng handler at tapusin doon ang pagbasa, saka kopyahin ang kinakailangang data sa mga regular na field. Sa loob lamang din ng handler valid ang span ng mensahe mismo.

## Pagpapalaki, pagbalik ng posisyon at pagreserba ng mga byte [#growing-rewinding-and-reserving]

Nagsisimula ang writer sa array na may hindi bababa sa `initialSize` na byte. Kapag aabot sa dulo ang pagsulat, humihiram ito ng array na doble sa kinakailangang laki, kinokopya rito ang dating laman at ibinabalik ang dating array. Kaya nababawasan ang pagkopya kung itatakda ang `initialSize` sa karaniwang laki ng mensahe.

Sa pagtatakda ng `Position`, nagbabago ang posisyon ng susunod na pagsulat. Laging nagtatapos ang `Span` sa `Position`, kaya umiikli ang ipapadalang data kapag iniurong ang posisyon. Nilalaktawan ng `Advance(int byteCount)` ang mga byte nang hindi binubura ang laman ng mga ito. Maaaring magbigay ang pool ng array na may lumang data, kaya sulatan ang mga nilaktawang byte, halimbawa, isulat doon ang haba ng data kapag alam na ito.

Panatilihing maliit ang mga mensahe sa network. Itinatapon ng laro ang anumang mensaheng lampas sa 8113 byte at anumang mensaheng magpapalampas sa 262144 byte sa queue ng pagpapadala, nang walang error (tingnan ang [Networking](../networking.md)).

## Pag-save ng mga file [#saving-files]

Tinatanggap ng `FileStorage.WriteFile(string, Span<byte>)` ang parehong span, kaya magagamit din ang writer para sa mga save file sa isang world.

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

Isulat muna ang numero ng bersiyon, gaya sa itaas, upang mabasa pa rin ng mas bagong bersiyon ng world ang mga lumang save file. Kailangang magbigay muna ng pahintulot ang manlalaro para sa storage ng file bago gumana ang lahat ng ito, at sa kasalukuyang build ng laro, sa unang `WriteFile` na gumagamit ng bagong pangalan, kailangan din ang `FileStorageReadRawFiles`. Tingnan ang [Storage ng File](../file-storage.md) para sa mga pahintulot at quota.

## Mga kaugnay na pahina [#related]

Tingnan ang [Networking](../networking.md) at [Storage ng File](../file-storage.md). Tinatalakay sa [Serialization](../serialization.md) ang mga field sa Inspector, na nasa isang hiwalay na sistema.
