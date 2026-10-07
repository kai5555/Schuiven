# Opvolging

voorlopig hier: textures komen van polyhaven

To run: copy Project1/.env.example to Project1/.env and fill in the connection string."

## Map format (from the worlds collection)
- length = number of columns (16), width = number of rows (9)
- P = player start, . = empty, # = wall, B = box
- Rows separated by \n; most maps end with a trailing \n (ignore empty last row)

### Irregularities found
- "Twee muren": only 8 rows instead of 9, no trailing \n
  → decision: missing cells are treated as empty
- "Omweg": P is at row 1, column 0 instead of top-left
  → decision: ... (asked teacher / chose ... because ...)
- "Overvol": many adjacent boxes, possibly unsolvable → restart matters