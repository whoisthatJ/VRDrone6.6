# Data licences for the Kazakhstan geodata pipeline

This file records the licence of every open data source we plan to bake into the shipped (commercial, offline, desktop) simulator, and what each licence makes us do.

- **Date read:** 2026-12-09. Every statement below comes from a page or document opened on that day. The URL is given next to it. Nothing was filled in from memory; where a page could not be reached the section says **NOT READ**.
- **This is not legal advice.** It is a careful reading by a non-lawyer. Have a lawyer check sections 1, 2 and 3 before release, because they carry real obligations.
- Text in "quotation marks" inside a *Credit text* point is copied word for word from the source. Text marked **proposed** is ours.
- "No account" checks were made with anonymous HTTP requests on the same day.

Each section answers the same six points:
1. Licence name and version
2. URLs read
3. What it obliges us to do in a shipped commercial product
4. Exact credit text
5. Bulk access without an account
6. Differences from what we expected

---

## 1. OpenStreetMap, via the Geofabrik Kazakhstan extract

**1. Licence.** Open Data Commons Open Database License (ODbL) 1.0. Licensor: the OpenStreetMap Foundation (OSMF). Geofabrik adds no terms of its own: "All OpenStreetMap derived data on the download server is licensed under the Open Database License 1.0. You may use the data for any purpose, but you have to acknowledge OpenStreetMap as the data source. Derived databases have to retain the same license."

**2. URLs read.**
- https://www.openstreetmap.org/copyright
- https://osmfoundation.org/wiki/Licence/Attribution_Guidelines (adopted by the OSMF board 2021-06-25)
- https://opendatacommons.org/licenses/odbl/1-0/ (sections 1.0, 4.2 to 4.6)
- https://www.geofabrik.de/data/download.html (Geofabrik's terms, "License" paragraph)
- https://download.geofabrik.de/asia/kazakhstan.html

**3. Obligations.**
- **Attribution (ODbL 4.3).** If we publicly use a Produced Work, we must include a notice "reasonably calculated to make any Person that uses, views, accesses, interacts with, or is otherwise exposed to the Produced Work aware that Content was obtained from the Database ... and that it is available under this License."
- **Games have their own rule in the OSMF guideline.** "For video or computer games, attribution can be provided either by a splash screen on application startup, in the game view, during gameplay, on the credits page, in the menu, or in another suitable location. Detailed information must be provided in a suitable location if the initial attribution does not provide detailed information." Splash-screen text "must be easily legible and visible such that the typical viewer has time to comprehend the attribution".
- **The credit must also say the data is under ODbL.** The guideline: "Attribution must also make it clear that the data is available under the Open Database License." Online this is done by a link; an offline game cannot link, so print the URL `https://www.openstreetmap.org/copyright` in the credits (the copyright page says: "In media where links are not possible ... please include the full URL").
- **Share-alike of a derived database (ODbL 4.4, 4.2).** Any Derivative Database that we publicly use or convey must be under ODbL, with a copy of the licence or its URI, and with existing notices kept intact.
- **A rendered work is not a derived database (ODbL 4.5 b).** "Using this Database, a Derivative Database, or this Database as part of a Collective Database to create a Produced Work does not create a Derivative Database for purposes of Section 4.4". A Produced Work is "a work (such as an image, audiovisual material, text, or sounds) resulting from using the whole or a Substantial part of the Contents".
- **But 4.6 still reaches us.** "If You Publicly Use a Derivative Database or a Produced Work from a Derivative Database, You must also offer to recipients ... a copy in a machine readable form of: a. The entire Derivative Database; or b. A file containing all of the alterations made to the Database or the method of making the alterations". It must be free if offered over the internet. In practice: if our pipeline first builds a modified OSM database (filtered, cleaned, merged with other data) and the game scenery is made from it, we must be ready to offer that intermediate database or the method (the pipeline scripts plus the list of manual fixes).
- **Warning from the guideline.** "if a Produced Work is used to extract, copy, or recreate substantial parts of the OpenStreetMap data, it is considered to be a Derivative Database". If the shipped build contains OSM data in a form that can be read back as data (road graph, building footprints with tags, place names table), that part is safer treated as an ODbL database shipped alongside the game, with the ODbL notice next to it.
- **No endorsement, no false impression.** Other logos or text must not suggest OSM made the game.

