# API examples

One JSON file per bound type, named after its key in `public/assets/wasm-api.json` (for example `UnityEngine.Transform.json`, `CVR.Player.json`, `TMPro.TMP_Dropdown.json`). The type pages under `/wasm/api/types/` are built from these files and the API data. Every example is compiled against the CCK WASM module and checked with the ChilloutVR rules before it is published, so an example that does not compile cleanly is not accepted.

```json
{
  "type": "UnityEngine.Transform",
  "summary": "One or two sentences on what the type is for in a ChilloutVR script.",
  "example": {
    "title": "Spin a prop and keep it level",
    "target": "prop",
    "code": "using UnityEngine;\nusing WasmScripting;\n\npublic partial class Spinner : WasmBehaviour\n{\n    ...\n}\n",
    "explanation": "One to three sentences: what the script does and what to wire up in the inspector."
  },
  "combine": ["UnityEngine.Rigidbody", "CVR.Networking"],
  "members": {
    "position": {
      "target": "prop",
      "code": "full C# file",
      "explanation": "One or two sentences on this member and the pattern the code shows.",
      "combine": ["UnityEngine.Transform.rotation", "UnityEngine.Rigidbody.MovePosition"]
    }
  }
}
```

## Rules for every example

1. `code` is a complete C# file that compiles on its own: the `using` lines, one `public partial class Name : WasmBehaviour`, at most 40 lines. Use a class name that describes the example.
2. `target` is the content type the example is written for: `world`, `prop` or `avatar`. Only choose `avatar` when every API the example uses works in avatars (members without access checks). World-only APIs need `world`.
3. The example uses the member it documents (for `.ctor`, it calls `new TypeName(...)`), and shows it combined with something useful, not in isolation.
4. Methods called from UnityEvents (buttons, interactables) are `public` and carry `[WasmScripting.ExternallyVisible]`. Lifecycle and game events (`Start`, `Update`, `OnPlayerJoined`) are plain methods.
5. Only use APIs that exist in `wasm-api.json` or the CCK stubs; never invent members or overloads. Read the C# signature in the CCK WASM module proxies before using a member.
6. `explanation` is plain prose: no bullet points, no em or en dashes, no emoji. Never mention file paths of game or CCK code; describe behaviour as it works in the current game build.
7. `combine` lists related types (`Module.Type`) or members (`Module.Type.member`) that the reader will likely need next.
