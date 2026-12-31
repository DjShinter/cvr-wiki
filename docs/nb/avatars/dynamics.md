---
title: "Dynamikk: Dynamic Bones, Magica Cloth og vind"
description: "Sekundærbevegelse på avatarer og propper i gjeldende spillbuild: Dynamic Bones, Magica Cloth 1 og 2, kollisjoner mellom spilleres innhold, vindsoner, synkronisert tyngdekraft, tilbakestilling ved teleportering og innholdsfiltre som fjerner dynamikk."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

Sekundærbevegelse omfatter alt som svinger, spretter eller blafrer av seg selv, som hår, haler, ører, skjørt og annet stoff. ChilloutVR bruker tre systemer til dette: Dynamic Bones, Magica Cloth 1 og Magica Cloth 2. Her beskrives hvilke innstillinger for skjuling spillet overstyrer når avataren eller proppen din er lastet inn, hvordan andre spilleres hender påvirker dynamikken, hvordan vind og tyngdekraft virker, og hva innholdsfiltrene til den som ser innholdet, fjerner.

## Støttede systemer [#supported-systems]

Ingen av de tre systemene følger med CCK. Importer pakken fra Unity Asset Store i prosjektet og bruk komponentene på vanlig måte. CCK har ingen tilleggsmodul for dem. Spillet har sin egen kopi av hvert system, som det bruker til å kjøre de lagrede komponentene dine.

| System | Tillatt i | Merknader |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatarer, propper og verdener | Spillet kjører dem med sin egen implementasjon, så enkelte detaljer avviker fra versjonen i Asset Store. Komponenter med flere røtter bruker fordelingskurvene på hver rot. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatarer, propper og verdener | Alle tre typene fungerer: Mesh Cloth, Bone Cloth og Bone Spring. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` og tilhørende collidere) | avatarer, propper og verdener | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` og vindkomponentene til Magica Cloth 1 er bare tillatt i verdener. |
| Unity `Cloth` | bare verdener | Spillet fjerner komponenten fra avatarer og propper. |

Magica Cloth 2 er en betalt ressurs som du kjøper separat. Spillet refererer til den med det vanlige assemblynavnet `MagicaClothV2`, så importer pakken som den er, og behold navnet på assemblydefinisjonen. Sjekk versjonsmerknadene for å finne ut hvilken versjon av Magica Cloth 2 spillet bruker, før du oppgraderer pakken i prosjektet.

## Innstillinger for skjuling som spillet overstyrer [#culling-settings-the-game-enforces]

Når en avatar eller prop lastes inn, endrer spillet innstillingene for Camera Culling på Magica-komponentene. Innstillingene du velger i Inspector, er derfor ikke alltid de spillet bruker.

| Komponent | Din egen avatar | Alle andre kopier (andre spilleres avatarer og alle propper) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, Mesh Cloth | Camera Culling `Off` | Camera Culling `Keep` (pause når stoffet er skjult), metoden `ManualRenderer`, med stoffets egne kildekomponenter for gjengivelse som grunnlag for skjuling |
| Magica Cloth 2, Bone Cloth og Bone Spring | Camera Culling `Off` | Beholder innstillingen du har valgt |
| Magica Cloth 1, alle stofftyper | Spillet overstyrer skjulemodusen | Spillet overstyrer skjulemodusen for Mesh Cloth og beholder innstillingen for øvrige stofftyper |

