---
title: Yksin pelattava roolipeli
description: "Yhden pelaajan roolipeli maailmoihin: HP, XP, tasot, kulta, tasonnousukäyrä ja tallennukset FileStorage-rajapinnalla."
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

Pelkistetty roolipeli toimii pohjana oman pelin toteutukselle. Pelissä on kolme toimintopainiketta (Attack, Heal, Rest) ja neljä hahmoarvojen tekstikenttää (HP, Level, XP, Gold). Taso nousee automaattisesti, kun kokemuspisteet ylittävät kynnysarvon, ja tallennukset tehdään `FileStorage`-rajapinnalla. Tallennustila on maailmakohtainen, mutta tiedostojen sisältö on paikallisen peliasiakkaan oma, joten jokaisella pelaajalla on oma tallennuksensa. Skriptin jo seuraaman tilan varaan voi rakentaa viholliskohtaamisia, esinevalikoiman ja tehtäviä. Peli toimii vain maailmassa, koska se tarvitsee `FileStorage`-rajapinnan. Propissa tallennuskutsuilla ei ole vaikutusta.

## Skenen asetukset [#scene-setup]

Luo maailmaan Canvas ja lisää siihen neljä TMP-tekstikenttää (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) sekä `statusLabel` toimintojen palautetekstille.

Lisää kolme pelitoimintojen painiketta (Attack, Heal ja Rest) ja kytke ne vastaaviin metodeihin `OnAttackClicked`, `OnHealClicked` ja `OnRestClicked`. Lisää myös Reset-painike, joka kutsuu metodia `OnResetClicked`. Kaikki neljä metodia ovat `public`, ja ne on merkitty attribuutilla `[ExternallyVisible]`.

Lisää `RpgGame`-komponentti maailman GameObject-objektiin, vedä kaikki tekstikentät komponentin vastaaviin kenttiin ja määritä `Save File Name` (oletusarvo `rpg-save.bin`).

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

Tallennuksen koko on 25 tavua. Skripti kirjoittaa sen `BufferWriter`-luokalla, välittää tavut näkymänä `w.Span` metodille `FileStorage.WriteFile` ja lukee ne takaisin lausekkeella `new BufferReader(file.Bytes)`. Jokaiseen tallennukseen ja lataukseen tarvitaan siis yksi `FileStorage`-kutsu.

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

Jokaisella tasonnousulla terveyspisteiden enimmäismäärä kasvaa kymmenellä ja pisteet palautuvat täyteen. Samalla seuraavaan tasonnousuun vaadittava kokemuspistemäärä kasvaa 50 pisteellä. Sovita luvut pelin tarpeisiin. Jos suuri kokemuspistebonus ylittää useita kynnysarvoja yhdellä kutsulla, `while`-silmukka käsittelee jokaisen tasonnousun erikseen.

## Käytännön ohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Tässä esimerkissä jokainen painikkeen painallus käynnistää tallennuksen, sillä 25 tavun kirjoittaminen kerran painallusta kohti on kevyt toimenpide. Tallenna yleensä vain olennaisten tilamuutosten yhteydessä. Älä lue tai kirjoita tiedostoja metodissa `Update`. Jatkuva kirjoittaminen levylle joka ruudulla hidastaa ruudunpäivitystä ja kuluttaa skriptin käytettävissä olevaa suoritusaikaa. Kiintiössä huomioidaan vain tiedostojen koko, joten saman pienen tiedoston kirjoittaminen uudelleen ei täytä kiintiötä. Älä myöskään tarkista kiintiötä jokaisen tallennuksen yhteydessä kutsumalla metodia `FileStorage.GetTotalSize()`. Kiintiön ylittävä kirjoitus epäonnistuu, ja `catch`-lohko ilmoittaa siitä.

