---
title: "Deaktivering af et GameObject i hjemmeinstansen"
description: "Skjul et GameObject i dit indhold, mens den lokale spiller er i en offline hjemmeinstans, ved hjælp af InstancesAPI.IsHomeInstance og et Bound Object."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Scriptet skjuler et GameObject, mens du er i en offline hjemmeinstans, f.eks. et skilt med en opfordring til at besøge din verden, som er overflødigt derhjemme. Eksemplet viser, hvordan scriptet får adgang til et andet objekt via et Bound Object, kontrollerer, om bindingen virker, og læser instansens tilstand fra `InstancesAPI`.

Scriptet virker på en avatar, en prop eller i en verden, så længe objektet, der skal skjules, er en del af det samme indhold, fordi `SetActive` kun virker på objekter i scriptets eget indhold.

## Opsætning [#setup]

1. Tilføj en `CVR Lua ClientBehaviour`-komponent til et valgfrit GameObject i dit indhold.
2. Tryk på Add Bound Object under Bound Objects, indtast `TargetGameObject` som navn, og træk det objekt, der skal skjules, ind i værdifeltet.
3. Opret et CVR Lua Script med koden nedenfor, og træk det ind i feltet Script Asset.

## Kode [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## Virkemåde [#how-it-works]

`BoundObjects.TargetGameObject` er `nil`, når posten er tom eller peger på noget uden for dit indhold. Scriptet kontrollerer derfor værdien først og skriver en meddelelse i stedet for at fejle. Uden kontrollen ville et kald til `SetActive` på `nil` udløse en fejl og stoppe scriptet.

`InstancesAPI.IsHomeInstance` er kun `true` i en offline hjemmeinstans, dvs. den kopi af din hjemmeverden, som spillet indlæser uden at oprette forbindelse til en server. Det sker f.eks., når Home Instance Privacy (Settings, General) er sat til Offline, eller når spillet ikke kan oprette en onlineinstans til dig. Med alle andre adgangstyper opretter spillet en onlineinstans af din hjemmeverden, når du starter spillet eller går hjem. Der er værdien `false`, ligesom i alle andre instanser. Scriptet læser værdien én gang i `Start`, så resultatet afspejler den instans, hvor indholdet blev indlæst.

Ændringen sker kun på de klienter, der kører scriptet. I en verden kører alle spillere scriptet og kontrollerer hver især, om deres egen instans er hjemmeinstansen. På en avatar eller prop, hvor indstillingen for kun at køre scriptet hos ejeren er slået til, kører scriptet kun hos dig, så objektet skjules kun på din skærm.

## Test [#test-it]

Vælg en verden, der indeholder objektet, som din hjemmeverden, eller tag avataren eller proppen med derhen. Sæt Home Instance Privacy til Offline, og gå hjem. Objektet skjules, og Lua-konsollen viser meddelelsen "Disabling". I alle onlineinstanser, også den instans spillet opretter, når du går hjem med en anden adgangstype, forbliver objektet synligt, og konsollen viser den anden meddelelse. Hvis du ser "Target GameObject not bound", så kontrollér posten i Bound Objects og se årsagen i scriptloggen.
