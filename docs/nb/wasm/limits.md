---
title: Grenser
description: Hvor mye tid, minne, lagringsplass og båndbredde et WASM-skript i CVR får, hva som skjer ved overskridelser, hvilke Unity-kall spillet begrenser eller avviser, og hvordan du holder deg innenfor grensene.
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "1eb92271faed"
---

Alle skript har et tidsbudsjett per kall, grensekontroller for Unity-kall som kan medføre risiko, en lagringskvote per verden og et nettverksbudsjett per innholdsobjekt. Her finner du grenseverdiene, hva som skjer når skriptet overskrider dem, og hvordan du kan holde deg innenfor dem.

## Beregningsbudsjett [#compute-budget]

Hver innlastede kopi av innholdet (verdenen, hver prop som er satt ut, hver avatar) har en beregningspott som alle skriptkomponentene i kopien deler. Hvert kall til skriptene bruker tid fra potten, enten det er `Update`, en fysikkcallback, en spillerhendelse eller mottak av en melding. Spillet måler den faktiske tiden som går fra skriptkallet begynner til det returnerer, inkludert tiden det bruker på Unity- og CVR-kall.

| Innstilling | Verden | Prop eller avatar |
| --- | --- | --- |
| Full beregningspott | 10000 ms | 500 ms |
| Påfyllingshastighet | 200 ms per sekund | 50 ms per sekund |
| Minste tidsbudsjett per kall | 10 ms | 2 ms |
| Største tidsbudsjett per kall | 200 ms | 50 ms |

Før hvert kall fylles potten på ut fra tiden som har gått siden forrige kall, opp til full kapasitet. Kallet får bruke tiden som er tilgjengelig i potten, men alltid innenfor nedre og øvre grense. Etterpå trekkes tiden kallet brukte, fra potten. I praksis kan et verdensskript bruke omtrent 200 ms på beregning for hvert sekund som går (20 %), mens et propskript eller avatarskript kan bruke omtrent 50 ms (5 %). Bruker skriptet mer, tømmes potten, og alle senere kall får bare minstebudsjettet.

Det første bildet er et unntak. Fram til innholdets første fysikkbilde er ferdig, kan et kall bruke hele potten uten øvre grense per kall. Oppretting av skriptkomponentene, gjenoppretting av feltverdiene og den første runden med hendelser kan dermed ta opptil 10 s i en verden eller 0,5 s i en prop eller avatar.

### Følger av en overskridelse [#what-a-call-that-runs-over-does]

Spillet avbryter kallet der det er kommet, og loggen viser en `TrapException`. Hva som skjer videre, avhenger av når avbruddet oppstår.

| Tidspunkt | Hva som skjer |
| --- | --- |
| Under oppretting av skriptkomponentene og gjenoppretting av de lagrede feltverdiene | Loggen viser `WasmVM threw a trap exception:` med årsaken. Innholdets skript merkes som krasjet, og ingen av skriptkomponentene i innholdet mottar flere hendelser. |
| I en senere hendelse | Loggen viser en `TrapException`. Spillet fortsetter å kalle skriptene i innholdet, men en modul som er avbrutt midt i koden, kan ikke fortsette. Alle senere kall til skriptene i innholdet mislykkes umiddelbart med en ny `TrapException`, og ingen av dem kjører igjen før innholdet lastes inn på nytt. Endringer fra det avbrutte kallet blir stående ufullført. |

