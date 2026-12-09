---
title: "Lager"
description: "Lager som ChilloutVR reserverar i Unity, tillåtna lager för props, hanteringen vid världsinläsning, världens kollisionsmatris och lagret Camera Only."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR ger de flesta av Unitys 32 lager en bestämd funktion och flyttar objekt från lager som innehållet inte får använda. Det påverkar bland annat världskollisioner, barriärer som bara stoppar spelare, props på särskilda lager och objekt som bara ska synas i den portabla kameran.

## Lageröversikt [#the-layer-table]

CCK skriver lagernamnen i projektets tagghanterare. Lager 6 till 15 återställs alltid till CCK:s namn, medan lager 16 till 31 behåller de namn som angetts. Spelets konstanter i `ABI_RC.Core.CVRLayers` använder något annorlunda namn för lager 13 till 15, så båda namnen visas.

| Index | Namn i CCK-projekt | Spelkonstant | Funktion | Tillåtet för props |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Vanlig geometri. Objekt på otillåtna lager flyttas hit. | ja |
| 1 | `TransparentFX` | `TransparentFX` | Inbyggt lager i Unity. | ja |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Träffas inte av raycasts. Utlösare för [Gravity Zone](/cck/components/gravity-zone) finns här. Partiklar på avatarer och props kolliderar aldrig med lagret. | ja |
| 3 | (tomt) | `Layer3` | Används inte av spelet. | nej |
| 4 | `Water` | `Water` | Utlösare för [Fluid Volume](/cck/components/fluid-volume) finns här. | ja |
| 5 | `UI` | `UI` | Gränssnitt för världar och props. Den portabla kameran har en separat växel för lagret. | ja |
| 6 | `PassPlayer` | `PassPlayer` | Stoppar `Default` men släpper igenom spelare. | ja |
| 7 | `BlockPlayer` | `BlockPlayer` | Stoppar spelare men släpper igenom `Default`. | ja |
| 8 | `PlayerLocal` | `PlayerLocal` | Den lokala spelarens avatar och kollisioner. | nej |
| 9 | `PlayerClone` | `PlayerClone` | Reserverat av spelet. | nej |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Övriga spelares avatarer. | nej |
| 11 | `MirrorReflection` | `MirrorReflection` | Ingår i speglarnas förinställning **Reflect Players**. Spelarkameran renderar också lagret. | ja |
| 12 | `Camera Only` | `CameraOnly` | Syns i den portabla kameran men inte i spelarens vy. | ja |
| 13 | `CVRReserved1` | `CVRReserved2` | Spelets egen volym för efterbearbetning. | nej |
| 14 | `CVRReserved2` | `CVRReserved3` | Världsspeglar, så att de inte speglar varandra. | nej |
| 15 | `CVRReserved3` | `UIInternal` | Spelets menyer och andra interna gränssnitt. | nej |
| 16 till 31 | `CVRContent1` till `CVRContent16` | `CVRContent1` till `CVRContent16` | Fritt tillgängliga för världar och omfattas av den anpassade kollisionsmatrisen. | nej |

Kollisionsbeteendet för `PassPlayer` och `BlockPlayer` styrs av spelets fysikinställningar. Eftersom inställningarna ligger utanför spelkoden bygger uppgifterna här på versionsanteckningarna. Sedan 2024r174 kolliderar `PassPlayer` även med `Ignore Raycast`. Spelets menyer kolliderar inte längre med något av de två barriärlagren, så barriärerna blockerar inte menyerna. Tredjepersonskameran passerar genom `PassPlayer` och genom lager 2, 4 och 8 till 14.

## Avatarer [#avatars]

Avatarer kan inte välja lager. När spelet filtrerar en avatarkopia flyttas varje GameObject till `PlayerLocal` (8) för den lokala spelarens avatar eller till `PlayerNetwork` (10) för andra spelares avatarer. Även avatarer som visas i stället för blockerade avatarer hamnar på dessa lager. Avatarförhandsvisningen i menyerna ligger på `Camera Only` (12), det enda lager som förhandsvisningskameran renderar.

