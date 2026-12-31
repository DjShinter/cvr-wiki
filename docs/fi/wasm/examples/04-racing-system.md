---
title: "04: Kierroskilpailu"
description: "Maailman kierroskilpailu: järjestyksessä ylitettävät tarkistuspisteet, kierroslaskuri, parhaan kierrosajan seuranta, HUD ja nollaus."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

Maailmaan tarkoitettu kierroskilpailu koostuu kahdesta yhdessä toimivasta skriptistä. Kunkin tarkistuspisteen laukaisualueella oleva `Checkpoint` ilmoittaa paikallisen pelaajan ylityksistä. Yksi `RaceController` tarkistaa ylitysjärjestyksen, laskee kierrokset, mittaa kierrosajat ja päivittää TextMeshProlla toteutetun HUD-näytön. Esimerkki havainnollistaa pelaajien tunnistamista laukaisualueella ja skriptien välisiä metodikutsuja.

## Skenen valmistelu [#scene-setup]

1. Luo maailmaan `Race`-niminen GameObject ja lisää siihen `RaceController`.
2. Luo sen alle yksi GameObject kutakin tarkistuspistettä varten, esimerkiksi `Checkpoint_Start`, `Checkpoint_1`, `Checkpoint_2`. Lisää kuhunkin `BoxCollider` (tai muu törmäytin), valitse Is Trigger ja mitoita törmäytin niin, että pelaaja kulkee sen läpi. Lisää myös `Checkpoint`-komponentti. Törmäyttimen ja `Checkpoint`-komponentin on oltava samassa GameObjectissa.
3. Aseta kunkin `Checkpoint`-komponentin `Race Controller` -kenttään `Race`-objekti. Aseta `Index`-kenttään yhteiselle lähtö- ja maaliviivalle `0` ja muille pisteille `1`, `2` ja niin edelleen pelaajien ylitysjärjestyksessä.
4. Lisää radan lähelle maailmakoordinaatistossa näkyvä `Canvas` ja siihen `TextMeshProUGUI`-tekstikomponentit kierrosnumerolle, ajalle ja parhaalle kierrosajalle sekä halutessasi tilaviestille. Vedä ne kenttiin `Lap Label`, `Time Label`, `Best Label` ja `Status Label` komponentissa `RaceController`.
5. Täytä `Ordered Checkpoints` vetämällä tarkistuspisteiden komponentit siihen ajojärjestyksessä, yhteinen lähtö- ja maaliviiva ensimmäisenä. Aseta kierrosmäärä kenttään `Total Laps` (oletus `3`).

## Checkpoint [#checkpoint]

Skripti on tarkoitettu maailmaan.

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

Pelaajien törmäyttimet eivät koskaan laukaise Unityn `OnTriggerEnter(Collider)`-tapahtumaa WASM-skriptissä. Kun pelaaja saapuu laukaisualueelle, peli kutsuu kyseisen GameObjectin skripteissä metodia `OnPlayerTriggerEnter(Player)` ja välittää sille saapuneen pelaajan. Pelaajan poistuessa peli kutsuu metodia `OnPlayerTriggerExit` (allekirjoitukset löytyvät sivulta [Tapahtumat](../events.md)). Koska tapahtuma saapuu kyseisen tarkistuspisteen omaan skriptiin, `this.index` riittää ilmoittamaan `RaceController`-komponentille, minkä tarkistuspisteen pelaaja ylitti. Myös muiden pelaajien ylitykset laukaisevat tapahtuman, joten skripti ottaa huomioon vain paikallisen pelaajan ylitykset.

`raceController.ReportCheckpoint(index)` on tavallinen C#-metodikutsu. Yhden maailman kaikki skriptit kootaan samaan moduuliin, joten ne voivat viitata toisiinsa kenttien kautta ja kutsua suoraan toistensa metodeja.

## RaceController [#racecontroller]

Skripti on tarkoitettu maailmaan.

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

