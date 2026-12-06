---
title: CCK 4.0.0:n WASM-julkaisuversiot
description: CCK:n WASM-julkaisuversiot buildista 4.0.0 Release-WASM.28 buildiin Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Sivu kattaa CCK 4.0.0:n `Release-WASM.N`-buildit. Jakson merkittävin muutos oli serialisoinnin uudistus buildissa Release-WASM.32.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

Tämä oli ensimmäinen build, joka julkaistiin nimellä `CCK_4.0.0_Release-WASM.28.unitypackage` ilman `Preview.N`-etuliitettä. Julkaisuilmoituksessa ei kerrottu haaraa eikä koontitunnusta.

**Kehittäjän ilmoitus**

Poikkeusilmoitusten pitäisi nyt olla helpompia tulkita. Ajoympäristö käärii jokaisen poikkeuksen `ScriptException`-poikkeukseen, jonka `ToString` tuottaa aiempaa tarkemman tulosteen. Siitä käyvät ilmi lähdetiedoston polku, rivinumero, poikkeuksen aiheuttanut koodirivi ja kutsupinon kehykset.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[varmistettu]** Kun paketteja `CCK_4.0.0_Preview.27-WASM.27.unitypackage` ja `CCK_4.0.0_Release-WASM.28.unitypackage` verrataan, CCK:n lähdekoodin ainoa toimintaan vaikuttava muutos löytyy luokasta `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK-paketissa päivitetään vain kiinnitetty ajoympäristön moduuliversio. Poikkeukset kääritään automaattisesti ladattavassa WASM-moduulissa (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`), joten `ScriptException`-toteutusta ei ole CCK-paketin lähdekoodissa.

Muut tiiviste-erot syntyivät sidontojen uudelleenluonnissa, joka koski noin 194:ää `*Links`-tiedostoa sekä tiedostoa `RegisterLinks.TMPro`. Tiedostojen metatiedot muuttuivat, mutta niiden sisältö vastaa rivi riviltä WASM.27:ää. Kummassakin paketissa on edelleen samat 1 135 kohdetta, koska tiedostoja ei lisätty eikä poistettu.

**[ei ilmoitettu]** Paketin nimeämistapa muuttui muodosta `CCK_4.0.0_Preview.27-WASM.27.unitypackage` muotoon `CCK_4.0.0_Release-WASM.28.unitypackage`. Tämä on arkiston ensimmäinen build ilman `Preview.N`-etuliitettä, vaikka kehittäjä ei maininnut muutosta ilmoituksessa.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata julkaisi ilmoituksen 12.5.2026 mainitsematta haaraa tai koontitunnusta.

**Kehittäjän ilmoitus**

Poikkeusten käsittely korjattiin toimimaan myös projekteissa, joissa on paljon koodia.

Korjaus täydentää WASM.28:ssa käyttöön otettua `ScriptException`-toteutusta, jonka poikkeuskääre ei käsitellyt suuria vierasmoduuleja oikein.

**[varmistettu]** Pakettien `CCK_4.0.0_Release-WASM.28.unitypackage` ja `CCK_4.0.0_Release-WASM.29.unitypackage` vertailussa ainoa muuttunut tiedosto oli `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Tällä kertaa yhtäkään `*Links`-tiedostoa ei luotu uudelleen. Sidonnat vastaavat tavu tavulta WASM.28:aa, ja esimerkiksi `AnimatorLinks`-tiedoston tiiviste pysyi samana. Tiedostoja ei lisätty eikä poistettu, joten kummassakin paketissa on 1 135 kohdetta. Korjaus sisältyy kokonaisuudessaan ajoympäristön moduuliin `0.0.67`, jonka CCK määrittää käytettäväksi versioksi.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata julkaisi ilmoituksen 12.5.2026 noin kolme tuntia WASM.29:n jälkeen. Ilmoituksessa ei annettu haaraa eikä koontitunnusta.

**Kehittäjän ilmoitus**

Unityn matematiikkatyyppien käsittelystä korjattiin useita virheitä.

Korjaus koskee buildissa Preview.16-WASM.19 lisättyjä `Unity.Mathematics`-tyyppejä, kuten `float3` ja `quaternion`, joiden tietojen muuntaminen vierasmoduulin ja isännän välillä oli lakannut toimimasta oikein.

**[varmistettu]** Pakettien `CCK_4.0.0_Release-WASM.29.unitypackage` ja `CCK_4.0.0_Release-WASM.30.unitypackage` vertailusta näkyy sama kuin siirryttäessä buildista .28 buildiin .29. Ainoa muutos on luokassa `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Sidontoja ei luotu uudelleen eikä tiedostoja lisätty tai poistettu, joten kohteita on edelleen 1 135. Korjaus on ajoympäristön moduulissa `0.0.68`.

