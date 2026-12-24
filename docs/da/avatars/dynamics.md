---
title: "Dynamik med Dynamic Bones, Magica Cloth og vind"
description: "Det aktuelle spilbuilds simulering af sekundær bevægelse på avatarer og props, herunder Dynamic Bones, Magica Cloth 1 og 2, kollisioner, vindzoner, netværkssynkroniseret tyngdekraft, nulstilling ved teleportering og indholdsfiltrering."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

Sekundær bevægelse omfatter alt, der svajer, hopper eller bølger, såsom hår, haler, ører, skørter og stof. ChilloutVR bruger Dynamic Bones, Magica Cloth 1 og Magica Cloth 2 til denne simulering. Når en avatar eller prop er indlæst, styrer spillet, hvornår simuleringen kører, hvordan andre spilleres hænder kan påvirke den, hvordan vind og tyngdekraft virker på den, og hvilke dele spillerens indholdsfilter kan fjerne.

## Understøttede systemer [#supported-systems]

CCK leverer hverken pakkerne eller tilføjelsesmoduler til dem. Importér den relevante pakke fra Unity Asset Store i projektet, og brug dens komponenter som normalt. Spillet har sin egen kopi af hvert system og bruger den til at køre de serialiserede komponenter.

| System | Tilladt indhold | Bemærkninger |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | Avatarer, props, verdener | Spillet kører komponenterne via sin egen jobbaserede implementering (`Zettai.DbJobsAvatarManager`). Komponenter med flere rødder anvender fordelingskurverne på hver rod. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | Avatarer, props, verdener | Spillet understøtter mesh cloth, bone cloth og bone spring uden et CCK-modul. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` og de tilhørende collidere) | Avatarer, props, verdener | Spillet tillader kun `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` og vindkomponenterne fra Magica Cloth 1 i verdener. |
| Unity `Cloth` | Kun verdener | Spillet fjerner komponenten fra avatarer og props. |

Magica Cloth 2 købes separat. Spillet henviser til pakken via dens sædvanlige assemblynavn `MagicaClothV2`, så importér den som leveret, og behold navnet på dens assemblydefinition. Det aktuelle spilbuild angiver ikke den medfølgende version af Magica Cloth 2. Kontrollér derfor udgivelsesnoterne, inden du opgraderer pakken i projektet.

## Spillets indstillinger for frasortering [#culling-settings-the-game-enforces]

Når en avatar eller prop indlæses, overskriver spillet indstillingerne for kamerabaseret frasortering på Magica-komponenter, så de kan afvige fra indstillingerne i Inspector.

| Komponent | Din egen avatar | Alle andre kopier (andre spilleres avatarer og alle props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Kamerafrasortering på `Off` | Kamerafrasortering på `Keep` (pause, mens objektet er skjult) med metoden `ManualRenderer` og stoffets egne kilderenderere som grundlag |
| Magica Cloth 2, bone cloth and bone spring | Kamerafrasortering på `Off` | Spillet bevarer indstillingen |
| Magica Cloth 1, alle stoftyper | Spillet overskriver frasorteringstilstanden | Spillet overskriver tilstanden for mesh cloth og bevarer indstillingen for øvrige stoftyper |

Stofsimuleringen på din egen avatar fortsætter, også når du kigger væk eller bruger et spejl. Med standardtilstanden `AnimatorLinkage` følger bone cloth fra Magica Cloth 2 avatarens `Animator`. For andre spilleres avatarer sætter spillet Animator-tilstanden til Cull Update Transforms, hvilket svarer til `Reset` i Magica Cloth 2. Bone cloth nulstilles derfor, når ingen af dens renderere er synlige.

Spillet slår også Magicas egen teleporteringshåndtering fra på avatarer, fordi det selv nulstiller stoffet. Det sætter Magica Cloth 2-feltet `teleportMode` til none og slår `ResetAfterTeleport` fra i Magica Cloth 1. Se [Teleportering](#teleports).

## Kollision mellem spilleres dynamikkomponenter [#intercollision]

Kollision mellem spilleres dynamikkomponenter lader én spillers collidere skubbe til en anden spillers Dynamic Bones og Magica Cloth 2. `CVRDynamicsManager` håndterer kollisionerne og følger udelukkende hver enkelt spillers indstillinger, så en avatar kan ikke selv slå funktionen til eller fra. Magica Cloth 1 deltager ikke.

| Indstillingsnøgle | Værdier | Værdi efter migrering af indstillinger | Virkning |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | til, fra | til | Slår funktionen til eller fra. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Hvilke spilleres dynamikkomponenter dine collidere må påvirke. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Hvilke spilleres collidere der må påvirke dine dynamikkomponenter. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Kollision mellem to andre parter. Med `Friends` skal begge være dine venner. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Hvilke collidere spillet deler, ud fra knoglen de sidder under i Humanoid-rigget. |

Spillet finder colliderens placering ved at søge op gennem højst 20 niveauer i hierarkiet efter den nærmeste Humanoid-knogle. `Hands` deler collidere under venstre eller højre håndknogle, `HandAndFingers` medtager fingerknoglerne, og `Everything` deler alle collidere, også dem der ikke sidder under en Humanoid-knogle.

Spillet bruger kun kategorierne egen og ven for spilleravatarer. For en prop bruger det vennestatus for spilleren, der spawnede den. En prop, du selv har spawnet, tæller hverken som din egen avatar eller en vens. Med standardværdien `Friends` påvirker dine hænder derfor ikke stoffet på dine egne props. Det kræver `Everyone`.

### Standardcollidere til hænder [#default-hand-colliders]

Spillet gennemgår begge hænder på hver Humanoid-avatar, så de kan påvirke andre spilleres dynamikkomponenter. Hvis der mangler en Dynamic Bone-collider eller en Magica Cloth 2-kapselcollider under en håndknogle, tilføjer spillet den på knoglen og beregner størrelsen ud fra håndens knoglelængder. Finder spillet allerede en collider af den pågældende type under hånden, markerer det den som håndcollider. Tilføj egne håndcollidere for at styre størrelsen på den flade, der kan påvirke andre spilleres dynamikkomponenter.

### Delte collidere [#which-colliders-are-shared]

Dynamic Bones springer en collider over, hvis `Bound` er `Inside`, hvis collideren er plan, eller hvis dens størrelse overstiger `0.5`. Størrelsen er produktet af den største akse i verdensskaleringen og den største af radius, sekundær radius og højde. Magica Cloth 2 deler aldrig plane collidere.

Sæt `NIC` i kantede parenteser i GameObjects navn, f.eks. `HandCollider [NIC]`, hvis en Dynamic Bone-collider kun skal påvirke avatarens egne knogler. Når collideren starter, kontrollerer spillet mønsteret `\[.*NIC.*\]` med forskel på store og små bogstaver og slår kollision med andre spilleres dynamikkomponenter fra for den. Magica Cloth 2 har ingen tilsvarende navnemarkør.

### Globale kollisioner i Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Siden 2026.4.0 bruger Magica Cloth 2 en fælles pulje til kollisioner mellem spilleres dynamikkomponenter. Hver stofkomponent får kun collidere fra avatarer og props, hvis referencepunkt ligger inden for 3 m af komponentens eget referencepunkt. Spillet opdaterer puljen ca. én gang i sekundet, så global kollision ikke giver hak i fyldte instanser. Kollisioner mellem spilleres Dynamic Bones har ingen tilsvarende afstandsgrænse.

## Vind [#wind]

Al vind i spillet går gennem `ABI.CCK.Components.CVRWindZone` i `Assembly-CSharp.dll`, som ikke følger med CCK. Når en verden eller prop indlæses, finder spillet hver Unity `WindZone`, hver `MagicaWindZone` fra Magica Cloth 2 og hver vindkomponent fra Magica Cloth 1. Spillet tilføjer en `CVRWindZone` ved siden af komponenten, kopierer dens indstillinger og opretter de manglende modstykker på samme objekt. Én zone driver dermed Unitys egen vind, som bl.a. bruges af træer på terræn, samt Magica Cloth 1, Magica Cloth 2 og Dynamic Bones.

Spillet tillader kun vindkilder på props og i verdener. Det fjerner både Unity Wind Zone, `MagicaWindZone` og `CVRWindZone` fra avatarer, så en avatar ikke kan skabe vind i sit eget hår. Den tidligere vindindstilling for Dynamic Bones er fjernet. Vind påvirker altid Dynamic Bones, og en spiller kan fjerne vindzoner fra props via indholdsfilteret for vindzoner.

| Felt i `CVRWindZone` | Standard | Interval | Bemærkninger |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` |  | Se tilstandene nedenfor. |
| `windMain` | `5` | `0` til `30` | Styrke. |
| `windTurbulence` | `1` | `0` til `1` |  |
| `radius` | `10` |  | Kugletilstande. |
| `boxSize` | `(10, 10, 10)` |  | Kassetilstand. |
| `directionAngleX`, `directionAngleY` | `0` | `-180` til `180` | Retning i forhold til objektet i tilstande med en fast retning. |
| `windPulseMagnitude` | `0.5` | `0` til `1` | Spillet sender værdien til Unitys vind. |
| `windPulseFrequency` | `0.5` | `0` til `10` | Spillet sender værdien til Unitys vind og Magica Cloth 1. |
| `attenuation` | Blød overgang fra `1` til `0` |  | Kraftens aftagning fra zonens centrum til dens kant. |
| `isAddition` | `false` |  | Additiv zone, se nedenfor. |

