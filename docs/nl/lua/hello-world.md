---
title: "Eerste Lua-script"
description: "De basisbegrippen van Lua aan de hand van een eerste ChilloutVR-script waarmee een prop \"Hello, world!\" afdrukt."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

In dit eerste voorbeeld drukt een kubus bij het spawnen "Hello, world!" af. Voeg daarvoor een `CVRLuaClientBehaviour` toe aan de kubus en koppel een nieuw CVR Lua Script met de aanroep `print("Hello, world!")` in `Start()`. Upload de kubus vervolgens als prop. Bij de stappen komen de Lua-begrippen aan bod die voor dit voorbeeld nodig zijn.

## De component [#the-component]

De component `CVRLuaClientBehaviour` houdt een verwijzing naar het gekoppelde script bij en voert dat script uit.

1. Kies in de Unity-editor *GameObject* > *3D Object* > *Cube* om een kubus aan te maken.
2. Selecteer de aangemaakte kubus.
3. Klik onder in de Inspector op *Add Component*, zoek op `cvrlua` en selecteer *CVR Lua Client Behaviour*.

## Het script [#the-script]

1. Maak eventueel een aparte map voor scripts, bijvoorbeeld `Lua/Hello World`, om het project overzichtelijk te houden.
2. Open met de rechtermuisknop het contextmenu van de map en kies *Create* > *CVR Lua Script*.
3. Geef het bestand de naam `helloworld.lua` en wijs het toe aan het scriptveld van de component.
4. Open in VSCode eerst de projectmap (de map boven `Assets`) en daarna `helloworld.lua`. Raadpleeg [Projectconfiguratie voor Lua](/lua/getting-started/) als VSCode nog moet worden ingesteld.

## Inhoud van het sjabloon [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

In het sjabloon komen al twee elementen van Lua voor, functies en commentaar.

Een *functie* begint met het sleutelwoord `function`, gevolgd door een naam zonder spaties die niet met een cijfer mag beginnen. Na de naam staan tussen haakjes nul of meer *argumenten*, gevolgd door de *instructies* die de functie uitvoert en het afsluitende `end`. Een functie kan verschillende typen argumenten aannemen, waaronder *getallen*, *tekenreeksen* (tekst) en *tabellen* (lijsten of structuren met sleutel-waardeparen), en kan een waarde *teruggeven*.

Twee koppeltekens (`--`) geven het begin van *commentaar* aan. De interpreter slaat die tekst over, zodat die alleen van belang is voor wie de code leest.

Net als een `MonoBehaviour` in Unity gaat een Lua-scriptinstantie van start zodra CVR het bijbehorende avatar-, prop- of wereldobject aanmaakt en blijft die bestaan tot CVR het object vernietigt. CVR roept bij het starten één keer `Start()` aan en daarna elk frame `Update()`, zolang de component actief is. [Gebeurtenissen](/lua/api/events/) geeft een overzicht van alle functies die CVR kan aanroepen.

## Tekstuitvoer [#print-the-message]

Roep `print` aan in `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

In CVR schrijft de ingebouwde functie `print` het bericht naar het logbestand van het spel en naar de scriptconsole in het spel.

Als het enige argument een tekenreeks is die letterlijk in de code staat, mogen de haakjes weg. In Lua is `print "Hello, world!"` dus dezelfde aanroep. Zo’n verkorte schrijfwijze heet *syntax sugar*.

Lua koppelt de argumenten op volgorde aan de parameters van de functie. De eerste doorgegeven waarde hoort bij de eerste parameter, de tweede bij de tweede, enzovoort.

## Upload van de prop [#upload]

Voeg een `CVRSpawnable` toe aan de kubus en upload de kubus als prop. Bij het spawnen van de prop verschijnt "Hello, world!" in het logbestand van het spel en in de scriptconsole.