Molemmat skriptit ovat myös ladattavissa tiedostoina [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) ja [/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

`Update` päivittää ajan tekstikomponenttiin vain, kun näytettävä sekunnin sadasosa vaihtuu. Näin tekstin kirjoituskertoja on vähemmän.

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
| Kilpailu käynnissä | Pelaaja ylittää odotetun tarkistuspisteen (pisteet 1…N-1) | Kilpailu käynnissä | `expectedIndex` siirtyy seuraavaan pisteeseen |
| Kilpailu käynnissä | `expectedIndex` on 0 ja pelaaja ylittää tarkistuspisteen 0 | Kierros valmis | `bestLapTime` päivittyy, jos kierros oli aiempaa nopeampi |
| Kierros valmis | `currentLap` on pienempi kuin `totalLaps` | Kilpailu käynnissä | `currentLap++`, `lapStartTime = now`, `expectedIndex = 1` |
| Kierros valmis | `currentLap` on yhtä suuri kuin `totalLaps` | Kilpailu päättynyt | `raceFinished = true`, `raceActive = false` |

Jos pelaaja ylittää tarkistuspisteen väärässä järjestyksessä, skripti näyttää tilaviestin (`"Missed checkpoint N -- go back!"`), mutta kierros jatkuu. Tiukenna tarvittaessa sääntöjä muuttamalla `ReportCheckpoint`-metodia niin, että se aloittaa kierroksen alusta tai hylkää kierrosajan.

## Kilpailun toiminta paikallisessa peliasiakkaassa [#why-this-is-client-local]

Jokainen peliasiakas suorittaa oman kopionsa molemmista skripteistä, ilmoittaa vain paikallisen pelaajan ylityksistä ja mittaa kilpailuaikaa omalla kellollaan. Tietoja ei tarkoituksellisesti synkronoida. Vain pelaajan oma peliasiakas tietää varmasti, milloin pelaaja ylitti tarkistuspisteen, joten tapahtumajärjestystä ei tarvitse sovittaa yhteen eikä ohjausvastuusta tarvitse sopia.

Toteuta kaikille yhteinen tulostaulu lähettämällä viimeisen kierroksen päättyessä ilmoitus maaliin saapumisesta metodilla `Networking.SendMessage` ja toimitustavalla `SendType.Reliable`. Kerää viestit jokaisessa peliasiakkaassa ja näytä tulokset erillisessä tekstikomponentissa. Viestien lähetys ja vastaanotto kuvataan sivulla [Verkkoliikenne](../networking.md), ja sivulla [06: Verkossa synkronoitava laskuri](06-networked-counter.md) on pieni esimerkki.

## Tuetut sisältötyypit [#where-it-works]

Kilpailu on tarkoitettu maailmaan. Laukaisutapahtumat toimivat myös propissa, mutta HUD-näytön tekstejä voi muuttaa vain skriptin omassa sisällössä. `LocalPlayer.CharacterController`-rajapinnan kautta tehdyt muutokset, kuten alla ehdotettu lähtölaskenta, vaikuttavat vain kyseisen peliasiakkaan paikalliseen pelaajaan.

## Testaus [#test-it]

Käytä CCK:n koontipaneelin Build & Test -toimintoa. Kulje pelissä lähtöviivan yli. Kierrosnäyttöön ilmestyy `Lap 1 / 3` ja ajanotto alkaa. Ylitä tarkistuspisteet järjestyksessä ja lopuksi uudelleen lähtöviiva, jolloin kierros päättyy. Jätä tarkoituksella yksi tarkistuspiste väliin, jotta näytössä näkyy viesti "Missed checkpoint". Jos mikään ei reagoi, tarkista, että kunkin tarkistuspisteen törmäyttimessä on Is Trigger valittuna ja että törmäytin on samassa GameObjectissa kuin kyseinen `Checkpoint`. Tarkista myös mahdolliset poikkeukset pelin lokista ([Pelin lokit](/logs/)).

## Esimerkin laajentaminen [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Haamutila | Tallenna `LocalPlayer.CharacterController.GetPosition()` rengaspuskuriin jokaisella `FixedUpdate`-kutsulla parhaan kierroksen ajalta. Toista liike seuraavalla yrityksellä läpikuultavalla haamua esittävällä GameObjectilla. |
| Lähtölaskenta | Lisää lähtölaskenta 3, 2, 1 ja lähtömerkki ennen kuin `raceActive` muuttuu todeksi. Käytä `Time.time`-arvojen erotuksia. `LocalPlayer.CharacterController.SetImmobilized(true)` pitää pelaajan lähtöruudussa lähtömerkkiin asti. |
| Väliajat | Tallenna `Time.time - lapStartTime` kullakin tarkistuspisteellä ja näytä ero parhaan kierroksen vastaavaan aikaan merkinnällä `+/-`. |
| Uudelleenkäynnistyspainike | Maailmakoordinaatistossa näkyvä käyttöliittymäpainike, jonka On Click () kutsuu metodia `RaceController.ResetRace()`. |

Uudelleenkäynnistyspainikkeen metodin vaatimukset kuvataan ohjeessa [UnityEventin kytkemisestä skriptin metodiin](../events.md#calling-your-methods-from-unity-events).
