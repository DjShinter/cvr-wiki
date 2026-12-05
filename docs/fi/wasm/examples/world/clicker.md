---
title: Napsautuspeli
description: Yksin pelattava napsautuspeli maailmoihin. Kun laskuri saavuttaa kynnysarvon, skenen objekti tulee näkyviin.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Painike kasvattaa laskuria. Aina kun laskuri saavuttaa määritetyn kynnysarvon, sitä vastaava `GameObject` tulee näkyviin. Se voi olla esimerkiksi jalusta, koriste tai ovi. Tila pysyy paikallisena ilman verkkoliikennettä, joten jokaisella pelaajalla on oma laskurinsa. Määritä tasotaulukko Inspectorissa. Tila on `[WasmSerialized]`-kentissä, ja HUD-näyttö päivittyy vain tilan muuttuessa.

## Skenen asetukset

Luo maailmaan Canvas, jossa on kaksi painiketta, "Click" (`onClick` → `OnClicked`) ja "Reset" (`onClick` → `OnResetClicked`). Lisää kaksi `TextMeshProUGUI`-komponenttia ja nimeä ne `countLabel` ja `hintLabel`.

Lisää `Clicker`-komponentti maailman juuriobjektiin, kytke molemmat TMP-kentät ja täytä taulukko `tiers[]` Inspectorissa. Anna jokaiselle tasolle käyttöön otettava `GameObject`, kynnysarvo ja pelaajalle näkyvä nimi. Jätä tasojen GameObject-objektit aluksi pois käytöstä. Skripti ottaa ne käyttöön, kun laskuri saavuttaa niiden kynnysarvot.

## Koodi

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

Lähdekoodi on tiedostossa `examples/world/Clicker.cs`.

`Tier` on `[Serializable]`-tietuerakenne, jossa on `GameObject` ja `string`. CCK:n lähdekoodigeneraattori tuottaa sille serialisointikoodin. Merkitse tällaiset sisäkkäiset tyypit määreellä `partial`, jotta tuotettu osa voidaan liittää niihin.

## Vinkit ja tavalliset virheet

Pidä kentässä `count` attribuutti `[WasmSerialized]`, jotta Inspectorissa määritetty aloitusarvo siirtyy ajoympäristöön. Määritä tasot Inspectorissa, jotta voit kytkeä objektit vetämällä ne suoraan taulukkoon. Ajonaikainen taulukon rakentaminen veisi tämän edun.

Muuta skeneä vain tason vaihtuessa. Tasotaulukon läpikäynti jokaisella napsautuksella on vierasmoduulissa kevyt operaatio. `SetActive`-kutsut tehdään vain, kun `newUnlocked` poikkeaa arvosta `unlockedIndex`, joten `SetActive(...)` tarvitaan tason vaihtuessa. Myös tekstin muodostamiseen riittää yksi merkkijonointerpolointi tapahtumaa kohti. `StringBuilder` on turha, ja laskentabudjetti riittää jopa tuhansiin napsautuksiin sekunnissa.

Jos haluat pysyvän tallennuksen, kirjoita `count` tiedostotallennustilaan `FileStorage` vain nollauksen, tason avautumisen tai lyhyen toimettomuusjakson jälkeen, kuten [joutopelissä](idle.md). Synkronoi laskuri verkossa vain, jos toteutat moninpelin. Napsautuspelissä edistyminen on yleensä pelaajakohtaista, ja synkronointi vaatii omistajuuden käsittelyä.

## Tarkistin

Liitä `Clicker.cs` [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Skripti toimii myös esineessä, koska se käyttää vain molemmille yhteisiä sidontoja.

## Jatkoideoita

Automaattinen napsautus voi kasvattaa laskuria ajan mittaan samaan tapaan kuin [joutopelissä](idle.md). Jos haluat päivityksille hinnan, vähennä se kentästä `count`, kun päivitys avautuu, ja palauta se nollauksen yhteydessä. Äänipalautetta varten lisää lapsiobjektiin `AudioSource` ja toista äänileike metodissa `OnClicked`. Metodi `AudioSource.Play()` on sidottu.

## Koko lähdekoodi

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
