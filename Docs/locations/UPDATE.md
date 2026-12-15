# Updating the real places (once a year, or when a customer asks)

The map changes, the buildings change, and the pack a school has shows the day its data were taken. This is the whole
procedure. Nothing here is done by hand in Unity, and nothing generated is edited: a wrong building is corrected on
OpenStreetMap (then everyone has it) or in `geo/overrides/<id>.yaml` with a reason and a source.

Needed: the development PC with the project, `geo/.venv` (see `geo/README.md`), an internet connection for step 1 only,
about 20 GB of free disk.

1. **New data.** Delete the old country extract from `geo/cache/osm` (it is only a cache), then
   `python -m grgeo fetch all`. The date and the hash of every file go to `geo/sources.lock.json`; look at its diff. If a
   source's licence text has changed, stop: `Docs/DATA_LICENSES.md` has to be checked again first.
2. **Databases.** `python -m grgeo build all`. Read what it prints: an override whose object is gone from the map is
   named there, and has to be moved or removed by a person. Then `python -m grgeo check all` (must print nothing) and
   `python -m grgeo report all`.
3. **The map check.** `python -m grgeo accept` compares the ten cities with the raw map (acceptance tests 2 to 6) and
   writes `Docs/locations/MAP_CHECK.md`. It must end without a "NOT passed".
4. **What changed.** Compare the new `report.md` of each place with the last one (`git diff Docs/locations`): how many
   buildings and streets came and went. A place that lost a tenth of its buildings is a mapping accident: look before
   going on.
5. **Scenes.** For each place, in the editor: `LocationScenes.Save(id)`, `LocationFlight.Save(id)` (flight scene, start
   points, gate courses), `LocationProfileExport.Export(id)` (the map, the street names and the profile that scenarios
   use). Then `CatalogBuilder.BuildTracks()`.
6. **Measure.** `LocationAcceptance.Run(id)` for each city (the same tests on the generated meshes), `LocationOverlay`
   for its picture, `LocationBenchmark` on High and Low. A landmark's model stays where its anchor is; if the outline
   under it moved, `LandmarkTests` says so.
7. **Tests.** The whole edit-mode suite. `RealPlaceEduTests` lays out every scenario in every place; then fly them:
   `ScenarioMatrix.Run` (or the program with `-edu-matrix FILE -edu-matrix-places <ids>`).
8. **Credits and the hand-over.** `python -m grgeo credits` (the list on the credits screen) and
   `python -m grgeo release all` (the databases under ODbL, for anyone who asks; they go to `geo/cache/release`).
9. **Build.** The school build writes the content packs by itself (`Builds/School/Packs`), and
   `Tools/Installer/UshqyrEdu.iss` offers each as a component.
10. **People.** Where a centre was rebuilt, ask someone who lives there to look at the new pictures. Only locals can say
    that a place is right.

Scenarios and students' results are not touched by an update. A teacher's own scenario holds coordinates from the
start point of the place: if step 5 moved a start point, scenarios made there before no longer fit. `git diff` on
`Assets/_Project/Data/Tracks/free-<id>.json` shows whether it moved.
