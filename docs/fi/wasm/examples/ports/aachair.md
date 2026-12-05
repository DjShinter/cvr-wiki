---
title: AAChair-sovitus
description: Kamishiron VRChat Udonille tekemän AAChairin CVR WASM -sovitus käyttää CCK:n istuinta ja sovittaa istumakorkeuden avatarin pituuden mukaan.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/AAChair/AutoAdjustSeat.cs
sourceHash: "292ecea62430"
---

AAChair on VRChat-tuoli, joka säätää istuinkorkeuden avatarin jalan luiden sijainnin perusteella (jalkaterä, sääri ja reisi). CVR WASMissa ei ole VRChatin asemarajapintaa eikä pääsyä muiden avatarien luihin. Sovituksessa aseman tilalla on CCK:n `CVRSeat`, joka kytketään UnityEvent-tapahtumilla. Istumakorkeuden siirtymä lasketaan lineaarisesti paikallisen pelaajan metodista `Player.GetCurrentHeight()` saadun pituuden perusteella.

## Alkuperäisen toiminta

1. Pelaaja napsauttaa tuolia, ja `Interact()` käynnistää kutsun `UseAttachedStation()`.
2. `OnStationEntered` ottaa omistajuuden, lähettää kaikille viestin törmäyttimen poistamisesta käytöstä ja asettaa `Animator`-totuusarvon päälle.
3. Istumisen aikana skripti etsii jokaisella `LateUpdate`-kutsulla pienimmän arvon `y` neljästä sääriluusta ja pienimmän arvon `z` neljästä jalkaterän luusta. Se laskee niistä istuimen siirtymän ja asettaa aseman istumispisteen.
4. `[UdonSynced]` välittää siirtymän muille pelaajille, jotta istuimen sijainti näkyy heille samana.

## Sovituksen toteutus

| Alkuperäinen | Sovitus |
| --- | --- |
| `VRCStation` ja `UseAttachedStation()` | CCK:n `CVRSeat`, `onEnterSeat` ja `onExitSeat` kytketään metodeihin `OnSitClicked()` ja `OnStandClicked()` |
| `GetBonePosition(HumanBodyBones.*)` | `Player.GetCurrentHeight()` (pelkkä skalaari) |
| Sovitus luiden mukaan | Lineaarinen siirtymä `delta.y = (h − referenceHeight) * verticalGain` |
| `[UdonSynced]` ja `RequestSerialization` | `BufferWriter` ja `BufferReader` sekä `Networking.SendMessage(..., Reliable)` |
| Uudelleensynkronointi tapahtumassa `OnPlayerJoined` | WASMissa on samanniminen tapahtuma (tavallinen metodi) |

## Kytkentä

1. Lisää `AutoAdjustSeat` tuolin juuriobjektiin.
2. Lisää samaan GameObjectiin CCK:n `CVRSeat`. Kytke sen UnityEvent-tapahtuma **On Enter Seat** metodiin `AutoAdjustSeat.OnSitClicked` ja **On Exit Seat** metodiin `OnStandClicked`. `CVRSeat` kutsuu niitä vain istuvan tai nousevan pelaajan peliasiakkaalla. Tämä peliasiakas laskee siirtymän ja lähettää sen kaikille.
3. Määritä `Animator` ja `enterPoint`-viite lapsiobjektin Transform-komponenttiin, jota istuin käyttää ankkuripisteenä.
4. Aseta `referenceHeight` vastaamaan tavoittelemaasi istuvan avatarin pituutta. `verticalGain` määrää, kuinka paljon istuin laskee lyhyillä avatareilla.

## Lähdekoodi

Skripti on tiedostossa [`examples/ports/AAChair/AutoAdjustSeat.cs`](/assets/examples/ports/AAChair/AutoAdjustSeat.cs). Istuinta ohjaava pelaaja lähettää nykyisen tilan uudelleen tapahtumassa `OnPlayerJoined`, jotta myöhemmin liittyvät pelaajat saavat saman tilan. `Networking.GetInstanceOwner()` ei nykyisessä koontiversiossa palauta todellista pelaajaa, joten jokainen peliasiakas valitsee ohjaajan itse. Ohjaaja on metodin `Player.GetAllPlayers()` palauttamasta listasta pienimmän verkkotunnisteen pelaaja, joka on kaikilla sama.
