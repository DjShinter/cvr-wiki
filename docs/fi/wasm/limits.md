---
title: Rajoitukset
description: "ChilloutVR:n WASM-skriptien aika-, muisti-, tallennus- ja tiedonsiirtorajat, niiden ylitysten seuraukset ja Unity-kutsujen rajoitukset tai estot."
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "10ec856e43ee"
---

Skriptien toimintaa rajoittavat kutsukohtainen suoritusaika, riskialttiimpien Unity-kutsujen suojaukset, maailmakohtainen tallennuskiintiö ja sisältökohtainen verkkoliikenteen budjetti. Tällä sivulla esitellään raja-arvot, niiden ylittämisen seuraukset ja keinot pysyä rajoissa.

## Laskentabudjetti [#compute-budget]

Kullakin ladatulla sisällön kopiolla (maailmalla, jokaisella maailmaan tuodulla propilla ja jokaisella avatarilla) on aikavaranto, jonka kaikki sen käyttäytymiskomponentit jakavat. Jokainen skriptikutsu kuluttaa varantoa, olipa kyseessä `Update`, fysiikan takaisinkutsu, pelaajatapahtuma tai vastaanotettu viesti. Aika mitataan skriptin koodiin siirtymisestä siihen, kun kutsu palaa. Myös skriptin tekemissä Unity- ja CVR-kutsuissa kulunut aika lasketaan mukaan.

| Asetus | Maailma | Prop tai avatar |
| --- | --- | --- |
| Täysi aikavaranto | 10 000 ms | 500 ms |
| Varannon täydentymisnopeus | 200 ms sekunnissa | 50 ms sekunnissa |
| Kutsun käytettävissä oleva vähimmäisaika | 10 ms | 2 ms |
| Kutsun käytettävissä oleva enimmäisaika | 200 ms | 50 ms |

Ennen jokaista kutsua aikavaranto täydentyy edellisestä kutsusta kuluneen ajan mukaan, enintään täyteen määrään asti. Kutsun käytettävissä on varannossa jäljellä oleva aika, kuitenkin vähintään taulukon vähimmäisaika ja enintään sen enimmäisaika. Lopuksi varannosta vähennetään kutsuun kulunut aika. Käytännössä maailmaskripti voi käyttää laskentaan noin 200 ms sekunnissa (20 %) ja propin tai avatarin skripti noin 50 ms sekunnissa (5 %). Jos skripti kuluttaa aikaa nopeammin, varanto ehtyy ja seuraavien kutsujen käytössä on vain vähimmäisaika.

Ensimmäinen ruutu on poikkeus. Ennen kuin sisällön ensimmäinen fysiikkaruutu on käsitelty, kutsu voi käyttää koko aikavarannon ilman kutsukohtaista ylärajaa. Käyttäytymiskomponenttien luomiseen, niiden kenttäarvojen palauttamiseen ja ensimmäisiin tapahtumiin voi siis kulua maailmassa enintään 10 s ja propissa tai avatarissa 0,5 s.

### Kutsun aikarajan ylittämisen seuraukset [#what-a-call-that-runs-over-does]

Peli keskeyttää kutsun ja lokissa näkyy `TrapException`. Seuraukset riippuvat siitä, milloin raja ylittyi.

| Ajankohta | Seuraukset |
| --- | --- |
| Käyttäytymiskomponenttien luomisen ja niiden tallennettujen kenttäarvojen palauttamisen aikana | Lokissa näkyy `WasmVM threw a trap exception:` ja virheen syy. Peli merkitsee sisällön skriptit kaatuneiksi, eikä yksikään sen käyttäytymiskomponentti enää saa tapahtumia. |
| Missä tahansa myöhemmässä tapahtumassa | Lokissa näkyy `TrapException`. Peli jatkaa sisällön kutsumista, mutta kesken skriptikoodin suorituksen pysähtynyt moduuli ei palaudu toimintakuntoon. Jokainen myöhempi kutsu sisältöön epäonnistuu heti uuteen `TrapException`-poikkeukseen, joten sisällön skriptit toimivat jälleen vasta, kun sisältö ladataan uudelleen. Keskeytyneen kutsun tekemät päivitykset jäävät kesken. |