**4. Credit text.**
- Rule, quoted: "Attribution must be to “OpenStreetMap”." and "The historical forms of attribution “© OpenStreetMap contributors” or “© OpenStreetMap” are acceptable." Also offered: "Map data from OpenStreetMap."
- ODbL's own example notice (section 4.3 a): "Contains information from DATABASE NAME, which is made available here under the Open Database License (ODbL)."
- Geofabrik's page footer (their own credit, not something they require of us): "Data processed by Geofabrik GmbH and created by OpenStreetMap Contributors | License: ODbL 1.0".
- **Proposed** line for our credits screen: `Map data © OpenStreetMap contributors, available under the Open Database License (ODbL) 1.0. https://www.openstreetmap.org/copyright`

**5. Access without an account.** Yes, still true.
- File: `https://download.geofabrik.de/asia/kazakhstan-latest.osm.pbf` (redirects to `https://download.geofabrik.de/asia/kazakhstan/kazakhstan-latest.osm.pbf`, which today redirects to the dated file `kazakhstan-261208.osm.pbf`).
- Size today: **218 MB** on the page; 228,657,138 bytes by HTTP header. Last modified 2026-12-09 00:13 GMT. Updated daily. An `.md5` file sits next to it.
- Dated snapshots are kept in `https://download.geofabrik.de/asia/kazakhstan/` (for example `kazakhstan-261201.osm.pbf`, 217 MB). Use a dated file, not `-latest`, so the build can be repeated.
- The public files have user names, user IDs and changeset IDs removed. Files with full metadata need an OSM login; we do not need them.

**6. Differences from expectation.**
- Licence, share-alike and "a rendered game is a produced work" all match.
- The OSMF guideline now says the credit "must be to OpenStreetMap" and must make the ODbL clear. "© OpenStreetMap contributors" is called a *historical form* that is still acceptable. So the bare string alone is not enough in an offline product: add the licence name and the printed URL.
- There is a specific safe-harbour rule for computer games (splash screen, credits page or menu).
- ODbL 4.6 (offer the derived database or the method) applies even when only a produced work is shipped. This was not in the expectation.

---

## 2. Overture Maps, buildings theme

