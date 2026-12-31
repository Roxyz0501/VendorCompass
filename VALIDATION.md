# Vendor Compass 1.0.0.3 — 2027-01-01

- The only registered command, /vendorcompass, opens the window and ignores arguments. Registration, removal and the command reference share a single constant. The table has one syntax column, description and copy icon.
- Checked the three shared sources byte for byte against the templates. Headless ImGui at 680 × 400 exercised Settings, Commands, Information, Language settings and Support in order. Switched the active language through all seven codes. Clicked the copy icon in each language with an isolated clipboard callback. Each click wrote exactly /vendorcompass once. The system clipboard was untouched.
- The simulated dependency checks, navigation cases, 15,711 indexed items and configuration recovery passed. Five changes wrote 220 logical bytes and 480 unchanged checkpoints wrote nothing. The command list is static and requires no network, game sheet or disk reads on tab selection.
- Release rebuild and packaging completed without warnings or errors. Checked the DLL and manifest version, all five archive entries, notices, URLs and matching Japanese and English listing strings. No live client or OS clipboard integration test.

# Vendor Compass 1.0.0.2 — 2026-12-12

Compared 1.0.0.1 and 1.0.0.2 offline against the same local SqPack (2026.11.25.0000.0000). .NET 10 Release, tiered compilation disabled, Dalamud API 15. The harness invoked the production methods with Lumina game sheets, simulated host services and a headless native ImGui context. Each timing and current-thread allocation is a median of seven warmed samples after garbage collection. The test uses a fixed character position in territory 129 and 160 simulated teleport entries. These timings include test doubles and do not measure live game frames or network latency.

| Operation | Calls per sample | Before → after, µs per call | Before → after, bytes per call |
| --- | ---: | ---: | ---: |
| Build catalog | 1 | 112039.1 → 99367.7 | 42761688 → 28098520 |
| Warm item membership | 200000 | 0.003 → 0.002 | 0 → 0 |
| Enumerate 92 placements | 5000 | 3.770 → 0.323 | 3848 → 40 |
| Idle movement update | 1000000 | 0.007 → 0.002 | 32 → 0 |
| Non-item menu | 10000 | 0.027 → 0.019 | 80 → 24 |
| Reopen item 4868, 92 placements | 1000 | 50.293 → 3.559 | 48464 → 48 |
| Alternate items 4868 and 5056, one pair | 500 | 57.086 → 4.978 | 60368 → 344 |
| Reopen item 25, one placement | 2000 | 4.534 → 0.023 | 8288 → 0 |
| Render one page of 12 rows | 500 | 15.373 → 11.029 | 3360 → 848 |
| Open all 15711 indexed items in sequence, one pass | 1 | 88127.1 → 13694.1 | 146652376 → 3402336 |

- One catalog task per plugin instance. Simulated destination length reads per open fell from 321 to 0 for one placement and from 321 to 161 for 92 placements, counting one length check in each mock indexer call. Current territory reads fell from 184 to 1 for 92 placements. Item 4868 needed three sheet handles on first display in both versions and three versus zero on repeat. The plugin reads current attunements whenever they can change the order. The name cache is limited to NPC and territory pairs in the current catalog plus one item name. It expires on logout, game language change or unload. Two row buffers are bounded by the largest result. Rendering pages and idle updates require no new sheet lookups or external requests by inspection.
- Compared all item IDs, item names, ordered NPC IDs, territories, maps, XYZ coordinates and labels, plus repeated selections at eight territories and two positions and changes to available destinations. Both versions produced SHA-256 75c9430b395fc65f4822cf398168c49e4f7c493eafb7d7464ed8bac276c548de. No duplicate placements. Verified build cancellation, NQ, HQ, collectible and invalid IDs. Injected sheet failures retained the previous page. Switching game data from English to Japanese and back refreshed names. Logout cleared both row buffers and labels.
- Simulated missing navigation, busy paths, unavailable teleport, cancellation while planning, rejected path end, arrival, absent NPC, combat, loading, missing player, incorrect zone and timeout. No extra player read while awaiting departure or loading. No cancelled path started and no unrelated navigation was stopped.
- Five settings changes wrote 220 logical bytes. 480 unchanged checkpoints wrote nothing. Three backups, flush, reload and recovery passed. Headless information-tab regression passed for seven languages, initial status, 120 unchanged frames, refresh, failure, install and manage actions and hidden callback. The separate pre-existing UI harness emitted CS8600. Clean plugin Release rebuild and packaging had zero warnings or errors.
- Compared SHA-256 for templates, bundled shared sources and the embedded configuration and tab code before and after editing. All matched. Only vendor-specific logic, tests, version and this record changed.
- Live in-game context menus, teleport, movement and frame time were not tested. No game actions were performed.

