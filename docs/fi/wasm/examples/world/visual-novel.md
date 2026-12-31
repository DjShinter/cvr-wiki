---
title: Visuaalinen romaani tai kuvakäsikirjoitus
description: Pieni haarautuvien visuaalisten romaanien tarinamoottori maailmoihin. Teksti tulee näkyviin merkki kerrallaan, ja haarautumiskohdissa on kaksi vaihtoehtoa.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Pienellä tarinamoottorilla voi toteuttaa haarautuvan dialogin esimerkiksi maailmaan sijoitettavassa visuaalisessa romaanissa tai kuvakäsikirjoituksessa. Tarina muodostuu Inspectorissa muokattavasta `DialogNode`-tietuerakenteiden taulukosta. Kussakin dialogisolmussa määritellään puhuja, teksti, oletusarvoinen seuraava solmu sekä kahden vaihtoehdon tekstit ja indeksit, jotka osoittavat vaihtoehtoja vastaaviin solmuihin. Skripti tuo tekstin näkyviin merkki kerrallaan ja näyttää sitten joko jatkopainikkeen tai kahden vaihtoehdon valintapaneelin sen mukaan, sisältääkö nykyinen solmu valintoja. Kaikki tapahtuu paikallisesti skenessä ilman tallennusta tai verkkoliikennettä, joten jokainen pelaaja lukee tarinaa omaan tahtiinsa. Skripti on tehty maailmaa varten, mutta se toimii myös propissa, sillä se ei käytä pelkästään maailmoissa saatavilla olevia toimintoja.

## Skenen asetukset [#scene-setup]

Luo maailmaan Canvas-objekti, jossa on seuraavat osat.

