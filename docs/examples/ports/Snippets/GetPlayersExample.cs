// CVR WASM port of VRChat's GetPlayers UdonSharp snippet.
//
// VRChat: caller allocates a big VRCPlayerApi[] and VRCPlayerApi.GetPlayers
//         fills it in-place; walk and skip nulls.
// CVR:    Player.GetAllPlayers() returns a fresh Player[] already sized to
//         the current population. No ceiling allocation, no nulls to skip.

using UnityEngine;
using WasmScripting;
using CVR;

public partial class GetPlayersExample : WasmBehaviour
{
    void Start()
    {
        Player[] players = Player.GetAllPlayers();
        if (players == null) return;
        for (int i = 0; i < players.Length; i++)
        {
            Player p = players[i];
            if (p == null) continue;
            Debug.Log(p.GetUsername());
        }
    }
}