## Props [#props]

Props får bara använda lager 0, 1, 2, 4, 5, 6, 7, 11 och 12 (masken `6391` i `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`). Vid filtrering flyttas objekt på alla andra lager till `Default`. Det sker en gång på prefaben och omfattar därför samtliga objekt som ingår i propen.

`MirrorReflection` ingår i listan i den aktuella spelbuilden, även om äldre versionsanteckningar utelämnade lagret.

## Världar [#worlds]

Världar får använda alla lager utom de fyra interna lagren 9 (`PlayerClone`), 13, 14 och 15. `CVRLayers.IsInternalLayer` returnerar `true` för just dessa lager. När världen läses in flyttas varje objekt på ett internt lager till `Default`. Det gäller objekt i scenen, prefabs som världen spawnar senare och terrängens trädprototyper. Spegelkomponenten placerar världsspeglar på lager 14. Se [CVR Mirror](/cck/components/cvr-mirror).

Samma regel gäller för Lua vid körning. En skrivning till `GameObject.layer` som anger ett internt lager kastar `InternalLayerUsedException`. Alla andra lager kan anges via Lua, även för props och avatarer, eftersom deras lager bara kontrolleras när innehållet läses in.

## Kollisionsmatris [#the-collision-matrix]

Spelet ändrar bara kollisioner där minst ett innehållslager (16 till 31) ingår. Kollisioner mellan lager 0 till 15 följer alltid spelets fysikinställningar och kan inte ändras.

Utan en anpassad matris kolliderar alla lager med lager 16 till 31, med undantag för `UI` (5) och `UIInternal` (15). När **Use Advanced Settings** och **Use Custom Collision Matrix** är aktiverade i [CVR World](/cck/components/cvr-world) använder spelet i stället `collisionMatrix` för dessa lagerpar. CCK hämtar matrisen från projektets Physics-inställningar med Capture Collision Matrix. Matrisen ställs därför in i Unitys Project Settings och hämtas före uppladdningen.

| Matrisrad | Effekt i spelet |
|------------|----------------|
| Valfritt lager mot 16 till 31 | `Physics.IgnoreLayerCollision` ställs in enligt matrisen. |
| `PlayerLocal` (8) mot 16 till 31 | Avgör även om den lokala spelarens rörelsekontroller och tredjepersonskameran kolliderar med innehållslagret. |
| Lagerpar inom 0 till 15 | Ignoreras. Spelets inställningar gäller. |

Matrisen tillämpas när världen läses in. När en värld utan avancerade inställningar läses in återställs standardmatrisen.

## Kameror och lagret Camera Only [#cameras-and-the-camera-only-layer]

När världen har en referenskamera ignorerar spelet kamerans culling mask. Spelarkameran renderar alla lager utom 12 (`Camera Only`), 13 och 15. Utan referenskamera används standardmasken, som också utesluter de tre lagren. Spelarkamerans efterbearbetning omfattar alltid spelets volym på lager 13 men läser aldrig volymer på lager 12.

Den portabla kameran utgår från spelarkamerans mask, lägger till lager 12 och tar bort lager 15. Den har egna växlar för `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) och `PlayerNetwork` (10) och läser volymer för efterbearbetning på lager 12. Bankameran lägger också till lager 12 och tar bort 5 och 15.

Objekt på `Camera Only` syns därför bara i den portabla kameran och dess banläge. Det kan vara dolda hjälpobjekt, en fotobakgrund eller en volym för efterbearbetning som bara ska påverka bilder. En spegel återger lagret om det ingår i spegelns reflektionsmask, och CCK visar då en varning.

## Vidare läsning [#related]

[Innehållsfiltrering](/cck/content-filtering) beskriver filtreringsstegen som flyttar objekt mellan lager. [CVR Mirror](/cck/components/cvr-mirror) beskriver hur speglar hanterar lager.

## Källa [#source]

`ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` and `ABI_RC.Systems.Camera.PortableCamera` in `Assembly-CSharp.dll`.
