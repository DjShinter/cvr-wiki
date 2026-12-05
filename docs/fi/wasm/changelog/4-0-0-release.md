---
title: Version 4.0.0 julkaisuversiot
description: CCK:n WASM-koontiversiot versiosta 4.0.0 Release-WASM.28 versioon Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Tällä sivulla ovat CCK 4.0.0:n `Release-WASM.N`-koontiversiot. Suurin muutos tehtiin versiossa Release-WASM.32, jossa serialisointi uudistettiin.

## 4.0.0-Release-WASM.28

Ensimmäinen koontiversio, joka julkaistiin tiedostonimellä `CCK_4.0.0_Release-WASM.28.unitypackage` (ilman `Preview.N`-etuliitettä). Ilmoituksessa ei kerrottu haaraa eikä koontitunnusta.

**Kehittäjän ilmoitus:** Poikkeusilmoituksista saattaa nyt saada selvää. Kaikki poikkeukset kääritään nyt `ScriptException`-poikkeukseen, jonka `ToString` antaa tarkemmat tiedot. Tulosteessa näkyvät lähdetiedoston polku, rivinumero, virheen aiheuttanut lähdekoodirivi ja kutsupinon kehykset:

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[varmistettu]** Pakettien `CCK_4.0.0_Preview.27-WASM.27.unitypackage` ja `CCK_4.0.0_Release-WASM.28.unitypackage` vertailussa ainoa toimintaan vaikuttava muutos CCK:n lähdekoodissa löytyi luokasta `WasmBuildUtility`:

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK kiinnittää uuden ajoympäristön moduuliversion. Poikkeusten kääriminen tapahtuu automaattisesti ladattavassa WASM-moduulissa (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`), joten CCK-paketin lähdekoodista ei löydy `ScriptException`-toteutusta.

Muut sisältötiivisteiden erot (noin 194 `*Links`-tiedostoa sekä `RegisterLinks.TMPro`) syntyivät, kun sidonnat luotiin uudelleen. Rivit ovat samoja kuin WASM.27:ssä, ja ainoastaan tiedostojen metatiedot muuttuivat. WASM.27:n ja WASM.28:n välillä ei lisätty eikä poistettu tiedostoja. Kummassakin paketissa on 1135 kohdetta.

**[ei ilmoitettu]** Paketin nimi vaihtui nimestä `CCK_4.0.0_Preview.27-WASM.27.unitypackage` nimeen `CCK_4.0.0_Release-WASM.28.unitypackage`. Kehittäjän ilmoituksessa ei mainittu muutosta, mutta tämä on arkiston ensimmäinen koontiversio ilman `Preview.N`-etuliitettä.

## 4.0.0-Release-WASM.29

Exterrata julkaisi ilmoituksen 2026-05-12. Haaraa tai koontitunnusta ei ilmoitettu.

**Kehittäjän ilmoitus:** Korjattiin poikkeusten käsittely, joka hajosi, jos projektissa oli liikaa koodia.

Korjaus jatkoi WASM.28:ssa aloitettua `ScriptException`-työtä. Suuret vierasmoduulit aiheuttivat virheen uudessa poikkeuskääreessä.

**[varmistettu]** Pakettien `CCK_4.0.0_Release-WASM.28.unitypackage` ja `CCK_4.0.0_Release-WASM.29.unitypackage` vertailussa ainoa muuttunut tiedosto on `WasmBuildUtility`:

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Tällä kertaa `*Links`-tiedostoja **ei luotu uudelleen lainkaan**. Sidonnat ovat tavu tavulta samat kuin WASM.28:ssa. Esimerkiksi `AnimatorLinks`-tiedoston tiiviste on ennallaan. Tiedostoja ei lisätty eikä poistettu, ja kummassakin paketissa on 1135 kohdetta. Koko korjaus on ajoympäristön moduulissa `0.0.67`. CCK käyttää nimenomaan tätä versiota.

## 4.0.0-Release-WASM.30

Exterrata julkaisi ilmoituksen 2026-05-12, noin kolme tuntia WASM.29:n jälkeen. Haaraa tai koontitunnusta ei ilmoitettu.

**Kehittäjän ilmoitus:** Korjattiin useita Unityn matematiikkatyyppien toiminnassa olleita virheitä.

Korjaus koskee versiossa Preview.16-WASM.19 lisättyjä `Unity.Mathematics`-tyyppejä, kuten `float3` ja `quaternion`. Näiden tyyppien tietojen muuntaminen vierasmoduulin ja isännän välillä oli lakannut toimimasta oikein.

**[varmistettu]** Pakettien `CCK_4.0.0_Release-WASM.29.unitypackage` ja `CCK_4.0.0_Release-WASM.30.unitypackage` vertailu näyttää samalta kuin siirtymä versiosta .28 versioon .29. Ainoa muutos on luokassa `WasmBuildUtility`:

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Sidontaluokkia ei luotu uudelleen eikä tiedostoja lisätty tai poistettu. Paketissa on 1135 kohdetta. Korjaus on ajoympäristön moduulissa `0.0.68`.

**[havaittu]** WASM.28, .29 ja .30 päivittävät kukin vain ajoympäristön moduulin (versiosta `0.0.66` versioon `0.0.67` ja sitten versioon `0.0.68`). CCK-paketin lähdekoodissa vaihtuu vain kiinnitetyn version ilmoittava rivi, joten WASM.28:n [rajapinnan sidonnat](/wasm/api/bindings-surface/) pätevät myös versioihin .29 ja .30. Alla käsiteltävä WASM.31 on ensimmäinen versio .28:n jälkeen, jossa sidonnat muuttuivat.

## 4.0.0-Release-WASM.31

Haara `feature_wasm`, koontitunnus **23402374**. Ilmoituksen julkaisi NotAKid.

**Kehittäjän ilmoitus:** Lisättiin sidonnat tyypeille `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` ja `UnityEngine.WheelCollider` sekä attribuutille `UnityEngine.RequireComponent`. Unity-tapahtumien uudelleenkytkentä korjattiin toimimaan myös silloin, kun kohdeominaisuus on itse `Behaviour`-komponentissa. Käytännössä muutos koski ominaisuutta `enabled`. Useat tapahtumat, joille ei ole tukea, ohitetaan nyt, jotta virheellistä kytkentää ei synny.

**[varmistettu]** Pakettien `CCK_4.0.0_Release-WASM.30.unitypackage` ja `CCK_4.0.0_Release-WASM.31.unitypackage` vertailussa löytyi **3 uutta tiedostoa**:

| Tiedosto | Huomautukset |
| --- | --- |
| `JointSpringLinks` | Luotu automaattisesti. Rekisteröidään metodilla `JointSpringLink.BindFunctions` luokassa `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Kirjoitettu käsin. Tässä tiedostossa sidotaan myös `WheelFrictionCurve`, joten erillistä `WheelFrictionCurve`-tiedostoa ei ole. |
| `WheelHitLinksManual` | Kirjoitettu käsin. Sisältää metodin `WheelCollider.GetGroundHit` palauttaman tietuerakenteen sidonnat. Tyyppiä **ei mainittu** kehittäjän ilmoituksessa, mutta se lisättiin samalla. |

Sidonnat saivat siis **4** uutta tyyppiä (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`), vaikka ilmoituksessa mainittiin kolme. [Rajapinnan sidontojen](/wasm/api/bindings-surface/) tyyppimäärä nousi 285:stä 289:ään.

**Toimintaan vaikuttavat lähdekoodimuutokset** uudelleenluotujen tiedostojen lisäksi olivat `WasmBuildProcessor` (tapahtumien uudelleenkytkentä), `BindingManager`, `TypeMap` ja `WasmAccessManager` (uusien tyyppien ja `RequireComponent`-attribuutin rekisteröinti ja käyttöoikeudet) sekä `RegisterLinks.UnityEngine` ja `RegisterLinks.CVR`. Lisäksi kokoonpanoon `Assembly-CSharp.dll` lisättiin CCK-komponentti `ABI.CCK.Components.CVRWheelController`, joka käyttää tyyppiä `WheelFrictionCurve`.

126 `*Links`-tiedostoa luotiin uudelleen. Uudet tyypit muuttavat tyyppitunnisteita, joten sidontaluokat on luotava uudelleen. Tiedostoja ei poistettu, ja kohteiden määrä nousi 1135:stä 1138:aan. Ajoympäristön moduuliversio vaihtui versiosta `0.0.68` versioon **`0.0.71`** (kehityksen sisäisten versioiden `0.0.69` ja `0.0.70` yli).

**[havaittu]** `WheelCollider` ja `WheelHit` sidotaan **käsin kirjoitetuilla** sovitteilla (`*LinksManual`), samoin kuin `Debug`, `GameObject`, `GraphicsBuffer` ja `Object`. Lähdekoodigeneraattori ei voi luoda näitä sidontoja automaattisesti. WheelColliderissa on ylikuormitettuja metodeja ja `out`-parametreja, kuten metodissa `GetGroundHit(out WheelHit)`. `RequireComponent` on attribuutti, joten sitä ei näy kutsuttavien tyyppien luettelossa. Koonti tunnistaa sen nyt tarkistaessaan komponenttivaatimuksia.

## 4.0.0-Release-WASM.32

Ilmoituksessa ei ollut `Build ID` -tunnusta. Kehittäjän ilmoitusta ei ole tallessa sanatarkasti, joten tämä osio perustuu paketin vertailuun WASM.31:n kanssa.

**Havaitut muutokset** (koko luettelo perustuu pakettien `CCK_4.0.0_Release-WASM.31.unitypackage` ja `CCK_4.0.0_Release-WASM.32.unitypackage` vertailuun):

**CCK:n perusversio vaihtui versiosta `4.0.0` versioon `4.0.1`.** Muutos luokassa `CVRCommon`:

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Vanha staattinen ominaisuus `CCK_UNITYPACKAGE_NAME` korvattiin metodilla `GetUnityPackageName(bool isWasm = false)`. Se lisää päätteen `_WASM`, kun WASM-työkalut kutsuvat sitä, ja päätteen `.<PreviewNumber>`, kun julkaisutyyppi on `Preview`. **Seuraava esiversio** voisi siksi saada nimeksi `CCK_WASM_4.0.1_Preview.1.unitypackage` aiemman `CCK_4.0.0_Preview.N-WASM.M.unitypackage`-muodon sijaan. Nykyiset `Release`-koontiversiot säilyttävät tiedostonimen `CCK_4.0.0_Release-WASM.<n>.unitypackage`, koska ehto `ReleaseType == Release` valitsee muodon ilman esiversion numeroa.

**`WasmSerializer` kirjoitettiin uudelleen** Unityn null-vertailun mukaiseksi. Objektityyppiset kentät käsitellään nyt näin:

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(Huomaa tässä `return`. Alla käsiteltävä WASM.33 vaihtaa sen muotoon `continue`.) Aiempi toteutus muunsi objektin suoraan tyypiksi `UnityEngine.Object` ja käytti vertailua `obj == null`. Näin Unityn tuhoutunutta mutta edelleen olemassa olevaa viitettä edustava arvo päätyi huomaamatta serialisointiin.

**`WasmSerializedObject` rakennettiin uudelleen** (noin 40 muuttunutta riviä). Viitteet ovat nyt kääreissä, kuten alla olevasta koontiprosessorin muutoksesta näkyy.

**`WasmBuildProcessor` ohjaa viitteet uudelleen.** Taulukon `serializedObject.references[i]` alkiot ovat nyt kääreitä, joiden ominaisuus on `.Value`. Viitteen uudelleenkytkentä muuttui näin:

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Viite luetaan yleisempänä tyyppinä `object`, instanssitunniste haetaan tunnistetusta `WasmBehaviour b` -komponentista ja sijoitus tehdään ominaisuuden `.Value` kautta. Myös kentän lukijan eli serialisoidun objektin lataavan ajoympäristön on käytettävä ominaisuutta `.Value`.

**`CVRLineRendererHelper`-komponentin nimi valikossa korjattiin:**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Aiemmassa julkaisussa valikon nimi oli jäänyt kopioitaessa samaksi kuin komponentilla `CVRLeg`.

**`WasmSourceGenerator.dll`** päivitettiin. Binääritiedoston muutosta ei voi vertailla tekstinä. Päivitys liittyy todennäköisesti uuteen `.Value`-kääreeseen ja serialisoinnin muutoksiin.

Seuraavien uudelleen luotujen tiedostojen tiivisteet muuttuivat, vaikka niiden rivit pysyivät samoina: `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream`, `CCK_CVRParameterStreamEditorEntries`.

Ajoympäristön moduuliversio vaihtui versiosta `0.0.71` versioon **`0.0.72`**, tällä kertaa yhden version verran. 127 `*Links`-tiedostoa luotiin uudelleen. Tiedostoja ei lisätty eikä poistettu, ja kohteita on edelleen 1138.

**[havaittu]** Rajapinnan sidonnat pysyivät samoina kuin WASM.31:ssä, eikä `*Links`-tiedostoja lisätty tai poistettu. WASM.31:n [rajapinnan sidonnat](/wasm/api/bindings-surface/) (289 tyyppiä) pätevät edelleen.

## 4.0.0-Release-WASM.33

WASM.32:n pikakorjaus. `Build ID` -tunnusta ei ilmoitettu, eikä kehittäjän ilmoitusta ole tallessa sanatarkasti.

**Havaitut muutokset** (kahden tiedoston rivivertailu):

**`WasmSerializer`-virhekorjaus, jossa `return` vaihtuu muotoon `continue`.** WASM.32:n null-käsittely käytti taulukoiden ja listojen serialisointisilmukoissa alkion kohdalla lausetta `return`:

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Lause `return` keskeytti *koko* serialisoinnin listan ensimmäisen null-alkion kohdalla, joten yhtäkään myöhempää alkiota ei kirjoitettu eikä virheestä ilmoitettu. Tallennusdata katkesi, jos taulukossa oli null-alkio. `continue` ohittaa vain kyseisen alkion. **Tämä on käyttäjille näkyvin muutos** versioissa .32 ja .33. Jos tallennusdatastasi näytti katoavan alkioita .32:een päivittämisen jälkeen, kyse oli tästä virheestä.

**`WasmBuildProcessor` serialisoi ensin kaikki käyttäytymiskomponentit kerran ja hakee tulokset tarpeen mukaan.** Aiemmin jokaisen kohteen kohdalla ajettiin:

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Uusi toteutus:

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Kukin käyttäytymiskomponentti serialisoidaan kerran, ja tulos käytetään uudelleen. Ylimääräinen työ jää pois, ja eri kohteet saavat saman tuloksen, vaikka serialisoijan tila voisi tuottaa eri kerroilla eri tuloksen.

**[varmistettu]** Ajoympäristön moduuli **pysyy versiossa `0.0.72`**, sillä `WasmBuildUtility` ei muuttunut. WASM.33 korjaa vain CCK:n editoritoimintoja, joten korjauksiin ei tarvita uutta ajoympäristön koontiversiota.

**[havaittu]** Rajapinnan sidonnat ovat samat kuin versioissa WASM.31 ja .32. Rajapinnan sidonnat -sivun tiedot pätevät edelleen.

## 4.0.0-Release-WASM.34

Exterrata julkaisi ilmoituksen 2026-06-13. Koontitunnusta ei ilmoitettu.

**Kehittäjän ilmoitus:** Tyypin `UnityEngine.AnimationCurve` serialisointi on nyt korjattu. Muutos rikkoo yhteensopivuuden, joten kaikki WASM-sisältö on koottava uudelleen.

Kaksi tiedostoa muuttui.

**[varmistettu]** **`AnimationCurve`- ja `Gradient`-viitteet serialisoituvat oikein.** `WasmSerializedObject.ReferenceEntry` saa omat `[SerializeField]`-kentät tyypeille `AnimationCurve` ja `Gradient` sekä kaksi uutta `ReferenceKind`-arvoa. Aiemmin arvot päätyivät `[SerializeReference]`-kenttään, joka on tarkoitettu hallituille objekteille. Unity ei tallenna näitä tyyppejä kyseiseen kenttään (lähdekoodin kommentin mukaan kyse on taas Unityn erikoistapauksista). Tämä korjaa tilanteen, jossa `WasmBehaviour`-komponentin animaatiokäyrä- tai liukuvärikentät olivat ajon aikana tyhjiä.

Ajoympäristön moduuliversio vaihtui versiosta `0.0.72` versioon **`0.0.73`**.
