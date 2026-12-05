---
title: Roolipeli (yksinpeli)
description: Maailmassa pelattava yhden pelaajan roolipeli, jossa on terveys- ja kokemuspisteet, tasot, kulta, kasvava kokemusvaatimus ja FileStorage-tallennus.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Tästä roolipelin rungosta voit lähteä rakentamaan omaa peliäsi. Siinä on kolme toimintopainiketta (Attack, Heal ja Rest), neljä hahmoarvoja näyttävää tekstikenttää (HP, Level, XP ja Gold), automaattinen tasonnousu kokemuspisteiden saavuttaessa kynnysarvon ja tallennus rajapinnalla `FileStorage`. Tallennustila on maailmakohtainen, mutta tiedostojen sisältö on peliasiakaskohtainen, joten jokaisella pelaajalla on oma tallennuksensa. Voit hyödyntää pelin jo seuraamaa tilaa viholliskohtaamisissa, esinevalikoimassa ja tehtävissä. Skripti toimii maailmassa etenkin siksi, että se tarvitsee rajapinnan `FileStorage`.

## Skenen asetukset

Luo maailmaan Canvas-objekti, jossa on neljä TMP-tekstikenttää (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) ja kenttä `statusLabel` toimintojen palautteelle.

Lisää kolme pelipainiketta (Attack, Heal ja Rest) ja kytke ne vastaaviin metodeihin `OnAttackClicked`, `OnHealClicked` ja `OnRestClicked`. Lisää myös Reset-painike ja kytke se metodiin `OnResetClicked`. Kaikki neljä metodia ovat `public` ja merkitty attribuutilla `[ExternallyVisible]`.

Lisää `RpgGame`-komponentti maailman juuriobjektiin, kytke kaikki tekstikentät ja aseta `saveFileName` (oletus `rpg-save.bin`).

## Tallennusmuoto

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Tallennus vie 25 tavua. Skripti kirjoittaa sen luokalla `BufferWriter` ja välittää datan muodossa `w.Span` metodille `FileStorage.WriteFile`. Takaisinluku tapahtuu lausekkeella `new BufferReader(file.Bytes)`. Kukin tallennus ja lataus tarvitsee siis yhden `FileStorage`-isäntäkutsun.

## Tasonnousun kokemusvaatimus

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

Jokainen tasonnousu kasvattaa terveyspisteiden enimmäismäärää 10:llä, palauttaa terveyspisteet täyteen ja kasvattaa seuraavan tason kokemusvaatimusta 50 pisteellä. Muuta luvut peliisi sopiviksi. `while`-silmukka käy läpi jokaisen tasonnousun myös silloin, kun saat yhdellä kutsulla tarpeeksi kokemuspisteitä ylittääksesi useita kynnysarvoja.

## Vinkit ja tavalliset virheet

Tässä jokainen painallus käynnistää tallennuksen, koska 25 tavun kirjoittaminen kerran painallusta kohti on kevyt toimenpide. Tallenna yleensä vain, kun tila muuttuu pelin kannalta olennaisesti. Pidä tiedostojen lukeminen ja kirjoittaminen poissa metodista `Update`, sillä tallentaminen joka ruudulla täyttää tallennuskiintiön nopeasti ilman hyötyä. Voit jättää myös kiintiön tarkistuksen metodilla `FileStorage.GetTotalSize()` pois yksittäisistä tallennuksista. Jos kirjoitus ylittäisi kiintiön, se epäonnistuu ja `catch` ilmoittaa virheestä.

`StorageReady()` tarkistaa käyttöoikeudet `FileStorageApiAllowed` ja `FileStorageReadRawFiles`. Skripti pyytää oikeuksia, jos niistä kumpi tahansa puuttuu, sillä pelin nykyisessä koontiversiossa tiedoston luominen vaatii molemmat. Katso [Tiedostotallennustila](../../file-storage.md#differences-in-the-current-game-build).

Jos tallennus on vioittunut, puuttuu tai on eri versiota, aloita alusta. Pelaajan edistyminen häviää, mutta peliä voi yhä pelata.

Säilytä tila perustyyppeinä. `int` ja `byte` pakkautuvat tiiviisti luokalla `BufferWriter`, joten käytä omia serialisoitavia luokkia vain, jos ne helpottavat sisällön tekemistä selvästi. Tallenna terveyspisteet kokonaislukuna, jotta vältyt `float`-arvojen tarkkuusvirheiltä ja voit pitää tallennuksen tiiviinä. Tallenna vain viimeisin tilannekuva, jotta tiedosto ei kasva rajatta esimerkiksi jokaisesta toiminnosta. Kokoa historia tarvittaessa tapahtumista tai erillisistä lokeista. Reflektioon perustuvat serialisoijat kuten `Newtonsoft.Json` eivät sovellu tähän, sillä moduuli poistaa reflektion oletusarvoisesti käytöstä. Tavallisesti käytetään luokkia `BufferWriter` ja `BufferReader`.

Kun arvot satunnaisluvun, kirjoita nimiavaruus näkyviin kutsussa `UnityEngine.Random.Range(...)`, sillä `using System;` tuo näkyviin myös tyypin `System.Random`.

## Tarkistin

Liitä `RpgGame.cs` [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Konteksteissa **Avatar** ja **Prop** tarkistin ilmoittaa, että `FileStorage` ja `WorldPermissions` ovat käytettävissä vain maailmoissa.

## Jatkoideoita

| Laajennus | Toteutus |
| --- | --- |
| Esinevalikoima | Käytä taulukkoa `int[] itemIds` tai `byte[] itemCounts`. Serialisoi ensin taulukon pituus ja sitten sen sisältö tavuina. |
| Viholliset | Käytä `TurnBasedGame`-esimerkin mukaista käsittelyä, jossa maailma kantaa ohjausvastuun ja ei-pelattavan hahmon logiikka ohjaa vihollista. |
| Tehtävät | Käytä taulukkoa `byte[] questFlags` ja vaihda määrättyjen bittien arvoa, kun pelaaja poimii esineen tai käy tietyssä paikassa. |
| Moninpeli | [Verkossa pelattava roolipeli](networked-rpg.md) näyttää, miten laajennat tämän usean pelaajan roolipeliksi yhteisessä maailmassa. |

## Koko lähdekoodi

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

## Katso myös

[Tiedostotallennustila](../../file-storage.md) kuvaa tallennusrajapinnan, ja [BufferReader ja BufferWriter](../../api/buffer-reader-writer.md) näyttää, miten arvot pakataan binäärimuotoon. [Joutopeli](idle.md) käyttää samantapaista tallennusta ja latausta ajan seuraamiseen.
