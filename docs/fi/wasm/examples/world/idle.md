---
title: Joutopeli
description: Maailmassa pelattava joutopeli, jossa resursseja kertyy pelaajan poissa ollessa ja pelin tila tallentuu FileStorage-rajapinnalla.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

Joutopelissä resursseja kertyy sekunnissa arvon `perSecond` verran myös silloin, kun pelaaja ei ole maailmassa. Pelaajan palatessa poissaolon aikana kertynyt määrä lasketaan tallennetusta millisekunteina ilmaistusta Unix-aikaleimasta. Skripti pakkaa tilan tiiviiseen binäärimuotoon luokilla `BufferWriter` ja `BufferReader` ja tallentaa sen `FileStorage`-rajapinnalla. Skripti tarvitsee siksi maailman käyttöoikeuden `FileStorageApiAllowed` ja pelin nykyisessä buildissa lisäksi oikeuden `FileStorageReadRawFiles`. Peli toimii vain maailmassa, koska `FileStorage` ja `WorldPermissions` ovat vain maailmojen käytettävissä. Propissa kutsuilla ei ole vaikutusta.

## Skenen asetukset [#scene-setup]

1. Luo maailmakoordinaatistossa toimiva Canvas ja lisää siihen kaksi `TextMeshProUGUI`-tekstikenttää, yksi resurssimäärälle ja toinen tilaviesteille.
2. Lisää kolme painiketta, Save, Load ja Reset, ja kytke niiden On Click () -tapahtumat vastaavasti metodeihin `OnSaveClicked`, `OnLoadClicked` ja `OnResetClicked`.
3. Lisää `Idle`-komponentti maailman GameObject-objektiin, vedä tekstikentät kenttiin `Resource Label` ja `Status Label`, määritä haluttu kertymänopeus kentässä `Per Second` ja pidä `Save File Name` samana (oletusarvo `idle-save.bin`), sillä nimen muuttaminen myöhemmin aloittaa uuden tallennuksen.

## Tallennusmuoto [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Yhden tallennuksen koko on 17 tavua. Skripti pakkaa tiedot itse, joten tallentamiseen tarvitaan vain yksi kutsu `FileStorage.WriteFile(saveFileName, w.Span)` ja lataamiseen yksi `FileStorage.ReadFile`-kutsu.

## Edistyminen poissaolon aikana [#offline-progress]

Tallenna pari `(resources, lastTickUnixMs)` yhdessä, jotta resurssimäärän lisäksi tallentuu tieto siitä, milloin määrä laskettiin. Tallennusta ladatessaan skripti tekee seuraavat vaiheet:

