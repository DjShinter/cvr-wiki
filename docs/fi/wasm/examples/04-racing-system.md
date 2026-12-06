---
title: "04: Kierroskilpailu"
description: "Maailman ratakilpailu, jossa tarkistuspisteet ylitetään määräjärjestyksessä. Kierroslaskuri ja paras kierrosaika näkyvät HUD-näytössä, ja kilpailun voi nollata."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Maailman kierroskilpailu koostuu kahdesta yhdessä toimivasta käyttäytymiskomponentista. Kunkin tarkistuspisteen laukaisualueen GameObjectissa on `Checkpoint`-komponentti, joka ilmoittaa paikallisen pelaajan ylityksestä radan yhteiselle `RaceController`-komponentille, kun pelitapahtuma `OnPlayerTriggerEnter` laukeaa. Kilpailua ohjaava komponentti tarkistaa, missä järjestyksessä pelaaja ylittää pisteet, seuraa meneillään olevaa kierrosta ja parasta kierrosaikaa sekä päivittää TextMeshProlla toteutettua HUD-näyttöä.

## Maailman skenen valmistelu [#scene-setup-world-context]

1. Luo maailmaan radan juuriobjektiksi `Race`-niminen GameObject ja lisää siihen `RaceController`. Luo sen alle yksi GameObject kutakin radan tarkistuspistettä varten ja nimeä ne `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, ... Lisää jokaiselle tarkistuspisteelle `BoxCollider` tai muu perusmuotoinen törmäytin, aseta `Is Trigger = true` ja mitoita törmäytin niin, että pelaaja kulkee sen läpi. Lisää pisteeseen myös `Checkpoint` ja aseta sen `Race Controller` -kenttä viittaamaan radan juuriobjektiin. Aseta yhteisen lähtö- ja maaliviivan `Index`-kentän arvoksi `0` ja anna muille pisteille arvot `1`, `2`, ... kierroksen ajojärjestyksessä.

2. Tee HUD-näyttö lisäämällä maailmakoordinaatistossa renderöitävä `Canvas` radan juuriobjektiin tai radan varrella olevaan näyttötauluun. Lisää sen lapsiobjekteihin `TextMeshProUGUI`-komponentit näyttämään kierrosnumeroa, aikaa ja parasta kierrosaikaa sekä halutessasi tilaviestiä. Kytke tekstikomponentit `RaceController`-komponentin kenttiin `lapLabel`, `timeLabel`, `bestLabel` ja `statusLabel`. Vedä kenttään `orderedCheckpoints` ensin yhteisen lähtö- ja maaliviivan tarkistuspiste ja sitten muut tarkistuspisteiden komponentit ajojärjestyksessä. Aseta kierrosmäärä kenttään `totalLaps`, jonka oletusarvo on `3`.

3. Lisää maailman juuriobjektiin `CCKWasmProjectDescriptor`.

## Checkpoint [#checkpoint]

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Checkpoint : WasmBehaviour
{
    public RaceController raceController;
    public int index;

    // Game event: fires on this behaviour when a player enters this trigger.
    // Player colliders never reach Unity's OnTriggerEnter(Collider).
    public void OnPlayerTriggerEnter(Player player)
    {
        if (raceController == null || player == null) return;
        Player me = LocalPlayer.PlayerObject;
        if (me == null || player != me) return;
        raceController.ReportCheckpoint(index);
    }
}
```

Pelaajan törmäytin ei koskaan laukaise WASM-käyttäytymiskomponentin Unity-tapahtumaa `OnTriggerEnter(Collider)`. Kun laukaisualueelle saapuu törmäytin, jolla on tunniste `LocalPlayer` tai `NetworkPlayer`, `WasmRuntimeBehaviour` ohittaa Unity-tapahtuman ja välittää juuri kyseiselle käyttäytymiskomponentille pelitapahtuman `OnPlayerTriggerEnter(Player)`, jonka allekirjoitus on sivulla [Tapahtumat](../events.md). Koska kunkin pisteen komponentti saa oman tapahtumansa, `this.index` riittää ilmoittamaan `RaceController`-komponentille, minkä pisteen pelaaja ylitti. Skripti ottaa huomioon vain paikallisen pelaajan ylitykset.

## RaceController [#racecontroller]

