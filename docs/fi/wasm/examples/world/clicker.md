---
title: Napsautuspeli
description: Maailmaan sijoitettavassa yhden pelaajan napsautuspelissä skenen objekteja tulee näkyviin, kun laskuri saavuttaa niille asetetut kynnysarvot.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Painikkeen napsautus kasvattaa laskuria, ja aina kun laskuri saavuttaa määritetyn kynnysarvon, sitä vastaava `GameObject` tulee näkyviin. Kyseessä voi olla esimerkiksi jalusta, koriste tai ovi. Jokaisella pelaajalla on oma laskurinsa, koska pelin tila säilyy paikallisena eikä sitä synkronoida verkon kautta. Tasot määritetään Inspectorissa, tila säilyy `[WasmSerialized]`-kentissä ja HUD-näyttö päivittyy vain tilan muuttuessa.

## Skenen määritys [#scene-setup]

Luo maailmaan Canvas ja lisää siihen painikkeet **Napsauta** (`onClick` → `OnClicked`) ja **Nollaa** (`onClick` → `OnResetClicked`). Lisää myös kaksi `TextMeshProUGUI`-komponenttia nimillä `countLabel` ja `hintLabel`.

Lisää maailman juuriobjektiin `Clicker`-komponentti. Kytke molemmat TMP-kentät ja täytä taulukko `tiers[]` Inspectorissa. Merkitse kullekin tasolle käyttöön otettava `GameObject`, laskurin kynnysarvo ja pelaajalle näkyvä nimi. Jätä tasoihin liitetyt GameObjectit aluksi pois käytöstä, jotta skripti voi ottaa ne käyttöön sitä mukaa kuin laskuri saavuttaa kynnysarvot.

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

Esimerkin lähdekoodi löytyy tiedostosta `examples/world/Clicker.cs`.

Tietuerakenteella `Tier` on attribuutti `[Serializable]` sekä kentät, joiden tyypit ovat `GameObject` ja `string`. CCK:n lähdekoodigeneraattori tuottaa rakenteen serialisointikoodin. Merkitse tällaiset sisäkkäiset tyypit määreellä `partial`, jotta generaattorin tuottama osa liittyy samaan tyyppiin.

## Toteutusohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Säilytä kentän `count` attribuutti `[WasmSerialized]`, jotta Inspectorissa asetettu aloitusarvo on käytössä myös ajon aikana. Määritä tasot Inspectorissa, sillä taulukon etuna on, että siihen voi vetää objektit suoraan. Jos taulukko kootaan vasta ajon aikana koodissa, tämä etu menetetään.

Muuta skeneä vain tason vaihtuessa. Tasotaulukon läpikäynti jokaisella napsautuksella on vierasmoduulille kevyttä, ja `SetActive` suoritetaan vain, kun `newUnlocked` poikkeaa arvosta `unlockedIndex`. Näin `SetActive(...)` kutsutaan kerran tasonvaihtoa kohti. Tekstin muodostamiseen riittää yksi merkkijonointerpolointi tapahtumaa kohti, joten `StringBuilder`-oliota ei tarvita joka napsautuksella. Laskentabudjetti riittää tällä toteutuksella tuhansiinkin napsautuksiin sekunnissa.

Jos pelin tila pitää tallentaa pysyvästi, kirjoita `count` rajapinnan `FileStorage` kautta vain nollauksen tai tason avautumisen yhteydessä tai lyhyen toimettomuusjakson jälkeen, kuten [joutopelissä](idle.md). Synkronoi laskuri verkon yli vain moninpelitilassa, sillä napsautuspelin edistyminen on yleensä pelaajakohtaista ja verkkosynkronointi tuo mukanaan omistajuuden hallinnan.

## Tarkistin [#validator]

Liitä tiedosto `Clicker.cs` [tarkistimeen](../../validator.mdx) ja valitse tarkistuskontekstiksi **World**. Skripti toimii myös propissa, sillä se käyttää vain maailmojen ja propien yhteisiä sidontoja.

## Laajennusideoita [#extending-it]

Laskuria voi kasvattaa automaattisesti ajan mittaan samaan tapaan kuin [joutopelissä](idle.md). Jos päivitys on maksullinen, vähennä sen hinta kentän `count` arvosta päivityksen avautuessa ja hyvitä hinta nollauksen yhteydessä. Lisää äänipalautetta varten lapsiobjektiin `AudioSource` ja toista äänileike metodissa `OnClicked`. Äänileikkeen toistoon on sidottu metodi `AudioSource.Play()`.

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