| Osa | Käyttötarkoitus |
| --- | --- |
| `speakerLabel` (TMP) | Puhuja. |
| `textLabel` (TMP) | Vähitellen näkyviin tuleva dialogin teksti. |
| `continuePanel` | Sisältää `Advance`-painikkeen (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Kaksi painiketta, joiden tekstikentät ovat `choiceALabel` ja `choiceBLabel`. Kytke painikkeet metodeihin `OnChoiceAClicked` ja `OnChoiceBClicked`. |

Määritä painikkeiden kutsut niiden On Click () -luetteloissa. Lisää sitten `VisualNovel`-komponentti maailman GameObjectiin, vedä tekstikentät ja paneelit niille tarkoitettuihin kenttiin ja rakenna tarina komponentin `Nodes`-taulukkoon. Kussakin solmussa on kentät `speaker` ja `text` sekä joko suoraan seuraavaan solmuun johtava `nextDefault` tai haarautumisen määrittävät kentät `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto`.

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

Seuraavassa on muutama esimerkki Unityn Inspectorissa määriteltävistä solmuista.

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

`OnAdvanceClicked` tuo koko tekstin heti näkyviin, jos sen näyttäminen on kesken. Muussa tapauksessa se siirtyy kentän `nextDefault` osoittamaan solmuun. `OnChoiceAClicked` ja `OnChoiceBClicked` siirtyvät valintaa vastaavan indeksin osoittamaan solmuun. Kaikki kolme metodia ovat `public`, ja niillä on `[ExternallyVisible]`-attribuutti, koska painikkeet kutsuvat niitä UnityEvent-tapahtumien kautta.

CCK generoi koodin, jolla `DialogNode`-tietuerakenteen Inspector-arvot tallennetaan, joten määrittele se avainsanalla `partial` kuten itse käyttäytymiskomponenttikin. Ilman avainsanaa `partial` skripti kääntyy edelleen, mutta tietuerakenteen tallennuskoodia ei generoida. Heti kun `Nodes`-taulukossa on alkio, CCK:n koonti keskeytyy Inspector-arvojen tallennuksessa poikkeukseen `InvalidCastException`.

Lähdekoodin voi myös ladata tiedostona [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Käytännön ohjeet ja tavalliset virheet [#tips-and-common-mistakes]

Pidä kaikki dialogi Inspectorissa yhtenä `DialogNode[]`-taulukkona, jolloin tekstiä ei tarvitse jäsentää ajon aikana eikä tiedostoja lukea solmu kerrallaan. Käytännössä kyse on staattisesta resurssista, jonka lataaminen ajon aikana `FileStorage`-rajapinnasta edellyttäisi pelaajan myöntämää käyttöoikeutta ja tiedoston lukemista jokaisen solmun kohdalla.

Skripti laskee kuluneen ajan käyttämällä arvoa `Time.time` metodissa `Update` ja vähentämällä siitä tallennetun aloitusajan `revealStartTime`. Laskenta on kevyt, eikä kellon ajautuminen pelikerran aikana vaikuta olennaisesti tekstin näyttötahtiin. Unityn korutiineja ei voi käyttää tässä, koska `StartCoroutine` ei ole skriptien käytettävissä. `Substring` tekee tekstin näyttämisen aikana yhden muistivarauksen ruutua kohti. Se on hyväksyttävää, mutta vältä ylimääräisiä merkkijonojen muistivarauksia.

Määrittele `currentIndex` attribuutilla `[SerializeField]`, jotta aloitussolmun voi valita Inspectorissa testauksen ajaksi. Nykyisessä esimerkissä kentällä on attribuutti `[WasmSerialized]`, joten Unity ei näytä kenttää ja tarina alkaa aina solmusta 0. Tarkista ennen siirtymää kentät `nextDefault`, `choiceAGoto` ja `choiceBGoto` suhteessa arvoon `nodes.Length`, sillä virheellisen indeksin kohdalla skripti ei tee mitään eikä ilmoita virheestä.

Jos tarina haarautuu käyttäjän mukaan, älä käytä metodia `Player.GetUsername()`, koska sen palauttama nimi voi muuttua. Käytä käyttäjäkohtaiseen tallennukseen metodia `Player.GetUserId()` (edellyttää `AccessUserIdentity`-käyttöoikeutta) tai suoraan `FileStorage`-rajapintaa, jonka tallennukset ovat jo käyttäjäkohtaisia.

## Testaus [#test-it]

Käytä CCK:n koontityökalun Build & Test -toimintoa. Ensimmäisen solmun teksti tulee näkyviin merkki kerrallaan. Paina jatkopainiketta kerran, niin koko teksti tulee heti näkyviin, ja uudelleen, niin tarina etenee. Valintoja sisältävässä solmussa näkyvät molemmat valintapainikkeet, ja kumpikin johtaa omaan solmuunsa. Jos painikkeesta ei tapahdu mitään, tarkista, että sen kohdeindeksi on taulukon rajojen sisällä.

## Tarkistin [#validator]

Liitä `VisualNovel.cs` [skriptien tarkistimeen](../../validator.mdx) ja valitse kontekstiksi **World**. Skripti ei määrittele pelitapahtumia, koska dialogi toimii kokonaan paikallisesti.

## Laajennusideat [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Ääni jokaiselle repliikille | Lisää `AudioClip`-kenttä tietuerakenteeseen `DialogNode` ja toista äänileike metodissa `ShowNode`. |
| Hahmokuvat | Lisää `Sprite`-kenttä ja aseta se hahmokuvalle varatun `UnityEngine.UI.Image`-komponentin kuvaksi. |
| Edistymisen tallennus | Hyödynnä [joutopelin](idle.md) tallennusmallia, jotta viimeksi nähty solmu säilyy muistissa pelikertojen välillä. |
| Haarautuminen lippujen perusteella | Lisää tilan seurantaan `bool[] flags` ja ehdolliset `goto`-siirtymät metodiin `TakeChoice`. |
| Muotoiltu teksti | TMP tukee tekstin sisäisiä tunnisteita, joten muotoile yksittäisiä sanoja lisäämällä solmun tekstiin tunnisteita `<color>` / `<b>`. |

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

[Tiedostotallennus](../../file-storage.md)-sivusta on apua edistymisen tallennuksen lisäämisessä. [Tapahtumat](../../events.md)-sivulla luetellaan tapahtumat, joita voi käyttää korutiinien sijaan.
