---
title: Pikaopas
description: 'Ensimmäisen ChilloutVR:n WASM-skriptin kirjoittaminen, koonti ja suoritus. Skripti kirjoittaa pelin lokiin viestin "Hello, world!".'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

Tässä ohjeessa luodaan tyhjä `WasmBehaviour`-skripti, lisätään se maailmassa olevaan objektiin, kootaan maailma Build & Test -toiminnolla ja etsitään skriptin kirjoittama viesti pelin lokista. Unity-skriptejä aiemmin kirjoittaneelta tähän kuluu muutama minuutti työkalujen ensimmäisen latauskerran lisäksi.

## Edellytykset [#what-you-need]

ChilloutVR:stä tarvitaan public-scripting-betahaara (myös public-nightly käy). Oletushaarassa peli poistaa WASM-skriptit kaikista ladattavista maailmoista, propeista ja avatareista, joten skriptiä ei suoriteta. Unity-projektissa on oltava ChilloutVR:n CCK ja sen WASM-skriptauspaketti. Editorin version on oltava välillä 2021.3.19f1 ja 2022.3.61f1, käyttöjärjestelmän Windows tai Linux ja kohdealustan Windows. CCK hylkää muut editoriversiot ja näyttää ilmoituksen "Unity version '...' is not supported." Lisää Linuxissa Windows Build Support sivun [Linux](/linux) ohjeiden mukaan. WASM CCK on vielä suljetussa testauksessa, ja sen rajapinta muuttuu edelleen julkaisujen välillä.

Ensimmäinen koonti lataa kääntäjän työkalut, joten se edellyttää internetyhteyttä ja kestää muutaman minuutin. Seuraavat koonnit valmistuvat muutamassa sekunnissa.

## Vaihe 1. Skriptin luominen [#step-1-create-the-script]

Valitse Project-ikkunassa Create > CVR Wasm Behavior (C#) ja nimeä tiedosto `HelloWorld`. Avaa tiedosto ja lisää seuraava lokiviesti metodiin `Start`.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

Mallissa on kolme olennaista kohtaa. `using WasmScripting;` tuo käyttöön tyypin `WasmBehaviour` ja attribuutit. `: WasmBehaviour` korvaa kantaluokan `MonoBehaviour`, jota skripteissä ei voi käyttää. Määre `partial` on pakollinen, koska koonnissa luodaan luokan toinen osa. Viestin alussa oleva tunniste `[HelloWorld]` helpottaa viestin löytämistä, sillä lokista ei käy ilmi, mikä skripti kirjoitti rivin.

## Vaihe 2. Skriptin lisääminen sisältöön [#step-2-put-it-in-your-content]

Käytä ensimmäiseen testiin maailmaa. Pelin nykyisessä buildissa Build & Test ei tuo propeja maailmaan (ChilloutVR näyttää ilmoituksen "Loading local test prop", mutta mitään ei ilmesty), ja avatarin skripteissä lähes jokainen kutsu aiheuttaa poikkeuksen (katso [Avatarin skriptit](permissions.md#avatar-scripts)). Kun testaat propin skriptiä, lähetä prop ja tuo se maailmaan.

1. Valitse maailman skenestä objekti. Myös tyhjä objekti käy.
2. Valitse Inspectorissa Add Component, etsi `HelloWorld` ja lisää se.

Muita asetuksia ei tarvita. CCK löytää skriptin koonnin aikana.

## Vaihe 3. Koonti ja testaus [#step-3-build-and-test]

1. Avaa CCK:n ohjauspaneeli ja valitse maailma.
2. Vaihda koontitilaksi Local Test ja napsauta Build & Test -painiketta.
3. Odota ensimmäisellä koontikerralla, kun edistymispalkissa näkyvät tekstit "Installing .NET SDK", "Installing WASI SDK" ja "Installing CCK Wasm Module". Sitten alkaa käännös "Compiling Wasm", jonka jälkeen ChilloutVR käynnistyy ja lataa sisällön.

Jos koonti epäonnistuu, syy selviää Unityn Console-ikkunan punaisista riveistä. Niiden lukemista käsitellään sivulla [WASM-koontiprosessi](build-pipeline.md#where-build-errors-appear).

## Vaihe 4. Lokiviestin tarkistaminen [#step-4-find-your-message]

Instanssiin ei tarvitse liittyä erikseen. ChilloutVR poistuu nykyisestä instanssista ja lataa maailman paikalliseen testi-instanssiin, jossa on vain paikallinen pelaaja. Latauksen aikana näkyy ilmoitus "Loading local test world". Skripti suorittaa metodin `Start` heti maailman latauduttua. Avaa pelin loki ja etsi tunniste `[HelloWorld]`.

```text
[HelloWorld] Hello, world!
```

Windowsissa lokitiedosto on `Player.log` kansiossa `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. Protonilla tiedosto on vastaavassa kansiossa pelin Proton-ympäristössä, `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. Pelissä kansion voi avata valitsemalla Settings > Support > Open Logs Folder. Peli aloittaa uuden lokin jokaisella käynnistyskerralla, joten tarkista loki ennen uudelleenkäynnistystä. Lokin lukemisesta kerrotaan tarkemmin sivulla [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md).

## Seuraavat aiheet [#what-to-read-next]

[WASM-skriptin kirjoittaminen](authoring.md) käsittelee skriptiluokkien sääntöjä ja skriptien yhteistoimintaa. [Tapahtumat](events.md) luettelee kaikki tapahtumat, joihin skripti voi reagoida, kuten `Update`, `OnPlayerJoined` ja laukaisutapahtumat. [Skriptin käyttöoikeudet](permissions.md) selittää, miksi osa kutsuista aiheuttaa poikkeuksen. [Skriptin elinkaari](runtime-lifecycle.md) kertoo, mitä koodia suoritetaan missäkin vaiheessa ja missä peliasiakkaissa.

[Esimerkit](/wasm/examples/) etenevät tästä kokonaiseen kilpa-ajojärjestelmään. [Vianmääritys](troubleshooting.md) käsittelee tavallisimpia aloitusongelmia. Ensimmäinen koonti voi vaikuttaa pysähtyneen, jokin tyyppi voi kääntyä Unityssa mutta aiheuttaa koontivirheen, tai skripti voi kääntyä tekemättä mitään.