| Tilstand | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind` med `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind` med `boxSize` |
| `SphereRadial` | Spherical | Sphere radial | `MagicaAreaWind` med `radius` |

Når spillet konverterer en Unity Wind Zone, bliver Directional til `GlobalDirectional` og Spherical til `SphereRadial`, mens styrke, turbulens og begge pulsværdier bevares. En `MagicaWindZone` bevarer tilstand, styrke, turbulens, retning, aftagning, størrelse og indstillingen for additiv vind. En retningsbestemt vind fra Magica Cloth 1 bliver til `GlobalDirectional`, mens en områdevind bliver til `BoxDirectional` eller `SphereDirectional`. Værdier, som kilden ikke har, beholder standardværdierne ovenfor.

### Kombination af vindzoner i Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones kombinerer vind på samme måde som Magica Cloth 2. For hvert billede beregner spillet vinden ét sted pr. sæt Dynamic Bones ved midten af avatarens eller proppens knogler.

1. Spillet medtager alle zoner med mærkbar kraft i punktet. En global zone tæller som uendeligt stor.
2. Spillet bruger kraften fra den mindste ikke-additive zone som grundkraft, så et lille område med vindstød kan overtage vinden i en verden med global vind.
3. Spillet lægger kraften fra op til tre additive zoner til i den rækkefølge, de blev aktiveret, og ser bort fra yderligere additive zoner.

## Tyngdekraft [#gravity]

Tyngdekraftszoner og ændringer i verdens tyngdekraft påvirker også dynamikkomponenterne. Din klient sender retningen på den tyngdekraft, den anvender på dig, i bevægelsespakken. De øvrige klienter anvender retningen på Dynamic Bones, Magica Cloth 1 og Magica Cloth 2 på deres kopi af din avatar. Klienterne kan dermed vise håret falde i samme retning uden selv at beregne tyngdekraften for hver avatar i instansen. Se [Gravity Zone](/cck/components/gravity-zone) for selve zonerne.

## Teleportering [#teleports]

Når du teleporterer uden interpolation, f.eks. ved respawn, øger din klient en kontinuitetstæller i bevægelsespakken. Alle klienter, også din egen, nulstiller derefter Dynamic Bones, Magica Cloth 1 og Magica Cloth 2 på din avatar og bevarer deres aktuelle positur. Hår og stof flytter sig dermed direkte med avataren uden at strække sig hen over verdenen eller ryste. Derfor slår spillet Magicas egen registrering af teleportering fra på avatarer.

## Indholdsfiltre [#content-filters]

En spillers indholdsfilter kan fjerne dynamikkomponenter fra en avatar eller prop, inden den vises. [Indholdsfiltrering](/cck/content-filtering) beskriver filtrene og deres standardværdier. Tabellen viser, hvilke dynamikkomponenter de fjerner.

| Flag i `Removable` | Komponenter, som filteret fjerner |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, bone cloth og bone spring fra Magica Cloth 2 samt `MagicaBoneCloth` og `MagicaBoneSpring` fra Magica Cloth 1 |
| `DynamicMesh` | Mesh cloth fra Magica Cloth 2 og `MagicaMeshCloth` fra Magica Cloth 1 |
| `DynamicBones` og `DynamicMesh` sammen | `MagicaMeshSpring`, `MagicaRenderDeformer` og `MagicaVirtualDeformer` fra Magica Cloth 1 |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` og alle collidere fra Magica Cloth 1 og 2 |
| `WindZone` | Unity `WindZone`, `MagicaWindZone` og `CVRWindZone` på props |

Før 2026.4.0 fjernede filteret Dynamic Mesh kun mesh cloth fra Magica Cloth 2, hvis Dynamic Bones også var filtreret fra. Nu fjerner hvert filter sin egen stoftype uafhængigt.

Byg avataren, så den stadig ser rigtig ud, hvis filteret fjerner dynamikkomponenterne. Et skørt, der kun har den rigtige form under stofsimulering, vises forkert for spillere, der filtrerer simuleringen fra.

## Relaterede sider [#related]

[Skalering og frasortering](/avatars/scaling-and-culling) beskriver dynamikkomponenterne på andre spilleres frasorterede avatarer. [CVR Avatar](/cck/components/cvr-avatar) er rodkomponenten, og [CVR Pointer](/cck/components/cvr-pointer) forklarer, hvorfor pointere ikke bør ligge under Magica Cloth.
