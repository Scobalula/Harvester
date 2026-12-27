# Gaps

- Maps (`col_map`, `gfx_map`)
- `bitfield`, `ddl`, `fonticon`, `leaderboarddef`, `structuredtable`
- `#if`, `#elif` and `#define` values in zone files
- `ZONENAME`, `[platform]` and `[fastfilename]` in names
- `ignore_type` with `all`, `reset` or `-type`
- Names ending in `:` or `]` stop the export
- Missing `>class` and `#include` files stop the export
- Music, reverbs and ducks from a `.szc`
- Ducks in subfolders

Untested against the linker: destructibles, fonts, localized strings, map tables, siege anims, streamer hints.
