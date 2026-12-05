---
title: Visuaalinen romaani tai kuvakäsikirjoitus
description: Maailmaan sijoitettava pieni tarinamoottori, joka näyttää tekstin merkki kerrallaan ja antaa pelaajan valita kahden tarinahaaran välillä.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Tällä pienellä tarinamoottorilla voit toteuttaa maailmaan haarautuvaa dialogia esimerkiksi visuaalista romaania tai kuvakäsikirjoitusta varten. Tarina koostuu `DialogNode`-tietuerakenteiden taulukosta, jota muokkaat Inspectorissa. Jokaisessa dialogisolmussa on puhuja, teksti, oletusarvoinen seuraava solmu ja kahden valinnan tekstit sekä kohdeindeksit. Skripti näyttää tekstin merkki kerrallaan. Sen jälkeen se näyttää jatkopainikkeen tai kaksi vaihtoehtoa sen mukaan, onko solmussa valintoja. Kaikki tapahtuu paikallisesti skenessä ilman tallennusta tai verkkoliikennettä.

## Skenen asetukset

Luo maailmaan Canvas-objekti, jossa on seuraavat osat.

| Osa | Käyttötarkoitus |
| --- | --- |
| `speakerLabel` (TMP) | Näyttää puhujan. |
| `textLabel` (TMP) | Näyttää dialogin tekstin vähitellen. |
| `continuePanel` | Sisältää `Advance`-painikkeen (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Sisältää kaksi painiketta, joiden tekstikentät ovat `choiceALabel` ja `choiceBLabel`. Kytke painikkeet metodeihin `OnChoiceAClicked` ja `OnChoiceBClicked`. |

Lisää `VisualNovel`-komponentti maailman juuriobjektiin ja rakenna tarina sen `nodes[]`-taulukkoon. Täytä jokaiselle solmulle `speaker` ja `text`. Kun tarina jatkuu suoraan, täytä `nextDefault`. Kun tarina haarautuu, täytä `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto`.

## Dialogisolmun rakenne

```csharp
[Serializable]
public partial struct DialogNode
{
    public string speaker;
    public string text;
    public int    nextDefault;
    public string choiceA;
    public int    choiceAGoto;
    public string choiceB;
    public int    choiceBGoto;
}
```

Näin voit täyttää muutaman esimerkkisolmun Unityn Inspectorissa.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Koodin keskeiset kohdat

```csharp
void Update()
{
    if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
    string full = nodes[currentIndex].text ?? "";
    float t = Time.time - revealStartTime;
    int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
    textLabel.text = full.Substring(0, chars);
    if (chars >= full.Length) EndReveal();
}
```

Jos tekstiä vielä näytetään merkki kerrallaan, `OnAdvanceClicked` näyttää sen heti kokonaan. Muulloin metodi siirtyy solmuun `nextDefault`. `OnChoiceAClicked` ja `OnChoiceBClicked` siirtyvät valinnan kohdeindeksiin. Kaikki kolme metodia ovat `public` ja merkitty attribuutilla `[ExternallyVisible]`, sillä painikkeet kutsuvat niitä UnityEvent-tapahtumien kautta.

Koska `DialogNode` sisältää merkkijonoja, CCK:n lähdekoodigeneraattori tuottaa sille serialisointikoodin. Määrittele tyyppi avainsanalla `partial`, jotta generoitu osa voidaan liittää siihen.

Lähdekoodi on tiedostossa `examples/world/VisualNovel.cs`.

## Vinkit ja tavalliset virheet

Pidä koko dialogi Inspectorissa yhtenä `DialogNode[]`-taulukkona. Näin tekstiä ei tarvitse jäsentää ajon aikana eikä jokaisen solmun kohdalla tarvitse lukea tiedostoa. Taulukko on käytännössä staattinen resurssi. Sen lataaminen ajon aikana rajapinnalla `FileStorage` vaatisi käyttäjältä käyttöoikeuden ja jokaisella lukukerralla isäntäkutsun.

Skripti lukee arvon `Time.time` metodissa `Update` ja vähentää siitä tallennetun aloitusajan `revealStartTime` selvittääkseen, montako merkkiä näytetään. Lasku on kevyt, eikä kellon ajautuminen pelikerran aikana vaikuta tekstin tahtiin olennaisesti. Unityn korutiineja ei voi käyttää, sillä `StartCoroutine` puuttuu rajapinnan sidonnoista. Tekstin tullessa näkyviin `Substring` varaa muistia kerran ruudussa. Yksi varaus ruutua kohti riittää, joten vältä ylimääräisten merkkijonojen luomista.

Merkitse `currentIndex` attribuutilla `[WasmSerialized]`, jotta voit asettaa aloitussolmun Inspectorissa testausta varten. Tarkista ennen siirtymää, että `nextDefault`, `choiceAGoto` ja `choiceBGoto` ovat kelvollisia arvoon `nodes.Length` nähden. Virheellinen indeksi jättää siirtymän tekemättä ilman virheilmoitusta.

Jos haarautuminen riippuu käyttäjästä, tarvitset pysyvän tunnisteen. Metodin `Player.GetUsername()` palauttama nimi voi muuttua. Käyttäjäkohtaiseen tallennukseen voit käyttää metodia `Player.GetUserId()`, joka vaatii käyttöoikeuden `AccessUserIdentity`, tai suoraan rajapintaa `FileStorage`, jonka tallennukset ovat valmiiksi käyttäjäkohtaisia.

## Tarkistin

Liitä `VisualNovel.cs` [tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Skripti ei määrittele pelitapahtumia, sillä dialogi toimii kokonaan paikallisesti.

## Jatkoideoita

| Laajennus | Toteutus |
| --- | --- |
| Ääni jokaiselle repliikille | Lisää `AudioClip`-kenttä rakenteeseen `DialogNode` ja toista äänileike metodissa `ShowNode`. |
| Hahmokuvat | Lisää `Sprite`-kenttä ja aseta sen arvo hahmokuvalle varatun `UnityEngine.UI.Image`-komponentin kuvaksi. |
| Edistymisen tallennus | Käytä [joutopelin](idle.md) tallennusmallia, jotta peli muistaa viimeksi nähdyn solmun pelikertojen välillä. |
| Haarautuminen lippujen perusteella | Lisää `bool[] flags` tilan seurantaan ja lisää ehdolliset `goto`-siirtymät metodiin `TakeChoice`. |
| Muotoiltu teksti | TMP tukee tekstin sisäisiä tunnisteita. Muotoile yksittäisiä sanoja lisäämällä solmun tekstiin `<color>`- ja `<b>`-tunnisteita. |

## Koko lähdekoodi

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class VisualNovel : WasmBehaviour
{
    [Serializable]
    public partial struct DialogNode
    {
        public string speaker;
        public string text;
        public int    nextDefault;
        public string choiceA;
        public int    choiceAGoto;
        public string choiceB;
        public int    choiceBGoto;
    }

    public DialogNode[] nodes;
    public TextMeshProUGUI speakerLabel;
    public TextMeshProUGUI textLabel;
    public TextMeshProUGUI choiceALabel;
    public TextMeshProUGUI choiceBLabel;
    public GameObject choicePanel;
    public GameObject continuePanel;

    public float charsPerSecond = 40f;

    [WasmSerialized] private int currentIndex;
    [WasmSerialized] private float revealStartTime;
    [WasmSerialized] private bool revealed;

    void Start()
    {
        if (nodes == null || nodes.Length == 0) return;
        currentIndex = Mathf.Clamp(currentIndex, 0, nodes.Length - 1);
        ShowNode(currentIndex);
    }

    void Update()
    {
        if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
        string full = nodes[currentIndex].text ?? "";
        float t = Time.time - revealStartTime;
        int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
        textLabel.text = full.Substring(0, chars);
        if (chars >= full.Length) EndReveal();
    }

    [ExternallyVisible]
    public void OnAdvanceClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        if (!revealed)
        {
            if (textLabel != null) textLabel.text = nodes[currentIndex].text;
            EndReveal();
            return;
        }
        int next = nodes[currentIndex].nextDefault;
        if (next < 0 || next >= nodes.Length) return;
        ShowNode(next);
    }

    [ExternallyVisible]
    public void OnChoiceAClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceAGoto);
    }

    [ExternallyVisible]
    public void OnChoiceBClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceBGoto);
    }

    private void TakeChoice(int goTo)
    {
        if (nodes == null || goTo < 0 || goTo >= nodes.Length) return;
        ShowNode(goTo);
    }

    private void ShowNode(int idx)
    {
        currentIndex = idx;
        revealed = false;
        revealStartTime = Time.time;

        DialogNode n = nodes[idx];
        if (speakerLabel != null) speakerLabel.text = n.speaker ?? "";
        if (textLabel != null) textLabel.text = "";

        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(false);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);

        if (choiceALabel != null) choiceALabel.text = n.choiceA ?? "";
        if (choiceBLabel != null) choiceBLabel.text = n.choiceB ?? "";
    }

    private void EndReveal()
    {
        revealed = true;
        DialogNode n = nodes[currentIndex];
        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(hasChoices);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);
    }
}
```

## Katso myös

[Tiedostotallennustila](../../file-storage.md) auttaa lisäämään edistymisen tallennuksen. [Tapahtumat](../../events.md) luettelee tapahtumat, joita voit käyttää korutiinien sijaan.
