# TODO

Backlog created from the original Math! mod description provided in chat on 2026-03-26. The repo did not have a `TODO.md`, so this file records the carry-forward planned-feature items and the expected validation level for each one.

| Priority | Task | Source | Automatic validation | Human playtest needed |
| --- | --- | --- | --- | --- |
| High | Improve the in-game documentation system so it is easier for new users to understand and easier to maintain on the backend. | Planned Features | Build; startup/load smoke; automated checks for missing translation keys or startup errors when the info-card content registers. | Review the in-game docs for clarity, navigation, examples, and overall usability. |
| High | Reimplement the bill menu changes as a series of patches instead of recreating the whole menu from scratch, with BillMenu compatibility as the main goal. | Planned Features | Build `Source/Math.sln` or `Source/Math.csproj`; run a startup/load smoke with the runtime harness; capture `Player.log` for Harmony patch errors and menu-init failures. | Verify the bill configuration UI still behaves correctly in game, especially with other bill-menu-affecting mods enabled. |
