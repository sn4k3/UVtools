# Changelog

## /01/2027 - v7.2.6

- **Issue detection**
  - (Fix) Shallow gaps in rafts, closed by the build plate, were reported as suction cups. Suction cups on the build
    plate up to 1 mm tall are now ignored, change or disable (0) the limit in the suction cup settings (#1184)
  - (Fix) Repeated scans of the same file now report the same resin traps, and connected branches of resin traps and suction cups are grouped together.
  - (Fix) Measure touching pixels from the image edges and count each pixel once when margins overlap
  - (Fix) Report every layer above the printer's height limit, even when the last layer is within the limit
  - (Fix) Correct the area of nested contours and issues with multiple regions on a single layer
  - (Fix) Cancel paused scans promptly and release native image buffers when detection ends
  - (Improvement) Group resin traps and suction cups faster, with fewer allocations on prints with many cavities
- (Fix) Fix swapped display size of the Prusa SL1S SPEED preset by @Nezhinskiy (#1185)
- (Fix) Prevent a crash when grid rows change while the pointer is over the grid (#1183)
- (Fix) Keep horizontal row grid lines visible after scrolling back to the left


## 30/12/2026 - v7.2.5

- **Machine presets:** (#1181)
  - (Fix) Elegoo Mars 4 DLP: Resolution was 4098 x 2560 instead of 2560 x 1440, and the display size is now
    133.12 x 74.88 mm instead of 132.8 x 74.7 mm, for an exact 52 µm pixel size
  - (Fix) Anycubic Photon Mono X2: Height was 260 mm instead of 200 mm
  - (Fix) UniFormation GKtwo: Height was 200 mm instead of 245 mm, and the display mirror was vertical instead of
    horizontal
- **PCB exposure:**
  - (Fix) Gerber tracks and arcs using a rectangle aperture were not drawn (#1182)
- (Add) Menu -> Help -> Donate: Ko-fi
- (Fix) Security: Loading operation settings (.uvtop) or a profile that points to a script ran that script without asking. A confirmation with the full script path is now shown once per session, and the path is no longer accessed while loading the settings (GHSA-hj47-f63q-f76v)
- (Fix) Security: Loading operation settings (.uvtop) with network paths, e.g. the Lithophane image, connected to the
  remote computer without asking. A confirmation with the paths is now shown before loading (GHSA-hj47-f63q-f76v)
- (Fix) Security: Import layers: Double-clicking a listed file only opens images and known printer files, other files
  that came from the loaded settings could be programs (GHSA-hj47-f63q-f76v)
- (Fix) Pixel editor and issues: Clear the grid selection before clearing or replacing its items, reducing the risk of a crash when applying edits (#1173, #1183)

## 24/12/2026 - v7.2.4

- (Fix) Windows installer: Upgrading from v4 or older removed `System.IO.Compression.Native.dll`, crashing when opening files or closing the program. Downgrades could also lose files (#1177, #1179)
- **PCB exposure:**
  - (Fix) Gerber pads flashed by a D03 without coordinates, as Altium, Protel and Zuken write them, and full circle arcs without an end point were not drawn (#1178)
  - (Fix) Auto-center ignored the bulge of Gerber arcs, a full circle counted as a single point, and included pen-up moves inside regions (#1178)
  - (Fix) Gerber files with a percent sign inside a G04 comment, as Eagle 9 writes the X2 attributes, were not drawn (#1180)

## 20/12/2026 - v7.2.3

- (Fix) Anycubic zip formats (PWSZ, PP1M, ...): Print settings were only written to the user resin profile, leaving the factory profile read by Photon Workshop and the printer at its defaults, e.g. a 0.05 mm layer height that capped tall prints at the 300 mm machine height (#1176)

## 20/12/2026 - v7.2.2

- **Settings:**
  - (Add) Animations: Normal, Lite or Minimal control animations (menus, popups, dialogs, toggles, tabs), defaults to
    Lite (#1175)
  - (Add) Compactness: Super compact, Compact, Normal or Big spacing and sizing of the controls (#1175)
- **CLI:**
  - (Fix) `UVtools --cmd` waits for the command, shares the console output, returns its exit code and keeps arguments
    with spaces intact (#1175)
  - (Improvement) `convert` accepts the target extension with a leading dot, e.g. `.ctb` (#1175)
- (Upgrade) AvaloniaUI from 12.2.0 to 12.2.1

## 11/12/2026 - v7.2.1

- (Fix) Pixel editor preview updates now wait for the grid to finish processing selection changes, reducing the risk of a crash when applying edits (#1173)
- (Fix) Edit print parameters preserves layer Z positions when changing wait times (#1172)
- (Fix) Dynamic Layer Height includes the maximum height in its exposure table and applies the configured exposure
  to stacked layers
- (Fix) Layer Re-Height restores valid split and merge presets for layer heights such as 0.05 mm
- (Fix) Exposure Finder uses the selected exposure settings when patterning a model
- (Fix) The wait-before-cure suggestion includes the cutoff layer in the bottom group and starts transitions on
  the next layer
- (Fix) The layer height suggestion accepts heights at the recommended minimum and maximum
- (Fix) Infill preserves the floor and ceiling at exact layer boundaries
- (Fix) Calibration and Lithophane use the inherited layer height at its configured precision, preserving model
  heights, layer counts, and micron labels
- (Fix) Timelapse preserves the requested layer interval and raises at the right layers
- (Fix) Bottom-layer count and wait-time suggestions handle exact limits
- (Fix) Adjust layer height allows moving a layer exactly to Z = 0
- (Fix) Millimetre-to-pixel conversion preserves dimensions that land exactly on a pixel
- (Fix) CTB exposure times and transition exposure steps retain their hundredth-second midpoint rounding
- (Upgrade) .NET from 11.0.0 to 11.0.1

## 29/11/2026 - v7.2.0

- **3D preview: Object tool (#1110)**
  - (Add) Object tool: click an object on the 3D model to select its connected group of slice pixels, then move,
    duplicate or delete it on every layer, with undo and redo. The toolbar shows the selection size and accepts an
    exact X/Y offset in mm
  - (Add) Drag and drop the selected object to move it, with a translucent shadow at the drop position. The object
    stays on the build plate and moves by whole pixels, Shift locks the movement to one axis and Esc cancels
  - (Add) "Copy on drag" drops a copy and keeps the original, Ctrl (Cmd on macOS) inverts it for one drag and the
    shadow turns green when the drop duplicates
- **Memory RAM: (#1165)**
  - (Improvement) Layer clones share the compressed image instead of copying it, so opening a file, the undo snapshot
    taken before each operation, undo/redo and file conversions no longer duplicate every layer in memory
  - (Add) Disk cache: layers of the undo history that are no longer used by the file, and idle layers when the memory
    is low, are moved to a disk cache and read back on demand. Settings: enable, folder (on Linux defaults to
    `~/.cache/UVtools` as `/tmp` is often in RAM), maximum size, and whether the undo history moves after each
    operation. The cache is deleted on exit, and leftovers from a crash on the next start
  - (Add) Adaptive memory management: the number of parallel tasks is limited to what fits in the available memory,
    and when it runs low caches are trimmed, the large object heap is compacted and the work is throttled to one task at
    a time. Operations keep running slower instead of freezing the system. Also active on the command line
  - (Add) "Available RAM" hit action "Adaptive", the new default, never pauses or cancels the operation. The pause and
    cancel actions now only run when the adaptive management fails to relieve the pressure for 15 seconds, and a
    limit of 0 means an automatic reserve (8% of the memory RAM, from 1 to 3GB)
  - (Add) Maximum undo history (default 50 operations), the oldest operations are merged and the original layers are
    always kept
  - (Improvement) Layer contours are no longer cloned into the undo history, they are recalculated on demand
  - (Improvement) The layer cache used by mesh export is sized to the available memory instead of 5 layers per thread
  - (Improvement) Zip based formats with duplicated layers write each layer as soon as it is encoded, instead of
    holding the encoded images of every layer until the end
  - (Improvement) "Free unused RAM" also moves the unused undo history to the disk cache
  - (Improvement) Closing a file releases its space in the disk cache right away
  - (Improvement) The number of parallel tasks is also limited to the available memory while a file is opened and in the
    work outside the operations, such as the issues detection and the previews, not only in the operations
  - (Fix) Replacing the image of a layer no longer holds the layer lock while it compresses the image and while the
    property changed events are raised, a listener reading another layer could deadlock. The image is not moved to the
    disk cache while it is being read or replaced
- (Add) Peel curve HUD (2D and 3D preview): mechanical layer analysis modes to plot the area change in percent, the
  centroid drift in mm and a combined risk score of each layer relative to the layer below. The risk score is relative
  to the loaded file, it shows which layers are unusual and does not predict print failure (#1164)
- (Add) Flashforge SVGX: When the file does not contain the resolution and display size (FlashDLPrint, VoxelPrint),
  a dialog asks for the printer from the machine presets, searchable by name or resolution, and opens the file with its
  values instead of failing. When the file has no machine name, the chosen name is set on the file (#1168)
- (Add) The 3D Model Estimates HUD shows estimated resin used through the selected layer and resin remaining
  in mL and grams (#1167)
- (Add) Layer compression codec: TIFF (lossless, Adobe Deflate). It compresses layers less than PNG and is slower to
  decompress, it is only an alternative for testing and comparison
- (Fix) PCB exposure: Gerber tracks, arcs and aperture macro vector lines now keep their physical width on printers
  with non-square pixels, preserving gaps between tracks. Macro vector lines now have square ends (#1166)
- (Change) Default layer compression codec from Deflate@Optimal to Zstd@Fastest
- (Upgrade) AvaloniaUI from 12.1.4 to 12.2.0
- (Upgrade) .NET from 10.0.13 to 11.0.0
  - (Breaking) x86/x64 processors must now support x86-64-v2 (SSE4.2 and POPCNT, CPUs from about 2009 onwards), older
    processors fail to start UVtools with "The current CPU is missing one or more of the baseline instruction sets"
  - (Change) Files inside ZIP based formats are now checked against their CRC32, a corrupted or truncated file fails
    to open instead of loading damaged data
- (Upgrade) EmguCV from 5.0.0 to 5.1.0 (OpenCV 5.1)
- (Upgrade) Replace Avalonia DataGrid with ProDataGrid 12.2.0, themed to match SukiUI
- (Upgrade) SukiUI with fluent animations and improved performance 🐟

## 25/10/2026 - v7.1.2

- (Improvement) Linux: Present better error messages when libcvextern fails to load, and add a check for missing
  dependencies
- (Fix) Linux: libcvextern no longer requires the system libtiff.so.5 and libsqlite3, fixing startup on Debian 13 and
  Ubuntu 24.04+ (#1161)
- (Fix) macOS: The missing dependencies window never listed the libcvextern dependencies
- (Fix) Repair layers: Attach islands could hang forever on files with cloned layers, such as from timelapse, clone
  layers, double exposure, lithophane, stir resin and the calibration tests, as the clones shared the same lock
- (Fix) Issues: Resin traps, suction cups and print height issues on a single layer had their area calculated as a
  volume, multiplied by the layer height in pixels
- (Fix) Issues: Ignoring an island also ignored the islands with the same pixels on other layers

## 25/10/2026 - v7.1.1

- **PCB exposure:**
  - (Fix) Gerber X2 attributes (%TO, %TA, %TD) and other unsupported extended commands were parsed as
    coordinates and D codes, a net or component name like TX0, Y1 or D12 drew phantom copper or changed the aperture,
    dropping the next pads and tracks (#1159).
  - (Fix) Gerber arcs exact to the file resolution were rejected, mostly small arcs in inch files with few
    decimals (Eagle 2.4), and the next track then started from the arc start. An arc that can't be resolved is now drawn
    as a straight segment and still moves to its end point.
  - (Fix) Gerber aperture macro primitives were rotated clockwise instead of counterclockwise, and the
    center line rotation was rounded to whole degrees.
  - (Fix) defining a Gerber aperture also selected it, the following tracks and pads used the new
    aperture instead of the selected one.
  - (Fix) Gerber aperture macros flashed with clear polarity (%LPC) added copper instead of clearing it.
  - (Fix) Gerber aperture holes and macro parts with the exposure off erased the copper under them, and
    a clear flash with a hole added copper in the hole. They now show what is under them.
  - (Fix) Gerber rectangle pads were one pixel larger on each axis, and with "Size scale" they grew to the
    right and down only instead of staying centered.
  - (Fix) Gerber coordinates with a + sign were ignored, and only the first command of an extended block
    with several (%FSLAX24Y24*MOIN*%) was read, so such inch files were read as millimeters.
  - (Improvement) unsupported Gerber commands that change the image (step and repeat, block apertures,
    aperture mirroring, rotation and scaling) are recorded in `GerberFormat.UnsupportedCommands`.
- (Add) 3D preview: zoom level on the toolbar, relative to the whole model fitting the view (1x), click to fit the
  model to the view.
- (Add) 3D preview: "Auto zoom & center issues" setting (on by default), independent of the layer preview one. When
  off, selecting an issue centers the camera on it keeping the zoom. Hold [ALT] while selecting the issue to invert
  the behavior. (#1158)
- (Add) Issues: "Group each island with the floating parts resting on it" setting (off by default). The pixels of an
  island no longer support the layer above, everything that rests only on an island is floating too and is shown with it
  as a single island issue, from its lowest layer, the one to support, up to where it joins the supported model.
  Islands that join each other are merged in the same issue, and removing the issue removes the whole floating part.
  The repair tool still works on each island alone. Also available in the command line as `print-issues
  --group-islands` (#1047).
- (Fix) About window was showing available ram instead of used ram.
- (Fix) Typos in OSLA documentation by @hamidzr (#1160)
- (Upgrade) .NET from 10.0.12 to 10.0.13

## 16/10/2026 - v7.1.0

- (Change) Use NuGet mini runtimes for Windows, macOS, Ubuntu 24.04 x64 and Debian 13 (Trixie) ARM64, with custom
  cvextern overrides from build/platforms when available.
- (Fix) Anycubic PWSZ: saved files could be rejected by Photon Workshop because optional resin names
  were added to legacy user resins; omit absent names and preserve existing values (#1155).
- (Fix) Convert: thumbnails are now matched to the target format by size instead of by order, formats that list
  the largest thumbnail first (CTB, Chitubox ZIP, PHZ, ...) swapped the small and large previews when converted to
  formats that list the smallest first (GR1, GOO, CXDLP, ...), shrinking the large one and upscaling the small one
  (#1121).
- (Fix) Anycubic ZIP formats (PWSZ and PW0 layers): opening high resolution files could fail with "Failed to allocate"
  because every decoded layer image was kept in memory until the garbage collector freed it.
- (Fix) Image formats: saving leaked one layer image per save.
- (Fix) LGS: saving a file without a thumbnail leaked the generated preview image.
- (Improvement) Layer preview: rotate and mirror are now applied when drawing instead of rotating and flipping the full
  resolution layer image on every change, which is faster on high resolutions. Rotating keeps the zoom and the view
  centered on the same spot of the layer instead of zooming to fit, it still zooms to fit when the whole layer was in
  view.
- (Add) Layer preview: "Real aspect ratio" toggle on the toolbar, and its "Real aspect ratio on load" setting, to show
  the layer with the physical proportions of the printer pixels, printers with non-square LCD pixels, for example the
  Halot Mage S, looked stretched. It is enabled by default and view only, the layer image is never resized (#918).
- (Improvement) Layer preview: the crosshairs, the print volume, layer and contour bounds, the enclosing circles, the
  centroids and the triangles count are now drawn as vectors over the layer image instead of into it, they are crisp at
  any zoom, their text stays upright when the preview is rotated, and toggling them or zooming across the crosshair fade
  level no longer renders the layer image again. Their thickness and diameter settings are now in screen pixels, scaled
  to half of the value (at least 1) which is the same as before at 50% zoom.
- (Improvement) Layer preview: the layer bitmap is reused while the layer resolution doesn't change instead of
  allocating a new one for every layer, which is faster and reduces the memory churn on high resolution layers.
- (Improvement) Layer preview: layers with nothing to color (no issues, difference, outlines, masks or pixel editor
  operations on the layer) are displayed as the 8-bit image they are, instead of being expanded to a 32-bit image
  and bitmap. On a 13312x5120 layer it needs 142 MB instead of 598 MB, and changing the layer takes about 8 ms instead
  of 29 ms. Layers with colored pixels still use the 32-bit image, and the pixel editor always does.
- (Add) Layer preview: "Layer image sampling" setting (Auto, Nearest, Smooth), Auto is the default. Zoomed out, the
  layer is now drawn averaged instead of skipping pixels, which removed the aliasing and the shimmering of high
  resolution layers when panning or scrolling the layers. It is still sharp pixels when zoomed in. Choose Nearest to
  get the previous look.
- (Add) Layer preview: the layer difference (difference, similarity and onion skin) is drawn by the GPU ("GPU
  rendering" in the Difference menu, and a setting, on by default). The previous and next layers are drawn over the
  layer as tinted layers by the layer image box, which keeps the layer as the 8-bit image it is, instead of the CPU
  mixing the layers into a 32-bit image. The difference is the same as the CPU version; in the similarity the
  anti-aliased pixels of the other layers blend with the layer instead of replacing it; in the onion skin the ghosts
  have the same colors and priority, but the current layer is always white: there is no yellow for pixels without a
  layer below and no magenta for cavities. The exact CPU version is used whenever the layer has something else to
  color, like issues, or when the setting is off.
- (Add) Layer preview: onion skin with 7 layers (-3 to +3) [6 ghosts], the layer +3 is drawn in dark blue.
- (Add) Layer preview: compare mode ("Compare" on the toolbar), the current layer is shown on the left of a split line
  that is dragged with the mouse, and on its right the layer below or above, 10 layers below or above, or the same
  layer before the last operation, from the undo history, to see what the operation changed.
- (Add) Layer preview: rulers (toolbar toggle and setting, off by default) and a scale bar (toolbar toggle and setting,
  on by default) in millimeters, from the display size and the resolution of the file. The rulers are drawn over the
  layer along the top and left edges, with round steps that adapt to the zoom, upright labels and a mark that follows
  the pointer. They show the position of the layer pixels along the axes of the screen from the top-left pixel of the
  layer, also when the preview is rotated or flipped.
- (Add) Layer preview: minimap (toolbar toggle and setting, on by default) in the bottom right corner, a thumbnail of
  the whole layer with the visible part marked, shown only while the layer is zoomed in. Click or drag on it to move
  the view. Its size and corner, and the corner of the scale bar, are set in the settings.
- (Change) Layer preview: the cross-section and peel curve HUD moved to the top right corner, so it doesn't cover the
  minimap and the scale bar, and its shortcut is now [P] because [A] also pans the layer to the left.
- (Fix) Cross-section and peel curve HUD: in the layer preview it showed "No slice area data available" until the 3D
  preview was opened, the layer areas are now calculated when the HUD is shown and again when the layers change.
- (Fix) Cross-section and peel curve HUD: files without lift speeds and heights per layer now use the global bottom
  and normal values for the peel force, instead of empty layer values. The lift values are refreshed when the lift
  settings or the layers change.
- (Fix) Layer preview: the triangulate outline drew triangles over the empty areas of concave shapes and holes,
  now only the triangles inside the lit pixels are drawn and counted. The triangle count is shown in a fixed label at
  the top of the layer preview instead of on the layer image, so it is visible at any zoom, rotation and flip.
- (Improvement) Layer preview: [Q] and [E] change the layer when the key is pressed instead of released, and repeat
  while the key is held, like the arrow keys.
- (Add) Layer preview: pinch to zoom around the fingers with a two finger pan, and the magnify gesture of touchpads (
  "Touch and touchpad gestures" setting, on by default). The mouse is not affected.
- **AdvancedImageBox**
  - (Add) `PixelAspectRatio` property to show images with non-square pixels, the image is stretched vertically when
    drawing without being resampled, with the `ZoomFactorX` and `ZoomFactorY` properties that are the zoom factor of
    each axis. The `ZoomFactor` is the same as `ZoomFactorX` (#918).
  - (Add) `ImageRotation`, `FlipHorizontal` and `FlipVertical` properties to display the image rotated in steps of 90
    degrees and mirrored, without modifying or processing it. The image is flipped first and then rotated. The
    coordinates of the control (`PointToImage`, `GetOffsetPoint`, `CenterAt`, `ZoomToRegion`, `SelectionRegion`, ...)
    stay in pixels of the source image, `PixelAspectRatio` describes the source pixels, and the `TrackerImage` is
    transformed like the image. `GetSelectedBitmap(true)` returns the selection as it is displayed.
  - (Add) `Overlays` collection to draw vector items over the image: `ImageBoxLineOverlay`, `ImageBoxRectangleOverlay`,
    `ImageBoxEllipseOverlay`, `ImageBoxPolylineOverlay` (polygon when closed), `ImageBoxMarkerOverlay` and
    `ImageBoxTextOverlay`. The geometry is in pixels of the source image and follows the zoom, the scroll, the rotation,
    the flips and the `PixelAspectRatio` exactly like the image, while the stroke thickness, the marker size and the
    font size are in screen pixels and stay the same at any zoom, and the text is always upright. They have a stroke, an
    optional fill, `Opacity` and `IsVisible`, changing them redraws the control, `ReplaceAll()` and `AddRange()` redraw
    once, the items outside of the viewport are skipped, and `ShowOverlays` hides them all.
  - (Add) `InvalidateImage()` method to redraw the control after the pixels of the same `Image` bitmap were modified in
    place, which raises no change, without touching the zoom, the scroll position or the centering.
  - (Add) `BitmapSamplingMode` property (`Nearest` by default, `Auto` and `Smooth`) to draw a zoomed out image averaged
    instead of aliased. A `WriteableBitmap` is reduced by powers of two once for each content, about 15 ms for
    13312x5120 BGRA, and the reduction is drawn, so panning and zooming cost the same as nearest sampling, while
    Avalonia's high quality interpolation takes about 50 ms for every frame. Call `InvalidateImage()` after changing
    the pixels.
  - (Add) `GrayscaleImage` property and `GrayscaleImage` class to display an 8-bit image without expanding it to 32-bit
    (a quarter of the memory and of the copy), with an optional 256 entry color map (`SetColorMap`) applied when
    drawing. All the features work with it, `GetSelectedBitmap()` returns the colored selection. It is drawn with
    Skia, falling back to a 32-bit copy for other render backends. Needs the Avalonia.Skia package to be drawn with
    Skia, it is referenced by the control only to build, so it is not a new dependency of the NuGet package.
  - (Add) `CompositeLayers` collection to draw more images over or under the main one with the same transform and the
    same sampling, with their own cached reductions when zoomed out: `ImageBoxCompositeLayer` with a `GrayscaleImage` or
    a `Bitmap`, `Tint`, `Opacity`, `Placement` (`Above` or `Below`), `Blend` (`Normal`, `Plus`, `Screen`, `Multiply`,
    `Lighten`, `Darken`) and `Alpha` (`Luminance` uses the pixel values as alpha with the tint as color, which is what
    an onion skin needs). A grayscale layer is tinted by Skia without leaving 8-bit, a bitmap supports the opacity and
    the blend modes only. Nothing changes without layers.
  - (Add) `CompareSplitPosition` property (`null` by default) to draw a vertical split over the image where the
    composite layers with a `CompareSide` of `Left` or `Right` are drawn on their side of it, which the user drags with
    the mouse or a finger.
  - (Add) `ShowRulers` and `ShowScaleBar` properties (off by default) to draw rulers and a scale bar in physical units,
    with the `PixelWidth`, `PixelHeight` (the size of one pixel of the source image, 0 shows pixels) and `UnitName`
    ("mm") properties, `RulerSize`, `RulerBackground`, `RulerForeground` and `ScaleBarCorner`. The rulers are drawn over
    the viewport, they don't change the viewport nor any coordinate, and they show the coordinates of the source image
    along the axes of the screen, from its top-left pixel, whatever the rotation and the flips. `PixelAspectRatio` is
    independent of the pixel size.
  - (Add) `ShowMinimap` property (off by default) to draw a thumbnail of the whole image with the visible part marked
    in a corner of the viewport while the image is zoomed in, with the `MinimapCorner`, `MinimapSize`, `MinimapOpacity`
    and `MinimapViewportColor` properties. Clicking or dragging on it centers the view, without starting a pan or a
    selection and without reaching the pointer events of the control.
  - (Add) `MinimapBounds` and `ScaleBarBounds` properties with the bounds of the minimap and of the scale bar in the
    control, empty when they are not shown, to place other elements over the control without covering them.
  - (Add) `EnableTouchGestures` property (on by default) to zoom with the pinch gesture around the fingers, panning with
    them, and with the magnify gesture of touchpads, respecting the zoom limits. The mouse is not affected.
- (Upgrade) EmguCV to 5.0.0
- (Upgrade) AvaloniaUI from 12.1.3 to 12.1.4

## 09/10/2026 - v7.0.3

- **File formats:**
  - (Add) CXDLPv4: Support for the Creality HALOT-X1 (#1016), its layers use a different codec of 3 bit gray pixel
    pairs per row, which is detected when opening the file and used when the machine is a HALOT-X1 or the resolution
    is 15120x6230. Files of the other printers keep using the classic codec
  - (Fix) CXDLPv4: Anti-aliasing reported as 0 when the file header has a level of 0
  - (Add) VLR: Vlare file format of the Peopoly Phenom Forge (#513), it shares the OSF structure with a bigger header
    and a different layer codec
  - (Fix) PWSZ (Anycubic zip formats): overlapping or touching contours were filled as holes, for example supports
    inside the model, causing false islands and overhangs, the layers are now filled with the non-zero winding rule
    (#970)
  - (Fix) CXDLP: Print parameters were truncated instead of rounded to the integers the format stores, lift and
    retract speeds below 60 mm/min became 0 (#1116)
  - (Improvement) Edit print parameters: the values are limited to what the file format can store, for example the CXDLP
    speeds step in 60 mm/min and its integer fields have no decimals, and the confirmation shows the value that will be
    stored (#1116)
- (Add) PrusaSlicer printer: Creality Halot X1
- (Fix) Layer tracker: the issues were drawn at wrong positions after maximize or restore the window
- (Fix) AdvancedImageBox: The pixel grid image border and the selection were drawn over the scroll bars area when the
  image was clipped by the viewport, they are now clipped to the viewport (#959)

## 06/10/2026 - v7.0.2

- **File formats:**
  - (Improvement) Encoding is up to 10x faster for GR1 and MDLP, 2x for PWS, and 25-35% faster for cbddlp, N4/N7, and
    Photon S; decoding PWS, cbddlp, FDG, and PHZ is 25-45% faster. Runs are found with vectorized searches, and the
    duplicated CTB, anti-aliasing plane, and column line codecs are now shared
  - (Improvement) CTB, PHZ, and FDG layer encryption is processed 4 bytes at a time, and the CTB encrypted encoder
    writes layers in batches instead of keeping all of them in memory
  - (Improvement) Thumbnail encoding and decoding no longer compares strings or queries the channel count per pixel
  - (Improvement) QDT and SVGX decoding parse without allocating a string per token, SVGX decoding no longer searches
    the layer group linearly, and its encoding no longer creates a native wrapper per contour point
  - (Improvement) Truncated CTB RLE data now fails with a corrupted data error instead of an index out of range
  - (Fix) Anet: the last pixel of the layer was lost when it differed from the previous one, making the file unreadable
  - (Fix) OSF: encoding failed when the layer content touched the last row of the image, `Layer.LastPixelIndex` pointed
    one row below the last pixel
  - (Fix) cbddlp: layers with anti-aliasing 1 turned every gray pixel black, and identical layers did not copy the page
    number
  - (Fix) OSLA: the preview table padding used the layer table size
  - (Fix) Encoding layers to a zip with the cache enabled skipped the duplicated layers
  - (Fix) The hash helpers shared non-thread safe instances, and the AES padding bytes were not zeroed
  - (Fix) ZCode: wrong exception arguments for a too long G-code line; QDT: swapped resolution names on header errors
- (Fix) Crash `Cannot access a disposed object` on `Image.MeasureOverride` (#1150): the thumbnail and tool preview
  bitmaps are now disposed after the UI applied the new image, and the PCB exposure preview no longer leaks the previous
  bitmap
- **Windows and controls:**
  - (Improvement) 3D layer preview: model volume, weight, cost and base contact are cached instead of recomputed from
    the whole mesh on every plate change, clicking where the model is not hit skips the full mesh picking, and the
    orientation cube, peel curve and measure overlay no longer allocate geometries, pens and brushes on every frame
  - (Improvement) PCB exposure and Lithophane previews are rendered off the UI thread, outdated renders are discarded
  - (Improvement) Moving files and layers in the PCB exposure and Phased exposure tools no longer rebuilds the list
  - (Improvement) Tool windows scripting inputs share one numeric input implementation, and icon only buttons have
    tooltips
  - (Fix) Scripting: the save file dialog input was ignored when a file was picked, and the open file text was joined
    wrong
  - (Fix) 3D layer preview: wrong center of mass vertex on the wireframe
  - (Fix) Message window: custom button tags were lost
  - (Fix) Settings: parallelism and decimal values were parsed with the current culture instead of the invariant one
  - (Fix) Tool window: the layer count text, and Enter triggering the first button by default
  - (Fix) Layer import: unreadable images crashed the preview, and the filter index was not validated
  - (Fix) Pixel editor profiles: selection with no profile and out of range indexes
  - (Fix) Suggestion settings: stale content kept when no suggestion was active
  - (Fix) Benchmark: a zero duration produced a division by zero
- (Fix) Error when executing UVtooldCmd run with a script (#1138)
- (Fix) `LayerCache` disposed the wrong `SkiaSurface` when the layer was changed, and did not release the framebuffer
- (Fix) Zstd: the fastest compression level was not really the fastest
- (Improvement) Update `NativeCompressions` and use it LZ4 codec
- (Update) Benchmark 13900K reference values
- (Drop) `K4os.Compression.LZ4` library

## 02/10/2026 - v7.0.1

- (Improvement) Add a Windows renderer preference in 3D preview settings to prefer native OpenGL (WGL) after restarting
  UVtools; ANGLE stays the default, with WGL tried before software rendering (#1152, #1153)
- (Add) Pixel Arithmetic options to apply changes only to model top surfaces, with an optional margin from walls (#1151)
- (Improvement) Pixel editor: applying supports and drain holes is much faster, all of them are now drawn in a single
  pass that decodes and encodes each layer only once, in parallel
- (Fix) Pixel editor: multiple supports or drain holes on the same layer no longer share the drawn layers counter, which
  made their radius grow faster than intended
- (Improvement) Issues detection is up to 5x faster for islands/overhangs and about 2x faster for resin traps:
  - Layers are decoded only for the area needed instead of the whole resolution
  - Islands use a run-length component labeling, and layers whose pixels are all supported skip it
  - Overhangs only erode and trace the area that differs from the previous layer
  - Resin traps air map is updated in a single multi-threaded SIMD pass, with layers decoded ahead while processing
  - Touching bounds only decodes the layer when it is actually close to a border
- (Fix) Issues detection: partially supported islands were always discarded when the overhang check was not computed for
  the layer (overhang detection disabled or layer outside its white list), after the enhanced detection
- (Fix) Issues detection: touching bounds skipped the first rows of the layer content beside the left/right borders
- (Fix) Issues detection: native contour vectors were not released when the detection was cancelled
- (Improvement) Repair layers: gap closing and noise removal only process the area around the layer content, empty
  layers
  are skipped, and layers that the repair did not change are no longer rewritten
- **3D layer preview:**
  - (Improvement) Building the model is up to 5x faster (detailed quality on a 4K file went from 9.3s to 1.7s), the
    faces are found with vectorized row by row passes and only the area of the model is decoded from each layer
  - (Improvement) Building the issues overlay is up to 10x faster, the layers are rasterized in parallel
  - (Improvement) Moving the clip slider decodes less per layer to rebuild the cut cross-section
  - (Improvement) Exporting the mesh to STL/OBJ no longer freezes the window
  - (Fix) Export clipped mesh to OBJ exported the whole mesh, and the clipped STL lost the walls crossing the clip and
    was left open on the cut; it now meshes only the shown layers, closed, and respects the cutaway
  - (Fix) Model volume, weight and resin cost were overestimated on a coarse detail, they now come from the layer pixels
  - (Fix) Base contact area was overestimated on a coarse detail, and a floating model was reported as touching the
    plate
  - (Fix) Clicking the model while clipped could pick the hidden part of a tall wall instead of the visible surface
  - (Fix) Parts of the model were cut or showed stripes depending on the camera angle: the framebuffer provided by
    Avalonia only has a 16 bit depth buffer, too coarse for faces a fraction of a millimeter apart. The scene is now
    drawn into a 24 bit depth framebuffer and copied to the control
  - (Fix) The camera near/far planes are now fitted to the model bounds from the camera point of view, they were
    estimated from a bounding sphere around the orbit target, which clipped the model or made its faces fight each other
    (cuts and stripes) when the camera was panned, focused on an issue, zoomed in, or the model was rebuilt
  - (Fix) Snapshot bitmaps were never released
- **Operations:**
  - (Improvement) Most tools skip empty layers and no longer clone every layer when there is no mask to apply
  - (Improvement) Morph, Box/Median blur, Solidify, and Pixel dimming only process the area around the layer content,
    Solidify and Repair layers also rewrite only the layers they changed
  - (Improvement) Infill: gyroid pattern is computed from per-axis tables instead of per pixel, the neighbor layers used
    to find the floor and ceil are only decoded where needed, and the search stops once nothing is left to infill
  - (Improvement) Raft relief traces the raft layers in parallel, Heat map and Skeleton exports accumulate in parallel,
    Mesh export skips the empty pixels faster, HTML export traces only the layer area, Remove layers and Pattern are
    faster, Change resolution only decodes the model area
  - (Improvement) Calibration tolerance shares the identical layers instead of allocating one per layer, which used to
    take gigabytes of memory on every parameter change of the preview
  - (Improvement) Pixel arithmetic skips empty layers and only clones the layer when it has to restore pixels
  - (Improvement) Layer import skips merging empty images, and fails with a clear message on unreadable images
  - (Improvement) Progress notifications from parallel operations are throttled, to not flood the UI
  - (Fix) Blur: stack blur gave random pixels when layers were blurred in parallel (the OpenCV implementation is not
    thread safe) and misbehaved when using a ROI; pyramid blur had no effect at all
  - (Fix) Infill: using a mask without a ROI always failed, and the mask is now the area where the infill happens
  - (Fix) Layer arithmetic and Heat map export failed or used a wrong mask when a ROI and a mask were used together
  - (Fix) Operations mask application when the layer, ROI, and mask have different sizes
  - (Fix) Redraw model: checked the wrong layer to skip empty ones, never released the redraw file, and did not complete
    the progress
  - (Fix) Raft relief: tabs on the left and right sides were limited by the layer width instead of the height
  - (Fix) Layer import, Lithophane, and Edit parameters did not complete the progress when layers were skipped
  - (Fix) Grayscale and Elephant foot calibrations hanged or threw with a step of 0, Elephant foot threw when the start
    was higher than the end, Lift height, Stress tower, and Exposure finder threw or looped forever with invalid
    divisors/steps (decrease factor, layer height, spirals, layer height step)
  - (Fix) Dynamic layer height: repeated the same erosion up to the maximum number of times for nothing
  - (Fix) Calibrate XYZ accuracy drain hole was centered using the object width instead of the height, and Blooming
    effect text was added for objects that were not created

## 19/09/2026 - v7.0.0

- **AdvancedImageBox**
  - (Add) `PanBoundsMode` property to choose the pan bounds mode, if `Padding` is selected it will add that padding to
    scroll content bounds (#959)
    disabled
  - (Fix) Owned-image disposal, selection clamping, crop stride/alpha handling, zoom bounds, redraw invalidation,
    panning cursor reuse, and selection start bounds
  - (Breaking) `ZoomLevelCollection` now exposes `ICollection<int>` rather than positional
    `IList<int>` operations, because zoom levels are sorted and unique.
  - (Improvement) Rewrite the installer scripts, add windows install script, and uninstall scripts
  - (Improvement) Remove `e.Handled = true;` from handlers to allow subscribers to handle the event in same conditions
- **Packaging:**
  - (Add) Linux native packages for .deb, .rpm and .pkg.tar.zst and arm64 packages (maybe fix #1124)
  - (Improvement) Rewrite the installers, use more keys on registry, and registers the known file extensions to make
    double click on files to prompt for open with UVtools, it also allow to select it as default program (maybe fix
    #459)
- **3D layer preview:** GPU-accelerated, rotatable 3D model generated from the layer stack (#38, #602)
  - (Add) Solid, X-Ray, and Wireframe render modes, with Camera/Studio/Flat lighting and configurable voxel/background
    colors
  - (Add) Color modes: overhang heatmap, layer-height zones, peel force & area risk, and bed adhesion footprint
  - (Add) Clip modes (top/bottom/slab, with adjustable slab thickness) and X/Y cutaway with an invertible slider, to
    inspect the model's interior
  - (Add) Model dimensions, bounding box, volume/weight/resin cost, center of mass & first-layer contact stability, and
    cross-section area/peel-force curve HUD overlays, each independently toggleable
  - (Add) Per-type issue highlighting in 3D, with next/prev navigation and in-place solidify/drill repair
  - (Add) Measure tool: click two points on the model to get the distance between them
  - (Add) Orbit cube navigation (faces/edges/corners, roll, turntable/auto-rotate, home, fit-to-view), full keyboard
    shortcuts, and click-to-select-layer
  - (Add) Print simulation playback with adjustable speed
  - (Add) Export: mesh to STL/OBJ (full or clipped), current cross-section to PNG, snapshot to clipboard or file, and
    360° turntable animation to GIF
- **2D layer preview:**
  - (Add) Elapsed print time readout
  - (Add) Measure tool: click two points on the model to get the distance between them
  - (Add) Cross-section area/peel-force curve HUD overlay
  - (Add) Setting to start layer number at 1 instead of 0 on layer slider and navigation panel (#948)
- (Add) Dynamic lifts: Configure separate bottom/normal retract speeds and two-stage retract distance percentages (#927)
- (Add) Configure bottom height and transition layers for wait time after cure (#1093)
- (Add) Panel Gamma setting to compensate Exposure Time calibration tool in Multiple Brightness / grayscale mode (#1104)
- (Fix) Align pixel editor line brush preview and applied position (#966)
- (Add) Diagnostics tab to About window
- (Add) Announcements manager and live messages
- (Improvement) UI safety: Guaranteed GUI re-enabling via `try / finally` across file operations, exports, suggestions,
  and send-to actions
- (Improvement) Optimize issues collection view caching and selection lookups in issues DataGrid
- (Fix) Prevent SkiaSurface and framebuffer leaks during pixel editor preview drawing in `LayerCache`
- (Fix) Dispose previous thumbnail bitmaps, native OpenCV Mat instances, and ensure explicit disposal of timers and
  cache on window close
- (Improvement) pixel editor drawing with smooth, interpolated strokes committed on pointer release by @jorgerobles
  (#1139)
- (Improvement) Avoid eager pixel lists during island detection by @apullin (#1142)
- (Improvement) UI: Add `RelayCommand` attributes to various methods for improved command binding
- (Improvement) Redetect issues when ran operations: Rotate, Flip, Lithophane, LayerImport (#879)
- (Fix) Terminal error when sending a command (#1138)
- (Fix) 'Edit Print Paramters' menu item not visible in Tools (#1106)
- (Fix) empty-layer classification in linear time by @apullin (#1145)
- (Fix) Object reference not set to an instance of an object after clicking File -> Reload (#1141)
- (Fix) Disposed generated tracker and ROI crop bitmaps
- (Fix) UVtoolsCmd: it always return 1 exit code
- (Fix) SL1 layer height round trips by @apullin (#1147)
- (Fix) Culture-invariant serialization and parsing for SL1, CWS, and JXS config files and reflection extensions
- (Fix) Clear stale detected issues after layer image changes, undo, and redo (#879)
- (Fix) Undo/redo failing to revert differential layer edits in ClipboardManager
- (Fix) MessageBox from bug report and update show repeated header icon
- (Fix) Prevent SkiaSurface and framebuffer leaks during pixel editor preview drawing in `LayerCache`
- (Fix) Dispose previous thumbnail bitmaps and ensure explicit disposal of timers and cache on window close
- (Upgrade) .NET from 10.0.10 to 10.0.12
- (Upgrade) AvaloniaUI from 12.1.1 to 12.1.2

## 06/08/2026 - v6.2.0

- **Layer repair:**
  - Fixed single-pass island and suction-cup re-detection.
  - Fixed the inclusive layer range so the final selected layer is processed.
  - Restricted repairs and island detection to the selected range.
  - Removed the early return that skipped morphology and empty-layer removal.
  - Indexed issues by layer instead of repeatedly scanning all issues.
  - Added deterministic Mat disposal and exception-safe attachment locking.
  - Fixed attachment of early layers and prevented source-layer modification.