**1. Licence.** ODbL (the Overture page links to https://opendatacommons.org/licenses/odbl/, which is ODbL 1.0). Stated as "License for theme: ODbL" for Buildings.

**2. URLs read.**
- https://docs.overturemaps.org/attribution/
- https://docs.overturemaps.org/getting-data/ (Quickstart)
- https://docs.overturemaps.org/getting-data/cloud-sources/
- https://docs.overturemaps.org/release-calendar/
- https://github.com/OvertureMaps/overturemaps-py (README)
- Anonymous listing of `s3://overturemaps-us-west-2/release/`

**3. Obligations.** Same as section 1 (ODbL: attribution, share-alike of derived databases, the 4.6 offer). In addition the buildings theme is a mix of sources and each has its own credit line. The page lists these for Buildings:
- "© OpenStreetMap contributors. Available under the Open Database License."
- "Esri Community Maps contributors. Available under CC BY 4.0."
- "Global ML Building Footprints. Licensed by Microsoft under the Open Database License."
- "Google Open Buildings. Available under CC BY 4.0."
- "USGS 3D Elevation Program Digital Elevation Program." (no licence stated on the page)
- "Qian Shi, et al. A First High-quality Vector Data of Buildings in East Asian Countries Based on a Comprehensive Large-scale Mapping Framework. Zenodo, 22 July 2023, doi:10.5281/zenodo.8174931. Available under CC BY 4.0."
- "Work derived from BTN 2024 ign.es. Available under CC BY 4.0"
- "Contains information licensed under the Open Government Licence – Vancouver from the City of Vancouver, BC, Canada."

Each building record carries a `sources` field. The pipeline should record which sources actually occur inside Kazakhstan and credit those (most likely OSM, Microsoft and Google; this must be checked on the data, it was not read from a page).

**4. Credit text.** The Overture page gives two strings:
- Citation for publications (optional, "you may choose to add"): "Overture Maps Foundation, overturemaps.org"
- The line Overture itself uses to satisfy ODbL: "© OpenStreetMap contributors, Overture Maps Foundation"
- **Proposed** line for our credits: `Building data © OpenStreetMap contributors, Overture Maps Foundation (overturemaps.org), available under the Open Database License. Includes Microsoft Global ML Building Footprints (ODbL) and Google Open Buildings (CC BY 4.0).` Trim the last sentence to the sources really present.

**5. Access without an account.** Yes, still true.
- Release naming: `yyyy-mm-dd.x`, where `x` is a patch number. Latest today: **`2026-11-18.0`** (schema v2.0.0). The bucket today holds only `2026-10-21.0` and `2026-11-18.0`.
- S3: `s3://overturemaps-us-west-2/release/<RELEASE>/theme=buildings/type=building/*.parquet` (region us-west-2, anonymous, `--no-sign-request`).
- Azure: `https://overturemapswestus2.blob.core.windows.net/release/<RELEASE>`
- The latest release can be looked up at `https://stac.overturemaps.org/catalog.json`.
- CLI: `pip install overturemaps`, then for example
  `overturemaps download --bbox=<west>,<south>,<east>,<north> -f geoparquet --type=building -o buildings.parquet`
  Top-level commands: `download`, `gers`, `releases`, `changelog`.
- **Retention:** the release calendar page says public releases are kept for at most 60 days (two monthly releases). Keep our own copy of the release we build from and write the release name into the build log.

**6. Differences from expectation.**
- ODbL and "credit Overture and OSM" match.
- More credits are due than Overture and OSM: the buildings theme also contains Microsoft, Google, Esri and other sources with their own attribution lines.
- Releases disappear after about 60 days, so a build cannot be repeated later from the public bucket.

---

## 3. Copernicus DEM GLO-30 (public instance, COP-DEM-GLO-30-F)

**1. Licence.** "Licence for Copernicus DEM instance COP-DEM-GLO-30-F Global 30m Full, Free & Open / Licence for the use of the Copernicus WorldDEM-30". It is a custom licence, not a Creative Commons one. It is contained (pages 22 to 24) in the PDF "Copernicus Contributing Mission Data Access ... Licence", issue date 21/02/2025.

**2. URLs read.**
- https://dataspace.copernicus.eu/sites/default/files/media/files/2025-06/copernicus_contributing_mission_data_access_v2_cop_dem_licenses.pdf (the licence text, read in full)
- https://dataspace.copernicus.eu/explore-data/data-collections/copernicus-contributing-missions/collections-description/COP-DEM
- https://dataspace.copernicus.eu/sites/default/files/media/files/2025-06/ccm_data_access_restrictions_v2.pdf (V1.2, 16 April 2025)
- https://registry.opendata.aws/copernicus-dem/
- https://copernicus-dem-30m.s3.amazonaws.com/readme.html and `tileList.txt` in the same bucket
- Not reachable: https://spacedata.copernicus.eu/collections/copernicus-digital-elevation-model (connection refused). Not needed, the licence PDF was read.

**3. Obligations.**
- Rights granted (Article 4): reproduction; distribution; communication to the general public; "adaptation, modification and combination with other data and information". Worldwide, no time limit, free of charge. Commercial use is not excluded anywhere in this licence. (The same PDF also contains a restrictive, non-commercial licence, but that one is for the `-R` instances GLO-30-R and EEA-10-R, not for the public `-F` data we use.)
- Article 6 (a): when distributing the data, show the source notice (see point 4).
- Article 6 (b): when the data has been adapted or modified, which is our case, show the "produced using" notice (see point 4).
- Article 6 (c): add the no-liability sentence, "or its translation in any language", in "a licence or any legal warning or notice covering" our distribution (see point 4). A Russian or Kazakh translation is allowed.
- Article 6 (d): do not "convey the impression to the General Public that the user's activities are officially endorsed by" Airbus, the licensor or the Copernicus bodies.
- Article 6 (e): if we let others redistribute the data, they must be bound by the same obligations.
- Article 7: data is provided "as is"; we indemnify the licensor and Airbus against claims from our use.
- Article 9: no right to use Airbus trademarks or logos. The word WorldDEM may be used when referring to Copernicus WorldDEM-30.

**4. Credit text.** All three quoted exactly from Article 6 of the GLO-30-F licence.
- Unmodified data: "© DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS by the European Union and ESA; all rights reserved."
- Adapted or modified data (use this one): "produced using Copernicus WorldDEM-30 © DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS by the European Union and ESA; all rights reserved"
- No-liability sentence: "The organisations in charge of the Copernicus programme by law or by delegation do not incur any liability for any use of the Copernicus WorldDEM-30".

**5. Access without an account.** Yes, still true.
- Bucket `copernicus-dem-30m`, region eu-central-1: `aws s3 ls --no-sign-request s3://copernicus-dem-30m/`
- Tile pattern: `Copernicus_DSM_COG_10_N43_00_E076_00_DEM/Copernicus_DSM_COG_10_N43_00_E076_00_DEM.tif` (`10` means 10 arc seconds, which is GLO-30).
- Over HTTPS: `https://copernicus-dem-30m.s3.amazonaws.com/<tile>/<tile>.tif`
- Checked today: the Almaty tile (N43 E076) and an Astana tile (N51 E071) both answer HTTP 200.

**Country exclusions and Kazakhstan.**
- The AWS page says "a small subset of tiles covering specific countries are not yet released to the public by the Copernicus Programme".
- The Copernicus page names no current exclusions and says the December 2023 release (2023_1) opened GLO-30 for Armenia, Azerbaijan and Moldova, which had been restricted. Kazakhstan is not mentioned as restricted anywhere.
- Kazakhstan is not in the list of "Sensitive Countries" in the access-restrictions document (that list concerns ordering new radar acquisitions).
- Checked against the bucket's `tileList.txt`: in the box 40 to 55 N, 46 to 87 E every one-degree cell is present except nine cells at 40 to 41 N, 46 to 50 E. Those lie over Azerbaijan and Armenia, not Kazakhstan. **No Kazakhstan tile is missing.**
- Side note: one of those nine tiles (N40 E047) still answers 404 in the AWS bucket today, and `tileList.txt` is dated 2022-05-09. So the AWS mirror does not seem to have picked up the 2023 release of those countries. This does not affect Kazakhstan.

**6. Differences from expectation.**
- None on the main points: free licence, mandatory source notice, no-liability sentence to copy, bucket `copernicus-dem-30m`, no account.
- Small points: the licence calls the product "Copernicus WorldDEM-30", and that name is inside the notices; there is also a no-endorsement duty and a duty to pass the obligations on.

---

## 4. NASADEM and SRTM

**1. Licence.** Creative Commons Zero (CC0), by NASA's general data policy. No per-dataset licence text. The dataset pages say: "This dataset is openly shared, without restriction, in accordance with the EOSDIS Data Use and Citation Guidance."

**2. URLs read.**
- https://www.earthdata.nasa.gov/engage/open-data-services-software-policies/data-use-guidance
- https://www.earthdata.nasa.gov/data/catalog/lpcloud-nasadem-hgt-001 (NASADEM_HGT v001)
- https://www.earthdata.nasa.gov/data/catalog/lpcloud-srtmgl1-003 (SRTMGL1 v003)
- The old `lpdaac.usgs.gov` addresses now redirect to these pages.
- NASA's catalogue API (cmr.earthdata.nasa.gov) for the Almaty tile.

**3. Obligations.** None that bind. The guidance says: "Unless the content is marked with a use restriction or license, data provided from a NASA-led mission are licensed as Creative Commons Zero (CC0). While there are no restrictions on the use of these data, data users are very strongly urged to cite the data used in their work products."
**4. Credit text.** None required. Citation offered on the NASADEM page: "NASA JPL. (2020). NASADEM Merged DEM Global 1 arc second V001 [Data set]. NASA Land Processes Distributed Active Archive Center. https://doi.org/10.5067/MEASURES/NASADEM/NASADEM_HGT.001"
- **Proposed** short credit: `Elevation data: NASADEM (NASA JPL, 2020), doi:10.5067/MEASURES/NASADEM/NASADEM_HGT.001`

**5. Access without an account.** **No.** The official download needs a free NASA Earthdata Login. Checked today: the file `https://data.lpdaac.earthdatacloud.nasa.gov/lp-prod-protected/NASADEM_HGT.001/NASADEM_HGT_n43e076/NASADEM_HGT_n43e076.zip` redirects to the Earthdata sign-in page. Tile naming: `NASADEM_HGT_n43e076`. Coverage is 56 S to 60 N, which includes all of Kazakhstan. 14,520 files worldwide.

**6. Differences from expectation.**
- "Public domain" is close but the page's wording is **CC0**. For us the effect is the same.
- Citation is "very strongly urged", not required.
- Download needs an Earthdata account. No official account-free bucket was found.

---

## 5. High Mountain Asia 8 m DEM mosaics (NSIDC, HMA_DEM8m_MOS, Version 1)

**1. Licence.** No named licence on the dataset page. The only condition stated: "As a condition of using these data, you must cite the use of this data set." The dataset is distributed by a NASA data centre, so NASA's general CC0 policy (section 4) applies unless the content is marked otherwise; the page carries no other restriction. Version 1 is "the most recent version of these data".

**2. URLs read.**
- https://nsidc.org/data/hma_dem8m_mos/versions/1
- https://nsidc.org/about/data-use-and-copyright (NSIDC citation policies)
- NASA's catalogue API for the granule covering the test point.

**3. Obligations.** Cite the dataset. Nothing else is stated. Because the source imagery is commercial (GeoEye-1, QuickBird-2, WorldView-1/2/3 are listed as platforms) and the page names no licence, it would be wise to get a one-line confirmation from NSIDC User Services before shipping a commercial product that contains this DEM. That advice is ours, not something the page says.

**4. Credit text.** Quoted from the page: "Shean, D. (2017). High Mountain Asia 8-meter DEM Mosaics Derived from Optical Imagery. (HMA_DEM8m_MOS, Version 1). [Data Set]. Boulder, Colorado USA. NASA National Snow and Ice Data Center Distributed Active Archive Center. https://doi.org/10.5067/KXOVQ9L172S2."

**5. Access without an account.** **No.** "A free NASA Earthdata Login account is required to access these data." Checked today: the file URL redirects to the Earthdata sign-in page. Files are GeoTIFF tiles such as `HMA_DEM8m_MOS_20170716_tile-108.tif`; 417 files in total.

**Coverage.** Stated bounds: north 46, south 26, east 103, west 67. The page adds that only the outlined areas on its map are covered, so the box is not filled.
- **43.05 N 76.98 E (near Almaty) is inside.** NASA's catalogue returns `HMA_DEM8m_MOS_20170716_tile-108.tif` for that point (footprint roughly 42.35 to 43.31 N, 76.85 to 78.18 E; 211 MB).
- Everything in Kazakhstan north of 46 N is outside. Only the south-east mountain strip can use this DEM.
- The point sits roughly 10 km from the tile's western edge, so check for gaps in the actual pixels before relying on it.

**6. Differences from expectation.** None on the main points (open with citation, Earthdata login). Note that the page states no licence name at all.

---

## 6. Meta and WRI Global Canopy Height, 1 m

**1. Licence.** Creative Commons Attribution 4.0 International (CC BY 4.0). The AWS registry entry gives the licence as `https://creativecommons.org/licenses/by/4.0/`. (The code and model weights are Apache 2.0; we do not use those.)

**2. URLs read.**
- https://registry.opendata.aws/dataforgood-fb-forests/
- https://github.com/facebookresearch/HighResCanopyHeight (README)
- https://sustainability.atmeta.com/blog/2024/04/22/using-artificial-intelligence-to-map-the-earths-forests/
- Anonymous listing of the bucket and its `tiles.geojson` index.

**3. Obligations.** CC BY 4.0 (deed read at https://creativecommons.org/licenses/by/4.0/; the same applies to section 7): "You must give appropriate credit, provide a link to the license, and indicate if changes were made." Do not imply the licensor endorses us, and add no legal or technical restrictions on the original data. Offline, print the licence URL instead of a link. Commercial use is allowed (Meta's article: "All canopy height data and artificial intelligence models are free and publicly available for commercial use.").

**4. Credit text.** Quoted from the registry page, including its spelling: "Meta and World Resources Institude (WRI) - 2024. High Resolution Canopy Height Maps (CHM). Source imagery for CHM © 2016 Maxar. Accessed DAY MONTH YEAR."
- **Proposed** line for our credits (spelling corrected, licence and change note added as CC BY asks): `Tree heights: High Resolution Canopy Height Maps, Meta and World Resources Institute (WRI), 2024. Source imagery for CHM © 2016 Maxar. Licensed under CC BY 4.0; modified.`

**5. Access without an account.** Yes, still true.
- Bucket `dataforgood-fb-data`, region us-east-1: `aws s3 ls --no-sign-request s3://dataforgood-fb-data/forests/v1/alsgedi_global_v6_float/`
- Tiles: `forests/v1/alsgedi_global_v6_float/chm/<quadkey>.tif`. The index `tiles.geojson` (15 MB, 56,145 tiles) maps places to tile names. `CHM_acquisition_date.tif` and `metadata/` give the image dates.

**Kazakhstan coverage.** Covered. Meta's article says the map covers the global landmass except Antarctica and Greenland. Checked in the tile index today: Almaty is in tile `121323301`, Astana `121302123`, Shymkent `121322212`, Aktau `121223020`, Oskemen `121312303`. The Almaty tile exists (57 MB, HTTP 200).

**6. Differences from expectation.** None on licence and bucket. The credit must also carry the Maxar imagery line. Tiles are named by quadkey, not by latitude and longitude.

---

## 7. ESA WorldCover 10 m, 2021, v200

**1. Licence.** Creative Commons Attribution 4.0 International (CC BY 4.0). "The ESA WorldCover product is provided free of charge, without restriction of use. For the full license information see the Creative Commons Attribution 4.0 International License."

**2. URLs read.**
- https://esa-worldcover.org/en/data-access
- https://registry.opendata.aws/esa-worldcover-vito/
- Anonymous listing of the bucket for an Almaty tile.

**3. Obligations.** Credit as below; state the licence and that we modified the data. The page adds: "Publications, models and data products that make use of these datasets must include proper acknowledgement, including citing the datasets and the journal article".

**4. Credit text.** Quoted template: "© ESA WorldCover project [year] / Contains modified Copernicus Sentinel data ([year]) processed by ESA WorldCover consortium". For the 2021 map this becomes:
`© ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium`
Dataset citation: Zanaga, D., et al. (2022), ESA WorldCover 10 m 2021 v200, https://doi.org/10.5281/zenodo.7254221

**5. Access without an account.** Yes, still true.
- Bucket `esa-worldcover`, region eu-central-1: `aws s3 sync s3://esa-worldcover/v200/2021/map /local/path --no-sign-request`
- Tile pattern: `v200/2021/map/ESA_WorldCover_10m_2021_v200_N42E075_Map.tif` (this is the tile found for the Almaty area; 54 MB; present today).
- The WorldCover viewer and the Terrascope route need an account; the bucket and Zenodo do not.

**6. Differences from expectation.** None.

---

## 8. Copernicus Sentinel-2 data

**1. Licence.** "Legal notice on the use of Copernicus Sentinel Data and Service Information" (European Commission). Free, full and open access under EU law. Not a Creative Commons licence. The document is undated and refers to Regulation (EU) No 377/2014 and Delegated Regulation (EU) No 1159/2013.

**2. URLs read.**
- https://sentinels.copernicus.eu/documents/247904/690755/Sentinel_Data_Legal_Notice (PDF, read in full)
- https://registry.opendata.aws/sentinel-2-l2a-cogs/
- https://registry.opendata.aws/sentinel-2/

**3. Obligations.**
- Allowed: "(a) reproduction; (b) distribution; (c) communication to the public; (d) adaptation, modification and combination with other data and information; (e) any combination of points (a) to (d)." Commercial use is not excluded.
- No warranty; by using the data we renounce claims for damages against the EU and the data providers.
- When we distribute or show the data, we must tell recipients the source with the notice in point 4.

**4. Credit text.** Quoted from the legal notice.
- Unmodified: 'Copernicus Sentinel data [Year]'
- **Adapted or modified (our case): 'Contains modified Copernicus Sentinel data [Year]'**
- `[Year]` is the year the imagery was acquired. If several years are mixed, list them, for example `Contains modified Copernicus Sentinel data 2024, 2025` (the multi-year form is **proposed**; the notice itself shows a single year).

**5. Access without an account.** Yes.
- Cloud-optimised Level-2A scenes: bucket `e84-earth-search-sentinel-data`, region us-west-2: `aws s3 ls --no-sign-request s3://e84-earth-search-sentinel-data/`
- Search by area at `https://earth-search.aws.element84.com/v1` (collection `sentinel-2-l2a`). Checked today: 1,840 scenes match a small box over Almaty.
- The older buckets `sentinel-s2-l1c` and `sentinel-s2-l2a` are "Requester Pays", so they need an AWS account. The Copernicus Data Space portal also needs an account.

**6. Differences from expectation.** None. Added detail: the old AWS Sentinel-2 buckets are not account-free; the Element 84 bucket is.

---

## 9. Natural Earth

**1. Licence.** Public domain. "All versions of Natural Earth raster + vector map data found on this website are in the public domain." Current version shown on the download page: 5.1.1.

**2. URLs read.**
- https://www.naturalearthdata.com/about/terms-of-use/
- https://www.naturalearthdata.com/downloads/ and https://www.naturalearthdata.com/downloads/10m-cultural-vectors/

**3. Obligations.** None. "No permission is needed to use Natural Earth. Crediting the authors is unnecessary." The authors "are not responsible for any problems relating to accuracy, content, design, and how it is used." Commercial use is named as allowed.

**4. Credit text.** Optional. The page offers: "Made with Natural Earth." (short) and "Made with Natural Earth. Free vector and raster map data @ naturalearthdata.com." (long).

**5. Access without an account.** Yes, direct zip downloads from the site, no login. The download link printed on the page is oddly formed (`https://www.naturalearthdata.com/http//www.naturalearthdata.com/download/10m/cultural/ne_10m_admin_0_countries.zip`, 4.7 MB). The page says downloads are hosted by Amazon Web Services. The download itself was not tested today.

**6. Differences from expectation.** None.

---

## 10. Wikidata

**1. Licence.** Creative Commons CC0 (public domain dedication) for the structured data. "All structured data from the main, Property, Lexeme, and EntitySchema namespaces is available under the Creative Commons CC0 License; text in the other namespaces is available under the Creative Commons Attribution-ShareAlike License; additional terms may apply."

**2. URLs read.**
- https://www.wikidata.org/wiki/Wikidata:Copyright
- https://www.wikidata.org/wiki/Wikidata:Licensing
- https://www.wikidata.org/wiki/Wikidata:Database_download

**3. Obligations.** None for the structured data (items, properties, labels, coordinates). Do not copy text from help or project pages, which is CC BY-SA. Our own caution, not read from a page today: pictures that Wikidata items point to are separate files with their own licences, so do not assume CC0 for them.

**4. Credit text.** None given and none required. **Proposed** courtesy line: `Place names and facts from Wikidata (CC0).`

**5. Access without an account.** Yes. "Wikidata offers copies of the available content for anyone to download." JSON dumps are under `https://dumps.wikimedia.org/wikidatawiki/entities/`. For a single country the public query service or per-item requests are far smaller than the full dump; the query service was not read today.

**6. Differences from expectation.** None.

---

## 11. Poly Haven and ambientCG

### Poly Haven

**1. Licence.** CC0. "Our assets are all licensed as CC0, which is effectively Public Domain".

**2. URLs read.** https://polyhaven.com/license and https://polyhaven.com/our-api

**3. Obligations.** None for the assets. "You can use our assets for any purpose, including commercial work. You do not need to give credit or attribution when using them (although it is appreciated). You can redistribute them ... or even in a product you sell." Two limits that are not about the assets: (a) the website's own content (logos, example renders, text) is not CC0; (b) a product that calls the **live API** must make clear the assets come from Poly Haven. We bake files into the build, so (b) does not apply.

**4. Credit text.** None given. **Proposed** courtesy line: `Some textures, models and HDRIs from Poly Haven (polyhaven.com), CC0.`

**5. Access without an account.** Yes. Website downloads need no login; the public API `https://api.polyhaven.com` needs "no login or API key" and may be used for bulk download. The terms forbid web scraping of the site without permission, so use the API for bulk work.

### ambientCG

**1. Licence.** Creative Commons CC0 1.0 Universal. "All ambientCG assets are provided under the Creative Commons CC0 1.0 Universal License."

**2. URLs read.** https://docs.ambientcg.com/license/

**3. Obligations.** None. "You can copy, modify, distribute and perform the assets, even for commercial purposes, all without asking permission. You can include the raw files in your project, for example a video game."

**4. Credit text.** Optional. The page offers: "Created using <asset name> from ambientCG.com, licensed under the Creative Commons CC0 1.0 Universal License."

**5. Access without an account.** Yes, direct downloads; an API is documented at docs.ambientcg.com (API pages not read today).

**6. Differences from expectation (both).** None.

---

## Not allowed

These three must not go into the commercial build.

- **FABDEM** — **NOT READ.** The official dataset page (https://data.bris.ac.uk/data/dataset/s5hqmjcdj8yo2ibzi9b4ew3sn, also via its DOI 10.5523/bris.s5hqmjcdj8yo2ibzi9b4ew3sn) did not answer in three tries today. Fathom's product page (https://www.fathom.global/product/global-terrain-data-fabdem/) was read but states no licence terms. So the non-commercial status could not be confirmed from an official page today. Keep FABDEM excluded until the licence page has been read.
- **GlobalBuildingAtlas** — confirmed not usable commercially for the parts we would want. Read: https://github.com/zhu-xlab/GlobalBuildingAtlas (README) and https://huggingface.co/datasets/zhu-xlab/GBA.LoD1. The README says the dataset comes in three parts: "ODbL-licensed polygons (GBA.ODbLPolygon), CC BY-NC 4.0 polygons and LoD1 building models (GBA.Polygon and GBA.LoD1), and CC BY-NC 4.0 height maps (GBA.Height)". The heights and LoD1 models are non-commercial. Only the `GBA.ODbLPolygon` part is under ODbL; it holds footprints taken from OSM and Microsoft, which Overture already gives us.
- **"Sentinel-2 cloudless" by EOX** — confirmed not usable commercially without a paid licence. Read: https://cloudless.eox.at/documentation/license and https://cloudless.eox.at/license-legal (s2maps.eu now redirects to cloudless.eox.at). Non-commercial use is under CC BY-NC-SA 4.0; commercial use is allowed only "given that you obtained an EOX Commercial Attribution-RestrictedUse 1.2 License from EOX". The pages read today make no distinction by year.

---

## Differences from LOCATIONS_PLAN.md §5.1

Every place where what was read differs from the expectation.

1. **OpenStreetMap.** The bare credit "© OpenStreetMap contributors" is now described by OSMF as a historical form that is still acceptable; the rule is that the credit names OpenStreetMap *and* makes the ODbL clear. Offline, print the licence name and `https://www.openstreetmap.org/copyright`. There is a specific rule for computer games (splash screen, credits page or menu).
2. **OpenStreetMap, ODbL 4.6.** Even when only a produced work is shipped, if it was made from a modified OSM database we must offer that database or the method of making it. Any game data that can be read back as map data should be treated as an ODbL database.
3. **Overture buildings.** More credits than Overture and OSM: the theme also lists Microsoft (ODbL), Google Open Buildings (CC BY 4.0), Esri Community Maps (CC BY 4.0) and others. Credit the sources present in our area.
4. **Overture releases.** Kept only about 60 days in the public buckets (today: `2026-10-21.0` and `2026-11-18.0`). Archive the release we use.
5. **Copernicus DEM.** No difference on the main points. Extra duties: no implied endorsement; pass the obligations on. The AWS mirror still lacks some Armenia and Azerbaijan tiles; Kazakhstan is complete.
6. **NASADEM / SRTM.** The source says CC0, not "public domain" (same effect). Citation is strongly urged, not required. Download needs an Earthdata Login; no official account-free bucket.
7. **HMA 8 m DEM.** No licence name is stated on the page, only the duty to cite. Coverage box ends at 46 N. The Almaty test point is inside (tile-108).
8. **Meta + WRI canopy height.** The credit must include "Source imagery for CHM © 2016 Maxar". Tiles are named by quadkey.
9. **ESA WorldCover.** None.
10. **Sentinel-2.** None. The old AWS buckets are Requester Pays; use `e84-earth-search-sentinel-data`.
11. **Natural Earth.** None.
12. **Wikidata.** None.
13. **Poly Haven and ambientCG.** None.
14. **FABDEM.** Could not be confirmed today (NOT READ).
15. **GlobalBuildingAtlas.** One part (`GBA.ODbLPolygon`) is ODbL, not non-commercial. The heights and LoD1 models are CC BY-NC 4.0 as expected.
16. **EOX Sentinel-2 cloudless.** The pages read today apply the non-commercial terms to the product as a whole, with no "2018 and later" split. No page read today says an early year is free for commercial use, so treat every year as excluded.