```csharp
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class RaceController : WasmBehaviour
{
    public Checkpoint[] orderedCheckpoints;
    public int totalLaps = 3;

    public TextMeshProUGUI lapLabel;
    public TextMeshProUGUI timeLabel;
    public TextMeshProUGUI bestLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private int currentLap;
    [WasmSerialized] private int expectedIndex;
    [WasmSerialized] private float lapStartTime;
    [WasmSerialized] private float bestLapTime = float.MaxValue;
    [WasmSerialized] private bool raceActive;
    [WasmSerialized] private bool raceFinished;

    [WasmSerialized] private int lastRenderedHundredthsSecond;

    void Start()
    {
        ResetState();
        RefreshHud();
    }

    void Update()
    {
        if (!raceActive || raceFinished || timeLabel == null) return;

        float t = Time.time - lapStartTime;
        int hundredths = (int)(t * 100f);
        if (hundredths == lastRenderedHundredthsSecond) return;
        lastRenderedHundredthsSecond = hundredths;

        timeLabel.text = FormatTime(t);
    }

    [ExternallyVisible]
    public void ReportCheckpoint(int checkpointIndex)
    {
        if (raceFinished) return;
        if (orderedCheckpoints == null || orderedCheckpoints.Length == 0) return;

        bool atStartLine = (checkpointIndex == 0);

        if (!raceActive)
        {
            if (atStartLine)
            {
                StartRace();
                RefreshHud();
            }
            return;
        }

        if (checkpointIndex == expectedIndex)
        {
            if (atStartLine)
            {
                CompleteLap();
            }
            else
            {
                AdvanceExpectedIndex();
            }
            RefreshHud();
            return;
        }

        SetStatus($"Missed checkpoint {expectedIndex} -- go back!");
    }

    private void StartRace()
    {
        currentLap = 1;
        expectedIndex = 1;
        lapStartTime = Time.time;
        raceActive = true;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"GO! Lap 1 of {totalLaps}");
    }

    private void CompleteLap()
    {
        float lapTime = Time.time - lapStartTime;
        if (lapTime < bestLapTime) bestLapTime = lapTime;

        if (currentLap >= totalLaps)
        {
            raceActive = false;
            raceFinished = true;
            if (timeLabel != null) timeLabel.text = FormatTime(lapTime);
            SetStatus($"Finished! Best lap: {FormatTime(bestLapTime)}");
            return;
        }

        currentLap++;
        expectedIndex = 1;
        lapStartTime = Time.time;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"Lap {currentLap} of {totalLaps}");
    }

    private void AdvanceExpectedIndex()
    {
        expectedIndex++;
        if (expectedIndex >= orderedCheckpoints.Length) expectedIndex = 0;
    }

    [ExternallyVisible]
    public void ResetRace()
    {
        ResetState();
        RefreshHud();
        SetStatus("Cross the start line to begin.");
    }

    private void ResetState()
    {
        currentLap = 0;
        expectedIndex = 0;
        lapStartTime = 0f;
        bestLapTime = float.MaxValue;
        raceActive = false;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
    }

    private void RefreshHud()
    {
        if (lapLabel != null)
        {
            lapLabel.text = raceActive
                ? $"Lap {currentLap} / {totalLaps}"
                : (raceFinished ? "Finished" : "Ready");
        }
        if (bestLabel != null)
        {
            bestLabel.text = bestLapTime < float.MaxValue
                ? $"Best: {FormatTime(bestLapTime)}"
                : "Best: --:--.---";
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }

    private static string FormatTime(float t)
    {
        if (t < 0f) t = 0f;
        int minutes = (int)(t / 60f);
        float secondsAndMs = t - (minutes * 60f);
        int seconds = (int)secondsAndMs;
        int millis = (int)((secondsAndMs - seconds) * 1000f);
        return $"{minutes:D2}:{seconds:D2}.{millis:D3}";
    }
}
```

`Update` päivittää ajan tekstikomponenttiin vain, kun näytettävä sekunnin sadasosa vaihtuu, jotta TextMeshPro-tekstiin ei tarvitse kirjoittaa yhtä usein.

