---
title: Livssyklusen til skript
description: "WASM-skriptstart i ChilloutVR: rekkefølge for konstruktør, Awake, OnEnable og Start, kjøring per bilde og følger av fjerning eller ny innlasting."
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "1db24a98b7f5"
---

Et WASM-skript følger den kjente rekkefølgen fra Unity (`Awake`, `OnEnable`, `Start` og deretter hendelser per bilde), med noen ekstra trinn først for å sette verdiene fra Inspector. Verdensskript kjører på alle klienter. Avatar- og propskript kjører bare på klienter der innholdsfilteret Scripts tillater det. Denne siden følger skriptet fra innlasting til fjerning og forklarer til slutt hvordan du tester livssyklusen.

## Oppstart av skript [#when-your-scripts-start]

| Innhold | Når modulen starter |
| --- | --- |
| Verden | Mens verdensscenen lastes inn, før noe objekt i scenen kjører `Awake`. |
| Prop | Mens proppen lastes inn, før den vises. |
| Avatar | Mens avataren lastes inn for en spiller, før den vises. |

Første gang en klient laster inn en modul, kompilerer den modulen og lagrer den kompilerte kopien i mellomlageret. Dermed går det raskere å laste inn samme innhold senere.

Når modulen starter, oppretter spillet alle skriptene i innholdet på én gang, både på aktive og inaktive objekter. Deretter følger de vanlige callbackene i Unity etter hvert som objektene blir aktive.

1. Spillet oppretter hvert skriptobjekt med `new`, som kjører konstruktøren og feltinitialisatorene. Verdiene fra Inspector er ennå ikke satt.
2. Spillet setter verdiene som ble lagret fra Inspector under bygging, på hvert skript etter tur, og kaller skriptets `OnAfterDeserialize` rett etter at det har fått sine egne verdier. Andre skript kan fortsatt mangle verdiene sine, så ikke les feltene til andre skript i `OnAfterDeserialize`.
3. For hvert aktivt objekt kjøres `Awake`, etterfulgt av `OnEnable` hvis komponenten er aktivert.
4. `Start` kjøres før skriptets første `Update` hvis komponenten er aktivert.
5. Hendelsene per bilde begynner.

Fordi trinn 1 og 2 fullføres for alle skript før noen kjører `Awake`, kan alle skript trygt bruke referanser til andre skript i `Awake`. Feltene har allerede fått verdiene fra Inspector. Et skript på et inaktivt objekt gjennomgår trinn 1 og 2 ved innlasting, men `Awake` venter til objektet blir aktivt for første gang. En deaktivert komponent på et aktivt objekt får `Awake`, mens `OnEnable` og `Start` venter til komponenten aktiveres. Hvis komponenten deaktiveres og aktiveres igjen, kalles `OnDisable` og `OnEnable`, og `Awake` og `Start` kjøres aldri en gang til.

