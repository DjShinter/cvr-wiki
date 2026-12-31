---
title: "Inaktivering av ett GameObject i hemvärldsinstansen"
description: "Dölj ett GameObject i innehållet när den lokala spelaren befinner sig i en offlineinstans av hemvärlden, med hjälp av InstancesAPI.IsHomeInstance och ett Bound Object."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Skriptet döljer ett GameObject när den lokala spelaren befinner sig i en offlineinstans av hemvärlden, exempelvis en skylt med en uppmaning att besöka hemvärlden som inte behövs där. Exemplet visar hur ett annat objekt hämtas via Bound Object, hur bindningen kontrolleras och hur instansens tillstånd läses via `InstancesAPI`.

Skriptet fungerar på avatarer och props samt i världar, förutsatt att objektet som döljs tillhör samma innehåll. `SetActive` fungerar nämligen bara på objekt i skriptets eget innehåll.

## Konfiguration [#setup]

1. Lägg till en `CVR Lua ClientBehaviour` på valfritt GameObject i innehållet.
2. Klicka på Add Bound Object under Bound Objects, ange `TargetGameObject` som namn och dra objektet som ska döljas till värdefältet.
3. Skapa ett CVR Lua Script med koden nedan och dra det till Script Asset.

## Kod [#code]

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

## Funktion [#how-it-works]

`BoundObjects.TargetGameObject` är `nil` om posten är tom eller refererar till något utanför innehållet. Skriptet kontrollerar därför värdet först och skriver ett meddelande om objektet saknas. Utan kontrollen skulle ett anrop till `SetActive` på `nil` ge ett fel och avbryta skriptet.

`InstancesAPI.IsHomeInstance` är `true` bara i en offlineinstans av hemvärlden. Det är den kopia av hemvärlden som spelet läser in utan anslutning till en server, exempelvis när Home Instance Privacy (Settings, General) är inställt på Offline eller när spelet inte kan skapa en onlineinstans åt spelaren. Med övriga sekretessinställningar skapas en onlineinstans av hemvärlden när spelet startas eller spelaren återvänder hem. Där är värdet `false`, precis som i övriga instanser. Skriptet läser värdet en gång, i `Start`, så resultatet återspeglar var innehållet lästes in.

Ändringen sker bara på de klienter som kör skriptet. I en värld kör varje spelare skriptet och kontrollerar sin egen instans. På en avatar eller prop med kryssrutan för skriptkörning bara hos ägaren markerad körs skriptet enbart på ägarens klient, så objektet döljs bara på den spelarens skärm.

## Testning [#test-it]

Ställ in en värld som innehåller objektet som hemvärld eller ta med avataren eller propen dit. Ställ in Home Instance Privacy på Offline och gå hem. Objektet döljs och Lua-konsolen visar meddelandet med "Disabling". I alla onlineinstanser, inklusive den som skapas vid återgång till hemvärlden med en annan sekretessinställning, förblir objektet synligt och konsolen visar det andra meddelandet. Om "Target GameObject not bound" visas, kontrollera posten under Bound Objects och skriptloggen för att hitta orsaken.
