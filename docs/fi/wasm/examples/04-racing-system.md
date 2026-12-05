---
title: "04: Kierroskilpailu"
description: "Maailmaan rakennettava ratakilpailu, jossa on määräjärjestyksessä ylitettävät tarkistuspisteet, kierroslaskuri, parhaan kierrosajan seuranta, HUD ja nollaus."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

Tässä esimerkissä rakennat maailmaan kierroskilpailun kahdesta yhdessä toimivasta käyttäytymiskomponentista. Kunkin tarkistuspisteen laukaisualueella on `Checkpoint`, joka ilmoittaa paikallisen pelaajan ylityksestä yhteiselle `RaceController`-komponentille pelitapahtuman `OnPlayerTriggerEnter` kautta. Ohjain tarkistaa pisteiden järjestyksen, seuraa nykyistä kierrosta ja parasta kierrosaikaa sekä päivittää TextMeshProlla toteutetun HUD-näytön.

## Skenen valmistelu (maailman konteksti)

1. Rakenna radan objektihierarkia. Luo maailmaan `Race`-niminen GameObject radan juuriobjektiksi ja lisää siihen `RaceController`. Luo sen alle GameObjectit `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`, ... eli yksi jokaista radan tarkistuspistettä kohti. Lisää jokaiseen pisteeseen `BoxCollider` (tai muu perusmuotoinen törmäytin), jolla on `Is Trigger = true`, ja mitoita se niin, että pelaaja kulkee sen läpi. Lisää kuhunkin pisteeseen myös `Checkpoint`. Aseta `Race Controller` viittaamaan radan juuriobjektiin. Anna `Index`-kenttään lähtö- ja maaliviivalle arvo `0` ja seuraaville pisteille arvot `1`, `2`, ... siinä järjestyksessä, jossa pelaaja ylittää ne kierroksella.

2. Lisää HUD-näyttö. Lisää radan juuriobjektiin tai radanvarsitauluun maailmakoordinaatistossa näkyvä `Canvas`. Lisää sen alle `TextMeshProUGUI`-tekstit kierrosnumerolle, ajalle ja parhaalle kierrosajalle sekä halutessasi tilaviestille. Kytke tekstit `RaceController`-komponentin kenttiin `lapLabel`, `timeLabel`, `bestLabel` ja `statusLabel`. Vedä tarkistuspisteiden komponentit kenttään `orderedCheckpoints` ajojärjestyksessä lähtö- ja maaliviivasta alkaen. Aseta kierrosten määrä kenttään `totalLaps` (oletus `3`).

3. Lisää `CCKWasmProjectDescriptor` maailman juuriobjektiin.

## Checkpoint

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

Pelaajien törmäyttimet eivät laukaise Unityn `OnTriggerEnter(Collider)`-tapahtumaa WASM-käyttäytymiskomponentissa. Kun tunnisteella `LocalPlayer` tai `NetworkPlayer` merkitty törmäytin saapuu laukaisualueelle, `WasmRuntimeBehaviour` ohittaa Unity-tapahtuman ja välittää kyseiselle käyttäytymiskomponentille pelitapahtuman `OnPlayerTriggerEnter(Player)` (katso allekirjoitus sivulta [Tapahtumat](../events.md)). Koska tapahtuma tulee suoraan tarkistuspisteen komponentille, `this.index` riittää kertomaan `RaceController`-komponentille, minkä pisteen pelaaja ylitti. Skripti käsittelee vain paikallisen pelaajan ylitykset.

## RaceController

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

`Update` kirjoittaa ajan uudelleen vain silloin, kun näytettävät sekunnin sadasosat vaihtuvat. Näin TextMeshPro-tekstiä päivitetään harvemmin.

## Tilakone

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

Jos pelaaja ylittää pisteen väärässä järjestyksessä, skripti näyttää tilaviestin (`"Missed checkpoint N -- go back!"`). Kierros jatkuu. Jos haluat tiukemmat säännöt, muuta `ReportCheckpoint`-metodia niin, että se aloittaa kierroksen alusta tai hylkää kierrosajan.

## Käyttöoikeusmalli

Isäntä välittää tapahtuman `OnPlayerTriggerEnter` suoraan laukaisimen käyttäytymiskomponentille ilman käyttöoikeustarkistusta. Myöskään `LocalPlayer.PlayerObject` ei tee tarkistusta. TextMeshPro-tekstiin voi kirjoittaa, kun se on omassa sisällössäsi (käyttöalue `Self`). Maailman tekstit täyttävät tämän ehdon.

## Miksi kilpailu toimii paikallisesti

`ReportCheckpoint`-metodia kutsutaan vain paikalliselle pelaajalle. Jokainen peliasiakas käyttää omaa kilpailukelloaan, ja mitään tietoja ei synkronoida. Pelaajan oma peliasiakas ratkaisee, ylittikö hän tarkistuspisteen. Näin sinun ei tarvitse sovittaa yhteen asiakkaiden tapahtumajärjestystä tai ratkaista, minkä asiakkaan tieto on määräävä.

Jos haluat moninpelin tulostaulun, ilmoita viimeisen kierroksen päättymisestä lähettämällä `Reliable`-viesti metodilla `WasmScripting.Networking.SendMessage`. Kerää viestit jokaisessa peliasiakkaassa ja näytä tulokset toisessa tekstikentässä. Lähetys ja vastaanotto kuvataan sivulla [Verkkorajapinta](../networking.md).

## Esimerkin laajentaminen

| Laajennus | Toteutus |
| --- | --- |
| Haamutila | Tallenna `LocalPlayer.CharacterController.GetPosition()` rengaspuskuriin joka `FixedUpdate`-kutsulla parhaan kierroksen ajalta. Toista liike seuraavalla yrityksellä läpikuultavalla GameObjectilla. |
| Lähtölaskenta | Toteuta lähtölaskenta `Time.time`-arvojen erotuksen avulla ennen kuin `raceActive` muuttuu todeksi. `LocalPlayer.CharacterController.SetImmobilized(true)` pitää pelaajan lähtöruudussa lähtömerkkiin asti. |
| Väliajat | Tallenna `Time.time - lapStartTime` kullakin tarkistuspisteellä ja näytä ero parhaan kierroksen vastaavaan aikaan merkinnällä `+/-`. |
| Uudelleenkäynnistyspainike | Lisää maailmakoordinaatistossa näkyvä käyttöliittymäpainike, jonka `OnClick ()` kutsuu metodia `RaceController.ResetRace()`. |

Ohje [UnityEventin kytkemisestä skriptin metodiin](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) kertoo, miten koonti käsittelee uudelleenkäynnistyspainikkeen `OnClick ()` -merkinnän.
