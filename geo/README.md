# geo: map data to geodatabases

`grgeo` turns open map data into one geodatabase per location (`Assets/_Project/Data/Geo/<id>/`), which the Unity
generators read. Plan: `LOCATIONS_PLAN.md` §7. Licences: `Docs/DATA_LICENSES.md`. Nothing here ships in the simulator.

```
cd geo
.venv/Scripts/python -m grgeo fetch   kz_kyzylorda_centre    # downloads into geo/cache, records geo/sources.lock.json
.venv/Scripts/python -m grgeo build   kz_kyzylorda_centre    # writes the geodatabase; the same input gives the same bytes
.venv/Scripts/python -m grgeo report  kz_kyzylorda_centre    # Docs/locations/<id>/report.md and preview.png
.venv/Scripts/python -m grgeo check   kz_kyzylorda_centre    # exit 1 and the reasons if anything is wrong
.venv/Scripts/python -m grgeo credits                        # Assets/_Project/Resources/Geo/credits.txt
.venv/Scripts/python -m grgeo release kz_kyzylorda_centre    # the ODbL hand-over zip, in geo/cache/release
.venv/Scripts/python -m grgeo accept                         # the ten cities against the raw map: Docs/locations/MAP_CHECK.md
.venv/Scripts/python -m grgeo outline                        # the country's outline for the menu (Resources/Geo)
.venv/Scripts/python -m pytest                               # the tests (TestTown and DirtyTown fixtures)
```

Set up once: `python -m venv .venv` then `.venv/Scripts/python -m pip install -r requirements.txt`.
On Windows set `PYTHONUTF8=1` so names in Kazakh and Russian print.

- `locations.yaml` is written by `l0/resolve.py` from `locations.seed.yaml`; do not edit it by hand.
- Manual fixes go in `overrides/<id>.yaml` (each entry needs a `reason` and a `source`).
- The fixture towns are written by `tests/make_testtown.py`; do not edit the `.osm` files by hand. TestTown's
  geodatabase in the project is built with
  `python -m grgeo build testtown --locations tests/fixtures/locations.test.yaml`.
- The first build of a location reads the whole country extract (about seven minutes); later builds use `cache/raw`.
- The yearly update, start to finish: `Docs/locations/UPDATE.md`.
