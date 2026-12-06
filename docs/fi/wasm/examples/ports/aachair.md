---
title: AAChair-sovitus
description: Kamishiron AAChairin CVR WASM -sovituksessa VRChat Udonin aseman korvaa CCK:n istuin. Sovitus laskee istuimen korkeuden avatarin pituudesta, kun alkuperäinen versio käyttää luiden sijainteja.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

VRChatissa AAChair-tuoli säätää istuinkorkeutensa avatarin jalkaterän, säären ja reiden luiden sijainnin perusteella. CVR WASMissa ei ole asemarajapintaa eikä pääsyä muiden pelaajien avatarien luihin, joten aseman korvaa CCK:n `CVRSeat`, joka kytketään skriptiin UnityEvent-tapahtumilla. Skripti laskee istuimen siirtymän lineaarisesti paikallisen pelaajan pituudesta, jonka se lukee metodilla `Player.GetCurrentHeight()`.

## Alkuperäisen toteutuksen toiminta [#what-the-original-does]

1. Kun pelaaja napsauttaa tuolia, `Interact()` kutsuu metodia `UseAttachedStation()`.
2. `OnStationEntered` ottaa omistajuuden, lähettää kaikille viestin törmäyttimen poistamisesta käytöstä ja asettaa `Animator`-komponentin totuusarvoparametrin todeksi.
3. Kun pelaaja istuu, skripti hakee jokaisella `LateUpdate`-kutsulla neljän sääriluun `y`-arvoista ja neljän jalkaterän luun `z`-arvoista pienimmät. Näiden arvojen perusteella skripti laskee istuimen siirtymän ja asettaa aseman istumispisteen.
4. `[UdonSynced]` synkronoi siirtymän muille peliasiakkaille, jotta istuin näkyy kaikilla samassa kohdassa.

## Sovituksen toteutus [#port-strategy]

| Alkuperäinen | Sovitus |
| --- | --- |
| `VRCStation` ja `UseAttachedStation()` | CCK:n `CVRSeat`, `onEnterSeat` ja `onExitSeat` kytketään metodeihin `OnSitClicked()` ja `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (pelkkä skalaari) |
| Sovitus luiden mukaan | Lineaarinen siirtymä `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` ja `RequestSerialization` | `BufferWriter` ja `BufferReader` sekä `Networking.SendMessage(..., Reliable)` |
| Uudelleensynkronointi tapahtumassa `OnPlayerJoined` | WASMissa on samanniminen tapahtuma (tavallinen metodi) |

## Kytkentä [#wiring]

1. Lisää tuolin juuriobjektiin `AutoAdjustSeat`-komponentti.
2. Lisää samaan GameObjectiin CCK:n `CVRSeat` ja kytke sen UnityEvent-tapahtuma **On Enter Seat** metodiin `AutoAdjustSeat.OnSitClicked` ja **On Exit Seat** metodiin `OnStandClicked`. `CVRSeat` kutsuu näitä metodeja vain sen pelaajan peliasiakkaalla, joka istuutuu tai nousee. Siksi juuri kyseinen peliasiakas laskee siirtymän ja lähettää sen kaikille.
3. Aseta `Animator`-viite ja valitse kenttään `enterPoint` lapsiobjektin Transform-komponentti, jota istuin käyttää ankkurina.
4. Aseta `referenceHeight` vastaamaan istuvan avatarin tavoitepituutta. `verticalGain` määrää, kuinka alas istuin laskee lyhyillä avatareilla.

## Lähdekoodi [#source]

Sovituksen lähdekoodi on tiedostossa [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Istuinta ohjaava pelaaja lähettää istuimen senhetkisen tilan uudelleen tapahtumassa `OnPlayerJoined`, jotta istuin on samassa kohdassa myös myöhemmin liittyvillä pelaajilla. Koska `Networking.GetInstanceOwner()` ei pelin nykyisessä buildissa palauta todellista pelaajaa, kukin peliasiakas valitsee ohjaavan pelaajan itse. Kaikki päätyvät samaan pelaajaan valitsemalla metodin `Player.GetAllPlayers()` palauttamasta joukosta sen, jolla on pienin verkkotunniste.