# Vendor Compass 1.0.0.1 — 2026-11-23

- Copied StandardPluginInfo.cs and StandardPluginTabs.cs byte-for-byte from the project templates. A single cached StandardPluginInfo instance receives one feature dependency, vnavmesh. Its InternalName is verified against the upstream manifest and matches the existing navigation IPC.
- Native headless ImGui rendered the canonical tab group in seven languages. Japanese and French output inspected at the existing 680x400 window size. Font glyph input includes common information labels and all seven dependency descriptions.
- Simulated host state verified one InstalledPlugins read on initial information display, zero additional reads across 120 redraws, one read per explicit refresh, and unknown state after a read failure. Install and Manage clicks each invoked the installer once with vnavmesh and the appropriate AllPlugins/InstalledPlugins target. Language switching triggered zero additional reads/actions. Passing a null information callback performed zero state reads and hid the tab.
- Existing catalog and settings checks passed against the installed game files, including 15,711 indexed items, 220 logical bytes for five changed saves, and zero writes for 480 unchanged checkpoints. Clean Release build completed with zero warnings or errors.
- Runtime data access added by the tab is local and click-driven. The cached installed-plugin map is bounded by the host's installed-plugin list, refreshed on explicit request, and released with the window/plugin. Background polling, HTTP requests and settings writes from viewing the tab are zero by code inspection.
- Actual in-game rendering and opening the real Dalamud installer remain unverified. The native UI test used a simulated plugin host. No player movement was initiated.

# Vendor Compass 1.0.0.0 — 2026-11-07

New standalone plugin. .NET 10 Release rebuild, Dalamud API 15, zero errors and warnings.

- The offline checker uses the same catalog builder as the plugin against local SqPack version 2026.10.16.0000.0000. It found 15,710 distinct items. Gysahl Greens had 92 placements, Bronze Ingot 9 including Engerrand in territory 129, Hempen Yarn 8. Fire Shard returned no vendor. NQ, HQ and collectible menu IDs and invalid/event IDs passed.
- A single background build indexes GilShopItem and SpecialShop rewards, traverses menu handlers and InclusionShop categories, and joins Level and public field/town planevent placements. Opening an item menu only checks the in-memory item index. 100,000 repeated warm checks took 2 ms on this machine. Item selection resolves names only for the selected item and its vendors; switching pages performs no further sheet reads. No web requests or database writes. Rendering is limited to 12 rows per page. Movement IPC is queried only for an active trip, at most five update ticks per second.
- All 38 localized resource keys had seven non-empty values with matching placeholder counts. The host Noto Sans CJK font collection covered the required glyphs. The shared tab source matched the canonical template byte for byte. Game names use the host default font.
- Five changed saves wrote a combined 220 logical bytes. 480 unchanged checkpoints added zero writes. Verified three previous generations, logout flush, restart, and recovery from a damaged primary using isolated fixture files.
- Verified the release ZIP, assembly, manifest URLs/version, square 512 px icon, license and notices. Source and DLL inspected for workstation paths and credential signatures.
- In-game interaction is pending: item context menus in individual addons, shop unlock/quest conditions, teleport cast, zone transitions, actual mesh reachability, arrival/cancellation, and visual inspection in the running client. The plugin makes no purchases and does not interact with the NPC.
