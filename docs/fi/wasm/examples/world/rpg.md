---
title: Yksin pelattava roolipeli
description: Maailmassa pelattava yhden pelaajan roolipeli, jossa seurataan terveys- ja kokemuspisteitä, tasoa ja kultaa. Tasonnousuun tarvitaan yhä enemmän kokemuspisteitä, ja peli tallentaa edistymisen FileStorage-rajapinnalla.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Tämä pelkistetty roolipeli toimii pohjana omalle pelille. Pelaaja käyttää kolmea toimintopainiketta (Attack, Heal ja Rest), ja hahmoarvot näkyvät neljässä tekstikentässä (HP, Level, XP ja Gold). Hahmo nousee automaattisesti seuraavalle tasolle, kun kokemuspisteitä on riittävästi, ja peli tallentaa edistymisen `FileStorage`-rajapinnalla.

Tallennustila on maailmakohtainen, mutta tiedostojen sisältö on peliasiakaskohtainen, joten kullakin pelaajalla on oma tallennuksensa. Skriptin jo seuraaman tilan varaan voi rakentaa esimerkiksi viholliskohtaamisia, esinevalikoiman ja tehtäviä. Skripti toimii maailmassa ennen kaikkea siksi, että se tarvitsee `FileStorage`-rajapinnan.

## Skenen asetukset [#scene-setup]

Luo maailmaan Canvas-objekti ja lisää siihen neljä TMP-tekstikenttää hahmoarvoille (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) sekä `statusLabel` toimintojen palautetekstille.

Lisää Attack-, Heal- ja Rest-painikkeet ja kytke ne vastaaviin metodeihin `OnAttackClicked`, `OnHealClicked` ja `OnRestClicked`. Lisää myös Reset-painike, joka kutsuu metodia `OnResetClicked`. Kaikki neljä metodia ovat `public`, ja ne on merkitty `[ExternallyVisible]`-attribuutilla.

Liitä `RpgGame`-komponentti maailman juuriobjektiin ja kytke siihen kaikki tekstikentät. Aseta lopuksi `saveFileName`, jonka oletusarvo on `rpg-save.bin`.

## Tallennusmuoto [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Skripti kirjoittaa 25 tavun tallennuksen `BufferWriter`-luokalla ja välittää tavut `w.Span`-näkymänä `FileStorage.WriteFile`-metodille. Ladattaessa skripti lukee tavut lausekkeella `new BufferReader(file.Bytes)` luodulla lukijalla. Sekä tallennukseen että lataukseen riittää näin yksi `FileStorage`-isäntäkutsu.

## Tasonnousun kokemusvaatimus [#level-up-curve]

```csharp
private void AddXp(int amount)
{
    xp += amount;
    while (xp >= xpForNext)
    {
        xp -= xpForNext;
        level++;
        maxHp += 10;
        hp = maxHp;
        xpForNext = 100 + (level - 1) * 50;
    }
}
```

Kun hahmo nousee seuraavalle tasolle, terveyspisteiden enimmäismäärä kasvaa kymmenellä ja pisteet palautuvat uuteen enimmäisarvoon. Seuraavaan tasonnousuun tarvitaan 50 kokemuspistettä enemmän. Sovita luvut kehitettävään peliin. Jos yhdellä kutsulla myönnetty suuri kokemuspistebonus riittää useaan tasonnousuun, `while`-silmukka käsittelee niistä jokaisen.

## Käytännön ohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Tässä esimerkissä pelin tila tallentuu jokaisella painalluksella, sillä 25 tavun kirjoittaminen kerralla on kevyt toimenpide. Tallenna yleensä vain, kun pelin tila muuttuu olennaisesti. Älä lue tai kirjoita tiedostoja `Update`-metodissa, sillä tallentaminen joka ruudulla ylittää kiintiön nopeasti tuomatta mitään hyötyä. Älä myöskään tarkista kiintiötä `FileStorage.GetTotalSize()`-metodilla jokaisen tallennuksen yhteydessä. Kiintiön ylittävä kirjoitus epäonnistuu, jolloin `catch`-lohko ilmoittaa virheestä.

