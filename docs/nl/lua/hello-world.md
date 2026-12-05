---
title: "Je eerste Lua-script"
description: "Schrijf je eerste Lua-script voor ChilloutVR, laat een prop \"Hello, world!\" afdrukken en leer intussen de basisbegrippen."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

Voor je eerste script maak je een kubus die "Hello, world!" afdrukt zodra die spawnt. Voeg een `CVRLuaClientBehaviour` toe aan de kubus en koppel er een nieuw CVR Lua Script aan dat `print("Hello, world!")` aanroept in `Start()`. Daarna upload je de kubus als prop. Onderweg leer je de Lua-begrippen die je hiervoor nodig hebt.

## De component

De component `CVRLuaClientBehaviour` bevat de verwijzing naar het script en voert het uit.

1. Maak in de Unity-editor een kubus via *GameObject* > *3D Object* > *Cube*.
2. Selecteer de kubus.
3. Klik onderaan de Inspector op *Add Component*, zoek naar `cvrlua` en kies *CVR Lua Client Behaviour*.

## Het script

1. Maak desgewenst een map voor je scripts, bijvoorbeeld `Lua/Hello World`. Zo houd je je project overzichtelijk.
2. Klik met de rechtermuisknop op de map en kies *Create* > *CVR Lua Script*.
3. Noem het bestand `helloworld.lua` en koppel het aan het scriptveld van de component.
4. Open je projectmap (de map boven `Assets`) in VSCode en open vervolgens `helloworld.lua`. Zie [Aan de slag met Lua](/lua/getting-started/) als je VSCode nog moet instellen.

## Wat er in het sjabloon staat

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Het sjabloon gebruikt al functies en commentaar uit Lua.

Een *functie* begint met het sleutelwoord `function` en een naam. Die naam bevat geen spaties en mag niet met een cijfer beginnen. Na de naam volgen nul of meer *argumenten* tussen haakjes, daarna de uit te voeren *instructies* en tot slot `end`. Functies kunnen argumenten van allerlei typen aannemen, zoals *getallen*, *tekenreeksen* (tekst) en *tabellen* (lijsten of structuren met sleutel-waardeparen). Ze kunnen ook een waarde *teruggeven*.

Twee koppeltekens (`--`) beginnen een *commentaarregel*. De interpreter slaat commentaar over. Het is bedoeld voor wie de code leest.

Net als bij een `MonoBehaviour` in Unity start de Lua-scriptcomponent zodra CVR je avatar, prop of wereldobject aanmaakt. De component blijft bestaan totdat CVR dat object vernietigt. CVR roept `Start()` één keer aan zodra het script begint. Daarna roept het elk frame `Update()` aan zolang de component actief is. In [Gebeurtenissen](/lua/api/events/) staan alle functies die CVR kan aanroepen.

## Druk het bericht af

Voeg een aanroep van `print` toe binnen `Start()`.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` is een ingebouwde functie. In CVR schrijft die het bericht naar het logbestand van het spel en naar de scriptconsole in het spel.

Als het enige argument een tekenreeks is die je letterlijk in de code schrijft, mag je in Lua de haakjes weglaten. `print "Hello, world!"` doet dus hetzelfde. Zo'n verkorte schrijfwijze heet *syntax sugar*.

Argumenten zijn *positioneel*. De eerste waarde die je doorgeeft, wordt de eerste parameter van de functie, de tweede waarde wordt de tweede parameter, enzovoort.

## Uploaden

Voeg een `CVRSpawnable` toe aan de kubus en upload hem als prop. Zodra je de prop in het spel spawnt, verschijnt "Hello, world!" in het logbestand van het spel en in de scriptconsole.
