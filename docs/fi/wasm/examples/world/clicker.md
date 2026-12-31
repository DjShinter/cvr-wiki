---
title: Napsautuspeli
description: Maailmaan sijoitettava yhden pelaajan napsautuspeli, jossa skenen objekteja avautuu laskurin saavuttaessa kynnysarvoja.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

Tämä on yhden pelaajan napsautuspeli maailmaan. Painike kasvattaa laskuria, ja aina kun laskuri ylittää määritetyn kynnysarvon, sitä vastaava `GameObject` tulee näkyviin. Esimerkiksi jalusta, koriste tai ovi voi avautua näin. Koska pelin tila on kokonaan paikallinen ilman verkkoliikennettä, jokaisella pelaajalla on oma laskurinsa. Tasotaulukko määritetään Inspectorissa, skriptin tila säilyy kentissä ja HUD-näyttö päivittyy vain tilan muuttuessa. Skripti ei käytä vain maailmoissa toimivia rajapintoja, joten se toimii myös propissa.

## Skenen määritys [#scene-setup]

1. Luo maailmakoordinaatistossa toimiva Canvas ja lisää siihen painikkeet Click ja Reset sekä kaksi `TextMeshProUGUI`-komponenttia laskuria ja vihjetekstiä varten.
2. Lisää `Clicker`-komponentti maailmassa olevaan GameObjectiin ja vedä tekstikomponentit kenttiin `Count Label` ja `Hint Label`.
3. Kytke Click-painikkeen On Click () kutsumaan metodia `OnClicked` ja Reset-painikkeen tapahtuma metodia `OnResetClicked`.
4. Täytä taulukko `Tiers`. Kussakin tasossa on kynnysarvo `Threshold`, näkyviin tuleva GameObject `Unlock` ja vihjeteksti `Label`.
5. Poista tasojen GameObjectit käytöstä. Skripti ottaa ne käyttöön, kun laskuri saavuttaa niiden kynnysarvot.

## Koodiesimerkki [#code]

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

Lataa skripti halutessasi tiedostona [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

`Tier` on `[Serializable]`-attribuutilla merkitty tietuerakenne, jonka Inspectorissa asetettujen arvojen tallennuskoodin CCK tuottaa. Merkitse tällaiset sisäkkäiset tyypit määreellä `partial` aivan kuten käyttäytymiskomponentti itse. Ilman `partial`-määrettä skripti kääntyy edelleen, mutta tietuerakenteen tallennuskoodia ei synny. Heti kun taulukossa `Tiers` on yksikin alkio, CCK:n koonti keskeytyy tallennettaessa Inspectorin arvoja poikkeukseen `InvalidCastException`.

## Toteutusohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Kentän `count` arvo on jokaisella latauskerralla aluksi `0`. Jos aloitusarvo on tarkoitus asettaa Inspectorissa, määritä kenttä muodossa `[SerializeField] private int count;`, sillä Unity ei näytä yksityistä `[WasmSerialized]`-kenttää. Määritä tasot Inspectorissa. Taulukon etuna on, että objektit voi vetää suoraan siihen, joten taulukkoa ei kannata koota ajon aikana koodilla.

Muuta skeneä vain tason vaihtuessa. Tasotaulukon läpikäynti jokaisella napsautuksella on kevyttä, ja `SetActive`-kutsut suoritetaan vain, kun `newUnlocked` eroaa arvosta `unlockedIndex`. Näin `SetActive(...)` suoritetaan kerran tasonvaihtoa kohti jokaisen napsautuksen sijaan. Myöskään `StringBuilder`-oliota ei tarvita jokaisella napsautuksella. Yksi merkkijonointerpolointi tapahtumaa kohti riittää, ja laskentabudjetti kestää tuhansiakin napsautuksia sekunnissa.

Jos pelin tila on tarkoitus tallentaa pysyvästi, tallenna `count` rajapinnan `FileStorage` kautta nollauksen tai tason avautumisen yhteydessä tai lyhyen toimettomuusajan jälkeen kuten [joutopelissä](idle.md). Tietoa ei tarvitse tallentaa jokaisella napsautuksella. Synkronoi laskuri verkon kautta vain, jos pelissä on moninpelitila. Napsautuspelissä edistyminen on yleensä pelaajakohtaista, ja verkkoliikenne tuo mukanaan omistajuuden hallintaan liittyviä ongelmia.

## Testaus [#test-it]

Käytä CCK:n koontityökalun Build & Test -toimintoa. Napsauta, kunnes laskuri ylittää ensimmäisen kynnysarvon, ja tarkista, että ensimmäisen tason objekti tulee näkyviin ja vihjeteksti siirtyy seuraavaan tasoon. Piilota kaikki uudelleen painamalla Reset-painiketta. Laskuri alkaa joka latauskerralla nollasta, sillä tietoja ei tallenneta.

## Tarkistin [#validator]

Liitä `Clicker.cs` [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Skripti ei käytä vain maailmoissa toimivia rajapintoja, joten se toimisi myös propissa.

## Laajennusideoita [#extending-it]

Laskuria ajan myötä automaattisesti kasvattamalla syntyy [joutopeli](idle.md). Jos päivityksellä on hinta, vähennä se kentän `count` arvosta päivityksen avautuessa ja hyvitä se nollauksen yhteydessä. Lisää äänipalautetta varten lapsiobjektiin `AudioSource` ja toista äänileike metodissa `OnClicked` (`AudioSource.Play()` on käytettävissä).

## Koko lähdekoodi [#full-source]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
