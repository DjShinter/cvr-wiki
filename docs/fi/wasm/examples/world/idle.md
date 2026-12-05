---
title: Joutopeli
description: Maailmaan sijoitettava joutopeli kerryttää resursseja pelaajan poissa ollessa ja tallentaa tilansa FileStorage-rajapinnalla.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Tässä joutopelissä resursseja kertyy `perSecond` verran sekunnissa myös silloin, kun pelaaja on poissa maailmasta. Kun pelaaja palaa, skripti laskee poissaolon aikana kertyneet resurssit tallennetusta Unix-aikaleimasta, jonka yksikkö on millisekunti. Skripti kirjoittaa ja lukee tiiviin binääritallennuksen luokilla `BufferWriter` ja `BufferReader` ja käyttää tiedostoon rajapintaa `FileStorage`. Se tarvitsee maailman käyttöoikeuden `FileStorageApiAllowed` ja pelin nykyisessä koontiversiossa lisäksi oikeuden `FileStorageReadRawFiles`. Skripti toimii vain maailmassa, sillä `FileStorage` ja `WorldPermissions` on sidottu vain maailmoille.

## Skenen asetukset

Tarvitset maailmaan Canvas-objektin, jossa on `resourceLabel` (TMP), `statusLabel` (TMP) sekä kolme painiketta (Save, Load ja Reset). Kytke painikkeet vastaaviin `[ExternallyVisible]`-metodeihin `OnSaveClicked`, `OnLoadClicked` ja `OnResetClicked`.

Lisää `Idle`-komponentti maailman juuriobjektiin ja kytke TMP-kentät. Aseta kenttään `perSecond` haluamasi kertymä sekunnissa ja anna kentälle `saveFileName` pysyvä tiedostopolku. Oletus on `idle-save.bin`.

## Tallennusmuoto

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Tallennus vie 17 tavua. Vierasmoduuli käsittelee tavumuodon itse, joten tallennus tekee vain yhden isäntäkutsun `FileStorage.WriteFile(saveFileName, w.Span)` ja lataus yhden kutsun `FileStorage.ReadFile`.

## Edistyminen poissaolon aikana

Tallenna `(resources, lastTickUnixMs)` yhdessä, jotta tiedät, miltä hetkeltä resurssimäärä on. Skripti etenee latauksessa näin.

1. Lue tallennettu `(resources, lastTickUnixMs)`.
2. Laske `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Lisää kertymä lausekkeella `resources += offlineSeconds * perSecond`.
4. Aseta `lastTickUnixMs = now`.

Tämän jälkeen `Update` kerryttää resursseja reaaliajassa edellisestä päivityksestä lähtien, kun pelaaja on paikalla.

## Vinkit ja tavalliset virheet

Lue todellinen kellonaika kutsulla `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Moduuli lukee kellon WASI:n kautta, joten UTC-aika toimii oikein hiekkalaatikossa. `Time.time` nollautuu skenen latautuessa ja pysähtyy pelaajan poissa ollessa.

Tallenna yksittäisten tapahtumien yhteydessä, esimerkiksi kun pelaaja painaa painiketta, hankkii päivityksen tai lopettaa pelaamisen. `FileStorage.WriteFile` on kiintiöity isäntäkutsu, joka kirjoittaa koko tiedoston uudelleen, joten sitä ei pidä tehdä joka ruudulla.

Aloita tallennus versiota kuvaavalla tavulla. Kun muutat tallennusmuotoa, voit muuntaa vanhat tallennukset uuteen muotoon taustalla ja säilyttää pelaajan edistymisen. Käytä binäärimuotoa. Reflektioon perustuvat JSON-serialisoijat tarvitsevat reflektiota, jonka moduuli poistaa oletusarvoisesti käytöstä. 17 tavun binääritallennuksen käsittely on myös paljon kevyempää kuin tekstin jäsentäminen. Säilytä resurssit `double`-arvona tai kokonaislukuna, sillä `float` menettää tarkkuutta noin 16 miljoonan jälkeen.

Kutsu ennen jokaista tiedostokutsua metodia `StorageReady()`, joka tarkistaa sekä oikeuden `FileStorageApiAllowed` että oikeuden `FileStorageReadRawFiles`. Näin peli toimii myös uudessa maailmassa ja silloin, kun käyttäjä kieltäytyy antamasta oikeutta. Tarkista myös, onko tallennusta olemassa. Ensikertalaisella ei ole tallennusta, joten tarkista tiedosto metodilla `FileExists` ja aloita tarvittaessa alusta. Pelin nykyisessä koontiversiossa `ReadFile` aiheuttaa poikkeuksen, jos tiedosto puuttuu. Tyhjää `CVRFile`-arvoa ei palauteta. Skripti pyytää oikeudet, jos kumpi tahansa puuttuu, sillä nykyinen koontiversio tarvitsee molemmat tiedoston luomiseen. Katso [Tiedostotallennustila](../../file-storage.md#differences-in-the-current-game-build).

## Tarkistin

Liitä `Idle.cs` [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Konteksteissa **Avatar** ja **Prop** tarkistin ilmoittaa, että `FileStorage` ja `WorldPermissions` ovat käytettävissä vain maailmoissa.

## Jatkoideoita

| Laajennus | Toteutus |
| --- | --- |
| Useita resurssityyppejä | Tallenna tyyppien määrä yhteen tavuun ja kirjoita sen perään yksi `(tag, value)`-pari kutakin tyyppiä kohti. |
| Resursseja myös napsautuksista | Yhdistä [napsautuspeliin](clicker.md). `OnClicked` lisää kerralla tietyn määrän, ja `Update` jatkaa tasaista kertymää. |
| Päivityksiä, jotka kasvattavat arvoa `perSecond` kertoimella | Tallenna ostetut tasot `int[]`-taulukkoon ja laske kertymä uudelleen latauksen yhteydessä. |
| Tulostaulu | Lähetä `resources` silloin tällöin kaikille metodilla `Networking.SendMessage`. Hae kunkin rivin käyttäjänimi lähettäjän metodilla `GetUsername()`. |

## Koko lähdekoodi

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

    private const byte SAVE_VERSION = 1;

    // The current game build needs both flags before it can create the save file.
    static bool StorageReady() => WorldPermissions.CurrentPermissions.FileStorageApiAllowed
        && WorldPermissions.CurrentPermissions.FileStorageReadRawFiles;

    void Start()
    {
        if (!StorageReady())
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, FileStorageReadRawFiles = true });
                permissionRequested = true;
            }
            SetStatus("waiting for storage permission...");
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Katso myös

[Tiedostotallennustila](../../file-storage.md) kuvaa tallennusrajapinnan ja [Maailman käyttöoikeudet](../../world-permissions.md) käyttöoikeuksien pyytämisen. [BufferReader ja BufferWriter](../../api/buffer-reader-writer.md) kertoo, miten pakkaat tiedot binäärimuotoon.