Stoffet på din egen avatar tar aldri pause i simuleringen, selv når du ser bort eller bruker et speil. Hvis du beholder standardmodusen `AnimatorLinkage` for Bone Cloth i Magica Cloth 2, følger den avatarens `Animator`. Spillet setter hver avatars `Animator`, også på kopiene av andre spilleres avatarer, til Always Animate. Magica tolker dette som skjulemodusen `Off`, så Bone Cloth på andre spilleres avatarer fortsetter å simuleres selv når ingen av stoffets gjengivelseskomponenter er synlige. Skjuling på grunn av avstand, synsfelt og rang deaktiverer fortsatt hele avataren, inkludert stoffet (se [Skalering og skjuling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

På avatarer slår spillet også av Magicas egen håndtering av teleportering (setter `teleportMode` i Magica Cloth 2 til ingen og fjerner avkrysningen for `ResetAfterTeleport` i Magica Cloth 1), siden spillet selv tilbakestiller stoffet. Se [Teleportering](#teleports) nedenfor.

## Kollisjoner mellom spilleres innhold [#intercollision]

Collidere fra én spiller kan dytte på Dynamic Bones og Magica Cloth 2 hos en annen spiller. Innstillingene til hver spiller under Settings > Interactions > Dynamic Bone Interaction styrer dette fullt ut, så du kan ikke tvinge funksjonen av eller på fra avataren din. Magica Cloth 1 deltar ikke i slike kollisjoner.

| Innstilling (nøkkel) | Verdier | Standardverdi | Funksjon |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | på, av | på | Hovedbryter for funksjonen. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Hvem dine collidere kan påvirke dynamikken til. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Hvem som kan påvirke din dynamikk med sine collidere. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Kollisjoner mellom to andre parter. Med Friends må begge være vennene dine. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Hvilke collidere som deles ut fra hvilket humanoidbein de ligger under. |

Spillet finner plasseringen til en collider ved å søke etter nærmeste humanoidbein blant overordnede objekter, opptil 20 nivåer opp. Hands deler collidere under venstre eller høyre håndbein, mens HandAndFingers også tar med fingerbeina. Everything deler alle collidere, også de som ikke ligger under et humanoidbein.

Spillet regner bare spillerens avatar som «deg» eller «en venn». Ved behandling av propper bruker spillet vennestatusen til spilleren som satte dem ut. En prop du selv har satt ut, regnes verken som din egen eller som en venns prop. Med standardvalget Friends påvirker derfor ikke dine egne hender stoff på dine egne propper. Det krever Everyone.

### Standardcollidere for hender [#default-hand-colliders]

For at hendene skal fungere på alle humanoidavatarer, legger spillet til en Dynamic Bone-collider og en kapselcollider for Magica Cloth 2 på begge håndbeina når det mangler en collider av den aktuelle typen under hånden. Størrelsen følger den målte lengden på håndbeina. Hvis det allerede finnes en collider av typen et sted under hånden, bruker spillet den og merker den som håndcollider i stedet for å legge til en ny. Plasser egne håndcollidere for å bestemme hvor stort område hendene dine påvirker i dynamikken til andre spillere.

### Deling av collidere [#which-colliders-are-shared]

Ikke alle collidere deltar. For Dynamic Bones utelater spillet en collider hvis `Bound` er `Inside`, hvis den er en plancollider, eller hvis størrelsen er større enn `0.5`. Størrelsen beregnes ved å gange den største aksen i verdensskalaen med den største av colliderens radius, andre radius og høyde. Magica Cloth 2 deler aldri plancollidere.

Hvis en Dynamic Bone-collider bare skal påvirke dine egne bein, setter du `NIC` i hakeparenteser i navnet på GameObject-et, for eksempel `HandCollider [NIC]`. Når collideren starter, sjekker spillet navnet mot mønsteret `\[.*NIC.*\]` (med skille mellom store og små bokstaver) og slår av kollisjoner med andre spilleres innhold for den ved treff. Collideren påvirker fortsatt dine egne bein. Magica Cloth 2 har ingen tilsvarende navnemerking for collidere.

### Globale kollisjoner for Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Siden 2026.4.0 bruker Magica Cloth 2 en felles samling med collidere ved kollisjoner mellom spilleres innhold, i stedet for å legge til alle tillatte collidere på hver stoffkomponent. Hver stoffkomponent mottar bare collidere fra avatarer og propper med referansepunkt innenfor 3 m fra sitt eget. Spillet oppdaterer samlingen omtrent én gang i sekundet. Dette hindrer hakking i instanser med mange spillere når Global Interaction er aktivert. Dynamic Bones har ingen tilsvarende avstandsgrense for kollisjoner mellom spilleres innhold.

## Vind [#wind]

Plasser én vindkilde i en prop eller verden, enten Unitys `WindZone` eller `MagicaWindZone` fra Magica Cloth 2 (vindkomponentene fra Magica Cloth 1 fungerer bare i verdener). Den påvirker alle systemene: Unitys egen vind (trær i terrenget og alt annet som bruker Unity Wind Zones), Magica Cloth 1, Magica Cloth 2 og Dynamic Bones. Når innholdet lastes inn, legger spillet til tilsvarende vindkilder for de andre systemene på objektet med innstillingene fra tabellen nedenfor. Du trenger derfor ikke én vindkomponent for hvert system. Vind fra en Magica-kilde dreier også Unity-vinden når objektet dreies.

Vindkilder er bare tillatt i propper og verdener. Unity Wind Zones og `MagicaWindZone` er ikke tillatt på avatarer, så en avatar kan ikke blåse på sitt eget hår. Den tidligere vindinnstillingen for Dynamic Bones er fjernet. Vind påvirker nå alltid Dynamic Bones. Spillere som ikke ønsker vind fra propper, kan fjerne vindsonene med innholdsfilteret Wind Zones.

| Komponent du plasserer | Resulterende modus | Verdier som kopieres fra komponenten | Verdier som ikke kopieres |
|-----------|---------|----------------------------|------------|
| Unity `WindZone`, Directional | Global retningsbestemt vind | Main, Turbulence, Pulse Magnitude, Pulse Frequency. Retningen følger objektets fremoverretning. | |
| Unity `WindZone`, Spherical | Radiell vind i en kule | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. Sonen får alltid radius `10`, og spillet setter også Radius på Unity-sonen til `10`. |
| `MagicaWindZone` | Samme modus: Global, Sphere, Box eller Sphere Radial | Main, turbulens, retningsvinkler, demping, flagget for additiv vind og radius eller boksstørrelse | Pulsstyrke og pulsfrekvens |
| Retningsbestemt vind i Magica Cloth 1 | Global retningsbestemt vind | Main, turbulens, frekvens, retning | Pulsstyrke |
| Områdebasert vind i Magica Cloth 1 | Retningsbestemt vind i en boks eller kule | Main, turbulens, frekvens, retning, områdets radius og størrelse | Demping |

For verdier som ikke kopieres, bruker spillet standardverdiene: styrke `5` (intervall fra `0` til `30`), turbulens `1`, radius `10`, boksstørrelse `10` langs hver akse, retningsvinkler `0`, pulsstyrke `0.5`, pulsfrekvens `0.5`, en dempingskurve som går gradvis fra `1` i sentrum til `0` ved kanten, og additiv vind avslått. Dynamic Bones måler en kulesone som radiusen ganget med objektets skalering langs X-aksen, og en bokssone i objektets lokale koordinater. Når objektet skaleres, skaleres dermed også området.

| Modus | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| Global retningsbestemt vind | Directional | Global | Directional Wind |
| Retningsbestemt vind i en kule | Directional | Sphere | Area Wind med angitt radius |
| Retningsbestemt vind i en boks | Directional | Box | Area Wind med angitt boksstørrelse |
| Radiell vind i en kule | Spherical | Sphere Radial | Area Wind med angitt radius |

### Kombinasjon av vindsoner i Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones kombinerer vinden på samme måte som Magica Cloth 2. For hvert bilde måler spillet vinden i ett punkt per sett med Dynamic Bones (midtpunktet av beina på avataren eller proppen), fremfor å måle ved hvert bein:

1. Ta med alle soner som gir merkbar kraft i målepunktet. Regn en global sone som uendelig stor.
2. Bruk den ikke-additive sonen med minst volum som grunnkraft. Et lite vindkastområde i en bris som dekker hele verdenen, erstatter dermed brisen.
3. Legg til kraften fra opptil tre additive soner i rekkefølgen de ble aktivert. Se bort fra øvrige additive soner.

## Tyngdekraft [#gravity]

Tyngdekraftsoner og endringer i verdenens tyngdekraft påvirker også dynamikken din. Spillet synkroniserer retningen over nettverket. Klienten din legger tyngdekraften den bruker på deg, i bevegelsesdataene dine. Alle andre klienter bruker denne retningen på Dynamic Bones, Magica Cloth 1 og Magica Cloth 2 på sin kopi av avataren din, slik at alle ser håret ditt falle samme vei. Se [Gravity Zone](/cck/components/gravity-zone) for selve sonene.

## Teleportering [#teleports]

Når du teleporterer uten interpolering, for eksempel når du plasseres på nytt ved respawn, tilbakestiller både din egen klient og alle mottakerklientene Dynamic Bones, Magica Cloth 1 og Magica Cloth 2 på avataren din, samtidig som de beholder den gjeldende posituren. Hår og stoff flyttes dermed direkte til den nye posisjonen uten å strekke seg over kartet eller riste. Derfor slår spillet av Magicas egen registrering av teleportering på avatarer.

## Deaktivering av Dynamic Bones [#disabling-dynamic-bones]

Når en `DynamicBone` som spillet allerede simulerer, deaktiveres, for eksempel av en animasjon som slår av komponenten eller GameObject-et, gjenoppretter spillet den lokale posisjonen og rotasjonen beina hadde da komponenten ble satt opp. Rotbeinet beholder posisjonen og får bare rotasjonen tilbake hvis det ikke forgrener seg i flere underordnede bein. Før build 27541677 (2026-12-20) ble beina stående i den siste simulerte posituren.

## Innholdsfiltre [#content-filters]

Innholdsfilteret til en annen spiller kan fjerne dynamikk fra avataren eller proppen din før den vises. Hver oppføring under Removables i Settings > Content Filters kan settes til Hide, Friends eller Show. Se [Innholdsfiltrering](/cck/content-filtering) for standardverdiene. Tabellen viser hva hvert filter fjerner fra dynamikksystemene.

| Filter | Komponenter som fjernes |
|--------|---------|
| Bone Dynamics | `DynamicBone`, Bone Cloth og Bone Spring i Magica Cloth 2, og `MagicaBoneCloth` og `MagicaBoneSpring` i Magica Cloth 1 |
| Cloth Dynamics | Mesh Cloth i Magica Cloth 2 og `MagicaMeshCloth` i Magica Cloth 1 |
| Bone Dynamics og Cloth Dynamics sammen | `MagicaMeshSpring`, `MagicaRenderDeformer` og `MagicaVirtualDeformer` i Magica Cloth 1 |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` og alle collidere i Magica Cloth 1 og 2 |
| Wind Zones (bare propper) | Unity `WindZone` og `MagicaWindZone`, samt vinden spillet la til for dem |

Før 2026.4.0 fjernet filteret Cloth Dynamics bare Mesh Cloth fra Magica Cloth 2 hvis Bone Dynamics også var filtrert bort. Nå fjerner hvert filter sin egen stofftype uavhengig av det andre.

Bygg avataren slik at den fortsatt ser riktig ut uten dynamikk. Et skjørt som bare ser ut som et skjørt mens stoffet simuleres, vil se ødelagt ut for alle som filtrerer bort dynamikken. Test dette ved å sette Bone Dynamics og Cloth Dynamics til Hide mens Filter Own Avatar er aktivert (innstillingen bruker filtrene på din egen avatar og er på som standard). Last avataren inn på nytt og se på den i et speil.

## Se også [#related]

[Skalering og skjuling](/avatars/scaling-and-culling) beskriver hva som skjer med dynamikken på andre spilleres avatarer når de skjules. [CVR Avatar](/cck/components/cvr-avatar) er rotkomponenten, og [CVR Pointer](/cck/components/cvr-pointer) forklarer hvorfor pekere ikke bør ligge under Magica Cloth i hierarkiet.
