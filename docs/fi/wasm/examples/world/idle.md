---
title: Joutopeli
description: Maailmaan sijoitettavassa joutopelissä resursseja kertyy pelaajan poissa ollessa, ja pelin tila tallentuu FileStorage-rajapinnan kautta.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Tässä joutopelissä resursseja kertyy sekunnissa arvon `perSecond` verran silloinkin, kun pelaaja on poissa maailmasta. Pelaajan palatessa skripti laskee poissaolon aikana kertyneen määrän millisekunteina tallennetun Unix-aikaleiman perusteella.

Skripti pakkaa tilan tiiviiseen binäärimuotoon luokalla `BufferWriter` ja purkaa sen luokalla `BufferReader`. Tiedoston tallentamiseen käytettävä `FileStorage` edellyttää maailman käyttöoikeutta `FileStorageApiAllowed` ja pelin nykyisessä buildissa lisäksi oikeutta `FileStorageReadRawFiles`. Skripti toimii vain maailmoissa, koska `FileStorage` ja `WorldPermissions` ovat vain maailmojen käytettävissä.

## Skenen määritys [#scene-setup]

Luo maailmaan Canvas ja lisää siihen kaksi TMP-tekstielementtiä, `resourceLabel` ja `statusLabel`, sekä painikkeet **Tallenna**, **Lataa** ja **Nollaa**. Kytke painikkeet samassa järjestyksessä attribuutilla `[ExternallyVisible]` merkittyihin metodeihin `OnSaveClicked`, `OnLoadClicked` ja `OnResetClicked`.

Lisää maailman juuriobjektiin `Idle`-komponentti ja kytke sen TMP-kentät. Määritä kentässä `perSecond`, paljonko resursseja kertyy sekunnissa, ja anna kentässä `saveFileName` tiedostopolku, joka pysyy samana pelikerrasta toiseen. Oletuspolku on `idle-save.bin`.

## Tallennusmuoto [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Yksi tallennus vie 17 tavua. Vierasmoduuli pakkaa tiedot itse, joten tallentamiseen riittää yksi isäntäkutsu `FileStorage.WriteFile(saveFileName, w.Span)` ja lataamiseen yksi kutsu `FileStorage.ReadFile`.

## Edistyminen poissaolon aikana [#offline-progress]

Tallenna `(resources, lastTickUnixMs)` yhtenä parina, jotta resurssimäärän mukana säilyy tieto sen laskentahetkestä. Ladatessaan tallennuksen skripti käy läpi seuraavat vaiheet.

1. Skripti lukee tallennetun parin `(resources, lastTickUnixMs)`.
2. Skripti laskee poissaolon keston sekunteina lausekkeella `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Skripti lisää poissaolon aikana kertyneet resurssit lausekkeella `resources += offlineSeconds * perSecond`.
4. Skripti päivittää kertymän aikaleiman sijoituksella `lastTickUnixMs = now`.

Kun poissaolon kertymä on lisätty, `Update` huolehtii enää reaaliaikaisesta kertymästä pelaajan ollessa paikalla. Jokaisella päivityksellä skripti lisää edellisen päivityksen jälkeen kertyneen määrän.

## Toteutusohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Hae todellinen kellonaika kutsulla `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Moduuli lukee kellon WASI:n kautta, joten UTC-aika on oikein myös hiekkalaatikossa. Pelin `Time.time` ei sovellu tähän, koska se nollautuu skenen latautuessa eikä etene pelaajan poissa ollessa.

Tallenna vain yksittäisten tapahtumien yhteydessä, esimerkiksi kun pelaaja painaa painiketta, hankkii päivityksen tai lopettaa pelaamisen. Vältä tallentamista joka ruudulla, sillä `FileStorage.WriteFile` on kiintiön alainen isäntäkutsu, joka kirjoittaa koko tiedoston uudelleen.

Kirjoita tallennuksen ensimmäiseen tavuun tallennusmuodon versio. Sen perusteella vanhat tallennukset voi muuntaa automaattisesti tallennusmuodon muuttuessa, jolloin pelaajan edistyminen säilyy. Käytä JSONin sijaan binäärimuotoa, sillä reflektioon perustuvat serialisoijat edellyttävät reflektiota, joka on moduulissa oletusarvoisesti pois käytöstä. Lisäksi 17 tavun binääritallennuksen käsittely on selvästi kevyempää kuin tekstin jäsentäminen. Säilytä resurssimäärä `double`-arvona tai kokonaislukuna, sillä `float` menettää tarkkuutta, kun arvo ylittää noin 16 miljoonaa.

Varmista ennen jokaista tiedosto-operaatiota metodilla `StorageReady()`, että sekä `FileStorageApiAllowed` että `FileStorageReadRawFiles` on myönnetty. Kun tiedostokutsu tehdään vain oikeuksien ollessa kunnossa, peli toimii myös uudessa maailmassa tai silloin, kun käyttäjä ei myönnä oikeuksia.

Tarkista ennen latausta metodilla `FileExists`, onko tallennustiedosto olemassa. Jos tiedostoa ei vielä ole, kuten ensimmäisellä pelikerralla, aloita peli alkutilasta. Pelin nykyisessä buildissa puuttuvan tiedoston lukeminen metodilla `ReadFile` aiheuttaa poikkeuksen palauttamatta tyhjää `CVRFile`-arvoa. Skripti pyytää käyttöoikeudet, jos jompikumpi puuttuu, sillä nykyinen build edellyttää tiedoston luomiseen molempia oikeuksia. Yksityiskohdat kuvataan sivulla [Tiedostotallennus](../../file-storage.md#differences-in-the-current-game-build).

## Tarkistin [#validator]

Liitä tiedosto `Idle.cs` [tarkistimeen](../../validator.mdx) ja valitse tarkistuskontekstiksi **World**. Jos kontekstiksi valitaan **Avatar** tai **Prop**, tarkistin ilmoittaa, että `FileStorage` ja `WorldPermissions` on sidottu vain maailmoille.

## Laajennusideoita [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Useita resurssityyppejä | Tallenna tyyppien määrä yhteen tavuun ja kirjoita sen perään yksi `(tag, value)`-pari kutakin tyyppiä kohti. |
| Resursseja myös napsautuksista | Yhdistä [napsautuspeliin](clicker.md). `OnClicked` lisää kerralla tietyn määrän, ja `Update` jatkaa tasaista kertymää. |
| Päivityksiä, jotka kasvattavat arvoa `perSecond` kertoimella | Tallenna ostetut tasot `int[]`-taulukkoon ja laske kertymä uudelleen latauksen yhteydessä. |
| Tulostaulu | Lähetä `resources` silloin tällöin kaikille metodilla `Networking.SendMessage`. Hae kunkin rivin käyttäjänimi lähettäjän metodilla `GetUsername()`. |

## Koko lähdekoodi [#full-source]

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

## Aiheesta lisää [#related]

Tallennusrajapinta kuvataan sivulla [Tiedostotallennus](../../file-storage.md) ja käyttöoikeuspyynnön käsittely sivulla [Maailman käyttöoikeudet](../../world-permissions.md). Tietojen pakkaamista binäärimuotoon käsitellään sivulla [BufferReader ja BufferWriter](../../api/buffer-reader-writer.md).
