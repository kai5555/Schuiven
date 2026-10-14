# Opvolging

voorlopig hier: textures komen van polyhaven

To run: copy Project1/.env.example to Project1/.env and fill in the connection string.

## Map format (from the worlds collection)
- length = number of columns (16), width = number of rows (9)
- P = player start, . = empty, # = wall, B = box
- Rows separated by \n; most maps end with a trailing \n (ignore empty last row)

### Irregularities found
- "Twee muren": only 8 rows instead of 9, no trailing \n
  → decision: missing cells are treated as empty
- "Omweg": P is at row 1, column 0 instead of top-left
  → decision: the player starts at the P from the map; without a P, top-left.
    Still to confirm with the teacher.
- "Overvol": many adjacent boxes, possibly unsolvable → restart matters

## Log

### 2026-10-14
- Game model in Schuiven.Game: Position, Direction, World, WorldParser
- Movement rules: walls, grid edges, pushing one box, no two boxes at once, no pulling
- Win condition (rightmost column, any row) and restart
- Schuiven.Game.Tests: 30 xUnit tests, references only Schuiven.Game
  (proves the logic is separate from the GUI)
- WorldParser handles the irregularities found in the data
  (trailing \n, "Twee muren" with 8 rows, P not top-left)
- Problems: ... (anything that went wrong, e.g. a red test and what you fixed)
- Next: gameplay (arrow keys, restart, next level) and the 3D world