# Team 5885 modpacks: layout and releasing

## Layout
- One modpack and one Workshop item per game. A modpack belongs to a single game (`BaseModpackSO.GameOption`).
- Every mod lives on `main`. Use short-lived branches for new work (`reefscape/fix-l4`, `2027/new-robot`) and merge them back.
- `main` is upstream plus our mods. `upstream/main` is the clean copy. When MoSim updates, merge `upstream/main` into `main`, then
  play-test each pack and re-release any that need it. Never let GitHub's "Sync fork" discard commits.

| | 2026 Rebuilt | 2025 Reefscape |
|---|---|---|
| Robot | Pharaoh | Poseidon |
| Pack name and Workshop title | Wiredcats5885 Pharaoh | Wiredcats5885 Poseidon |
| Folder under `Assets/Prefabs/Games/` | `Rebuilt/Robots/Mods/Wiredcats5885Pharaoh/` | `Reefscape/Robots/Mods/Wiredcats5885Poseidon/` |
| Workshop item | [3860723535](https://steamcommunity.com/sharedfiles/filedetails/?id=3860723535) | [3861746469](https://steamcommunity.com/sharedfiles/filedetails/?id=3861746469) |
| Notes | `docs/pharaoh/` | `docs/poseidon/` |

## Names and versions
- Everything is named after the robot. New pack: name `Wiredcats5885 <Robot>`, mod folder and asmdef `Wiredcats5885<Robot>`, modpack asset `<Robot>Modpack`,
  robot folder, asset, prefab and script `<Robot>`, other files `<Thing><Robot>`, docs `docs/<robot>/`, source `ModSource/<robot>/`.
  Every pack needs its own asmdef name, because the game loads only one assembly per name.
- Version is `<season year>.<minor>.<patch>`. Use Bump Minor or Bump Patch. **Bump Major would change the year.**
- Tag releases `5885-<game>-<version>`, for example `5885-rebuilt-26.0.2`.
- Don't rename a published pack. The game's pack ID is built from pack name, author and game, so a rename resets the selection of
  everyone using it to the official pack. Renaming a robot's metadata asset, team name or number changes the robot's ID the same way.

## Release a pack
1. Be on `main` with a clean tree. Play-test the robot.
2. `Tools > Modding > Steam Workshop Uploader`, with Steam running on the account that owns the item. Pick the modpack asset.
3. Delete the pack's folders under `BuiltMods/` and `BuiltMods/_Staging/` (builds don't clear them, so a renamed DLL would ship beside the new one). Bump the version (26.0.2 and 25.0.1 are already set for the next uploads), then **Build All Platforms + Stage** (needs the Mac and Linux Mono build modules).
4. Check visibility: every upload sends it. Add a change note and **Upload Staged Build to Steam**.
5. `git restore` the `.meta` files the build stamped with `assetBundleName`. Commit the version and metadata assets, then tag.
6. To test the Workshop copy, subscribe and first remove hand-installed copies from `%USERPROFILE%\AppData\LocalLow\CascadeStudios\MoSim\Mods`,
   including ones under an old pack name.

Uploads come from Unity, so pushing to GitHub publishes nothing on Steam. Don't attach built packs to GitHub Releases or share
them as zips: the license (section 2) allows distribution only through MoSim's official channel.

### First upload of a new pack
- **Create Workshop Metadata** in the uploader, with a 16:9 preview under 1 MB. Set visibility to Private.
- Upload, then **commit the `publishedFileId`** Steam writes into the metadata. Without it the next upload creates a duplicate item.
- Subscribe and test. Then set visibility to Public in the metadata and upload again. Add the pack to the README.

### Before making Poseidon public
- Ask the MoSim team about `PoseidonLevelHud`. On-screen UI is not in the modding docs, and undocumented features are unsupported
  under the license. To ship without it, remove the component from `Poseidon.prefab`.
- Work through "Not tested" in `docs/poseidon/TESTING.md`.