Skriptikoodin käsittelemätön poikkeus toimii eri tavalla. Peli käsittelee poikkeuksen tapahtuman lopussa, kirjaa sen lokiin ja jatkaa suoritusta (katso [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md#exceptions-in-your-script)). Pysäytä tarvittaessa sisällön skriptit tarkoituksella kutsumalla metodia `CVRUtils.CrashVM()` nimiavaruudesta `CVR`. Lokissa näkyy `Purposely crashing the WasmVM.`, eikä yksikään sisällön käyttäytymiskomponentti enää saa tapahtumia. `CVRUtils` on käytettävissä vain WASM-buildissa. Se puuttuu CCK:n rajapintakopiosta, jota vasten Unity kääntää skriptit. Sijoita siksi kutsu ehdon `#if CVR_SCRIPTING_ENVIRONMENT` sisään.

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Fysiikan päivitystaajuus [#physics-rate]

`FixedUpdate` ei toimi Unityn tavanomaisella 50 askeleen sekuntinopeudella. Peli määrittää arvon `Time.fixedDeltaTime` VR-tilassa VR-lasien virkistystaajuuden ja työpöytätilassa ruutunopeusrajan perusteella (144, jos rajaa ei ole). Fysiikka-askelia on 30:stä 144:ään sekunnissa, ja peli pienentää taajuutta portaittain, kun ruutujen käsittely kestää pidempään. Taajuus vaihtelee pelaajittain ja voi muuttua pelin aikana, joten lue `Time.fixedDeltaTime` suoraan.

## Säikeet ja muisti [#threads-and-memory]

Skriptit toimivat yhdessä säikeessä. Työsäikeitä ei ole, ja `async`-koodin suoritus jatkuu samassa säikeessä, joten `await` ei mahdollista rinnakkaista laskentaa.

Peli ei aseta skriptille omaa muistirajaa. Skriptin varaamaa muistia ei palauteta sisällön ollessa ladattuna, vaikka roskienkeruu vapauttaisi sen skriptin sisällä. Siksi suuri kerrankin varattu taulukko pitää muistin varattuna koko istunnon ajan.

## Suojaukset [#guards]

Peli tarkistaa sellaisten Unity-kutsujen argumentit, jotka voivat haitata peliä tai muuta sisältöä. Estetty kutsu aiheuttaa skriptissä poikkeuksen ja taulukossa ilmoitetun virheviestin (lokissa poikkeuksen nimi on `InvalidOperationException`. Sivun kohta [Skriptin poikkeukset](errors-and-debugging.md#exceptions-in-your-script) näyttää, miten poikkeus käsitellään). Jos arvo rajataan sallitulle välille, peli muuttaa sitä ilman virhettä. Useimmat näistä kutsuista ovat muutenkin käytettävissä vain maailmoissa.

| Kutsut | Rajoitus | Virheviesti estetyssä kutsussa |
| --- | --- | --- |
| Tekstuurien ja renderöintitekstuurien luominen | Enintään 16 384 pikseliä sivua kohti ja 1 GiB tekstuuria kohti | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` tai `RenderTexture size is too large: ...` |
| Tekstuurien luominen argumentilla `createUninitialized: true` | Estetty | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Vain tunnisteet, jotka `Shader.PropertyToID` palautti nimelle, jonka alussa on `_CCK`, `_AudioTexture` tai `_Udon` | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Arvon `Physics.gravity` tai `Physics2D.gravity` asettaminen | Vektorin pituus enintään 1 000 ja äärellinen | `Physics.gravity magnitude is capped at 1000.` (tai `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, NavMeshin aluekustannukset ja `NavMesh.avoidancePredictionTime` | Arvojen on oltava äärellisiä. Varjoetäisyys rajataan alueelle 0...10 000, kaskadien jakokohdat alueelle 0...1 ja ennakointiaika alueelle 0...60 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Tason tai alueen indeksi 0:sta 31:een | `Layer index must be 0..31.` tai `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Vain kyseisen maailman skriptien luomat agenttiasetukset | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | Maskista poistetaan aina tasot 13, 14 ja 15 | Ei virheviestiä, arvo muuttuu |
| `AudioClip.Create` | 1...8 kanavaa, 1 000...192 000 Hz, vähintään yksi näyte, näytteiden ja kanavien määrän tulo enintään 48 000 000 | `AudioClip.Create: invalid length/channels/frequency.` tai `AudioClip.Create: clip is too large to be created at runtime.` |

Skriptin metodilla `AddComponent` lisäämät äänilähteet ohjataan pelin maailman äänitehosteiden mikseriin. `AudioSource.PlayClipAtPoint` tuottaa maailmaskriptissä maailman ääntä ja muissa skripteissä propin ääntä.

Kun maailman lataus puretaan, peli kumoaa maailmaskriptien globaalit muutokset. Arvo `Time.timeScale` palautuu arvoon 1 ja painovoima arvoon `(0, -9.81, 0)`. Peli palauttaa 2D-tasojen törmäysmaskien ja varjoasetusten oletusarvot sekä nollaa skriptin kirjoittamat globaalit varjostinominaisuudet. Peli vapauttaa myös skriptin käytössä olleet väliaikaiset renderöintitekstuurit ja poistaa sen luomat NavMesh-tiedot, linkit ja agenttiasetukset.

## Tiedostotallennus [#file-storage]

Koko rajapinta kuvataan sivulla [Tiedostotallennus](file-storage.md).

| Rajoitus | Arvo |
| --- | --- |
| Tallennuskiintiö | Pelaajan käyttöoikeussivulla valitsema määrä. Kiintiö on 4 Mt, jos pelaaja hyväksyi pyynnön oletusarvon, ja 0, jos pelaaja ei ole vastannut pyyntöön. Jokainen tallennettu tiedosto kuluttaa kiintiötä tietosisältönsä ja nimensä verran sekä 129 tavua lisää. Kiintiön ylittävä kirjoitus aiheuttaa poikkeuksen, eikä mitään kirjoiteta. |
| Tiedostot | 1 000 maailmaa kohti, pelin oma indeksitiedosto mukaan lukien. |
| Tiedostonimet | Enintään 100 ASCII-merkkiä. Windowsin tiedostonimissä kielletyt merkit eivät ole sallittuja. |
| Käyttöalue | Vain maailmaskripteissä, kun pelaaja on myöntänyt File Storage -käyttöoikeuden. Tiedoston luominen edellyttää nykyisessä peliversiossa myös Read User Files -käyttöoikeutta. |

## Verkkoliikenne [#networking]

Sivulla [Verkkoliikenne](networking.md) kuvataan, miten nämä rajat vaikuttavat lähetysjonoon ja erälähetykseen. Kullakin sisällön ladatulla kopiolla on oma budjettinsa.

| Rajoitus | Arvo | Seuraukset rajan ylittyessä |
| --- | --- | --- |
| Viestin koko | 8 113 tavua sisältöä | Viesti hylätään kutsun `SendMessage` yhteydessä ilman virhettä |
| Jatkuva lähetysnopeus | 8 kt sekunnissa | Viestit jäävät odottamaan jonoon |
| Lähetyspiikki | 32 kt | Viestit odottavat, kunnes lähetysvaranto täydentyy |
| Jono | 256 kt | Uudet viestit hylätään ilman virhettä |

## Ensimmäinen koonti ja lataus [#startup-cost]

Ensimmäisellä koontikerralla CCK lataa koneelle .NET SDK:n, WASI SDK:n ja CCK:n WASM-moduulin CVR:n koontityökalujen kansioon. Myöhemmät koonnit käyttävät samoja tiedostoja. Peli puolestaan kääntää moduulin sisällön ensimmäisellä latauskerralla ja tallentaa tuloksen välimuistiin. Seuraavilla latauskerroilla peli käyttää välimuistia, mikä nopeuttaa latausta huomattavasti.

## Rajoissa pysyminen [#staying-inside-the-limits]

| Vältä | Syy ja vaihtoehto |
| --- | --- |
| Pitkiä silmukoita yhdessä tapahtumassa | Propeissa ja avatareissa kutsun ehdoton yläraja on 50 ms, ja tyhjällä aikavarannolla käytettävissä on vain 2 ms. Jaa työ usealle ruudulle. |
| Suurten taulukoiden varaamista joka ruudussa | Varatun muistin määrä kasvaa, eikä muistia palauteta. Varaa taulukot kerralla ja käytä niitä uudelleen. |
| Lukuisia Unity- tai CVR-kutsuja jokaista käyttäytymiskomponenttia kohti joka ruudussa | Jokainen kutsu siirtää suorituksen peliin. Säilytä arvot välimuistissa ja tee työ erissä (katso [Suorituskyky](performance.md)). |
| Jokaisen pelaajan tietojen kyselyä joka ruudussa | Ylläpidä omaa luetteloa tapahtumien `OnPlayerJoined` ja `OnPlayerLeft` perusteella. |
| Tilan lähettämistä joka ruudussa | Lähetä tila sen muuttuessa ja pidä usein lähetettävät viestit pieninä. |

## Aiheesta lisää [#related]

[Suorituskyky](performance.md) käsittelee laskentabudjetissa pysymistä, [Ajonaikainen elinkaari](runtime-lifecycle.md) luettelee sitä kuluttavat kutsut ja [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md) näyttää näistä rajoituksista johtuvat lokirivit.
