---
title: Kørselsforløb
description: Hvornår et WASM-script i ChilloutVR starter, rækkefølgen af konstruktøren, værdier fra Inspector, Awake, OnEnable og Start, hvad der kører for hvert billede, hvilke klienter der kører koden, og hvad der sker, når indhold fjernes, eller en verden genindlæses.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "85f7cf74fe72"
---

Et WASM-script følger den velkendte rækkefølge i Unity (`Awake`, `OnEnable`, `Start` og derefter hændelser for hvert billede), men indlæser først feltværdierne fra Inspector. Verdensscripts kører på alle klienter. Avatar- og propscripts kører kun på klienter, hvis indholdsfilter Scripts tillader dem. Her gennemgås hele forløbet fra indlæsning til fjernelse af scriptet og til sidst, hvordan du kan teste det.

## Scriptopstart [#when-your-scripts-start]

| Indhold | Hvornår modulet starter |
| --- | --- |
| Verden | Under indlæsning af verdensscenen, før noget objekt i scenen kører `Awake`. |
| Prop | Under indlæsning af proppen, før den vises. |
| Avatar | Under indlæsning af en spillers avatar, før den vises. |

Første gang klienten indlæser et modul, kompilerer den det og gemmer den kompilerede kopi i cachen, så samme indhold starter hurtigere ved senere indlæsninger.

Når modulet starter, opretter spillet på én gang alle scripts i indholdet, både på aktive og inaktive objekter. Derefter følger de sædvanlige callbacks fra Unity, efterhånden som objekterne bliver aktive.

1. Spillet opretter hvert scriptobjekt med `new`, så dets konstruktør og feltinitialiseringer kører. Værdierne fra Inspector er endnu ikke indlæst.
2. Spillet indlæser værdierne fra Inspector, som blev gemt under build, i hvert script efter tur. Det kalder scriptets `OnAfterDeserialize`, lige efter at scriptets egne værdier er indlæst. Andre scripts har muligvis endnu ikke fået deres værdier, så læs ikke felter fra andre scripts i `OnAfterDeserialize`.
3. På hvert aktivt objekt kører `Awake` og derefter `OnEnable`, hvis komponenten er aktiveret.
4. `Start` kører før scriptets første `Update`, hvis komponenten er aktiveret.
5. Scriptet begynder at modtage hændelser for hvert billede.

Da trin 1 og 2 er gennemført for alle scripts, før noget script kører `Awake`, kan alle scripts sikkert bruge referencer til andre scripts i `Awake`. Felterne indeholder allerede værdierne fra Inspector. Et script på et inaktivt objekt gennemgår trin 1 og 2 ved indlæsning, men dets `Awake` venter, til objektet aktiveres første gang. På en deaktiveret komponent på et aktivt objekt kører `Awake`, mens `OnEnable` og `Start` venter, til komponenten aktiveres. Hvis du deaktiverer og aktiverer den igen, kaldes `OnDisable` og `OnEnable`. `Awake` og `Start` kører kun én gang.