`StorageReady()` tarkistaa sekä `FileStorageApiAllowed`- että `FileStorageReadRawFiles`-käyttöoikeuden. Jos jompikumpi puuttuu, skripti lähettää käyttöoikeuspyynnön, sillä pelin nykyinen build edellyttää molempia tallennustiedoston luomiseen. Lisätietoa on [tiedostotallennuksen buildikohtaisissa poikkeuksissa](../../file-storage.md#differences-in-the-current-game-build).

Alusta pelin tila, jos tallennus puuttuu, on vioittunut tai on eri versiota. Pelaajan edistyminen menetetään, mutta peliä voi edelleen pelata.

Säilytä pelin tila perustyyppisinä arvoina. `int`- ja `byte`-arvot voi pakata tiiviisti `BufferWriter`-luokalla, joten käytä omia serialisoitavia luokkia vain, jos ne helpottavat sisällön tekemistä selvästi. Tallenna terveyspisteet kokonaislukuna, jotta `float`-arvojen tarkkuusvirheiltä vältytään ja tallennus vie vähemmän tavuja. Pidä tallennuksessa vain viimeisin tilannekuva, sillä tiedosto kasvaisi rajatta, jos siihen lisättäisiin esimerkiksi jokainen toiminto. Kokoa pelihistoria tapahtumista tai erillisistä lokeista. Moduuli poistaa reflektion oletusarvoisesti käytöstä, joten reflektioon perustuvat serialisoijat, kuten `Newtonsoft.Json`, eivät sovellu tähän. Tavallisesti kirjoittamiseen käytetään `BufferWriter`-luokkaa ja lukemiseen `BufferReader`-tyyppiä.

Arvo satunnaisluvut kutsulla `UnityEngine.Random.Range(...)` ja kirjoita nimiavaruus näkyviin, sillä `using System;` tuo näkyviin myös `System.Random`-tyypin.

## Tarkistin [#validator]

Liitä `RpgGame.cs` [skriptien tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Jos kontekstiksi on valittu **Avatar** tai **Prop**, tarkistin ilmoittaa, että `FileStorage` ja `WorldPermissions` ovat käytettävissä vain maailmoissa.

## Laajennusideat [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Esinevalikoima | Käytä taulukkoa `int[] itemIds` tai `byte[] itemCounts`. Serialisoi ensin taulukon pituus ja sitten sen sisältö tavuina. |
| Viholliset | Käytä `TurnBasedGame`-esimerkin mukaista käsittelyä, jossa maailma kantaa ohjausvastuun ja ei-pelattavan hahmon logiikka ohjaa vihollista. |
| Tehtävät | Käytä taulukkoa `byte[] questFlags` ja vaihda määrättyjen bittien arvoa, kun pelaaja poimii esineen tai käy tietyssä paikassa. |
| Moninpeli | [Verkossa pelattava roolipeli](networked-rpg.md) näyttää, miten laajennat tämän usean pelaajan roolipeliksi yhteisessä maailmassa. |

## Koko lähdekoodi [#full-source]

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class RpgGame : WasmBehaviour
{
    public TextMeshProUGUI hpLabel;
    public TextMeshProUGUI levelLabel;
    public TextMeshProUGUI xpLabel;
    public TextMeshProUGUI goldLabel;
    public TextMeshProUGUI statusLabel;
    public string saveFileName = "rpg-save.bin";

    [WasmSerialized] private int  maxHp = 100;
    [WasmSerialized] private int  hp;
    [WasmSerialized] private int  level = 1;
    [WasmSerialized] private int  xp;
    [WasmSerialized] private int  gold;
    [WasmSerialized] private int  xpForNext = 100;
    [WasmSerialized] private bool loaded;
    [WasmSerialized] private bool permissionRequested;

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
            InitializeFresh();
            Refresh();
            return;
        }
        Load();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady() && !loaded)
        {
            Load();
            Refresh();
        }
    }

    // --- gameplay buttons ---

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        int roll = UnityEngine.Random.Range(1, 11); // 1..10 damage
        int xpGain = UnityEngine.Random.Range(10, 26);
        int goldGain = UnityEngine.Random.Range(0, 8);
        AddXp(xpGain);
        gold += goldGain;
        SetStatus($"hit for {roll}. +{xpGain} xp, +{goldGain} gp");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnHealClicked()
    {
        int cost = 10;
        if (gold < cost) { SetStatus("not enough gold"); return; }
        gold -= cost;
        hp = Mathf.Min(maxHp, hp + 30);
        SetStatus($"healed (-{cost} gp)");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        hp = maxHp;
        SetStatus("fully rested");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        InitializeFresh();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); }
        Refresh();
        SetStatus("reset");
    }

    // --- state math ---

    private void InitializeFresh()
    {
        maxHp = 100; hp = maxHp;
        level = 1; xp = 0; gold = 0; xpForNext = 100;
        loaded = true;
    }

    private void AddXp(int amount)
    {
        xp += amount;
        while (xp >= xpForNext)
        {
            xp -= xpForNext;
            level++;
            maxHp += 10;
            hp = maxHp;
            xpForNext = 100 + (level - 1) * 50;
        }
    }

    // --- persistence ---

    private void Save()
    {
        if (!StorageReady()) return;
        try
        {
            using var w = new BufferWriter(48);
            w.Write(SAVE_VERSION);
            w.Write(maxHp);
            w.Write(hp);
            w.Write(level);
            w.Write(xp);
            w.Write(gold);
            w.Write(xpForNext);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName)) { InitializeFresh(); return; }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 25) { InitializeFresh(); return; }
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) { InitializeFresh(); return; }
            r.Read(out int mHp);
            r.Read(out int curHp);
            r.Read(out int lvl);
            r.Read(out int x);
            r.Read(out int g);
            r.Read(out int xNext);
            maxHp = mHp; hp = curHp; level = lvl; xp = x; gold = g; xpForNext = xNext;
            loaded = true;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); InitializeFresh(); }
    }

    // --- UI ---

    private void Refresh()
    {
        if (hpLabel != null)    hpLabel.text    = $"HP {hp} / {maxHp}";
        if (levelLabel != null) levelLabel.text = $"Lvl {level}";
        if (xpLabel != null)    xpLabel.text    = $"XP {xp} / {xpForNext}";
        if (goldLabel != null)  goldLabel.text  = $"GP {gold}";
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Aiheesta lisää [#related]

Tallennusrajapinta kuvataan [tiedostotallennuksen ohjeessa](../../file-storage.md), ja sivulla [BufferReader ja BufferWriter](../../api/buffer-reader-writer.md) käsitellään arvojen pakkaamista binäärimuotoon. [Joutopelin](idle.md) tallennus ja lataus toimivat samaan tapaan, mutta perustuvat ajan seurantaan.
