# Combat maneuver emblem measurements

## What was measured

Four user-supplied 1920 × 1200 WebP captures from 18 December 2026. The filenames end in 140448, 140510, 140702 and 140731. The first, second and fourth show action slots. The third shows Maneuver Training. These are lossy VP8 screen captures with antialiasing, UI scaling and chroma subsampling. There is no unique inverse from those pixels to the source texture.

| Quantity | Action bar | Maneuver Training list |
|---|---:|---:|
| Visible interior used for layout | 44 px | 54 px |
| Ring observations | 13 | 6 |
| Median outer diameter | 43.437 px | 51.843 px |
| Median band width, measured radially | 2.432 px | 3.976 px |
| Width, 10th to 90th percentile | 2.425–2.463 px | 3.969–4.009 px |
| Median centerline radius | 20.500 px | 23.929 px |
| Ring core | `#A25845` | `#9F573A` |
| Figure interior | `#A2523E` | `#A1553A` |
| Upper-right accent | `#5B476A` | `#594970` |
| Interior field | `#390B04` | `#DBBD91` |

The values above are estimates of displayed geometry and channel-wise medians of selected pixels. The medians for radius, width and outer diameter are computed separately. Repeated slots across frames are observations of the same artwork. The table does not imply that the source used two different reds.

## Construction

The action SVG uses a 44-unit square with a center at (22, 22), a 20.5-unit radius to the stroke center, and a 2.432-unit stroke. Its exact outer diameter is 43.432 units. At 64 px the width is 3.53745 px and the outer diameter is 63.17382 px. Scale the entire viewBox together. The open arc leaves 47° for the upper-right badge. This is a design choice within the observed range of openings. The exact ink values in the SVG use the corresponding action medians above. A gentle diagonal field runs from lower left to upper right through the following stops.

| Position | Color |
|---:|---|
| 0% | `#280700` |
| 26% | `#300803` |
| 50% | `#390B04` |
| 72% | `#410E06` |
| 100% | `#5E221A` |

The parchment SVG uses the training medians and a transparent field. The existing [Rapid Reload template](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/8980e524c0badf8ca3eb21570f5240338de64555/tools/icon-art/Export-IconPilot.ps1#L49-L63) uses `#A6533F` and a complete 3 px stroke centered at radius 26 on a 64 px canvas. That is a related project convention. The action bar here has a larger, open ring and a secondary purple mark.

## Method and checks

`ring-fits.csv` gives zero-based pixel centers and fitted dimensions per observation. For the action bar, exclude the bright hover and selection treatments from the fit. The control sample includes other unhighlighted emblems that share the ring. Exclude the outside gold bevel, the upper-right badge, key label and interfering Roman numerals from the relevant arcs. On each remaining annulus fit a circle with a finite stroke, a locally sloping background and Gaussian-softened edges to decoded luma. Use robust least squares. The fitted stroke measures the distance between the two half-coverage edges, not the total number of colored pixels touched.

For the action bar, use channel medians from 903 core ring samples within the central portion of the band, 2,028 red interior samples, 7,687 dark field samples and 132 violet accent samples. Pixel selection excludes blended edges where practical. WebP loss is most visible in the small violet badges. The action mark and gradient are original vector shapes based on those measurements. A 64 px candidate reduced to 44 px refitted to a radius of 20.505 px and width of 2.399 px. The small difference is consistent with resampling. This is an offline preview. The final engine render remains unmeasured.