Konstruktøren, feltinitialiseringerne og `OnAfterDeserialize` kræver særlig forsigtighed. En undtagelse her stopper hele modulet (se [Sådan kører scripts](architecture.md#when-your-script-throws)). Hold koden her enkel, og udfør det egentlige arbejde i `Awake` eller `Start`.

Scriptet her skriver hvert trin til loggen, så du kan følge rækkefølgen i spillets log.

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

## Hændelser for hvert billede [#every-frame]

Alle aktiverede scripts på aktive objekter modtager de hændelser for hvert billede, som de definerer.

| Hændelse | Tidspunkt |
| --- | --- |
| `FixedUpdate` | Nul eller flere gange pr. billede, ved hvert fysiktrin. Trinnets varighed afhænger af spillerens indstilling for billedfrekvens eller headsettets opdateringsfrekvens, så læs `Time.fixedDeltaTime` i stedet for at antage 0,02 s. |
| `PostFixedUpdate` | Efter hvert fysiktrin, når spillet og alle andre scripts har afsluttet deres `FixedUpdate`. |
| `Update` | Én gang pr. billede. |
| `PostUpdate` | Når spillet og alle andre scripts har afsluttet `Update`. |
| `LateUpdate` | Én gang pr. billede, efter animation. |
| `PostLateUpdate` | Efter `LateUpdate`, når spillet har beregnet alle spilleres positur for billedet. Læs de endelige knogle- og synspositioner her. |
| `OnInputReady` | Én gang pr. billede, når spillet har indsamlet billedets input. |

Spilhændelser som `OnPlayerJoined`, `OnPropSpawned` eller en netværksbesked kommer ind imellem disse hændelser, når spillet udløser dem. Hændelser for hvert billede og de fleste spilhændelser når kun aktiverede scripts på aktive objekter. `OnWorldPermissionsChanged` når alle scripts i en verden, og trigger- og kollisionshændelser når også deaktiverede scripts, ligesom i Unity. [Hændelser](events.md) viser alle hændelser og deres tidspunkter.

Ved en given hændelse kører scriptene i vilkårlig rækkefølge. `[DefaultExecutionOrder]` kompilerer, men har ingen virkning i den nuværende CCK (se [Kørselsrækkefølge](events.md#execution-order)).

## Klienter, der kører koden [#who-runs-your-code]

Alle klienter i instansen indlæser verdenen samt de props og avatarer, som spillerens filtre tillader. Verdensscripts kører på alle klienter. Avatar- og propscripts kører kun, hvor spillerens indholdsfilter Scripts tillader det. Den enkelte spiller indstiller filteret i Settings på fanen Content Filters, særskilt for avatarer og props. Som standard tillader det scripts på spillerens egen avatar og egne props samt på vennernes avatarer og props. En spiller, der ikke er ven med spilleren, som bruger avataren eller spawnede proppen, har derfor slet ingen kopi af scriptet. Hvis en spiller vælger at gennemtvinge visning af en avatar via personlig moderation, kører avatarens scripts hos spilleren uanset filterets indstilling. Det samme gælder ikke ved tvungen visning af en prop. Verdener filtreres aldrig.

Hverken du eller spilleren får besked, når et script fjernes. Avataren eller proppen fungerer på den pågældende klient uden scriptet og hverken modtager eller sender nogen af dine netværksbeskeder. Sørg derfor for, at indholdet ser acceptabelt ud og fungerer uden scriptet. Hvis Enable Verbose Logging under Content Filter (Experimental settings) er slået til, viser spillerens log linjer som `Destroying WasmRuntimeBehaviour on <name>.` og `Destroying WasmVMAnchor on <name>.`

Ændringer i én klients kopi når kun de andre klienter, hvis du sender dem via [Netværk](networking.md). Med `WasmUtils.GetOwnerContext()` kan hver kopi finde sin ejerkontekst.

| Indhold | `GetOwnerContext()` på ejerens klient | På alle andre klienter |
| --- | --- | --- |
| Verden | `Any` | `Any` |
| Prop | `Self` på klienten hos spilleren, der spawnede proppen | `Other` |
| Avatar | `None` i det nuværende klientbuild, også hos spilleren, der bruger avataren | `None` |

Lad kopien hos spilleren, der spawnede proppen, træffe beslutningerne og sende dem til de andre. I en verden kører alle klienter det samme script, så du skal selv vælge den styrende spiller. Det normale valg er spilleren med det laveste netværks-id, som alle klienter finder på samme måde (se [Valg af styrende spiller](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` returnerer ingen reel spiller i det nuværende klientbuild, så basér ikke styringen på den.

Når en spiller kommer til senere, indlæser spillerens klient indholdet på ny. Kopien starter ved trin 1 ovenfor med værdierne fra Inspector, uafhængigt af hvor langt de andre klienter er nået. Lad derfor nye spillere anmode den styrende spiller om den aktuelle tilstand. I en verden udløses `OnPlayerJoined` også for hver spiller, der allerede var i instansen, fordi klienten indlæser verdenen, før den opretter forbindelse til instansen. En prop eller avatar indlæses, når disse spillere allerede er til stede. Den får derfor ingen `OnPlayerJoined` for dem. Opret den første spillerliste med `Player.GetAllPlayers()` i `Start`. Spring i begge tilfælde spillere over, som allerede er på listen.

## Oprettelse af scripts under kørsel [#scripts-created-while-running]

Et verdensscript kan kopiere objekter med `Instantiate`. Spillet opretter hvert script på kopien og indlæser de værdier fra Inspector, der blev gemt under build. De aktuelle feltværdier på originalen overføres ikke. Derefter kører `Awake`, `OnEnable` og `Start` som for alle andre scripts. Originalen skal være et objekt i dit indhold. Et prefabasset fra projektet kan ikke bruges.

`gameObject.AddComponent<MyScript>()` med en af dine egne scriptklasser udløser en undtagelse i verdens- og propscripts i det nuværende klientbuild (det virker kun i CCK's testtilstand i editoren). Tilføj scriptet til objektet i Unity med komponenten deaktiveret, og aktivér den, når du får brug for den. Da kører `OnEnable`, og `Start` kører før næste `Update`.

## Stop af scripts [#when-scripts-stop]

`SetActive(false)` på et objekt eller `enabled = false` på et script kalder `OnDisable`, hvorefter hændelserne for hvert billede ophører for scriptet, indtil det aktiveres igen. `Destroy` på et objekt i dit indhold (i verdens- og propscripts) kalder `OnDisable` og `OnDestroy` på objektets scripts ved slutningen af billedet.

Spillet fjerner hele indholdet i følgende tilfælde.

| Indhold | Hvornår det fjernes |
| --- | --- |
| Prop | Spilleren, der spawnede proppen, sletter den, et script kalder `Prop.Destroy()`, spillet sletter den, eller du forlader instansen. |
| Avatar | Spilleren, der bruger avataren, skifter avatar eller forlader instansen. På en anden spillers klient også når avataren har været skjult på grund af afstanden eller spillerens grænse for antallet af viste avatarer i 60 sekunder (standardværdien). Når avataren vises igen, indlæses den fra trin 1. |
| Verden | Spilleren forlader verdenen, tilslutter sig en anden instans eller genindlæser verdenen. |

Unity destruerer derefter indholdets objekter, og spillet fjerner modulet i samme trin. Brug på dette tidspunkt `OnDisable` og `OnDestroy` til oprydning i dit eget modul. Beskeder, der stadig ligger i afsendelseskøen, når modulet fjernes, kasseres. Informér derfor de andre spillere om vigtige ændringer tidligere. Feltværdierne og `static`-felterne forsvinder sammen med modulet. Hvis data skal bevares til næste besøg, skal et verdensscript gemme dem i [fillageret](file-storage.md).

Når spillet fjerner en verden, nulstiller det også de globale indstillinger, som verdensscripts kan have ændret, f.eks. `Time.timeScale`, tyngdekraften, skyggeindstillinger, globale shaderværdier og NavMesh-data (se [Grænser](limits.md#guards)). Næste gang du indlæser verdenen, starter dens modul ved trin 1 med værdierne fra Inspector som første gang. Spillet husker spillerens valg i tilladelsesdialogen for verdenen på tværs af besøg (se [Verdenstilladelser](world-permissions.md)).

## Test af kørselsforløbet [#testing-the-lifecycle]

Brug Build & Test i CCK-kontrolpanelet til at bygge en verden eller avatar og indlæse den i ChilloutVR på din egen klient, hvor den kører under spillets faktiske regler. I det nuværende klientbuild spawner Build & Test ingen props, så upload en prop, og spawn den for at teste dens script. CCK's testtilstand i Unity-editoren kører også dine scripts. Gå til fanen Builder i CCK-kontrolpanelet, klik på den lille pileknap til højre for rullemenuen Selected Content, og vælg Test in PlayMode. Vælg Exit PlayMode i samme menu for at stoppe. Scriptenes beskeder fra `Debug.Log` vises i Unitys Console, men her kører alle scripts som ejer med fuld adgang. Adgangsfejl og undtagelser fra avatarscripts i spillet viser sig derfor ikke i editoren.

Indhold fra Build & Test findes kun på din klient. En testverden placerer dig alene i en lokal testinstans, og andre spillere modtager aldrig en testavatar. Hvis noget afhænger af, hvem der kører koden, så upload indholdet, og gå ind i samme instans fra en anden klient, f.eks. med en anden konto eller en ven. En prop, du spawner, returnerer `Self` på din klient og `Other` på den anden. Kun den anden klient viser dig, hvad en spiller, der kommer senere, ser. Med standardindstillingen for Scripts-filteret kører din vens klient dine avatar- og propscripts, mens en fremmed spillers klient ikke gør det. Test de andre kopier fra en klient, hvis spiller er din ven (eller hvor Scripts-filteret er sat til Show), og kontrollér, hvad andre ser, fra en klient, hvis spiller ikke er din ven, eller hvor Scripts-filteret er sat til Hide.

Gem spillets log, før du genstarter spillet, da den erstattes ved hver start. Siden om [Kompileringsfejl og fejlfinding](errors-and-debugging.md) forklarer, hvor den ligger, og hvilke linjer du skal lede efter.

## Relaterede sider [#related]

[Hændelser](events.md) viser alle hændelser og deres signaturer. [Sådan kører scripts](architecture.md) beskriver, hvad scripts deler, og hvordan undtagelser behandles. [Serialisering](serialization.md) viser, hvilke værdier fra Inspector der når felterne, og [Netværk](networking.md) forklarer, hvordan du holder klienterne synkroniseret.