**[havaittu]** Ajoympäristön moduuli vaihtui buildeissa WASM.28, .29 ja .30 ensin versioon `0.0.66`, sitten versioon `0.0.67` ja lopuksi versioon `0.0.68`. CCK-paketin toimintaan vaikuttaa näissä buildeissa vain moduuliversion määrittävän rivin muutos, joten WASM.28:n [rajapinnan sidonnat](/wasm/api/bindings-surface/) pätevät myös buildeihin .29 ja .30. Alla käsiteltävä WASM.31 on ensimmäinen build .28:n jälkeen, jossa itse sidonnat muuttuivat.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKidin ilmoittama `feature_wasm`-haaran koontitunnus oli **23402374**.

**Kehittäjän ilmoitus**

Tyypit `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` ja `UnityEngine.WheelCollider` sekä attribuutti `UnityEngine.RequireComponent` saivat sidonnat. Unity-tapahtumat kytketään nyt oikein myös silloin, kun ominaisuus kuuluu suoraan kohteena olevalle `Behaviour`-komponentille. Käytännössä tämä koski ominaisuutta `enabled`. Useita tapahtumia, joille ei ole tukea, ei enää kytketä virheellisesti, vaan ne jäävät vaille vaikutusta.

**[varmistettu]** Pakettien `CCK_4.0.0_Release-WASM.30.unitypackage` ja `CCK_4.0.0_Release-WASM.31.unitypackage` vertailussa löytyi kolme lisättyä tiedostoa.

