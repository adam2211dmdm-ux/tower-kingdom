# Cell budget, 2026-12-31

One calculation, taken from the code, replacing every earlier estimate.

## The two grids that matter

- **Path cells** (`Assets/Scripts/PathGrid.cs:21`): `Cell = 0.8f` metres, `Inflation = 0.4f`
  (`:22`). A building's footprint is stamped by `AddBox` (`:109`), which walks from
  `centre - (half + Inflation)` to `centre + (half + Inflation)` inclusive, so a rect of half
  extents `h` covers `floor(2*(h+0.4)/0.8) + 1` cells on that axis in the worst phase and one
  fewer when the centre falls on a cell edge. The table below uses the worst phase, so every
  number here is the most a building can take.
- **Placement mask** (`Battle.cs:630-645`): a 1 m sample grid. `MaskBuildable` only decides
  whether ground is legal; it does not consume cells. The 9-sample footprint test in
  `CanBuildAt` uses the same half extents as the table.

## The base's land, one side, 1v1

From `Battle.BuildBuildMask` (`:631`) and `MaskBuildable` (`:646`):
- width `2*(MapHalfX-0.6) = 2*(75-0.6)` = **148.8 m**
- depth `(MapHalfZ-0.6) - (RiverHalf+0.35) = (112.5-0.6) - (8.7+0.35)` = **102.9 m**
- minus the two bridge strips, `2 * 14 m * 2.15 m` = **60.2 m2**
- **land = 15243.9 m2**, which is **23819 path cells** at 0.64 m2 each

## Every building, both kingdoms, worst phase

| kind | light rect m | light m2 | light cells | dark rect m | dark m2 | dark cells |
|---|---|---|---|---|---|---|
| king | 34.00 x 30.00 | 1020.0 | 1716 (44x39) | 34.00 x 30.00 | 1020.0 | 1716 (44x39) |
| archertower | 7.08 x 7.95 | 56.3 | 110 (10x11) | 6.15 x 6.43 | 39.5 | 90 (9x10) |
| barracks | 7.17 x 7.06 | 50.6 | 100 (10x10) | 11.29 x 7.36 | 83.1 | 176 (16x11) |
| archery | 7.33 x 6.90 | 50.6 | 110 (11x10) | 7.33 x 6.90 | 50.6 | 110 (11x10) |
| knighthall | 8.08 x 7.16 | 57.9 | 120 (12x10) | 8.02 x 7.11 | 57.0 | 120 (12x10) |
| hunterhut | 10.25 x 5.92 | 60.7 | 126 (14x9) | 10.25 x 5.92 | 60.7 | 126 (14x9) |
| cookhouse | 9.20 x 7.95 | 73.1 | 143 (13x11) | 9.20 x 7.95 | 73.1 | 143 (13x11) |
| hospital | 12.60 x 18.09 | 227.9 | 408 (17x24) | 12.60 x 18.09 | 227.9 | 408 (17x24) |
| forge | 10.35 x 13.42 | 138.9 | 252 (14x18) | 10.35 x 13.42 | 138.9 | 252 (14x18) |
| sawmill | 12.98 x 11.82 | 153.4 | 288 (18x16) | 12.97 x 10.63 | 137.9 | 270 (18x15) |
| elixirmine | 16.86 x 16.54 | 278.9 | 506 (23x22) | 9.19 x 7.36 | 67.6 | 143 (13x11) |
| elixirstore | 5.87 x 5.53 | 32.5 | 72 (9x8) | 5.87 x 5.53 | 32.5 | 72 (9x8) |
| meatstore | 3.55 x 4.21 | 15.0 | 42 (6x7) | 3.55 x 4.21 | 15.0 | 42 (6x7) |
| waterworks | 6.33 x 4.39 | 27.8 | 63 (9x7) | 6.33 x 4.39 | 27.8 | 63 (9x7) |
| fishery | 4.21 x 4.57 | 19.2 | 49 (7x7) | 4.21 x 4.57 | 19.2 | 49 (7x7) |
| farm | 4.49 x 5.08 | 22.8 | 56 (7x8) | 4.49 x 5.08 | 22.8 | 56 (7x8) |
| dragonroost | 10.97 x 11.65 | 127.9 | 240 (15x16) | 10.97 x 11.65 | 127.9 | 240 (15x16) |
| port | 8.51 x 10.63 | 90.5 | 180 (12x15) | 8.51 x 10.63 | 90.5 | 180 (12x15) |
| wall | 10.03 x 1.60 | 16.0 | 56 (14x4) | 10.03 x 1.60 | 16.0 | 56 (14x4) |
| **total, 19 kinds** | | | **4637** | | | **4312** |

One of every kind, both kingdoms: light **4637 cells = 19.47%** of the land, dark **4312 cells = 18.10%**.
A real base never holds all 19: the cap is 24 buildings per side (`BuildCapPerSide`) with a
per-type cap (`TypeCap`), and the wall has its own cap of 40 pieces.

## What tonight's rect work changed

| kingdom | kind | old cells | new cells | delta |
|---|---|---|---|---|
| light | hospital | 240 | 408 | +168 |
| light | forge | 156 | 252 | +96 |
| dark | hospital | 240 | 408 | +168 |
| dark | forge | 156 | 252 | +96 |
| dark | sawmill | 288 | 270 | -18 |
| dark | elixirmine | 506 | 143 | -363 |

- light side: **+264 cells = +1.11%** of the land
- dark side: **-117 cells = -0.49%** of the land

The hospital and forge rects are shared by both kingdoms, so both sides paid for them; the
sawmill and elixir mine rects are the dark models' own half extents and are keyed to civ 1.
