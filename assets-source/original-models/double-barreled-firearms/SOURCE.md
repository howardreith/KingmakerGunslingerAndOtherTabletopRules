# Double-barreled pistol and musket: source

Original project work, made on 1 January 2027 for the Gunslinger expansion (GS04). It is covered by the license of this repository.

- `generate_double_barreled_firearms.py` builds both models and their paintings from parameters with Blender 4.5.10. No mesh, texture or image of
  the game, of another mod or of a third party is read. The wrist and butt were sized so that the game's hands fit as they do on the released
  single-barreled guns.
- `render_item_icons.py` renders the two item icon masters from the same models.
- `build-report.json` holds the counts and SHA-256 values of the shipped files in `assets/double-barreled-firearms/`. `renders/` holds review views.

Run with `PYTHONHASHSEED=0`; the commands are at the top of each script. The owner has not reviewed the look yet.