1. Lukee tallennetun parin `(resources, lastTickUnixMs)`.
2. Laskee poissaolon keston sekunteina lausekkeella `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Lisää kertyneet resurssit lausekkeella `resources += offlineSeconds * perSecond`.
4. Päivittää aikaleiman sijoituksella `lastTickUnixMs = now`.

Tämän jälkeen `Update`-silmukka huolehtii enää pelaajan paikalla ollessa kertyvistä resursseista ja lisää niitä reaaliajassa viimeisimmästä päivityksestä lähtien.

## Käytännön ohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Käytä todellisen kellonajan hakemiseen kutsua `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`, joka palauttaa skriptille todellisen UTC-ajan. `Time.time` ei sovellu tähän, sillä se mittaa pelin käynnistyksestä kulunutta aikaa eikä huomioi pelaajan poissaoloa.

Tallenna yksittäisten tapahtumien yhteydessä, kuten painiketta painettaessa tai parannusta hankittaessa. Älä tallenna joka ruudulla. `FileStorage.WriteFile` kirjoittaa koko tiedoston uudelleen, ja tiedosto lasketaan kiintiöön. Skripti ei koskaan saa tapahtumaa `OnApplicationQuit`, joten käytä tallennuspainiketta tai tallenna muutaman minuutin välein.

Kirjoita tallennuksen alkuun versiotavu. Sen avulla vanhat tallennukset voi muuntaa automaattisesti tallennusmuodon muuttuessa, jolloin edistyminen säilyy. Käytä binäärimuotoa JSONin sijaan. Reflektioon perustuvat serialisoijat edellyttävät reflektiota, joka on pois käytöstä, ellei `CCK Wasm Project Descriptor` -komponentin Enable Reflection -valintaa ole otettu käyttöön. Lisäksi 17 tavun binääritiedoston käsittely on huomattavasti kevyempää kuin tekstin jäsentäminen. Säilytä resurssimäärä `double`-arvona tai kokonaislukuna, sillä `float` menettää tarkkuutta noin 16 miljoonan jälkeen.

Tarkista ennen jokaista tiedostokutsua metodilla `StorageReady()` sekä `FileStorageApiAllowed`- että `FileStorageReadRawFiles`-käyttöoikeus. Näin peli toimii myös uudessa maailmassa tai silloin, kun käyttäjä on evännyt oikeudet. Käsittele myös puuttuva tiedosto. Ensimmäisellä pelikerralla pelaajalla ei ole tallennusta, joten tarkista tiedoston olemassaolo metodilla `FileExists` ja aloita tarvittaessa alkutilasta. Pelin nykyisessä buildissa puuttuvalle tiedostolle tehty `ReadFile`-kutsu aiheuttaa poikkeuksen tyhjän `CVRFile`-arvon palauttamisen sijaan. Skripti lähettää käyttöoikeuspyynnön, jos jompikumpi oikeuksista puuttuu, koska pelin nykyinen build edellyttää tallennustiedoston luomiseen molempia (katso [Tiedostotallennus](../../file-storage.md#differences-in-the-current-game-build)).

## Testaus [#test-it]

1. Käytä CCK:n Builder-ikkunan Build & Test -toimintoa. Hyväksy käyttöoikeuspyyntö niin, että File Storage ja Read User Files ovat käytössä, ja seuraa resurssimäärän kasvua.
2. Paina Save, poistu maailmasta, odota minuutti ja palaa. Resurssimäärässä näkyy myös poissaolon aikana kertynyt määrä.
3. Poista tallennus painamalla Reset. Jos käyttöoikeuspyyntö pitää saada uudelleen näkyviin, poista maailman `WasmPermissions.json` sivun [05: Tiedostoon tallentava muistio](../05-file-storage-notepad.md#where-the-note-is-saved) ohjeen mukaan.

## Tarkistin [#validator]

Liitä `Idle.cs` [skriptien tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Konteksteissa **Avatar** ja **Prop** tarkistin ilmoittaa, että `FileStorage` ja `WorldPermissions` ovat käytettävissä vain maailmoissa.

## Laajennusideoita [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Useita resurssityyppejä | Pakkaa tyyppien määrä yhteen tavuun ja kirjoita sen perään yksi `(tag, value)`-pari kutakin tyyppiä kohti. |
| Resurssien kerryttäminen napsautuksilla | Yhdistä [napsautuspeliin](clicker.md). `OnClicked` lisää kerralla tietyn määrän, ja `Update` kerryttää edelleen resursseja tasaisesti. |
| Parannukset, jotka kasvattavat kertoimella arvoa `perSecond` | Tallenna hankitut tasot `int[]`-taulukkoon ja laske kertymänopeus uudelleen ladattaessa. |
| Tulostaulu | Lähetä `resources` ajoittain kaikille metodilla `Networking.SendMessage` ja merkitse kukin tulos lähettäjän metodilla `GetUsername()` palauttamalla käyttäjänimellä. |

## Koko lähdekoodi [#full-source]

Lähdekoodin voi myös ladata osoitteesta [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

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

Tallennusrajapinta kuvataan sivulla [Tiedostotallennus](../../file-storage.md), käyttöoikeuspyynnön kulku sivulla [Maailman käyttöoikeudet](../../world-permissions.md) ja tietojen pakkaaminen binäärimuotoon sivulla [BufferReader ja BufferWriter](../../api/buffer-reader-writer.md).