`StorageReady()` tarkistaa sekä `FileStorageApiAllowed`- että `FileStorageReadRawFiles`-käyttöoikeuden. Skripti lähettää käyttöoikeuspyynnön, jos jompikumpi puuttuu, sillä pelin nykyisessä buildissa tallennustiedoston luominen edellyttää molempia (katso [Tiedostotallennus](../../file-storage.md#differences-in-the-current-game-build)).

Aloita alkutilasta, jos tallennus on vioittunut, puuttuu tai on eri versiota. Pelaajan edistyminen menetetään, mutta peliä voi edelleen pelata.

Säilytä pelin tila perustyyppisinä arvoina. `int`- ja `byte`-arvot voi pakata tiiviisti `BufferWriter`-luokalla. Vältä omia serialisoitavia luokkia, elleivät ne olennaisesti helpota pelin toteutusta. Säilytä terveyspisteet kokonaislukuna `float`-arvon sijaan, jotta tarkkuusvirheiltä vältytään ja tallennus vie vähemmän tavuja. Säilytä tallennus tilannekuvana ja vältä rajatta kasvavaa tallennusmuotoa (esimerkiksi jokaisen toiminnon lisäämistä tiedoston loppuun). Kokoa pelihistoria tapahtumista tai erillisistä lokeista. Reflektioon perustuvat serialisoijat, kuten `Newtonsoft.Json`, eivät sovellu tähän, koska reflektio on pois käytöstä, ellei `CCK Wasm Project Descriptor` -komponentin Enable Reflection -valintaa ole otettu käyttöön. Tavallisesti tietojen kirjoittamiseen käytetään `BufferWriter`-luokkaa ja lukemiseen `BufferReader`-luokkaa.

Arvo satunnaisluvut kutsulla `UnityEngine.Random.Range(...)` ja kirjoita nimiavaruus näkyviin, koska `using System;` tuo näkyviin myös tyypin `System.Random`.

## Testaus [#test-it]

1. Käytä CCK:n Builder-ikkunan Build & Test -toimintoa ja hyväksy käyttöoikeuspyyntö niin, että File Storage ja Read User Files ovat käytössä.
2. Paina Attack muutaman kerran, kunnes taso nousee, ja paina sitten Heal ja Rest.
3. Liity maailmaan uudelleen. Taso, kokemuspisteet ja kulta palautuvat tallennuksesta.
4. Aloita alusta painamalla Reset. Jos käyttöoikeuspyyntö pitää saada uudelleen näkyviin, poista maailman `WasmPermissions.json` sivun [05: Tiedostoon tallentava muistio](../05-file-storage-notepad.md#where-the-note-is-saved) ohjeen mukaan.

## Tarkistin [#validator]

Liitä `RpgGame.cs` [skriptien tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Konteksteissa **Avatar** ja **Prop** tarkistin ilmoittaa, että `FileStorage` ja `WorldPermissions` ovat käytettävissä vain maailmoissa.

## Laajennusideoita [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Esinevalikoima | Käytä taulukkoa `int[] itemIds` tai `byte[] itemCounts`. Serialisoi ensin taulukon pituus ja sitten sen sisältö tavuina. |
| Viholliset | Käytä `TurnBasedGame`-esimerkin mukaista silmukkaa, jossa maailma kantaa ohjausvastuun (omistaja) ja ei-pelattavan hahmon logiikka ohjaa vihollista. |
| Tehtävät | Käytä taulukkoa `byte[] questFlags`, jossa tiettyjen bittien arvo vaihtuu, kun pelaaja poimii esineen tai käy tietyssä paikassa. |
| Moninpeli | [Verkossa pelattava roolipeli](networked-rpg.md) näyttää, miten esimerkin voi laajentaa yhteisessä maailmassa pelattavaksi monen pelaajan roolipeliksi. |

## Koko lähdekoodi [#full-source]

Lähdekoodin voi myös ladata osoitteesta [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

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

Tallennusrajapinta kuvataan sivulla [Tiedostotallennus](../../file-storage.md) ja tietojen pakkaaminen binäärimuotoon sivulla [BufferReader ja BufferWriter](../../api/buffer-reader-writer.md). [Joutopelissä](idle.md) tallennus ja lataus toimivat samaan tapaan, mutta perustuvat ajan seurantaan.
