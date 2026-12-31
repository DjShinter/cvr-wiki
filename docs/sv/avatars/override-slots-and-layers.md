---
title: "Animator-lager och platser för ersättningsklipp"
description: "Klippen som ersätts för emotes, växlingslägen, säten och dödsfall i strid (Emote1 till Emote8, ToggleDefault, LocSitting) samt använda Animator-lager."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "78ce6c0ae1ce"
---

Emotes, de åtta växlingslägena, sittanimationer och dödsanimationen i strid fungerar genom att klipp byts ut i kontrollern som anges i fältet Animation Overrides på [CVR Avatar](/cck/components/cvr-avatar). Spelet hittar varje plats för ersättningsklipp efter namnet på ett klipp i den grundkontroller som kontrollern för ersättningsklippen bygger på. Platsen fungerar därför bara om grundkontrollern innehåller ett klipp med exakt det namnet. Alla platser finns i CCK:s standardkontroller `AvatarAnimator`.

## Konfiguration av kontrollern i spelet [#how-the-game-sets-up-your-controller]

När avataren läses in tilldelar spelet kontrollern från fältet Animation Overrides på CVR Avatar till avatarens `Animator` på rotobjektet. På tomma platser lägger spelet in sitt eget klipp med samma namn, om ett sådant finns. Om avataren saknar en kontroller för ersättningsklipp och dess `Animator` har en vanlig Animator Controller, ersätter spelet den med sin standardkontroller för avatarer. Avatarens egna lager försvinner då.

Spelet ställer också in några alternativ i rotobjektets `Animator`, oavsett vilka värden som sparats.

| Alternativ | Värde |
|--------|-------|
| Apply Root Motion | Off, så root motion i klippen aldrig flyttar spelaren |
| Update Mode | Normal (CCK tillåter inte bygge med något annat läge) |
| Keep Animator State On Disable | On, så tillstånd och parametrar bevaras när avataren döljs |
| Culling Mode | Always Animate, både på den egna avataren och på andra spelares kopior |

Animationer kan inte flytta eller rotera själva rotobjektet (det GameObject som har CVR Avatar och `Animator`). På bärarens klient sparar spelet rotobjektets lokala position och rotation innan `Animator` körs och återställer dem direkt efteråt. Samma sak sker även vid spelets egna framtvingade uppdateringar av `Animator`. På andra spelares klienter återställs avatarens rotobjekt till spelarens position och rotation varje bildruta. Ett klipp som animerar rotobjektets position eller rotation får därför ingen synlig effekt. Animera i stället ett underordnat objekt, exempelvis skelettet. Rotobjektets skala återställs inte, så äldre skalningsanimationer upptäcks fortfarande (se [Skalning och synlighetsgallring](/avatars/scaling-and-culling#legacy-scaling-animations)). Före 2026.6.0 återställde spelet inte rotobjektet.

## Platser för emotes [#emote-slots]

| Plats för ersättningsklipp | Standardklipp |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, platsen används även för dödsanimationen i strid (se nedan) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

På sidan för avataråtgärder i snabbmenyn finns kategorin Emotes med åtta knappar. Varje knapp visar namnet på platsens ersättningsklipp eller standardnamnet ovan om platsen är tom. Det är alltså klippnamnet som spelarna ser. En knapp med samma namn som något av standardklippen behåller den emotens ikon. Andra namn får ikonen för anpassade emotes. Vid knapptryckning sätts kärnparametern `Emote` till platsens nummer i 0,1 sekunder. Kontrollern måste ha en övergång som reagerar på värdet (se [Animator-parametrar](/avatars/animator-parameters/)). Om spelaren rör sig medan en emote spelas upp sätts `CancelEmote`, vilket får standardkontrollern att lämna emoten. I skrivbordsläge spelas samma åtta emotes upp med siffertangenterna 1 till 8.

## Platser för växlingslägen [#toggle-slots]

| Plats för ersättningsklipp | Standardnamn på knappen | Värde för `Toggle` |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

På samma sida i snabbmenyn finns kategorin Toggles med åtta knappar. Knapparna har samma namn som ersättningsklippen på platserna för växlingslägen, eller standardnamnen för övriga platser. Vid knapptryckning får kärnparametern `Toggle` knappens värde, som sedan når andra spelare via spelarens rörelsedata. Växlingslägena är fristående från Advanced Avatar Settings och använder inget av dess synkbudget. I skrivbordsläge väljs växlingslägena `0` till `7` med Ctrl och en siffertangent från 1 till 8.

## Sittanimationer: `LocSitting` [#seat-animations-locsitting]

När åtgärden Sit At Position i en [CVR Interactable](/cck/components/cvr-interactable)-komponent i en värld eller prop har en Overwrite Sit Animation, ersätter spelet klippet på avatarens plats `LocSitting` med det angivna klippet medan spelaren sitter där. När spelaren reser sig återställs avatarens eget `LocSitting`-klipp. Animationen tillämpas på alla kopior av avataren, även hos andra spelare. Deras klienter identifierar sittplatsen utifrån spelarens sittande tillstånd och den sittplats som spelaren är kopplad till. Klippet läggs också in på nytt om avataren läses in eller byts medan spelaren sitter kvar. Före 2026.4.0 fick bara bärarens egen avatarkopia sittplatsens animation.

## Dödsanimation i strid: `Emote3` [#combat-death-animation-emote3]

I en värld med ett [Combat System](/cck/components/combat-system) ser andra spelare en dödsanimation på avataren när dess bärare blir nedkämpad. Deras klient ersätter klippet på avatarens plats `Emote3` med spelets eget dödsklipp, spelar upp plats 3 och återställer avatarens eget `Emote3`-klipp efter den tid som anges i Respawn Time för Combat System. Varken världen eller avataren väljer klippet, och bärarens egen avatarkopia spelar inte upp det. Under uppspelningen ignorerar de andra spelarnas avatarkopior värdena för `Grounded` och `Emote` i bärarens rörelsedata.

## Lager som spelet använder [#layers-the-game-uses]

| Lagernamn | Spelets användning |
|------------|----------------------------|
| `Locomotion/Emotes` | Läser av klippet som spelas upp på lagret för att avgöra om en emote spelas |
| `LeftHand` | Sätter lagervikten till `0` medan en emote spelas upp och till `1` när den tar slut |
| `RightHand` | Samma som `LeftHand` |
| `Toggles` | Ingen användning, namnet hör bara till standardkontrollern |

Ett klipp på `Locomotion/Emotes` räknas som en emote om klippnamnet innehåller `Emote` eller är identiskt med något av de åtta emotenamnen: namnen på avatarens ersättningsklipp och standardnamnen (`Wave`, `Bow` och så vidare) för de platser som lämnats tomma. Alla sådana klipp, även egna ersättningsklipp, stänger av de två handlagren under uppspelning så att handgesterna inte motverkar emoten. Efter den första emoten lämnar spelet vikten för båda handlagren på `1`, även om kontrollern hade andra startvikter.

På andra spelares avatarkopior kontrolleras inte klippet. Bärarens klient anger i rörelsedata att en emote spelas upp. Mottagarnas kopior växlar då handlagren på samma sätt, slutar följa bärarens spårade pose och spelar upp emoten från sin egen `Animator` tills den tar slut.

För att ett klipp på `Locomotion/Emotes` inte ska stänga av handlagren får klippets namn varken innehålla `Emote` eller matcha ett emotenamn. Ett namnbyte kan lätt ändra beteendet, så ett eget lager för klippet är ett säkrare val.
