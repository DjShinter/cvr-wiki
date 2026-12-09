---
title: "Dynamikk: Dynamic Bones, Magica Cloth og vind"
description: "Sekundærbevegelse på avatarer og propper i gjeldende spillbuild, med Dynamic Bones, Magica Cloth 1 og 2, kollisjoner mellom spilleres innhold, CVRWindZone, synkronisert tyngdekraft, tilbakestilling ved teleportering og innholdsfiltre."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

Sekundærbevegelse er den ekstra bevegelsen i blant annet hår, haler, ører, skjørt og stoff. ChilloutVR simulerer den med Dynamic Bones, Magica Cloth 1 og Magica Cloth 2. Her finner du innstillingene spillet overstyrer ved innlasting, hvordan andre spilleres hender påvirker simuleringen, hvordan vind og tyngdekraft virker, og hva spillernes innholdsfiltre fjerner.

## Støttede systemer [#supported-systems]

CCK leverer ingen av de tre systemene og har ingen tilleggsmodul for dem. Importer pakken fra Unity Asset Store til prosjektet og bruk komponentene som vanlig. Spillet har sin egen kopi av hvert system og kjører de serialiserte komponentene med den.

| System | Tillatt i | Merknader |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatarer, propper og verdener | Spillet kjører dem med sin egen jobbaserte implementasjon (`Zettai.DbJobsAvatarManager`). Komponenter med flere røtter bruker fordelingskurvene på hver rot. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatarer, propper og verdener | Virker uten en CCK-modul. Mesh Cloth, Bone Cloth og Bone Spring støttes. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` og tilhørende collidere) | avatarer, propper og verdener | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` og vindkomponentene i Magica Cloth 1 er bare tillatt i verdener. |
| Unity `Cloth` | bare verdener | Spillet fjerner komponenten fra avatarer og propper. |

Magica Cloth 2 er en betalt ressurs du kjøper separat. Spillet bruker det vanlige assemblynavnet `MagicaClothV2`. Importer derfor pakken som den er, og behold navnet på assemblydefinisjonen. Gjeldende spillbuild oppgir ikke hvilken versjon av Magica Cloth 2 den bruker. Sjekk versjonsmerknadene før du oppgraderer pakken i prosjektet.

## Innstillinger for skjuling [#culling-settings-the-game-enforces]

Når spillet laster inn en avatar eller prop, overstyrer det innstillingene for Camera Culling på Magica-komponentene. Innstillingene i Inspector kan derfor avvike fra dem spillet bruker.

| Komponent | Din egen avatar | Alle andre kopier (andre spilleres avatarer og alle propper) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, Mesh Cloth | Camera Culling `Off` | Camera Culling `Keep` (pause når stoffet er skjult), metoden `ManualRenderer` og stoffets egne kilderendere som grunnlag for skjuling |
| Magica Cloth 2, Bone Cloth og Bone Spring | Camera Culling `Off` | Spillet beholder innstillingen du har valgt |
| Magica Cloth 1, alle stofftyper | Spillet overstyrer skjulemodusen | Spillet overstyrer skjulemodusen for Mesh Cloth og beholder innstillingen du har valgt for de øvrige typene |

Stoffet på din egen avatar fortsetter å simuleres mens du ser bort eller bruker et speil. Hvis du beholder standardmodusen `AnimatorLinkage` for Bone Cloth i Magica Cloth 2, følger den avatarens `Animator`. Spillet setter Animator på andre spilleres avatarer til Cull Update Transforms. Det tilsvarer `Reset`, slik at Bone Cloth på andre spilleres avatarer tilbakestilles når ingen av stoffets rendere er synlige.

