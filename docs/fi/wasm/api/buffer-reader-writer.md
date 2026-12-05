---
title: BufferReader ja BufferWriter
description: "WasmScripting.BufferWriter pakkaa arvot tavuiksi ja BufferReader lukee ne takaisin. Käytä niitä verkkoviesteissä ja tiedostotallennustilan datan käsittelyssä."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Kun lähetät verkkoviestin tai kirjoitat tallennustiedoston, tarvitset datan tavuina. `WasmScripting.BufferWriter` on luokka, joka pakkaa hallitsemattomat arvot, taulukot ja merkkijonot tarvittaessa kasvavaan, taulukkovarannosta lainattuun tavupuskuriin. `WasmScripting.BufferReader` on `ref struct`, joka lukee arvot takaisin samassa järjestyksessä. Molemmat toimivat kokonaan moduulisi sisällä ilman isäntäkutsuja, ja `Networking.SendMessage`-metodilla on ylikuormitus, joka ottaa suoraan `BufferWriter`-olion. Vanha yhdistelmätyyppi `BufferReaderWriter` on poistettu.

## Julkiset jäsenet

Tässä ovat tyyppien `WasmScripting.BufferWriter` ja `WasmScripting.BufferReader` julkiset jäsenet.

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

Kun välität tavut eteenpäin, käytä `writer.Span`-ominaisuutta. `writer.Buffer` ja `writer.Length` koskevat koko taulukkoa. Taulukkovarannosta lainattu `Buffer` on yleensä kirjoittamaasi dataa suurempi.

## Tavumuoto

Lukija ja kirjoittaja käyttävät alla kuvattuja tavurakenteita. Käytä lähetys- ja vastaanottokoodissa täsmälleen samoja tyyppejä samassa järjestyksessä.

| Kirjoitettava arvo | Tavut |
| --- | --- |
| `T` (hallitsematon tyyppi) | `sizeof(T)` tavua sellaisenaan isännän tavujärjestyksessä (WASMissa vähiten merkitsevä tavu ensin) |
| `T?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraavana on `T` |
| `ReadOnlySpan<T>` | Tavumäärä tyyppinä `int`, sitten tavut sellaisinaan |
| `T[]?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraavana on sama tavurakenne kuin span-näkymällä |
| `string?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraavana ovat tavumäärä tyyppinä `int` ja koodatut tavut (oletuksena UTF-8) |
| `string[]?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraavana ovat alkioiden määrä tyyppinä `int` ja merkkijonot yksitellen |
| `WriteRaw` | Pelkät tavut ilman etuliitettä |

Taulukon alussa on lippu, joka kertoo, onko arvo annettu. Span-näkymässä tätä lippua ei ole. Jos kirjoitat arvon tyyppinä `ReadOnlySpan<T>`, lue se takaisin tyyppinä `ReadOnlySpan<T>`. Lukeminen tyyppinä `T[]` tulkitsee tavut väärin.

Jos yrität lukea puskurin lopun yli, saat `IndexOutOfRangeException`-poikkeuksen, joka kertoo lukukohdan ja jäljellä olevien tavujen määrän.

## Kirjoittaminen ja lähettäminen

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

`SendMessage(BufferWriter, ...)` välittää `writer.Span`-näkymän. Isäntä kopioi tavut vierasmoduulin muistista kutsun aikana, joten voit vapauttaa kirjoittajan heti kutsun jälkeen. `Dispose` palauttaa taulukon `ArrayPool<byte>.Shared`-varantoon. Lopeta kirjoittajan käyttö siihen.

## Lukeminen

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

Koska `BufferReader` on `ref struct`, sitä ei voi tallentaa kenttään, pakata objektiksi eikä pitää käytössä `await`- tai `yield`-kohdan yli. Luo lukija käsittelijän sisällä ja lue data loppuun siellä. Jos tarvitset dataa myöhemmin, kopioi luetut arvot tavallisiin kenttiin.

## Kasvu ja kapasiteetti

Kirjoittaja lainaa aluksi `initialSize` tavua. Kun kirjoitus ulottuisi puskurin loppuun asti, kirjoittaja lainaa taulukon, jonka koko on kaksinkertainen tarvittavaan tilaan nähden. Se kopioi vanhan sisällön uuteen taulukkoon ja palauttaa vanhan taulukon varantoon. Kun asetat `initialSize`-arvoksi tyypillisen viestisi koon, vältyt kopioinnilta.

Pidä verkkoviestit pieninä. Isäntä hylkää kaikki yli 8113 tavun viestit ja rajoittaa kunkin virtuaalikoneen jonon 262144 tavuun. Katso [Verkkorajapinta](../networking.md).

## Tiedostotallennustila

`FileStorage.WriteFile(string, Span<byte>)` ottaa vastaan saman span-näkymän, joten voit käyttää kirjoittajaa myös tallennustiedostoihin.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Katso käyttöoikeudet ja tilarajat sivulta [Tiedostotallennustila](../file-storage.md).

## Katso myös

Katso [Verkkorajapinta](../networking.md) ja [Tiedostotallennustila](../file-storage.md). [Serialisointi](../serialization.md) käsittelee erillistä järjestelmää Inspector-kenttien serialisointiin.
