---
title: BufferReader ja BufferWriter
description: "BufferWriter ja BufferReader pakkaavat arvot tavuiksi verkkoviestejä ja tallennustiedostoja varten ja lukevat ne takaisin: tarkka tavumuoto ja virheet."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "43a646d50921"
---

Verkkoviestien lähettämiseen ja tiedostojen tallentamiseen tarvitaan tiedot tavuina. `WasmScripting.BufferWriter` pakkaa luvut, vektorit, taulukot ja merkkijonot kasvavaan tavupuskuriin, josta `WasmScripting.BufferReader` lukee ne takaisin samassa järjestyksessä. Molemmat toimivat skriptin sisällä ilman kutsuja peliin, joten ne ovat käytettävissä maailman, propin ja avatarin skripteissä. Metodilla `Networking.SendMessage` on ylikuormitus, joka hyväksyy suoraan `BufferWriter`-objektin.

## Julkiset jäsenet [#members]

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

Tyypin `T` on oltava hallitsematon tyyppi, esimerkiksi luku, `bool`, `char`, luettelotyyppi tai yksinkertainen tietuerakenne kuten `Vector3`, `Quaternion` ja `Color`. Objektiviitteitä, kuten `Player` tai `GameObject`, ei voi kirjoittaa puskuriin, eikä niillä olisi merkitystä toisella peliasiakkaalla. Kirjoita niiden sijaan objektin tunnistamiseen soveltuva arvo, esimerkiksi `Player.GetNetworkId()`-metodin palauttama tunniste.

Välitä tavut aina ominaisuuden `writer.Span` kautta. Älä käytä ominaisuuksia `writer.Buffer` tai `writer.Length`, sillä puskuri on lainattu yhteisestä taulukkovarannosta ja siihen mahtuu yleensä enemmän tavuja kuin siihen on kirjoitettu.

## Tavumuoto [#byte-layout]

Lähetys- ja vastaanottokoodissa on käytettävä samoja tyyppejä samassa järjestyksessä, sillä tavut eivät sisällä tietoa arvojen tyypeistä.

| Kirjoitettu arvo | Tavut |
| --- | --- |
| `T` (hallitsematon tyyppi) | `sizeof(T)` tavua, vähiten merkitsevä tavu ensin. `bool` vie yhden tavun |
| `T?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraavana on `T` |
| `ReadOnlySpan<T>` | Tavumäärä tyyppinä `int`, sitten tavut |
| `T[]?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraa span-näkymän tavurakenne |
| `string?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraavat tavumäärä tyyppinä `int` ja koodatut tavut (oletuksena UTF-8, ellei muuta koodausta anneta) |
| `string[]?` | `bool`-lippu kertoo, onko arvo annettu. Jos on, seuraavat alkioiden määrä tyyppinä `int` ja kukin alkio `string?`-tyypin tavumuodossa |
| `WriteRaw` | Pelkät tavut ilman lippua tai pituutta |

Taulukon ja span-näkymän tavumuodot eroavat toisistaan, sillä vain taulukossa on lippu, joka kertoo, onko arvo annettu. Jos kirjoitat arvon tyyppinä `ReadOnlySpan<T>`, lue se takaisin tyyppinä `ReadOnlySpan<T>`. Tyyppi `T[]` tulkitsisi tavut väärin.

Puskurin lopun yli lukeminen aiheuttaa poikkeuksen `IndexOutOfRangeException`, johon liittyy ilmoitus `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (lukuarvot riippuvat tilanteesta). Toisen peliasiakkaan viesti voi olla odotettua lyhyempi esimerkiksi tavumuodon muuttamisen jälkeen. Tarkista siis `Remaining` ennen lukemista tai sijoita lukukutsut `try`-lohkoon ja sieppaa `Exception` (virheenkorjausbuildissa `catch (IndexOutOfRangeException)` ei koskaan sieppaa poikkeusta, katso [Siepattavat virheet](index.md#errors-you-can-catch)).

## Lähettäminen ja vastaanottaminen [#sending-and-receiving]

Seuraava maailmoissa, propeissa ja avatareissa toimiva skripti lähettää viestitunnisteella varustetun tilaviestin, jonka se lukee muilla peliasiakkailla takaisin arvoiksi.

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

`SendMessage(BufferWriter, ...)` lähettää ominaisuuden `writer.Span` sisältämät tavut, jotka peli kopioi jo kutsun aikana. Kirjoittajan voi siis vapauttaa heti kutsun jälkeen. `Dispose` palauttaa taulukon yhteiseen varantoon ja poistaa kirjoittajan viitteen taulukkoon. Älä käytä kirjoittajaa enää sen jälkeen.

Koska `BufferReader` on `ref struct`, sitä ei voi tallentaa kenttään eikä pakata objektiksi, eikä se voi säilyä käytössä `await`-kohdan yli. Luo lukija tapahtumankäsittelijässä, lue arvot loppuun samassa käsittelijässä ja kopioi tarvittavat arvot tavallisiin kenttiin. Myös viestin span-näkymä on kelvollinen vain käsittelijän suorituksen ajan.

## Puskurin kasvattaminen, kirjoituskohdan siirtäminen ja tilan varaaminen [#growing-rewinding-and-reserving]

Kirjoittaja lainaa aluksi vähintään `initialSize` tavun kokoisen taulukon. Jos kirjoitus ulottuisi puskurin loppuun asti, kirjoittaja lainaa taulukon, joka on kaksi kertaa tarvittavan tilan kokoinen, kopioi siihen vanhan sisällön ja palauttaa vanhan taulukon varantoon. Aseta siis `initialSize`-arvoksi viestin tyypillinen koko, jotta kopiointeja ei tarvita.

Ominaisuuden `Position` asettaminen siirtää seuraavan kirjoituksen kohtaa. Koska `Span` päättyy aina kohtaan `Position`, kirjoituskohdan siirtäminen taaksepäin lyhentää lähetettävää tietoa. `Advance(int byteCount)` ohittaa tavut tyhjentämättä niitä. Varannosta lainatussa taulukossa voi olla vanhaa tietoa, joten täytä ohitetut tavut itse esimerkiksi kirjoittamalla niihin pituus, kun se on tiedossa.

Pidä verkkoviestit pieninä. Peli hylkää virhettä ilmoittamatta kaikki yli 8 113 tavun viestit sekä viestit, joiden lisääminen ylittäisi lähetysjonon 262 144 tavun rajan (katso [Verkkoliikenne](../networking.md)).

## Tiedostotallennus [#saving-files]

`FileStorage.WriteFile(string, Span<byte>)` hyväksyy saman span-näkymän, joten kirjoittaja soveltuu myös maailman tallennustiedostojen kirjoittamiseen.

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

Kirjoita ensimmäiseksi versionumero kuten esimerkissä, jotta maailman myöhempi versio pystyy lukemaan vanhoja tallennuksia. Pelaajan on ensin annettava tiedostotallennuksen käyttöoikeus. Pelin nykyisessä buildissa ensimmäinen uudella tiedostonimellä tehty `WriteFile`-kutsu edellyttää myös käyttöoikeutta `FileStorageReadRawFiles`. Käyttöoikeudet ja tallennuskiintiöt on kuvattu sivulla [Tiedostotallennustila](../file-storage.md).

## Aiheesta lisää [#related]

Katso [Verkkoliikenne](../networking.md) ja [Tiedostotallennustila](../file-storage.md). [Serialisointi](../serialization.md) käsittelee Inspector-kenttien erillistä serialisointijärjestelmää.