Konstruktøren, feltinitialisatorene og `OnAfterDeserialize` krever særlig forsiktighet, fordi et unntak der stopper hele modulen (se [Kjøring av skript](architecture.md#when-your-script-throws)). Hold dem enkle og gjør selve arbeidet i `Awake` eller `Start`.

Dette skriptet logger hvert trinn, slik at du kan følge rekkefølgen i spilloggen.

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## Hendelser per bilde [#every-frame]

Alle aktiverte skript på aktive objekter mottar hendelsene per bilde som de definerer.

| Hendelse | Tidspunkt |
| --- | --- |
| `FixedUpdate` | Null eller flere ganger per bilde, ved fysikksteget. Steglengden avhenger av spillerens innstilling for bildefrekvens eller hodesettets oppdateringsfrekvens, så les `Time.fixedDeltaTime` fremfor å anta 0,02 s. |
| `PostFixedUpdate` | Etter hvert fysikksteg, når spillet og alle andre skript har fullført `FixedUpdate`. |
| `Update` | Én gang per bilde. |
| `PostUpdate` | Når spillet og alle andre skript har fullført `Update`. |
| `LateUpdate` | Én gang per bilde, etter animasjon. |
| `PostLateUpdate` | Etter `LateUpdate`, når spillet har satt posituren til alle spillere for bildet. Les de endelige posisjonene til bein og synspunkter her. |
| `OnInputReady` | Én gang per bilde, når spillet har samlet inndataene for bildet. |

Spillhendelser som `OnPlayerJoined`, `OnPropSpawned` og mottak av nettverksmeldinger kommer innimellom disse når spillet utløser dem. Hendelser per bilde og de fleste spillhendelser når bare aktiverte skript på aktive objekter. `OnWorldPermissionsChanged` når alle skript i en verden, og trigger- og kollisjonshendelser når også deaktiverte skript, som i Unity. [Hendelser](events.md) viser alle hendelsene og når de utløses.

Innenfor én hendelse kjører skriptene i ubestemt rekkefølge. `[DefaultExecutionOrder]` kompilerer, men har ingen virkning i gjeldende CCK (se [Kjørerekkefølge](events.md#execution-order)).

## Kjøring på ulike klienter [#who-runs-your-code]

Alle klienter i instansen laster inn verdenen og alle propper og avatarer som spillerens filtre ikke blokkerer. Verdensskript kjører på alle klienter. Avatar- og propskript kjører bare der spillerens innholdsfilter Scripts tillater det. Hver spiller stiller inn filteret i Settings, på fanen Content Filters, separat for avatarer og propper. Som standard tillater filteret skript på spillerens egne avatarer og propper og på vennenes innhold. En spiller som ikke er venn med den som bruker avataren eller satte ut proppen, får derfor ingen kopi av skriptet. Når en spiller tvinger frem visning av en avatar ved egenmoderering, kjører avatarens skript på spillerens klient uansett filterinnstilling. Tilsvarende tvungen visning av en prop har ingen slik virkning. Verdener filtreres aldri.

Verken du eller spilleren får beskjed når et skript er fjernet. På den aktuelle klienten fungerer avataren eller proppen uten skriptet og verken mottar eller sender skriptets nettverksmeldinger. Lag derfor innholdet slik at det ser akseptabelt ut og fungerer også uten skriptet. Hvis Enable Verbose Logging under Content Filter (Experimental-innstillingene) er aktivert, viser spillerens logg linjer som `Destroying WasmRuntimeBehaviour on <name>.` og `Destroying WasmVMAnchor on <name>.`

Endringer i kopien på én klient når bare de andre hvis du sender dem med [Nettverk](networking.md). Med `WasmUtils.GetOwnerContext()` kan kopien finne ut hvilken eierkontekst den har.

| Innhold | `GetOwnerContext()` på eierens klient | På alle andre klienter |
| --- | --- | --- |
| Verden | `Any` | `Any` |
| Prop | `Self` på klienten til spilleren som satte ut proppen | `Other` |
| Avatar | `None` i gjeldende spillbuild, også for spilleren som bruker avataren | `None` |

For en prop lar du kopien hos spilleren som satte den ut, ta avgjørelsene og gi beskjed til de andre. I en verden kjører alle klientene samme skript, så du må selv velge hvem som får styringsrett. Et vanlig valg er spilleren med lavest nettverks-ID, som alle klientene finner på samme måte (se [Mønstre for styringsrett](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` returnerer ingen reell spiller i gjeldende spillbuild, så ikke baser løsningen på den.

En spiller som blir med senere, laster inn innholdet på nytt. Kopien begynner på trinn 1 ovenfor med verdiene fra Inspector, uavhengig av tilstanden de andre klientene har kommet til. La derfor nye spillere be klienten med styringsrett om gjeldende tilstand. I en verden utløses `OnPlayerJoined` også for alle spillere som allerede var i instansen, fordi klienten laster inn verdenen før den kobler seg til instansen. En prop eller avatar lastes inn etter at disse spillerne finnes, og mottar derfor ikke `OnPlayerJoined` for dem. Bygg den første spillerlisten fra `Player.GetAllPlayers()` i `Start`. Hopp i begge tilfeller over spillere som allerede er med i listen.

## Oppretting av skript under kjøring [#scripts-created-while-running]

Et verdensskript kan kopiere objekter med `Instantiate`. Hvert skript på kopien opprettes med verdiene som ble lagret fra Inspector under bygging, uavhengig av de gjeldende feltverdiene i originalen, og kjører deretter `Awake`, `OnEnable` og `Start` som alle andre skript. Originalen må være et objekt i innholdet ditt. Prefab-ressurser fra prosjektet kan ikke brukes.

`gameObject.AddComponent<MyScript>()` med en av dine egne skriptklasser kaster unntak i verdens- og propskript i gjeldende spillbuild (det fungerer bare i CCKs testmodus i editoren). Legg skriptet på objektet i Unity med komponenten deaktivert, og aktiver den når du trenger den. Da kjøres `OnEnable`, og `Start` kjøres før neste `Update`.

## Avslutning av skript [#when-scripts-stop]

`SetActive(false)` på et objekt eller `enabled = false` på et skript kaller `OnDisable`, og hendelser per bilde stopper for skriptet frem til det aktiveres igjen. `Destroy` på et objekt i innholdet ditt (verdens- og propskript) kaller `OnDisable` og `OnDestroy` på objektets skript på slutten av bildet.

Hele innholdet fjernes i disse tilfellene.

| Innhold | Fjernes når |
| --- | --- |
| Prop | Spilleren som satte ut proppen, sletter den, et skript kaller `Prop.Destroy()`, spillet fjerner den, eller du forlater instansen. |
| Avatar | Spilleren som bruker avataren, bytter avatar eller forlater instansen. På klienten til en som ser avataren, fjernes den også hvis den har vært skjult på grunn av avstand eller spillerens grense for antall viste avatarer i 60 sekunder (standardverdien). Når den vises igjen, lastes den inn fra trinn 1. |
| Verden | Spilleren forlater verdenen, blir med i en annen instans eller laster inn verdenen på nytt. |

Unity destruerer da objektene i innholdet, og spillet fjerner modulen i samme trinn. Bruk `OnDisable` og `OnDestroy` på dette tidspunktet til opprydding i din egen modul. Meldinger som fortsatt ligger i sendekøen når modulen fjernes, forkastes, så gi andre spillere beskjed om viktige ting tidligere. Feltverdier og `static`-felt forsvinner med modulen. Hvis data skal bevares til neste besøk, må et verdensskript lagre dem med [Fillagring](file-storage.md).

Når en verden lastes ut, tilbakestiller spillet også de globale innstillingene som verdensskript kan ha endret, som `Time.timeScale`, tyngdekraft, skyggeinnstillinger, globale shaderverdier og NavMesh-data (se [Grenser](limits.md#guards)). Når du laster inn verdenen igjen, starter modulen fra trinn 1 med verdiene fra Inspector, som ved første innlasting. Spillet husker likevel spillerens valg i dialogboksen for verdenstillatelser mellom besøk (se [Verdenstillatelser](world-permissions.md)).

## Testing av livssyklusen [#testing-the-lifecycle]

Bruk Build & Test i kontrollpanelet i CCK til å bygge en verden eller avatar og laste den inn i ChilloutVR på din egen klient, der den kjører under de faktiske spillreglene. I gjeldende spillbuild setter Build & Test ikke ut propper, så last opp en prop og sett den ut for å teste skriptet. Testmodusen i CCK i Unity-editoren kjører også skriptene. Klikk på den lille pilknappen til høyre for rullegardinmenyen Selected Content på fanen Builder i kontrollpanelet i CCK, og velg Test in PlayMode. Velg Exit PlayMode i samme meny for å avslutte. Meldingene skriptene skriver med `Debug.Log`, vises i Console i Unity. Der kjører imidlertid alle skript som eier med full tilgang, så tilgangsfeil eller unntak som avatarskript kaster i spillet, kommer ikke frem i editoren.

Innhold fra Build & Test finnes bare på din egen klient. En testverden plasserer deg alene i en lokal testinstans, og andre spillere mottar aldri en testavatar. Hvis noe avhenger av hvem som kjører koden, last opp innholdet og bli med i samme instans fra en annen klient, for eksempel med en annen konto eller sammen med en venn. En prop du setter ut, rapporterer `Self` på din klient og `Other` på den andre, og bare den andre klienten viser hva en spiller som blir med senere, ser. Med standardinnstillingen for Scripts kjører skriptene på avataren og proppene dine hos en venn, men ikke hos en fremmed. Test de andre kopiene fra klienten til en venn (eller der Scripts er satt til Show), og sjekk hva alle andre ser fra klienten til en spiller du ikke er venn med, eller der Scripts er satt til Hide.

Ta vare på spilloggen før du starter spillet på nytt, siden hver oppstart erstatter den. [Kompileringsfeil og feilsøking](errors-and-debugging.md) forklarer hvor den ligger og hvilke linjer du bør se etter.

## Relatert [#related]

[Hendelser](events.md) inneholder alle hendelsene og signaturene deres, [Kjøring av skript](architecture.md) beskriver hva skriptene deler og hvordan unntak håndteres, [Serialisering](serialization.md) viser hvilke verdier fra Inspector som når feltene, og [Nettverk](networking.md) forklarer hvordan klientene holdes synkronisert.
