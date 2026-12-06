---
title: Visuaalinen romaani tai kuvakäsikirjoitus
description: Maailmaan sijoitettava pieni tarinamoottori, joka näyttää dialogin merkki kerrallaan ja tarjoaa haarautumiskohdissa kaksi vaihtoehtoa.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Tällä pienellä tarinamoottorilla voi rakentaa maailmaan visuaalisen romaanin tai kuvakäsikirjoituksen, jossa dialogi haarautuu pelaajan valintojen mukaan. Tarina määritellään Inspectorissa `DialogNode`-tietuerakenteiden taulukkona. Dialogisolmu sisältää puhujan ja tekstin sekä tiedon siitä, mihin solmuun tarina oletuksena jatkuu. Kummallakin vaihtoehdolla on oma teksti ja kohdeindeksi, joka kertoo, mihin solmuun valinta johtaa.

Kun skripti on näyttänyt tekstin merkki kerrallaan, se näyttää joko jatkopainikkeen tai kahden vaihtoehdon valintapaneelin sen mukaan, onko solmussa valintoja. Dialogi toimii paikallisesti skenessä ilman tallennusta tai verkkoliikennettä.

## Skenen asetukset [#scene-setup]

Luo maailmaan Canvas-objekti ja lisää siihen taulukossa kuvatut osat.

| Osa | Käyttötarkoitus |
| --- | --- |
| `speakerLabel` (TMP) | Näyttää puhujan. |
| `textLabel` (TMP) | Näyttää dialogin tekstin vähitellen. |
| `continuePanel` | Sisältää `Advance`-painikkeen (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Sisältää kaksi painiketta, joiden tekstikentät ovat `choiceALabel` ja `choiceBLabel`. Kytke painikkeet metodeihin `OnChoiceAClicked` ja `OnChoiceBClicked`. |

Liitä `VisualNovel`-komponentti maailman juuriobjektiin ja kokoa tarina komponentin `nodes[]`-taulukkoon. Täytä jokaiselle solmulle `speaker` ja `text`. Aseta `nextDefault`, jos tarina jatkuu suoraan seuraavaan solmuun. Täytä haarautumiskohdissa kentät `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto`.

## Dialogisolmun rakenne [#shape]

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

Alla on esimerkkejä siitä, miten dialogisolmujen kentät täytetään Unityn Inspectorissa.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Dialogin eteneminen [#code-highlights]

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

Jos tekstin näyttäminen on vielä kesken, `OnAdvanceClicked` näyttää sen heti kokonaan. Kun koko teksti on jo näkyvissä, sama metodi siirtyy kentän `nextDefault` osoittamaan solmuun. Metodit `OnChoiceAClicked` ja `OnChoiceBClicked` siirtyvät siihen solmuun, johon valitun vaihtoehdon kohdeindeksi osoittaa. Kaikki kolme metodia ovat `public`, ja ne on merkitty `[ExternallyVisible]`-attribuutilla, koska painikkeet kutsuvat niitä UnityEvent-tapahtumien kautta.

CCK:n lähdekoodigeneraattori tuottaa `DialogNode`-tietuerakenteelle serialisointikoodin, koska rakenne sisältää merkkijonoja. Määrittele tyyppi avainsanalla `partial`, jotta CCK voi liittää generoimansa osan samaan tyyppiin.

Esimerkin lähdekooditiedosto on `examples/world/VisualNovel.cs`.

## Käytännön ohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Säilytä koko dialogi Inspectorissa yhtenä `DialogNode[]`-taulukkona, jolloin tekstiä ei tarvitse jäsentää ajon aikana eikä tiedostoa tarvitse lukea solmu kerrallaan. Dialogi on käytännössä staattinen resurssi, jonka lataaminen ajon aikana `FileStorage`-rajapinnalla vaatisi käyttäjän myöntämän käyttöoikeuden ja jokaisella lukukerralla isäntäkutsun.

Skripti laskee näkyviin tulevien merkkien määrän kuluneesta ajasta. Se lukee arvon `Time.time` metodissa `Update` ja vähentää siitä tallennetun aloitusajan `revealStartTime`. Lasku on kevyt, eikä kellon ajautuminen pelikerran aikana juuri vaikuta tekstin näyttötahtiin. Unityn korutiineja ei voi käyttää, koska `StartCoroutine` ei kuulu rajapinnan sidontoihin. Kun tekstiä tuodaan näkyviin, `Substring` varaa muistia kerran ruutua kohti. Tällainen varaus on kevyt, mutta vältä muiden merkkijonojen luomista samassa vaiheessa.

Merkitse `currentIndex` `[WasmSerialized]`-attribuutilla, jotta aloitussolmun voi asettaa testauksen ajaksi Inspectorissa. Tarkista ennen siirtymää, että kenttien `nextDefault`, `choiceAGoto` ja `choiceBGoto` indeksit ovat vähintään nolla ja pienempiä kuin `nodes.Length`. Jos indeksi on virheellinen, skripti ei siirry uuteen solmuun eikä ilmoita virheestä.

Käytä pysyvää tunnistetta, jos dialogin haarautuminen riippuu käyttäjästä. Älä tunnista käyttäjää metodilla `Player.GetUsername()`, sillä sen palauttama nimi voi muuttua. Käytä käyttäjäkohtaiseen tallennukseen metodia `Player.GetUserId()`, joka edellyttää `AccessUserIdentity`-käyttöoikeutta, tai suoraan `FileStorage`-rajapintaa, jonka tallennukset ovat jo valmiiksi käyttäjäkohtaisia.

## Tarkistin [#validator]

Liitä `VisualNovel.cs` [skriptien tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Koska dialogi toimii kokonaan paikallisesti, skriptissä ei määritellä pelitapahtumia.

## Laajennusideat [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Ääni jokaiselle repliikille | Lisää `AudioClip`-kenttä rakenteeseen `DialogNode` ja toista äänileike metodissa `ShowNode`. |
| Hahmokuvat | Lisää `Sprite`-kenttä ja aseta sen arvo hahmokuvalle varatun `UnityEngine.UI.Image`-komponentin kuvaksi. |
| Edistymisen tallennus | Käytä [joutopelin](idle.md) tallennusmallia, jotta peli muistaa viimeksi nähdyn solmun pelikertojen välillä. |
| Haarautuminen lippujen perusteella | Lisää `bool[] flags` tilan seurantaan ja lisää ehdolliset `goto`-siirtymät metodiin `TakeChoice`. |
| Muotoiltu teksti | TMP tukee tekstin sisäisiä tunnisteita. Muotoile yksittäisiä sanoja lisäämällä solmun tekstiin `<color>`- ja `<b>`-tunnisteita. |

## Koko lähdekoodi [#full-source]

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

## Aiheesta lisää [#related]

Ohje edistymisen tallentamiseen löytyy [tiedostotallennuksen kuvauksesta](../../file-storage.md). Korutiinien tilalla käytettävät tapahtumat luetellaan [Tapahtumat-sivulla](../../events.md).
