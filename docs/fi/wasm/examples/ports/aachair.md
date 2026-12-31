---
title: AAChair-sovitus
description: Kamishiron AAChairin (VRChat Udon) CVR WASM -sovitus käyttää asemien ja luihin perustuvan istuinsäädön tilalla CCK:n istuimia ja avatarin pituuteen perustuvaa säätöä.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "07814f6ae411"
---

AAChair on VRChat-tuoli, joka säätää istuinkorkeutta avatarin jalkaterän, säären ja reiden luiden sijaintien perusteella. CVR WASMissa ei ole asemarajapintaa eikä pääsyä muiden pelaajien avatarien luihin. Sovituksessa aseman tilalla on CVR Interactable -komponentin Sit At Position -toiminto, jonka istuintapahtumat kutsuvat skriptiä. Luiden sijaan siirtymä lasketaan lineaarisesti paikallisen pelaajan pituudesta metodilla `Player.GetCurrentHeight()`.

## Alkuperäisen toteutuksen toiminta [#what-the-original-does]

1. Pelaaja napsauttaa tuolia, jolloin `Interact()` käynnistää kutsun `UseAttachedStation()`.
2. `OnStationEntered` ottaa omistajuuden, lähettää kaikille viestin törmäyttimen poistamisesta käytöstä ja asettaa `Animator`-komponentin totuusarvoparametrin todeksi.
3. Skripti laskee istumisen aikana jokaisella `LateUpdate`-kutsulla neljän sääriluun `y`-arvoista ja neljän jalkaterän luun `z`-arvoista pienimmät. Näistä se laskee istuimen siirtymän ja asettaa aseman istumispisteen.
4. `[UdonSynced]` välittää siirtymän muille peliasiakkaille, jotta istuin näkyy heille samassa kohdassa.

## Sovituksen toteutus [#port-strategy]

| Alkuperäinen | Sovitus |
| --- | --- |
| `VRCStation` ja `UseAttachedStation()` | CVR Interactable -komponentin Sit At Position -toiminto, On Enter Seat ja On Exit Seat kytketään metodeihin `OnSitClicked()` ja `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (vain skalaari) |
| Luiden mukaan säätyvä istuin | Lineaarinen siirtymä: `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` ja `RequestSerialization` | `BufferWriter` ja `BufferReader` sekä `Networking.SendMessage(..., Reliable)` |
| Uudelleensynkronointi tapahtumassa `OnPlayerJoined` | WASMissa samanniminen tapahtuma (tavallinen metodi) |

## Kytkentä [#wiring]

1. Lisää `AutoAdjustSeat` tuolin juuriobjektiin.
2. Lisää tuoliin törmäytin ja `CVR Interactable`. Lisää On Interact Down -laukaisimelle Sit At Position -toiminto, aseta toiminnon Sitting Location -kenttään lapsiobjekti `enterPoint` ja kytke On Enter Seat -tapahtuma metodiin `AutoAdjustSeat.OnSitClicked` ja On Exit Seat metodiin `OnStandClicked`. Istuin seuraa Sitting Location -kohdetta, joten istuva pelaaja liikkuu mukana, kun skripti siirtää objektia `enterPoint`. Molemmat tapahtumat suoritetaan vain istuutuvan tai nousevan pelaajan peliasiakkaalla, joten kyseinen peliasiakas laskee siirtymän ja lähettää sen kaikille.
3. Määritä `Animator`-viite ja `enterPoint`-kenttään sama lapsiobjektin Transform-komponentti, joka on asetettu Sitting Location -kenttään.
4. Aseta `referenceHeight` vastaamaan ihanteellista istuvan avatarin pituutta. `verticalGain` määrää, kuinka paljon istuin laskee lyhyillä avatareilla.

## Testaus [#test-it]

Tuoli käyttää maailmaskriptiä. Lähetä maailma peliin ja liity siihen kahdella peliasiakkaalla, koska istuimen sijainti välitetään kaikille.

1. Istu tuolille ensimmäisellä peliasiakkaalla. Istuin nousee tai laskee avatarin pituuden mukaan, ja toisella peliasiakkaalla näkyy sama istuimen sijainti.
2. Nouse seisomaan. Istuin palaa lepoasentoonsa kummallakin peliasiakkaalla.
3. Liity vielä toisella peliasiakkaalla, kun joku istuu tuolilla. Se saa istuimen senhetkisen sijainnin tilasta vastaavalta pelaajalta.

## Lähdekoodi [#source]

Skripti on tiedostossa [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Tilasta vastaava pelaaja lähettää istuimen senhetkisen tilan uudelleen tapahtumassa `OnPlayerJoined`, jotta myös myöhemmin liittyvät pelaajat näkevät saman tilan. `Networking.GetInstanceOwner()` ei palauta todellista pelaajaa pelin nykyisessä buildissa, joten kukin peliasiakas valitsee tilasta vastaavan pelaajan itse. Kaikki valitsevat metodin `Player.GetAllPlayers()` palauttamasta joukosta pienimmän verkkotunnisteen pelaajan.
