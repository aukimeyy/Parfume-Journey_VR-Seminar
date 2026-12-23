# Phase 5.7: final check

Everything here comes from the Editor on a Mac. **Nothing was checked on a Quest.**

- `before_after_ahead.jpg`: before Phase 5, now, and a public-domain reference photo. `before_after_views.jpg`: to the sides and behind.
- `visit.mp4` (only on Ughurlu's Mac, not in git): a full visit, filmed in the Editor, without sound.
- `test_video.mp4` and `test_video_small.mp4` (only on Ughurlu's Mac, not in git): 79 seconds with the app's own sound. Cap, spray, strip, the ingredients in all three tones, a short walk past the ghost flowers, and back to the survey. Filmed in the Editor.
- `assembly_tool_example.jpg`: a test world put together from a folder by the new menu; the example is no longer in the project.

| Per eye, at most | Before Phase 5 | Now | Limit |
|---|---|---|---|
| Draw calls | 33 | 34 | 150 |
| Triangles | 123,656 | 380,962 | 500k for this phase (the team's warning is 150k) |
| Loaded textures | 35.2 MB | 52.9 MB | - |
| APK (development build) | 95.4 MB | 138.7 MB | - |

**Checked:** EditMode 200 of 200; PlayMode 127 passed, 0 failed, 13 skipped on purpose; scan: all checks passed; same logged events in a filmed visit. Building the world twice: same scene (apart from random ids), same ground picture, same changed files; the contents of the mesh files were not compared.

**Review (read-only agent):** all three tones read as the Mojave; dawn alone could pass for dusk. Fixed afterwards: a stone like a hollow orange shell, a black stone under
a bush, the shadow of the flowers beside the panel, a grass tuft like an X. The agent has not seen the fixes.

**Still open:** the magnolia glows burnt-out white (left alone, because it belongs to the interactions); Joshua trunks are smoother than real ones; the step where
the shrubs end and the picture ring begins.

**If the Quest drops below 72 fps,** cut in this order: far shrub density, grass, stones, ground texture reads. Never the ghost flowers.
