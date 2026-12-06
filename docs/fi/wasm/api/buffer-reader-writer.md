---
title: BufferReader ja BufferWriter
description: "WasmScripting.BufferWriter kirjoittaa arvot tavuiksi verkkoviestejä ja tiedostotallennusta varten, ja BufferReader lukee arvot tavuista."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Verkkoviestien ja tallennustiedostojen sisältö käsitellään tavuina. `WasmScripting.BufferWriter`-luokka lainaa taulukkovarannosta taulukon tavupuskuriksi ja kirjoittaa siihen hallitsemattomien tyyppien arvot, taulukot ja merkkijonot. Puskuri kasvaa tarvittaessa. `WasmScripting.BufferReader` on `ref struct`, joka lukee tiedot samassa järjestyksessä kuin ne kirjoitettiin. Molemmat toimivat kokonaan skriptin moduulissa ilman isäntäkutsuja, ja `Networking.SendMessage`-metodin yksi ylikuormitus hyväksyy suoraan `BufferWriter`-objektin. Aiempi lukemisen ja kirjoittamisen yhdistänyt `BufferReaderWriter`-tyyppi on poistettu.

## Julkiset jäsenet [#shape]

Alla on tyyppien `WasmScripting.BufferWriter` ja `WasmScripting.BufferReader` julkinen rajapinta.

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

Välitä tavut `writer.Span`-ominaisuuden kautta, sillä se kattaa vain kirjoitetut tavut. `writer.Buffer` viittaa koko taulukkoon ja `writer.Length` kertoo sen kapasiteetin. Taulukkovarannosta lainatussa `Buffer`-taulukossa on yleensä enemmän tilaa kuin kirjoitettu tieto vie.

## Tavumuoto [#wire-format]

Alla olevat tavurakenteet ovat samat sekä luettaessa että kirjoitettaessa, joten käytä lähetys- ja vastaanottokoodissa täsmälleen samoja tyyppejä samassa järjestyksessä.

| Kirjoitettava arvo | Tavut |
| --- | --- |
| `T` (hallitsematon tyyppi) | `sizeof(T)` tavua sellaisenaan isännän tavujärjestyksessä (WASMissa vähiten merkitsevä tavu ensin) |
| `T?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraavana on `T` |
| `ReadOnlySpan<T>` | Tavumäärä tyyppinä `int`, sitten tavut sellaisinaan |
| `T[]?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraavana on sama tavurakenne kuin span-näkymällä |
| `string?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraavana ovat tavumäärä tyyppinä `int` ja koodatut tavut (oletuksena UTF-8) |
| `string[]?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraavana ovat alkioiden määrä tyyppinä `int` ja merkkijonot yksitellen |
| `WriteRaw` | Pelkät tavut ilman etuliitettä |

Taulukon ja span-näkymän tavumuodot eivät ole keskenään yhteensopivia, sillä vain taulukon tavumuoto alkaa lipulla, joka kertoo, onko arvo annettu. Jos arvo on kirjoitettu tyyppinä `ReadOnlySpan<T>`, käytä lukiessa samaa tyyppiä `ReadOnlySpan<T>`. Tyyppi `T[]` tulkitsisi tavut väärin.

Jos lukukutsu ulottuu puskurin lopun yli, lukija aiheuttaa `IndexOutOfRangeException`-poikkeuksen, joka ilmoittaa lukukohdan ja jäljellä olevan tavumäärän.

## Kirjoittaminen ja lähettäminen [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` välittää `writer.Span`-näkymän, josta isäntä kopioi tavut vierasmoduulin muistista jo kutsun aikana. Kirjoittajan voi siksi vapauttaa heti kutsun jälkeen. Kun `Dispose` palauttaa taulukon `ArrayPool<byte>.Shared`-varantoon, kirjoittajaa ei enää saa käyttää.

## Lukeminen [#reading]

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

Koska `BufferReader` on `ref struct`, sitä ei voi tallentaa kenttään eikä pakata objektiksi, eikä se voi säilyä käytössä `await`- tai `yield`-kohdan yli. Luo lukija tapahtumankäsittelijässä ja lue tiedot loppuun samassa käsittelijässä. Kopioi luetut arvot tavallisiin kenttiin, jos niitä tarvitaan myöhemmin.

## Puskurin kapasiteetti ja kasvattaminen [#growth-and-capacity]

Kirjoittaja lainaa aluksi `initialSize` tavua. Jos kirjoitus ulottuisi puskurin loppuun asti, kirjoittaja lainaa taulukon, joka on kaksi kertaa tarvittavan tilan kokoinen, kopioi siihen aiemman sisällön ja palauttaa vanhan taulukon varantoon. Aseta `initialSize`-arvoksi viestin tyypillinen koko, jotta tietoja ei tarvitse kopioida.

Pidä verkkoviestit pieninä, sillä isäntä hylkää jokaisen yli 8 113 tavun viestin ja rajoittaa kunkin virtuaalikoneen viestijonon 262 144 tavuun. Rajat on kuvattu sivulla [Verkkoliikenne](../networking.md).

## Tiedostotallennus [#file-storage]

Samaa kirjoittajaa voi käyttää myös tallennustiedostojen kirjoittamiseen, sillä `FileStorage.WriteFile(string, Span<byte>)` hyväksyy saman span-näkymän kuin verkkoviestin lähetys.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Tiedostotallennuksen käyttöoikeudet ja tallennuskiintiöt on kuvattu sivulla [Tiedostotallennustila](../file-storage.md).

## Aiheesta lisää [#related]

Lisätietoa tavupuskurien käyttökohteista on sivuilla [Verkkoliikenne](../networking.md) ja [Tiedostotallennustila](../file-storage.md). [Serialisointi](../serialization.md) käsittelee Inspector-kenttien erillistä serialisointijärjestelmää.
