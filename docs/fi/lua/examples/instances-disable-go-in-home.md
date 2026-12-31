---
title: "GameObjectin poistaminen käytöstä koti-instanssissa"
description: "GameObjectin piilottaminen omassa sisällössä offline-koti-instanssissa InstancesAPI.IsHomeInstance-ominaisuuden ja Bound Object -sidonnan avulla."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Skripti piilottaa yhden GameObjectin offline-koti-instanssissa. Esimerkiksi kyltti, joka kehottaa vierailemaan tekijän maailmassa, on kotona tarpeeton. Esimerkki näyttää, miten toiseen objektiin päästään käsiksi Bound Object -sidonnan kautta, miten sidonnan onnistuminen tarkistetaan ja miten instanssin tila luetaan `InstancesAPI`-rajapinnasta.

Skripti toimii avatarissa, propissa ja maailmassa, kunhan piilotettava objekti kuuluu samaan sisältöön, sillä `SetActive` toimii vain skriptin omaan sisältöön kuuluvissa objekteissa.

## Käyttöönotto [#setup]

1. Lisää `CVR Lua ClientBehaviour` mihin tahansa sisällön GameObjectiin.
2. Paina Bound Objects -kohdassa Add Bound Object, kirjoita nimeksi `TargetGameObject` ja vedä piilotettava objekti arvokenttään.
3. Luo alla olevalla koodilla CVR Lua Script ja vedä se Script Asset -kenttään.

## Koodi [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## Toimintaperiaate [#how-it-works]

`BoundObjects.TargetGameObject` on `nil`, kun merkintä on tyhjä tai viittaa oman sisällön ulkopuoliseen kohteeseen. Skripti tarkistaa arvon ensin ja tulostaa tarvittaessa viestin, jolloin virhe vältetään. Ilman tätä tarkistusta metodin `SetActive` kutsuminen arvolle `nil` aiheuttaisi virheen ja pysäyttäisi skriptin.

`InstancesAPI.IsHomeInstance` on `true` vain offline-koti-instanssissa, eli kotimaailman kopiossa, jonka peli lataa muodostamatta yhteyttä palvelimeen. Näin tapahtuu esimerkiksi silloin, kun Home Instance Privacy (Settings, General) on Offline tai peli ei pysty luomaan pelaajalle verkkoinstanssia. Muilla yksityisyysasetuksilla peli luo kotimaailmasta verkkoinstanssin käynnistyessään tai pelaajan siirtyessä kotiin. Siellä arvo on `false`, samoin kuin kaikissa muissakin instansseissa. Skripti lukee arvon kerran funktiossa `Start`, joten tulos vastaa instanssia, jossa sisältö ladattiin.

Muutos tapahtuu vain skriptin suorittavissa peliasiakkaissa. Maailmassa jokainen pelaaja suorittaa skriptin ja tarkistaa oman instanssinsa tilan. Avatarissa tai propissa suoritusvalinnan ollessa päällä vain omistaja suorittaa skriptin, joten objekti piiloutuu vain hänen näytöllään.

## Testaaminen [#test-it]

Aseta objektin sisältävä maailma kotimaailmaksi tai tuo avatar tai prop sinne. Aseta Home Instance Privacy -asetukseksi Offline ja siirry kotiin. Objekti piiloutuu ja Lua-konsolissa näkyy viesti "Disabling". Kaikissa verkkoinstansseissa, myös muulla yksityisyysasetuksella kotiin siirryttäessä luotavassa instanssissa, objekti pysyy näkyvissä ja konsolissa näkyy toinen viesti. Jos näkyviin tulee "Target GameObject not bound", tarkista Bound Objects -merkintä ja etsi syy skriptin lokista.