| Tiedosto | Huomautukset |
| --- | --- |
| `JointSpringLinks` | Luotu automaattisesti. Rekisteröidään metodilla `JointSpringLink.BindFunctions` luokassa `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Kirjoitettu käsin. Tässä tiedostossa sidotaan myös `WheelFrictionCurve`, joten erillistä `WheelFrictionCurve`-tiedostoa ei ole. |
| `WheelHitLinksManual` | Kirjoitettu käsin. Sisältää metodin `WheelCollider.GetGroundHit` palauttaman tietuerakenteen sidonnat. Tyyppiä **ei mainittu** kehittäjän ilmoituksessa, mutta se lisättiin samalla. |

Sidonnat kattavat nyt neljä uutta tyyppiä (`JointSpring`, `WheelCollider`, `WheelFrictionCurve` ja `WheelHit`), vaikka ilmoituksessa mainittiin vain kolme. [Rajapinnan sidontojen](/wasm/api/bindings-surface/) tyyppimäärä kasvoi 285:stä 289:ään.

Sidontojen uudelleenluonnin lisäksi lähdekoodin toimintaan tehtiin muutoksia. `WasmBuildProcessor` muuttui Unity-tapahtumien uudelleenkytkennän myötä. Luokissa `BindingManager`, `TypeMap` ja `WasmAccessManager` muutettiin uusien tyyppien ja `RequireComponent`-attribuutin rekisteröintiä ja käyttöoikeuksia. Myös `RegisterLinks.UnityEngine` ja `RegisterLinks.CVR` muuttuivat. Kokoonpanoon `Assembly-CSharp.dll` lisättiin CCK-komponentti `ABI.CCK.Components.CVRWheelController`, joka käyttää tyyppiä `WheelFrictionCurve`.

Kun uusia tyyppejä lisätään, tyyppitunnisteet muuttuvat. Siksi sidontageneraattori loi uudelleen 126 `*Links`-tiedostoa. Tiedostoja ei poistettu, ja kohteiden määrä kasvoi 1 135:stä 1 138:aan. CCK vaihtoi ajoympäristön moduulin versiosta `0.0.68` suoraan versioon **`0.0.71`**, sillä `0.0.69` ja `0.0.70` olivat sisäisiä kehitysversioita.

**[havaittu]** `WheelCollider` ja `WheelHit` käyttävät käsin kirjoitettuja sovitteita (`*LinksManual`), samoin kuin `Debug`, `GameObject`, `GraphicsBuffer` ja `Object`. Lähdekoodigeneraattori ei pysty luomaan näitä sidontoja automaattisesti. WheelColliderissa on esimerkiksi ylikuormitettuja metodeja ja `out`-parametreja, kuten metodissa `GetGroundHit(out WheelHit)`. Koska `RequireComponent` on attribuutti, se puuttuu kutsuttavien tyyppien luettelosta, mutta CCK tunnistaa sen nyt koonnin komponenttivaatimusten tarkistuksessa.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

Ilmoituksessa ei annettu `Build ID` -tunnusta. Koska ilmoituksen tarkka sanamuoto ei ole tallessa, osio perustuu WASM.31:n ja WASM.32:n pakettien vertailuun.

**Havaitut muutokset** perustuvat kokonaisuudessaan pakettien `CCK_4.0.0_Release-WASM.31.unitypackage` ja `CCK_4.0.0_Release-WASM.32.unitypackage` vertailuun.

**CCK:n perusversio vaihtui versiosta `4.0.0` versioon `4.0.1`** luokassa `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Staattisen ominaisuuden `CCK_UNITYPACKAGE_NAME` korvaa metodi `GetUnityPackageName(bool isWasm = false)`. Kun WASM-työkalut kutsuvat metodia, se lisää päätteen `_WASM`, ja se lisää päätteen `.<PreviewNumber>`, kun julkaisutyyppi on `Preview`. Seuraavan esiversion tiedostonimi voisi siis olla `CCK_WASM_4.0.1_Preview.1.unitypackage`, kun aiemmissa esiversioissa käytettiin muotoa `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Nykyiset `Release`-buildit noudattavat edelleen muotoa `CCK_4.0.0_Release-WASM.<n>.unitypackage`, koska ehdolla `ReleaseType == Release` käytetään tiedostonimeä ilman esiversion numeroa.

**`WasmSerializer` uudistettiin** noudattamaan Unityn tapaa verrata objektiviitteitä null-arvoon. Serialisoija käsittelee objektityyppiset kentät nyt seuraavasti.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

Alla käsiteltävä WASM.33 korvaa lauseen `return` lauseella `continue`. Aiempi toteutus käytti suoraa tyyppimuunnosta tyyppiin `UnityEngine.Object` ja vertailua `obj == null`. Tällöin Unityn käyttämä, tuhottua mutta yhä viitattua objektia edustava arvo pääsi serialisointiin virhettä ilmoittamatta.

**`WasmSerializedObject`-luokan rakenne uudistettiin** noin 40 rivin osalta. Viitteet ovat nyt kääreissä, kuten seuraava koontikäsittelijän muutos osoittaa.

**Viitteiden uudelleenkohdistus luokassa `WasmBuildProcessor`.** Taulukon `serializedObject.references[i]` alkiot ovat nyt kääreitä, jotka tarjoavat ominaisuuden `.Value`. Seuraava vertailu näyttää, miten koontikäsittelijä kohdistaa viitteen uudelleen.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Viite luetaan nyt laajempana tyyppinä `object`, minkä jälkeen koontikäsittelijä lukee instanssitunnisteen löydetystä `WasmBehaviour b` -komponentista ja asettaa viitteen ominaisuuden `.Value` kautta. Myös serialisoidun objektin lataavan ajoympäristön on luettava kenttä ominaisuuden `.Value` kautta.

**`CVRLineRendererHelper`-komponentin valikkoteksti korjattiin.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Valikkoteksti oli aiemmassa julkaisussa jäänyt kopioinnin jäljiltä samaksi kuin komponentilla `CVRLeg`.

**`WasmSourceGenerator.dll` päivitettiin.** Koska kyseessä on binääritiedosto, muutoksia ei voi tarkastella tekstivertailulla. Päivitys liittyy todennäköisesti uuteen `.Value`-ominaisuudella varustettuun kääreeseen ja serialisoinnin muutoksiin.

Uudelleenluonti muutti seuraavien tiedostojen tiivisteitä, vaikka yksikään koodirivi ei muuttunut. Tiedostot ovat `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` ja `CCK_CVRParameterStreamEditorEntries`.

CCK päivitti ajoympäristön moduulin versiosta `0.0.71` seuraavaan versioon **`0.0.72`**. Uudelleen luotiin 127 `*Links`-tiedostoa. Koska tiedostoja ei lisätty eikä poistettu, kohteita on yhä 1 138.

**[havaittu]** Uudelleenluonti ei lisännyt eikä poistanut `*Links`-tiedostoja, ja rajapinnan sidonnat vastaavat WASM.31:tä. WASM.31:n [rajapinnan sidontoja](/wasm/api/bindings-surface/) koskeva kuvaus kattaa edelleen samat 289 tyyppiä.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

WASM.32 sai pikakorjauksen. Ilmoituksessa ei annettu `Build ID` -tunnusta, eikä ilmoituksen tarkka sanamuoto ole tallessa.

**Havaitut muutokset** käyvät ilmi kahden tiedoston rivivertailusta.

**`WasmSerializer`-korjaus korvaa lauseen `return` lauseella `continue`.** Kun WASM.32 serialisoi taulukoita ja listoja, se käsitteli null-arvot silmukassa alkio kerrallaan lauseella `return`.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

`return` keskeytti koko listan serialisoinnin heti ensimmäisen null-alkion kohdalla, joten kaikki myöhemmät alkiot jäivät kirjoittamatta ilman virheilmoitusta. Jos taulukossa oli null-alkio, tallennusdata katkesi sen kohdalta. `continue` ohittaa vain kyseisen alkion. Tämä on käyttäjille näkyvin muutos buildeissa .32 ja .33, sillä juuri tämä virhe sai tallennusdatasta katoamaan alkioita .32-päivityksen jälkeen.

**`WasmBuildProcessor` serialisoi kaikki käyttäytymiskomponentit etukäteen ja hakee tallennetun tuloksen kullekin kohteelle.** Aiemmin serialisointikutsu tehtiin erikseen jokaiselle kohteelle.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Nyt koontikäsittelijä hakee tuloksen komponentin instanssitunnisteella.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Koontikäsittelijä serialisoi kunkin käyttäytymiskomponentin täsmälleen kerran ja käyttää samaa tulosta uudelleen. Näin ylimääräinen työ jää pois ja tulos on kaikille kohteille sama, vaikka serialisoijan tila voisi muuten tuottaa eri kerroilla eri tuloksen.

**[varmistettu]** Ajoympäristön moduuliversioksi jäi **`0.0.72`**, sillä `WasmBuildUtility` ei muuttunut. WASM.33 korjaa vain CCK:n editoritoimintoja, joten korjausten käyttöön ei tarvita uutta ajoympäristön buildia.

**[havaittu]** Rajapinnan sidonnat vastaavat buildeja WASM.31 ja .32, joten Rajapinnan sidonnat -sivun kuvaus pätee edelleen.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata julkaisi ilmoituksen 13.6.2026 mainitsematta koontitunnusta.

**Kehittäjän ilmoitus**

`UnityEngine.AnimationCurve` serialisoituu nyt oikein. Muutos rikkoo yhteensopivuuden, joten kaikki WASM-sisältö on koottava uudelleen.

Päivitys muutti kahta tiedostoa.

**[varmistettu]** **`AnimationCurve`- ja `Gradient`-viitteiden serialisointi toimii nyt oikein.** `WasmSerializedObject.ReferenceEntry` sisältää omat `[SerializeField]`-kentät tyypeille `AnimationCurve` ja `Gradient` sekä kaksi uutta `ReferenceKind`-arvoa. Aiemmin nämä arvot menivät hallituille objekteille tarkoitettuun `[SerializeReference]`-kenttään, johon Unity ei tallenna kyseisiä tyyppejä. Lähdekoodin kommentissa puhutaan jälleen Unityn erikoistapauksista. Korjaus estää `WasmBehaviour`-komponentin animaatiokäyrä- ja liukuvärikenttiä jäämästä tyhjiksi ajon aikana.

CCK päivitti ajoympäristön moduulin versiosta `0.0.72` versioon **`0.0.73`**.
