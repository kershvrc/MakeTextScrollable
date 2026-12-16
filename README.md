# KershVRC Tools

Editor tools for VRChat worlds — scrollable text that actually works with a VRChat laser pointer, and a one-click announcement board built on it.

## The problem these solve

A plain Unity `ScrollRect` on a world-space canvas usually **doesn't scroll in VRChat**. The laser passes straight through it. That happens because VRChat needs more than a `GraphicRaycaster`:

- The canvas needs a **`VRCUiShape`** component, or the laser never interacts with the UI at all
- The scroll area needs a **graphic with `raycastTarget = true`** to catch the drag
- A `Mask` + `ContentSizeFitter` + `VerticalLayoutGroup` combo is the reliable way to size `Content` to wrapped text (TMP's `preferredHeight` isn't exposed to Udon, and counting lines × line height under-counts wrapped lines)

These tools apply that exact pattern for you, so you don't have to remember it.

## Tools

### 1. Make Text Scrollable — `MakeTextScrollable.cs`

Wraps **any** `TextMeshProUGUI` in a scrollable view, in place.

**Use it three ways:**

| Where | How |
|---|---|
| Top menu | Select the text → **Tools > KershVRC > Make Selected Text Scrollable** |
| Hierarchy right-click | Right-click the text's GameObject → **KershVRC > Make Text Scrollable** |
| Inspector right-click | Right-click the **TextMeshProUGUI** component header → **Make Scrollable** |

**What it does:**

1. Snapshots the text's position/size — the new `ScrollView` takes its exact place
2. Adds `VRCUiShape` + `GraphicRaycaster` to the parent canvas if missing
3. Builds `ScrollView > Viewport (Mask) > Content (VerticalLayoutGroup + ContentSizeFitter) > your text`
4. Moves the **original** text object into `Content` (not a copy — existing references like a loader's `displayText` keep working)
5. Adds a grabbable `Scrollbar Vertical` handle, wired to the `ScrollRect`, set to `AutoHideAndExpandViewport` (hides itself when the text fits)

**ScrollRect settings used** (proven in-world):

- `movementType = Elastic`, `elasticity = 0.1`
- `inertia = true`, `decelerationRate = 0.135`
- `scrollSensitivity = 25`, vertical only

**Safeguards:** the menu greys out if the text is already inside a `ScrollRect` (no double-wrapping), and everything is fully undoable with Ctrl+Z.

### 2. Announcement Board — `AnnouncementBoardGenerator.cs` + `AnnouncementLoader.cs`

Generates a ready-to-use announcement board prefab: flat background panel, header, and a scrollable body that loads text from a URL.

**Use it:** **Tools > KershVRC > Generate Announcement Board Prefab** → prefab lands in `Assets/GeneratedPrefabs/`.

**Setup:** select the generated prefab's root, fill in **Announcement Url** on the `AnnouncementLoader` (a raw `.txt` link). `displayText` and `scrollRect` are wired automatically.

**How it scrolls:** same pattern as above — drag the text area with the laser, or grab the scrollbar handle on the right. When new text loads, it jumps back to the top.

**How the loader works:** `AnnouncementLoader` fetches the URL with `VRCStringDownloader` on `Start()`. No Udon layout math — `ContentSizeFitter` sizes `Content` from the text's real wrapped height.

## Installation

1. Requires Unity with the **VRChat SDK**, **UdonSharp**, and **TextMeshPro**
2. Drop the `.cs` files into your project:
   - `MakeTextScrollable.cs` → any `Editor` folder
   - `AnnouncementBoardGenerator.cs` → any `Editor` folder
   - `AnnouncementLoader.cs` → anywhere in `Assets` (not an `Editor` folder)
3. Wait for compilation, then use the menus above

## Troubleshooting

| Symptom | Likely cause | Fix |
|---|---|---|
| Text displays but won't scroll | Canvas missing `VRCUiShape`, or nothing in the scroll area has `raycastTarget = true` | Re-run Make Text Scrollable on a fresh text, or add `VRCUiShape` to the canvas manually |
| Text is invisible / clipped to nothing | `Content` height calculated as 0, or a `RectMask2D`/`Mask` conflict | Use this tool's layout (LayoutGroup + ContentSizeFitter), don't mix in `RectMask2D` |
| Text shows placeholder but not your announcement | URL empty, not a raw `.txt` link, or download failed | Check the Console for `[AnnouncementLoader] Failed to load text` |
| Text fits, so nothing scrolls | Working as intended — the scrollbar auto-hides when content fits | Add longer text to test scrolling |

## Files

| File | What it is |
|---|---|
| `MakeTextScrollable.cs` | Editor tool — wraps any TMP text in a scroll view |
| `AnnouncementBoardGenerator.cs` | Editor tool — generates the announcement board prefab |
| `AnnouncementLoader.cs` | UdonSharp behaviour — downloads announcement text from a URL |
| `PlayerDetailsPrefabBuilder.cs` | Reference implementation the scroll pattern was taken from |

## License

Use it in your own worlds. No attribution required, but appreciated.