## Tilakone [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| Lähtötila | Laukaisin | Seuraava tila | Muutos |
| --- | --- | --- | --- |
| Odottaa (`raceActive` ja `raceFinished` ovat epätosia) | Pelaaja ylittää tarkistuspisteen 0 | Kilpailu käynnissä | `raceActive = true`, `currentLap = 1`, `expectedIndex = 1`, `lapStartTime = now` |
| Kilpailu käynnissä | Pelaaja ylittää odotetun tarkistuspisteen (tarkistuspisteet 1…N-1) | Kilpailu käynnissä | `expectedIndex` siirtyy seuraavaan pisteeseen |
| Kilpailu käynnissä | `expectedIndex` on 0 ja pelaaja ylittää tarkistuspisteen 0 | Kierros valmis | `bestLapTime` päivittyy, jos kierros oli aiempaa nopeampi |
| Kierros valmis | `currentLap` on pienempi kuin `totalLaps` | Kilpailu käynnissä | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Kierros valmis | `currentLap` on yhtä suuri kuin `totalLaps` | Kilpailu päättynyt | `raceFinished = true`, `raceActive = false` |

Jos pelaaja ylittää tarkistuspisteen väärässä järjestyksessä, skripti näyttää tilaviestin (`"Missed checkpoint N -- go back!"`), mutta kierros jatkuu. Tiukenna sääntöjä tarvittaessa muuttamalla `ReportCheckpoint`-metodia niin, että se aloittaa kierroksen alusta tai hylkää kierrosajan.

## Käyttöoikeusmalli [#permission-model]

Isäntä välittää tapahtuman `OnPlayerTriggerEnter` suoraan laukaisualueen käyttäytymiskomponentille tarkistamatta käyttöoikeuksia, eikä käyttöoikeuksia tarkisteta myöskään ominaisuudessa `LocalPlayer.PlayerObject`. TextMeshPro-tekstiä voi muuttaa vain, jos tekstikomponentti kuuluu skriptin omaan sisältöön (käyttöalue `Self`). Maailman tekstikomponentit täyttävät tämän ehdon.

## Kilpailun toiminta peliasiakkaassa [#why-this-is-client-local]

`ReportCheckpoint`-metodia kutsutaan vain paikallisen pelaajan ylityksistä, ja jokainen peliasiakas mittaa kilpailuaikaa omalla kellollaan synkronoimatta tietoja muiden kanssa. Tämä on tarkoituksellista. Koska pelaajan oma peliasiakas ratkaisee, ylittikö pelaaja tarkistuspisteen, asiakkaiden tapahtumajärjestystä ei tarvitse sovittaa yhteen eikä ohjausvastuusta tarvitse sopia.

Toteuta moninpelin tulostaulu lähettämällä viimeisen kierroksen päättyessä `Reliable`-viesti metodilla `WasmScripting.Networking.SendMessage`. Kerää viestit jokaisessa peliasiakkaassa ja näytä tulokset erillisessä tekstikomponentissa. Viestien lähetys ja vastaanotto kuvataan sivulla [Verkkoliikenne](../networking.md).

## Esimerkin laajentaminen [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Haamutila | Tallenna `LocalPlayer.CharacterController.GetPosition()` rengaspuskuriin joka `FixedUpdate`-kutsulla parhaan kierroksen ajalta. Toista liike seuraavalla yrityksellä läpikuultavalla GameObjectilla. |
| Lähtölaskenta | Toteuta lähtölaskenta `Time.time`-arvojen erotuksen avulla ennen kuin `raceActive` muuttuu todeksi. `LocalPlayer.CharacterController.SetImmobilized(true)` pitää pelaajan lähtöruudussa lähtömerkkiin asti. |
| Väliajat | Tallenna `Time.time - lapStartTime` kullakin tarkistuspisteellä ja näytä ero parhaan kierroksen vastaavaan aikaan merkinnällä `+/-`. |
| Uudelleenkäynnistyspainike | Lisää maailmakoordinaatistossa näkyvä käyttöliittymäpainike, jonka `OnClick ()` kutsuu metodia `RaceController.ResetRace()`. |

Lähtölaskennan vaiheet ovat 3, 2, 1 ja lähtömerkki.

Ohje [UnityEventin kytkemisestä skriptin metodiin](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) kuvaa, miten CCK käsittelee uudelleenkäynnistyspainikkeen `OnClick ()` -luettelon merkinnän koonnissa.