På avatarer slår spillet også av Magicas egen håndtering av teleportering. Det setter `teleportMode` i Magica Cloth 2 til ingen og slår av `ResetAfterTeleport` i Magica Cloth 1, siden spillet selv tilbakestiller stoffet. Se [Teleportering](#teleports).

## Kollisjoner mellom spilleres innhold [#intercollision]

Collidere fra én spiller kan påvirke Dynamic Bones og Magica Cloth 2 hos en annen. `CVRDynamicsManager` håndterer kollisjonene og følger innstillingene til hver spiller, så du kan ikke tvinge dem av eller på fra avataren din. Magica Cloth 1 deltar ikke.

| Innstillingsnøkkel | Verdier | Verdi etter migrering av innstillingene | Funksjon |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | på, av | på | Slår funksjonen av eller på. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Hvem dine collidere kan påvirke. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Hvem som kan påvirke dynamikken din med sine collidere. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Kollisjoner mellom to andre parter. Med `Friends` må begge være vennene dine. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Hvilke collidere som deles, ut fra hvilket Humanoid-bein de ligger under. |

Spillet tilordner hver collider det nærmeste Humanoid-beinet ved å sjekke overordnede objekter i opptil 20 nivåer. `Hands` deler collidere under venstre eller høyre håndbein, og `HandAndFingers` tar også med fingerbeina. `Everything` deler alle, også collidere som ikke ligger under et Humanoid-bein.

Spillet regner bare selve avataren som deg eller en venn. For propper bruker det vennestatusen til spilleren som satte dem ut. En prop du selv har satt ut, regnes verken som deg eller som en venn. Med standardvalget `Friends` påvirker derfor ikke dine egne hender stoffet på dine egne propper. Det krever `Everyone`.

### Standardcollidere for hender [#default-hand-colliders]

For at hendene skal virke på alle Humanoid-avatarer, legger spillet til en Dynamic Bone-collider og en kapselcollider for Magica Cloth 2 på hvert håndbein hvis hånden mangler en collider av den typen. Størrelsen følger lengden på håndbeina. Har du allerede lagt en collider av den aktuelle typen under hånden, bruker spillet den som håndcollider. Plasser egne håndcollidere hvis du vil bestemme hvor stor del av hånden som påvirker andre spilleres dynamikk.

### Deling av collidere [#which-colliders-are-shared]

For Dynamic Bones hopper spillet over en collider hvis `Bound` er `Inside`, hvis den er en plancollider, eller hvis størrelsen er over `0.5`. Spillet beregner størrelsen ved å gange den største aksen i verdensskalaen med den største av colliderens radius, andre radius og høyde. Magica Cloth 2 deler aldri plancollidere.

Sett `NIC` i hakeparenteser i navnet på GameObject-et, for eksempel `HandCollider [NIC]`, hvis en Dynamic Bone-collider bare skal påvirke din egen dynamikk. Når collideren starter, sjekker spillet navnet mot mønsteret `\[.*NIC.*\]`, med skille mellom store og små bokstaver. Ved treff slår spillet av kollisjoner med andres innhold for denne collideren. Magica Cloth 2 har ingen tilsvarende navnemerking.

### Globale kollisjoner for Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Fra 2026.4.0 bruker Magica Cloth 2 en felles samling med collidere. Hver stoffkomponent får bare collidere fra avatarer og propper med referansepunkt innenfor 3 m fra sitt eget. Spillet oppdaterer samlingen omtrent én gang i sekundet. Det hindrer hakking i folkerike instanser der den globale innstillingen er på. Kollisjoner mellom Dynamic Bones har ingen slik avstandsgrense.

## Vind [#wind]

All vind i spillet går via `ABI.CCK.Components.CVRWindZone` i `Assembly-CSharp.dll`. Komponenten finnes bare i spillet. Når en verden eller prop lastes inn, legger spillet til en `CVRWindZone` ved siden av hver `WindZone` fra Unity, hver `MagicaWindZone` fra Magica Cloth 2 og hver vindkomponent fra Magica Cloth 1. Spillet kopierer innstillingene til den nye sonen og oppretter komponentene som mangler på samme objekt. Én sone kan dermed styre vinden i Unity, Magica Cloth 1, Magica Cloth 2 og Dynamic Bones samtidig. Unity-vinden omfatter terrengtrær og alt annet som leser Unity Wind Zones.

Vindkilder er bare tillatt på propper og i verdener. Spillet tillater ikke lenger Unity Wind Zones, `MagicaWindZone` eller `CVRWindZone` på avatarer, så en avatar kan ikke blåse på sitt eget hår. Vind påvirker alltid Dynamic Bones etter at den tidligere vindinnstillingen ble fjernet. Spillere kan fjerne vindsoner fra propper med innholdsfilteret for vindsoner.

| Felt i `CVRWindZone` | Standardverdi | Intervall | Merknader |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` |  | Verdier i tabellen nedenfor. |
| `windMain` | `5` | `0` til `30` | Styrke. |
| `windTurbulence` | `1` | `0` til `1` |  |
| `radius` | `10` |  | Kulemoduser. |
| `boxSize` | `(10, 10, 10)` |  | Boksmodus. |
| `directionAngleX`, `directionAngleY` | `0` | `-180` til `180` | Retning for de retningsstyrte modusene, relativt til objektet. |
| `windPulseMagnitude` | `0.5` | `0` til `1` | Spillet overfører verdien til Unity-vinden. |
| `windPulseFrequency` | `0.5` | `0` til `10` | Spillet overfører verdien til Unity-vinden og Magica Cloth 1. |
| `attenuation` | jevn inn- og uttoning fra `1` til `0` |  | Demping fra midten av området til kanten. |
| `isAddition` | `false` |  | Additiv sone, se nedenfor. |

| Modus | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind` med `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind` med `boxSize` |
| `SphereRadial` | Spherical | Sphere Radial | `MagicaAreaWind` med `radius` |

Ved konvertering blir en Unity Wind Zone med Directional til `GlobalDirectional`, mens Spherical blir til `SphereRadial`. Spillet beholder styrke, turbulens og begge pulsverdiene. En `MagicaWindZone` beholder modus, styrke, turbulens, retning, demping, størrelse og flagget for additiv vind. Retningsbestemt vind fra Magica Cloth 1 blir til `GlobalDirectional`, mens områdebasert vind blir til `BoxDirectional` eller `SphereDirectional`. For felt kilden mangler, bruker spillet standardverdiene ovenfor.

### Kombinasjon av vindsoner i Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones legger sammen vind på samme måte som Magica Cloth 2. For hvert bilde måler spillet vinden i sentrum av beina på avataren eller proppen, én gang per sett med Dynamic Bones.

1. Ta med alle soner som gir en merkbar kraft ved målepunktet. Regn en global sone som uendelig stor.
2. Bruk den ikke-additive sonen med minst volum som grunnkraft. Et lite vindkastområde innenfor en vind som dekker hele verdenen, erstatter dermed den større sonen der de overlapper.
3. Legg til kraften fra opptil tre additive soner i rekkefølgen de ble aktivert. Se bort fra øvrige additive soner.

## Tyngdekraft [#gravity]

Tyngdekraftsoner og endringer i verdens tyngdekraft påvirker også dynamikken. Klienten din legger tyngdekraften den bruker på deg, i bevegelsespakken. De andre klientene bruker den mottatte retningen på Dynamic Bones, Magica Cloth 1 og Magica Cloth 2 på sin kopi av avataren din. Klientene slipper dermed å måle tyngdekraften for hver avatar i instansen, og alle ser håret ditt falle samme vei. Se [Gravity Zone](/cck/components/gravity-zone) for selve sonene.

## Teleportering [#teleports]

Når du teleporterer uten interpolering, for eksempel når spillet plasserer deg på nytt ved respawn, øker klienten en kontinuitetsteller i bevegelsespakken. Klienten din og alle mottakerklientene tilbakestiller da Dynamic Bones, Magica Cloth 1 og Magica Cloth 2 på avataren din, men beholder den gjeldende posituren. Hår og stoff flytter seg direkte til den nye posisjonen uten å strekke seg over kartet eller riste. Derfor slår spillet av Magicas egen registrering av teleportering på avatarer.

## Innholdsfiltre [#content-filters]

En spillers innholdsfilter kan fjerne dynamikk fra avataren eller proppen din før den vises. [Innholdsfiltrering](/cck/content-filtering) beskriver filtrene og standardvalgene. Tabellen viser hva hvert filter fjerner fra dynamikksystemene.

| `Removable`-flagg | Komponenter som fjernes |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, Bone Cloth og Bone Spring i Magica Cloth 2, og `MagicaBoneCloth` og `MagicaBoneSpring` fra Magica Cloth 1 |
| `DynamicMesh` | Mesh Cloth i Magica Cloth 2 og `MagicaMeshCloth` fra Magica Cloth 1 |
| `DynamicBones` og `DynamicMesh` sammen | `MagicaMeshSpring`, `MagicaRenderDeformer` og `MagicaVirtualDeformer` fra Magica Cloth 1 |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` og alle collidere fra Magica Cloth 1 og 2 |
| `WindZone` | Unity `WindZone`, `MagicaWindZone` og `CVRWindZone` på propper |

Før 2026.4.0 fjernet Dynamic Mesh-filteret Mesh Cloth fra Magica Cloth 2 bare hvis spilleren også filtrerte bort Dynamic Bones. Nå fjerner hvert filter sin egen stofftype uavhengig av det andre.

Bygg avataren slik at den fortsatt ser riktig ut uten dynamikk. Hvis et skjørt bare ser ut som et skjørt mens stoffet simuleres, ser det ødelagt ut for spillere som filtrerer bort simuleringen.

## Relaterte emner [#related]

[Skalering og skjuling](/avatars/scaling-and-culling) beskriver hva som skjer med dynamikken når spillet skjuler andre spilleres avatarer. [CVR Avatar](/cck/components/cvr-avatar) er rotkomponenten, og [CVR Pointer](/cck/components/cvr-pointer) forklarer hvorfor pekere bør ligge utenfor Magica Cloth-hierarkiet.