Et ubehandlet unntak i koden har en annen virkning. Spillet fanger unntaket på slutten av hendelsen, logger det og fortsetter (se [Kompileringsfeil og feilsøking](errors-and-debugging.md#exceptions-in-your-script)). Hvis du vil stoppe skriptene i innholdet med vilje, kan du kalle `CVRUtils.CrashVM()` fra navnerommet `CVR`. Loggen viser `Purposely crashing the WasmVM.`, og ingen av skriptkomponentene i innholdet mottar flere hendelser. `CVRUtils` finnes bare i WASM-builden og mangler i CCKs kopi av API-et som Unity kompilerer skriptene mot. Legg derfor kallet innenfor `#if CVR_SCRIPTING_ENVIRONMENT`.

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Fysikkfrekvens [#physics-rate]

`FixedUpdate` kjører med en annen frekvens enn Unitys vanlige 50 steg per sekund. Spillet setter `Time.fixedDeltaTime` ut fra hodesettets oppdateringsfrekvens i VR og bildefrekvensgrensen i skrivebordsmodus (144 hvis det ikke finnes noen grense). Frekvensen ligger mellom 30 og 144 steg per sekund, og spillet senker den trinnvis når bildene tar lengre tid. Den varierer mellom spillere og kan endre seg underveis i spillet, så les `Time.fixedDeltaTime` direkte framfor å anta en bestemt verdi.

## Tråder og minne [#threads-and-memory]

Skript kjører på én tråd. Det finnes ingen arbeidstråder, og `async`-kode fortsetter på samme tråd, så `await` gir ingen parallell kjøring.

Spillet setter ingen egen minnegrense for skript. Minne som skriptet tildeler, gis ikke tilbake så lenge innholdet er lastet inn, selv etter at minneoppryddingen har frigjort det i skriptet. Hvis skriptet tildeler minne til en stor tabell én gang, holder det derfor på minnet resten av økten.

## Grensekontroller [#guards]

Spillet kontrollerer argumentene til en rekke Unity-kall som kan skade spillet eller annet innhold. Når spillet avviser et kall, får skriptet et unntak med meldingen i tabellen (i loggen heter unntaket `InvalidOperationException`. [Unntak i skriptet](errors-and-debugging.md#exceptions-in-your-script) viser hvordan du fanger det). Verdier som begrenses til et tillatt intervall, endres uten feilmelding. De fleste av disse kallene er uansett forbeholdt verdener.

| Kall | Grense | Melding ved avvisning |
| --- | --- | --- |
| Oppretting av teksturer og renderteksturer | Høyst 16 384 piksler per side og 1 GiB per tekstur | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` eller `RenderTexture size is too large: ...` |
| Oppretting av teksturer med `createUninitialized: true` | Avvises | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Bare ID-er som `Shader.PropertyToID` returnerte for et navn som begynner med `_CCK`, `_AudioTexture` eller `_Udon` | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Endring av `Physics.gravity` eller `Physics2D.gravity` | Vektorlengden må være endelig og høyst 1000 | `Physics.gravity magnitude is capped at 1000.` (eller `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, NavMesh-områdekostnader og `NavMesh.avoidancePredictionTime` | Må være endelige tall. Skyggeavstanden begrenses til intervallet fra 0 til 10 000, kaskadegrensene til intervallet fra 0 til 1 og prediksjonstiden til intervallet fra 0 til 60 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Lag- eller områdeindeks fra 0 til 31 | `Layer index must be 0..31.` eller `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Bare agentinnstillinger som skriptene i verdenen din har opprettet | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | Lag 13 til 15 fjernes alltid fra masken | Ingen, verdien endres |
| `AudioClip.Create` | Fra 1 til 8 kanaler, fra 1000 til 192 000 Hz, minst én lydprøve og høyst 48 000 000 lydprøver ganget med antall kanaler | `AudioClip.Create: invalid length/channels/frequency.` eller `AudioClip.Create: clip is too large to be created at runtime.` |

Spillet fører lydkilder som et skript legger til med `AddComponent`, gjennom miksergruppen for lydeffekter i verdenen. Lyd fra `AudioSource.PlayClipAtPoint` regnes som verdenslyd i verdensskript og som propplyd ellers.

Når en verden lastes ut, tilbakestiller spillet de globale endringene verdensskriptene har gjort. `Time.timeScale` settes tilbake til 1 og tyngdekraften til `(0, -9.81, 0)`, kollisjonsmaskene for 2D-lagene og skyggeinnstillingene får tilbake standardverdiene, og globale shaderegenskaper som skriptet har skrevet til, tilbakestilles. Spillet frigjør midlertidige renderteksturer skriptet har beholdt, og fjerner NavMesh-data, forbindelser og agentinnstillinger som skriptet har opprettet.

## Fillagring [#file-storage]

[Fillagring](file-storage.md) beskriver hele API-et.

| Grense | Verdi |
| --- | --- |
| Lagringskvote | Verdien spilleren valgte på tillatelsessiden. 4 MB hvis spilleren godtok standardverdien i forespørselen, og 0 hvis spilleren aldri svarte. Hver lagret fil teller med størrelsen på fildataene, pluss 129 byte og størrelsen på filnavnet. Hvis skrivingen ville overskredet kvoten, kaster kallet et unntak uten å skrive noe. |
| Filer | 1000 per verden, inkludert spillets egen indeksfil. |
| Filnavn | Høyst 100 ASCII-tegn, uten tegnene Windows forbyr i filnavn. |
| Tilgjengelighet | Bare verdensskript etter at spilleren har godkjent File Storage. I gjeldende spillbuild krever filoppretting også Read User Files. |

## Nettverk [#networking]

[Nettverk](networking.md) forklarer hvordan grensene påvirker meldingskøen og sendingen i puljer. Hver innlastede kopi av innholdet har sitt eget budsjett.

| Grense | Verdi | Ved overskridelse |
| --- | --- | --- |
| Meldingsstørrelse | 8113 byte meldingsinnhold | Meldingen forkastes ved kall til `SendMessage`, uten feilmelding |
| Sendehastighet over tid | 8 KB per sekund | Meldinger venter i køen |
| Sendetopp | 32 KB | Meldinger venter til budsjettet er fylt på |
| Kø | 256 KB | Nye meldinger forkastes uten feilmelding |

## Tidsbruk ved første build og innlasting [#startup-cost]

Første gang du bygger med CCK på en maskin, laster CCK ned .NET SDK, WASI SDK og CCKs WASM-modul til mappen for CVRs byggeverktøy. Senere builds gjenbruker dem. Spillet gjør tilsvarende når det laster innholdet for første gang. Det kompilerer modulen og legger resultatet i mellomlageret, slik at senere innlastinger går langt raskere.

## Ressursbruk innenfor grensene [#staying-inside-the-limits]

| Unngå | Begrunnelse og alternativ |
| --- | --- |
| Lange løkker i én hendelse | I propper og avatarer er 50 ms den absolutte øvre grensen per kall, og når potten er tom, får kallet bare 2 ms. Fordel arbeidet over flere bilder. |
| Minnetildeling til store tabeller for hvert bilde | Minnebruken vokser, og minnet gis ikke tilbake. Tildel minnet én gang og gjenbruk tabellene. |
| Mange Unity- eller CVR-kall per bilde fra hver skriptkomponent | Hvert kall krever en overgang til spillet. Mellomlagre verdier og samle arbeidet i puljer (se [Ytelse](performance.md)). |
| Gjentatte oppslag om alle spillerne for hvert bilde | Før en egen spillerliste ved hjelp av `OnPlayerJoined` og `OnPlayerLeft`. |
| Sending av tilstand for hvert bilde | Send tilstanden når den endres, og hold meldinger som sendes ofte, små. |

## Se også [#related]

[Ytelse](performance.md) forklarer hvordan du holder skriptet innenfor beregningsbudsjettet, [Skriptets livssyklus](runtime-lifecycle.md) viser hvilke kall som bruker tid fra potten, og [Kompileringsfeil og feilsøking](errors-and-debugging.md) viser logglinjene som oppstår ved disse grensene.
