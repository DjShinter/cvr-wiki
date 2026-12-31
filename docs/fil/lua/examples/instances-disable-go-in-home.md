---
title: "Pag-disable ng GameObject sa Home Instance"
description: "Pagtatago ng GameObject sa content habang nasa offline na home instance ang lokal na manlalaro, gamit ang InstancesAPI.IsHomeInstance at isang Bound Object."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

Itinatago ng script na ito ang isang GameObject habang nasa offline na home instance ang lokal na manlalaro, halimbawa ang karatulang "visit my world" na hindi na kailangan kapag nasa sariling home world. Ipinapakita nito kung paano i-access ang ibang object gamit ang Bound Object, kung paano tiyaking matagumpay ang binding, at kung paano basahin ang state ng instance mula sa `InstancesAPI`.

Gumagana ito sa avatar, prop o world basta nasa loob ng parehong content ang itatagong object, dahil gumagana lamang ang `SetActive` sa mga object sa sariling content ng script.

## Pag-set up [#setup]

1. Magdagdag ng `CVR Lua ClientBehaviour` sa anumang GameObject sa content.
2. Sa ilalim ng Bound Objects, pindutin ang Add Bound Object, i-type ang `TargetGameObject` bilang pangalan at i-drag ang itatagong object sa field para sa value.
3. Gumawa ng CVR Lua Script gamit ang code sa ibaba at i-drag ito sa Script Asset.

## Code [#code]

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

## Pag-andar ng script [#how-it-works]

`nil` ang `BoundObjects.TargetGameObject` kapag walang laman ang entry o tumutukoy ito sa object sa labas ng content, kaya sinusuri muna ito ng script at nagpapakita ng mensahe sa halip na mabigo. Kung walang ganitong pagsusuri, maglalabas ng error ang pagtawag sa `SetActive` sa `nil` at hihinto ang script.

`true` lamang ang `InstancesAPI.IsHomeInstance` sa offline na home instance, ang kopya ng sariling home world ng manlalaro na nilo-load ng laro nang walang koneksiyon sa server. Halimbawa, ganito ang mangyayari kapag nakatakda sa Offline ang Home Instance Privacy (Settings, General) o kapag hindi makagawa ng online na instance ang laro para sa manlalaro. Sa ibang privacy setting, gumagawa ang pagsisimula ng laro o pag-uwi ng online na instance ng home world ng manlalaro. Doon, `false` ang value, gaya sa lahat ng ibang instance. Isang beses itong binabasa ng script, sa `Start`, kaya tumutugma ang resulta sa instance kung saan na-load ang content.

Sa mga client lamang na nagpapatakbo ng script nangyayari ang pagbabago. Sa world, pinapatakbo ito ng bawat manlalaro at sinusuri kung nasa sarili silang home instance. Sa avatar o prop na naka-on ang toggle para sa pagpapatakbo ng script, tanging may-ari ang nagpapatakbo nito, kaya sa screen lamang ng may-ari nakatago ang object.

## Pag-test [#test-it]

Itakda bilang home world ang isang world na naglalaman ng object, o dalhin doon ang avatar o prop. Itakda ang Home Instance Privacy sa Offline at umuwi. Matatago ang object at ipapakita ng Lua console ang mensaheng "Disabling". Sa anumang online na instance, kabilang ang instance na ginagawa sa pag-uwi gamit ang ibang privacy setting, mananatiling nakikita ang object at ipapakita ng console ang isa pang mensahe. Kung lumabas ang "Target GameObject not bound", suriin ang entry sa Bound Objects at ang log ng script para malaman ang dahilan.
