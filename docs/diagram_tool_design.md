# 2D Contraption Diagram Language & Renderer

## 1. Purpose & Background

Lambda's design documentation and player guides use flat 2D tile diagrams generated from plain-text ASCII contraptions to illustrate example builds. Before this renderer existed, illustrating a contraption meant launching Vintage Story, placing blocks by hand, hunting for an unobstructed 3D camera angle, and retaking screenshots whenever a puzzle changed. Even well-framed 3D screenshots suffered from perspective distortion and opaque sky or terrain backgrounds that clashed with light and dark Markdown themes.

Generated 2D tile diagrams solve those readability problems. Every block icon sits cleanly on a flat grid, and 3D wire crossings appear as a standard circuit crossover symbol. Because cell backgrounds are transparent with faint grid lines, the diagrams blend into both light and dark Markdown themes while keeping block spacing easy to count. Each diagram's ASCII source also lives inside the same Markdown file as its rendered image. Contributors can edit and review contraption changes as ordinary text diffs in Git.

Key features of the renderer include:

- **Cross-viewer compatibility**: Renders transparent diagrams that display cleanly in both the Antigravity Markdown viewer and GitHub's web Markdown viewer.
- **Shared unit-test notation**: Uses the same 2D ASCII symbols as the unit test suite so contraptions copy directly between tests and documentation.
- **Visible block annotations and hover tooltips**: Renders inline `/* ... */` source comments as visible callout labels on nearby blocks and attaches hover-over descriptions to tile icons.
- **In-place Markdown updates**: Reads ASCII diagram comments inside Markdown files and updates their rendered images and Markdown links automatically.
- **Staleness check**: Provides a non-mutating check mode (`--check`) so automated tests fail whenever a rendered diagram is out of sync with its ASCII source.

---

## 2. 2D ASCII Block Language Specification

### 2.1 Markdown Comment Wrapper, Directions, and One-to-One Tile Rule

The diagram language shares the 2D ASCII contraption notation used by the unit test suite, so contraptions copy directly between tests and Markdown documentation without manual translation. Diagrams use 2D map directions: **north** is up (previous line), **south** is down (next line), **east** is right (next character), and **west** is left (previous character).

In a Markdown document, each diagram source lives inside an HTML comment block matching this template:

```text
<!-- lambda-diagram: <id>
<optional custom symbol header>
---
<2D grid body>
-->
```

Here `<id>` is a filename-safe identifier unique within that Markdown file, such as `identity` or `swap`. The renderer uses `<id>` to name the generated output file (for example, `diagrams/<doc-stem>/<id>.svg`) and to label the diagram in error messages. Diagrams that need no custom symbols omit both `<optional custom symbol header>` and the `---` divider line.

The language provides two comment forms with distinct roles. Any line starting with `//` is an author-only line comment and is omitted completely from both the grid and the rendered image, whether it appears in the header or in the grid body. By contrast, an inline `/* ... */` comment in the grid body renders as a visible text annotation attached to nearby blocks by default (see Section 2.4). In the grid itself, `/* ... */` replaces its enclosed characters (including `/*` and `*/`) in place with spaces so every remaining block on that line preserves its exact column alignment.

On every non-`//` grid line, each character maps one-to-one to a single square tile at `(column, row)`. When the first grid row contains only spaces and `/* ... */` annotations (such as `/* A B ab */` above a top wall), it collapses into a compact top annotation band without grid lines. All other blank grid lines and leading spaces on the left render literally as rows and columns of empty grid cells. Trailing spaces on the right are preserved, and shorter lines are padded with empty grid cells to match the widest line.

All built-in symbols and repository examples use printable ASCII characters, which are encouraged because ASCII characters have guaranteed single-column width in monospace editors. For custom symbols declared in the header, the parser also accepts any single Unicode Basic Multilingual Plane character (a single UTF-16 `char`, matching C#'s `Legend` key type). Multi-`char` surrogate pairs and combining sequences are rejected so one character in source text always occupies one grid column.

### 2.2 Cardinal Connectivity and Standard Symbol Legend

Tiles in the 2D grid only interact with their four **cardinal neighbors**—the cells directly north, south, east, and west that share an edge. Diagonal cells never connect. Every connection runs on one of the three conduit channels (**scope**, **match**, or **term**): a source tile **starts** a channel, while connector and member tiles **connect** that channel across adjacent cells.

Unless a tile restricts a channel to specific sides (such as directional input and output ports on `A` or `M`), it connects on all four cardinal sides. Multi-neighbor connectors (`#`, `.`, and `+`) automatically select straight, corner, 3-way branch, or 4-way intersection graphics from their connected cardinal neighbors so paths appear continuous (and a branching `+` wire splits one term output to feed multiple inputs).

The built-in single-character symbols below require no header declaration:

| Symbol | Tile (and Default Hover Text) | Channels | Behavior & Visual Meaning |
| --- | --- | --- | --- |
| ` ` *(space)* | Empty grid cell | None | Transparent cell fill with faint semi-transparent grid lines so empty block positions stay countable on light and dark themes. |
| `#` | Scope block | `scope`, `match` | Connects `scope` to neighboring scope tiles (`#`, `i`, `o`) and scope-starting blocks (`F`, `f`, or a custom `puzzle`, `case`, or `matchin` block), inheriting that scope's color tint. Also connects `match` on all four sides so sibling `case` blocks along a scope frame still link back to `M`. |
| `.` | Match connector | `match` | Connects only `match` on all four sides, linking `M` to additional `case` or `matchin` branches without connecting their `scope` frames together. |
| `+` | Wire | `term` | Connects `term` on all four sides between compatible ports and adjacent wires. |
| `%` | Wire crossing (non-connecting) | `term` *(×2 isolated)* | Connects two independent `term` paths across one cell without joining them: one straight north–south wire and one east–west bridge wire hopping over it. |
| `F` | Function block | `scope` *(source)*, `term` *(east out)* | Starts a blue function `scope` on all four sides. When nested inside an outer expression, emits the function itself as a `term` on its east side. |
| `f` | Forall block | `scope` *(source)*, `term` *(east out)* | Starts a purple forall `scope` on all four sides and emits the constructed dependent function type as a `term` on its east side. |
| `M` | Match block | `match` *(source)*, `term` *(west in, east out)* | Starts `match` on all four sides, receives the input `term` to inspect on its west side, and emits the branch result `term` on its east side. |
| `A` | Application block | `term` *(west & north in, east out)* | Receives the applicand `term` on its west side and the argument `term` on its north side, emitting the applied result `term` on its east side. |
| `i` | Parameter port | `scope`, `match`, `term` *(interior out)* | Acts as a `#` scope tile that also starts a `term` output into the scope interior (defaulting south) for one bound parameter. |
| `o` | Result port | `scope`, `match`, `term` *(interior in)* | Acts as a `#` scope tile that also receives the scope's return `term` from the interior (defaulting west). |

**Hover-over tooltips**: In output formats that support per-tile tooltips (see Section 3.1), every built-in tile uses the exact name in the *Tile (and Default Hover Text)* column above, so identical built-in icons always display the same hover text.

**Port naming perspective note**: In the 3D game, players create a parameter port by attaching an *Out port* decor item onto the *inside* face of a scope wall (because data flows out of that wall into the interior), and create a result port by attaching an *In port* onto an inside wall. In the 2D diagram language, `i` and `o` take the whole function's external perspective instead: `i` marks a parameter entering the construct, and `o` marks the result leaving the construct. Using `i` and `o` matches the unit test suite directly, while the rendered icons draw directional triangles pointing along the wire flow so readers do not need to know the ASCII letter convention.

### 2.3 Header Syntax for Custom Symbols

Construct blocks that hold an item in their inventory slot—such as a top-level puzzle's target type, a case block's constructor, a match-in block's type family, or a constant term—vary from diagram to diagram. Each diagram declares those single-character symbols in the header section above `---`:

```text
<!-- lambda-diagram: swap
// Header declarations: <char>: <kind> "<label>" [port-overrides] [hover="<text>"]
@: puzzle "forall A B, A * B -> B * A"
c: case "pair" hover="Case branch matching the pair constructor"
p: const "pair" hover="Constant block outputting pair"
---
/* A B ab */
#@#i#i#i############
#      +           #
#      +M++++++++++o
#       . /*x   y*/#
#       c###i###i# #
#       #   +   +  #
#       #   +++ +  #
#       #     + +  #
#       #   ++%++  #
#       #   + +    #
#       #  pA+A++o #
#       ########## #
#                  #
####################
-->
```

Built-in grid symbols (space, `#`, `.`, `+`, `%`, `F`, `f`, `M`, `A`, `i`, and `o`), whitespace, and syntax delimiters used to parse headers and comments (`:`, `"`, `/`, `*`, and `-`) are reserved and cannot be redefined as custom symbols. Blank lines in the header above `---` are ignored.

The supported custom symbol kinds cover inventory-bearing blocks in both unit tests and survival gameplay:

- `puzzle "<type>"`: Top-level function block holding a recipe item. Starts a blue function scope with target type signature `<type>`.
- `case "<constructor>"`: Case block holding `<constructor>`. Connects to `match` and starts an orange case scope.
- `matchin "<type_family>"`: Match-in block holding `<type_family>`. Connects to `match` and starts a teal match-in scope.
- `const "<term>"`: Zero-input application/constant block starting a `term` output for `<term>` toward its wired neighbor (defaulting east).
- `app "<term>"`: Single-input application block whose own inventory slot supplies `<term>` for whichever input (applicand or argument) is left unwired, matching survival builds that place a constant directly inside an application block.

Each custom symbol declaration also accepts two optional trailing clauses. A port clause such as `out=s` or `in=n out=s` overrides the active port sides when a diagram rotates a constant or match block. A `hover="<text>"` clause sets custom hover-over text for every cell using that symbol. When `hover="..."` is omitted, the hover text defaults to `<Kind> block: <label>` (such as `Case block: pair`), keeping hover descriptions uniform across all instances of the same custom icon.

### 2.4 Visible Text Annotations and Placement Options *(Open Decision)*

In the unit test suite, `/* ... */` inline comments attach human-readable parameter names and notes to nearby blocks without shifting grid coordinates. Stripping those comments out of rendered diagrams would hide variable names such as `A`, `B`, and `ab` that explain how wires correspond to a type signature. The renderer therefore displays `/* ... */` comments as visible callout badges on the diagram image by default, using a minimum 12pt equivalent font size on an 8.5 × 11 inch page.

Auditing `test/*.cs` provides a concrete benchmark for automatic label placement. Two lexer tests (`ParseSchematicComment` and `SchematicCommentEnd`) only check that `#` is ignored inside comments. Eight contraption tests use `/* ... */` to label blocks (`DoublePending`, `DoubleAnd`, `NestedMultiuse`, `DisconnectedMatch`, `DisconnectedMatchNoOutput`, `OrAndOne`, `DoubleDanglingMatch`, and `DoubleMultiuse`).

Those eight contraptions contain 23 parameter tokens in total, including multi-character names such as `/* A B C D ab cd */` above `#@#i#i#i#i#i##i#########`. In all 23 cases, the token's starting column (`col_start`) sits directly north of its target `i` port at `(row + 1, col_start)`. Authors inserted extra `#` blocks after multi-character names so later tokens stayed column-aligned.

Three placement designs are candidates for turning `/* ... */` comments (and optional header notes) into visible badges:

#### Option 1 (Recommended): Priority Neighbor-Snapping Heuristic

The renderer splits a `/* ... */` comment on whitespace into separate tokens whenever each token's starting column touches a distinct high-priority target tile (`i`, `o`, `A`, `M`, `F`, `f`, or a custom block). If whitespace splitting does not map tokens cleanly onto distinct adjacent targets—or if text is enclosed in double quotes (`/* "swapped pair" */`)—the text stays intact as a single phrase.

For each token spanning columns `col_start..col_end` on `row`, the renderer checks `(row + 1, col_start)` south first and then scans remaining cardinal cells adjacent to the comment span. It snaps to the highest-priority neighbor: ports and construct blocks first, wires (`+`, `%`) second, and plain `#` scope blocks last. The badge renders inside the vacated comment space and draws a short pointer tick toward the snapped block. Faint grid lines are suppressed behind the badge so the label stays clean.

- **Pros**: Matches **23 out of 23 tokens (100%)** across all eight annotated unit-test contraptions with zero edits to existing test schematics, and centers multi-character labels like `ab` and `ab2` directly over the `i` port at `col_start`. It also handles in-grid parameter comments cleanly whenever an empty row sits above an inner scope (as demonstrated by `#       . /*x   y*/#` in `swap` in Test J).
- **Cons**: Requires at least five horizontal columns (`/*x*/`) of empty space adjacent to the target block. Tight inner `case` scopes placed directly beneath a wire or match connector (such as `c#i#i` directly under `+++M+++++o` in `OrAndOne`) have no empty cells above their inner `i` ports unless the author adds a `.` spacer row.

#### Option 2: Literal Span-Centered Badges (No Neighbor Snapping)

The renderer splits `/* ... */` on whitespace (respecting `"..."` quotes for multi-word phrases) and draws each badge centered directly over the exact columns `col_start..col_end` occupied by its characters, without inspecting neighboring blocks or drawing pointer ticks.

- **Pros**: Simpler placement rule with no neighbor-priority tie-breaking, and predictable positioning for free-floating notes placed inside large empty interiors.
- **Cons**: Multi-character parameter labels such as `ab` (`cols 7..8`) or `ab2` (`cols 10..12`) shift half a column or a full column east of the `i` port at `col_start`. Without a pointer tick, a badge sitting between an upper wire and a lower scope wall can also read ambiguously.

#### Option 3: Header-Attached Block Annotations (Standalone or Complement to Option 1)

Header declarations attach parameter names or coordinate callouts without placing comment text inside the 2D character grid. A scope-starting symbol can list parameter labels in standard left-to-right, top-to-bottom port order (such as `c: case "pair" params=["x", "y"]`), and standalone header lines can target grid coordinates (`label (12, 5) "x"`).

- **Pros**: Can label cramped inner scopes like `c#i#i` where five columns of `/*x*/` comment text cannot fit without widening the contraption or inserting a `.` connector row.
- **Cons**: As a standalone replacement for `/* ... */`, header annotations break copy-paste compatibility with existing unit-test comments and force authors to count `(column, row)` coordinates that go stale when lines change. If tight inner scopes prove common in documentation, `params=[...]` works best as an optional complement to Option 1 rather than a replacement.

---

## 3. Markdown Embedding Constraints & Live Rendering Tests

### 3.1 Sanitization, Sizing Units, and LLM Context Constraints

GitHub renders repository Markdown through `cmark-gfm` followed by `HTMLPipeline::SanitizationFilter` ([`sanitization_filter.rb`](https://raw.githubusercontent.com/gjtorikian/html-pipeline/main/lib/html_pipeline/sanitization_filter.rb): *"The main sanitization allowlist. Only these elements and attributes are allowed through by default."*). That sanitization allowlist rules out client-side scripts, inline styles, and inline vector markup on `github.com`:

- **No JavaScript (`<script>`)**: `<script>` and all `on*` event attributes are absent from `DEFAULT_CONFIG[:elements]` and stripped server-side, so client-side JS cannot dynamically swap ASCII blocks for icons on `github.com`.
- **No inline `<svg>` or `<style>`**: Neither `<svg>` nor `<style>` appears in `DEFAULT_CONFIG[:elements]`, and the `style="..."` attribute is absent from `DEFAULT_CONFIG[:attributes]`. Any inline `<svg>...</svg>` block is stripped completely on `github.com`, and any HTML tile grid relying on `style="display:grid"` or `style="line-height:0; padding:0; border:0"` loses all CSS styling.
- **No `data:` URIs on `<img>`**: `DEFAULT_CONFIG[:protocols]["img"]["src"]` permits only `["http", "https", :relative]`, stripping `<img src="data:image/svg+xml;base64,...">`.
- **External repository `.svg` and `.png` images are fully allowed**: Standard Markdown images `![alt](relative/path.svg)` and `![alt](relative/path.png)`, as well as HTML `<picture>` + `<source media="(prefers-color-scheme: dark)" srcset="...">` + `<img>`, pass sanitization untouched and preserve alpha transparency on both light and dark GitHub themes.

Inlining image payloads directly inside Markdown—whether as raw `<svg>` markup or base64 `data:` URIs—is also poorly suited to LLM-assisted workflows and Git reviews. A single inlined diagram injects 15 to 80 KB of coordinate markup or base64 text directly into the `.md` file. That payload bloats LLM context windows, slows down AI reads and edits, and obscures prose changes in diffs. Storing each rendered image in an external `.svg` or `.png` file keeps the Markdown file down to the compact ASCII source comment and a one-line `<img>` tag.

Plain Markdown `![alt](path.svg)` leaves vector display dimensions unspecified, causing Antigravity to stretch narrow `.svg` diagrams across the full page width. Emitting HTML `<img src="..." width="288" height="174" alt="...">` fixes the display size in both Antigravity and GitHub. Unlike CSS (`style="width: 18rem"`), which both sanitizers strip, HTML5 `width` and `height` attributes accept only unitless integers representing **CSS reference pixels** (`1/96` inch, `0.75pt`). Browsers automatically scale CSS pixels for HiDPI displays and page zoom while rendering the `.svg` vectors sharply, and viewer stylesheets (`max-width: 100%; height: auto;`) still shrink wide diagrams proportionally on narrow screens.

Visible `/* ... */` block annotations are drawn directly into the generated `.svg` and `.png` images, so they display automatically in every image-based format on both Antigravity and GitHub. Per-tile hover-over tooltips face an important browser restriction, however. When an external `.svg` loads inside `<img src="...">` (or `![alt](...)`), browsers isolate the image and ignore hover events on internal `<g><title>` elements. Those internal SVG `<title>` tooltips only appear in inline `<svg>` (Test F) or when opening the `.svg` file directly in a browser tab.

Showing per-tile hover tooltips inline on GitHub therefore requires each tile to be its own HTML `<img title="...">` element (**Tests C2 and C3** below). `HTMLPipeline::SanitizationFilter` strips `<svg>` and `<map>`/`<area>`, whereas it allowlists `src`, `alt`, `title`, `width`, `height`, and `align` on `<img>`. The live tests below check whether `align="top"` eliminates row seams cleanly enough to make a multi-`<img>` grid practical.

Because external relative `.svg` and `.png` images work natively on `github.com` (and in VS Code's `Ctrl+Shift+V` Markdown preview), **a separate `github.io` site is not necessary**. The one local drafting constraint applies to Antigravity's `.gemini` Artifact viewer: embedded local images must be real files inside `.gemini/antigravity/brain/<id>/` rather than symlinks pointing outside that folder (symlinked image folders fail Antigravity's path containment check and display *"Preview unavailable"*).

### 3.2 Live Embedding Test Matrix *(Temporary — For Selecting the Output Format)*

The live tests below render the polymorphic identity contraption (`forall A, A -> A`)—plus the nested `swap` contraption at the end—using prototype 36×36 icons copied directly into the `.gemini` artifact directory to verify viewer behavior in Antigravity and on GitHub.

#### Test A1 — Single Composite External SVG via Markdown `![alt](...)` (Relative Path)
*Observed: Renders on both GitHub and Antigravity, but Antigravity stretches Markdown `![...](*.svg)` images to fill the full page width instead of honoring the SVG's `288×174` pixel dimensions.*

![Identity contraption — relative composite SVG](diagram_tests/identity_composite.svg)

#### Test A1b — Single Composite External SVG via HTML `<img width="288" height="174">` (Relative Path)
*Observed: Renders at the exact same natural `288×174` size as Test B1 on both Antigravity and GitHub.*

<img src="diagram_tests/identity_composite.svg" width="288" height="174" alt="Identity contraption — sized composite SVG">

#### Test A2 — Single Composite External SVG (Absolute Artifact Subdirectory Path)
*Expected: Real `.svg` file inside `.gemini/.../diagram_tests/`; tests whether Antigravity previews external `.svg` files in artifact subdirectories.*

![Identity contraption — absolute subdir SVG](/home/kyle/.gemini/antigravity/brain/11468331-d5a3-40f8-93cf-2f590f1a054f/diagram_tests/identity_composite.svg)

#### Test A3 — Single Composite External SVG (Absolute Artifact Root Path)
*Expected: Real `.svg` file directly in the `.gemini/.../` root; isolates subdirectory handling from `.svg` file support.*

![Identity contraption — absolute root SVG](/home/kyle/.gemini/antigravity/brain/11468331-d5a3-40f8-93cf-2f590f1a054f/identity_composite.svg)

#### Test B1 — Single Composite External Alpha-Transparent PNG (Relative Path)
*Observed: Renders at natural `288×174` size with alpha transparency on both GitHub and Antigravity. (Note: the blocky pixel lettering below is not a stylistic choice—the zero-dependency prototype script drew characters from a tiny 5×7 bitmap table instead of loading a font library; a real PNG renderer using `SkiaSharp` or `ImageSharp.Drawing` renders anti-aliased vector fonts matching the SVG.)*

![Identity contraption — relative composite PNG](diagram_tests/identity_composite.png)

#### Test B2 — Single Composite External Alpha-Transparent PNG (Absolute Artifact Subdirectory Path)
*Expected: Real `.png` file inside `.gemini/.../diagram_tests/`; tests raster preview in an artifact subdirectory.*

![Identity contraption — absolute subdir PNG](/home/kyle/.gemini/antigravity/brain/11468331-d5a3-40f8-93cf-2f590f1a054f/diagram_tests/identity_composite.png)

#### Test B3 — Single Composite External Alpha-Transparent PNG (Absolute Artifact Root Path)
*Expected: Real `.png` file directly in the `.gemini/.../` root; baseline raster control.*

![Identity contraption — absolute root PNG](/home/kyle/.gemini/antigravity/brain/11468331-d5a3-40f8-93cf-2f590f1a054f/identity_composite.png)

#### Test C1 — Grid of Individual Tile Markdown Images Separated by `<br>` *(Live Images Omitted)*
*Failure mode: Plain Markdown `![](tile.svg)` syntax omits explicit HTML `width` and `height` attributes. In Antigravity, each vector tile expands into its own oversized block-level preview taking roughly a quarter of the screen, stacking dozens of giant tiles across multiple pages instead of forming an inline grid. Even in viewers that keep Markdown images inline, baseline alignment and paragraph `line-height` leave horizontal seams between `<br>`-separated rows.*

#### Test C2 — Per-Tile HTML `<img align="top" title="...">` Grid with Annotations & Hover Tooltips (Relative Paths)
*Expected: Uses only GitHub-allowlisted attributes (`src`, `alt`, `title`, `width`, `height`, `align="top"`) to support **per-tile hover-over text** and visible top annotations (`A`, `x`) on both GitHub and Antigravity; tests whether `align="top"` eliminates horizontal row gaps.*

<p><img src="diagram_tests/tiles/annot_blank.svg" width="36" height="30" align="top" alt=""><img src="diagram_tests/tiles/annot_blank.svg" width="36" height="30" align="top" alt=""><img src="diagram_tests/tiles/annot_blank.svg" width="36" height="30" align="top" alt=""><img src="diagram_tests/tiles/annot_A.svg" width="36" height="30" align="top" title="Annotation: A" alt="A"><img src="diagram_tests/tiles/annot_blank.svg" width="36" height="30" align="top" alt=""><img src="diagram_tests/tiles/annot_x.svg" width="36" height="30" align="top" title="Annotation: x" alt="x"><img src="diagram_tests/tiles/annot_blank.svg" width="36" height="30" align="top" alt=""><img src="diagram_tests/tiles/annot_blank.svg" width="36" height="30" align="top" alt=""><br><img src="diagram_tests/tiles/scope_nw.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/puzzle.svg" width="36" height="36" align="top" title="Puzzle function block: forall A, A -&gt; A" alt="@"><img src="diagram_tests/tiles/scope_ew.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/in_port_unwired.svg" width="36" height="36" align="top" title="Parameter port" alt="i"><img src="diagram_tests/tiles/scope_ew.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/in_port.svg" width="36" height="36" align="top" title="Parameter port" alt="i"><img src="diagram_tests/tiles/scope_ew.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/scope_ne.svg" width="36" height="36" align="top" title="Scope block" alt="#"><br><img src="diagram_tests/tiles/scope_ns.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/empty.svg" width="36" height="36" align="top" title="Empty grid cell" alt=" "><img src="diagram_tests/tiles/empty.svg" width="36" height="36" align="top" title="Empty grid cell" alt=" "><img src="diagram_tests/tiles/empty.svg" width="36" height="36" align="top" title="Empty grid cell" alt=" "><img src="diagram_tests/tiles/empty.svg" width="36" height="36" align="top" title="Empty grid cell" alt=" "><img src="diagram_tests/tiles/wire_ns.svg" width="36" height="36" align="top" title="Wire" alt="+"><img src="diagram_tests/tiles/empty.svg" width="36" height="36" align="top" title="Empty grid cell" alt=" "><img src="diagram_tests/tiles/scope_ns.svg" width="36" height="36" align="top" title="Scope block" alt="#"><br><img src="diagram_tests/tiles/scope_ns.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/empty.svg" width="36" height="36" align="top" title="Empty grid cell" alt=" "><img src="diagram_tests/tiles/empty.svg" width="36" height="36" align="top" title="Empty grid cell" alt=" "><img src="diagram_tests/tiles/empty.svg" width="36" height="36" align="top" title="Empty grid cell" alt=" "><img src="diagram_tests/tiles/empty.svg" width="36" height="36" align="top" title="Empty grid cell" alt=" "><img src="diagram_tests/tiles/wire_ne.svg" width="36" height="36" align="top" title="Wire" alt="+"><img src="diagram_tests/tiles/wire_ew.svg" width="36" height="36" align="top" title="Wire" alt="+"><img src="diagram_tests/tiles/out_port.svg" width="36" height="36" align="top" title="Result port" alt="o"><br><img src="diagram_tests/tiles/scope_sw.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/scope_ew.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/scope_ew.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/scope_ew.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/scope_ew.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/scope_ew.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/scope_ew.svg" width="36" height="36" align="top" title="Scope block" alt="#"><img src="diagram_tests/tiles/scope_se.svg" width="36" height="36" align="top" title="Scope block" alt="#"></p>

#### Test C3 — Per-Tile HTML `<img align="top" title="...">` Grid (Absolute Artifact Paths) *(Duplicate Markup Omitted)*
*Observed: Rendered in Antigravity and failed on GitHub (`404`). Live markup omitted now that relative paths in Test C2 are confirmed working in Antigravity, avoiding 7 KB of duplicate tile tags.*

#### Test D — HTML `<table>` Grid of Individual Tile Images
*Expected: Prevents mid-row wrapping, but GitHub (and most Markdown stylesheets) enforce default cell padding and visible cell borders around every tile because `style="border:0; padding:0"` is stripped.*

<table>
<tr><td><img src="diagram_tests/tiles/scope_nw.svg"></td><td><img src="diagram_tests/tiles/puzzle.svg"></td><td><img src="diagram_tests/tiles/scope_ew.svg"></td><td><img src="diagram_tests/tiles/in_port_unwired.svg"></td><td><img src="diagram_tests/tiles/scope_ew.svg"></td><td><img src="diagram_tests/tiles/in_port.svg"></td><td><img src="diagram_tests/tiles/scope_ew.svg"></td><td><img src="diagram_tests/tiles/scope_ne.svg"></td></tr>
<tr><td><img src="diagram_tests/tiles/scope_ns.svg"></td><td></td><td></td><td></td><td></td><td><img src="diagram_tests/tiles/wire_ns.svg"></td><td></td><td><img src="diagram_tests/tiles/scope_ns.svg"></td></tr>
<tr><td><img src="diagram_tests/tiles/scope_ns.svg"></td><td></td><td></td><td></td><td></td><td><img src="diagram_tests/tiles/wire_ne.svg"></td><td><img src="diagram_tests/tiles/wire_ew.svg"></td><td><img src="diagram_tests/tiles/out_port.svg"></td></tr>
<tr><td><img src="diagram_tests/tiles/scope_sw.svg"></td><td><img src="diagram_tests/tiles/scope_ew.svg"></td><td><img src="diagram_tests/tiles/scope_ew.svg"></td><td><img src="diagram_tests/tiles/scope_ew.svg"></td><td><img src="diagram_tests/tiles/scope_ew.svg"></td><td><img src="diagram_tests/tiles/scope_ew.svg"></td><td><img src="diagram_tests/tiles/scope_ew.svg"></td><td><img src="diagram_tests/tiles/scope_se.svg"></td></tr>
</table>

#### Test E — HTML `<div>` with Inline CSS Grid (`style="display:grid"`) *(Live Images Omitted)*
*Failure mode: Both GitHub's `SanitizationFilter` and Antigravity strip inline `style="..."` attributes, collapsing the CSS grid back to an unstyled `<div>`. Without explicit `width` and `height` attributes on each `<img>`, every vector tile expands into an oversized quarter-screen preview stacked across multiple pages, just like Test C1.*

#### Test F — Raw Inline `<svg>...</svg>` Embedded in Markdown *(Inline Payload Omitted)*
*Failure mode: Stripped completely by both GitHub's `SanitizationFilter` and Antigravity. Even in viewers that allow inline `<svg>`, embedding tens of kilobytes of raw vector coordinates directly inside a `.md` file bloats LLM context windows, slows down AI reads and edits, and clutters Git diffs.*

#### Test G — Base64 Data-URI `<img src="data:image/svg+xml;base64,...">` *(Inline Payload Omitted)*
*Failure mode: Renders in Antigravity, but stripped on GitHub (`data:` protocol is rejected on `<img>`). Like raw inline `<svg>`, inlining 15–100+ KB of base64 image data per diagram inside Markdown is also hostile to LLMs—burning thousands of tokens whenever an agent reads the document.*

#### Test H — HTML + Embedded `<script>` Replacing ASCII at Load Time
*Expected: `<script>` is blocked by Markdown XSS sanitizers in both GitHub and Antigravity, leaving the fallback `<pre>` ASCII text unreplaced.*

<div id="lambda-js-diagram-test"><pre>#@#i#i##
#    + #
#    ++o
########</pre></div>
<script>
document.getElementById("lambda-js-diagram-test").innerHTML = "<strong>JS executed: replaced ASCII with rendered diagram</strong>";
</script>

#### Test I — HTML `<picture>` Adaptive Light/Dark External SVG (with `width` / `height`)
*Observed: Renders on both GitHub and Antigravity; adding `width="288" height="174"` on the inner `<img>` keeps the SVG at its natural size in Antigravity.*

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="diagram_tests/identity_composite_dark.svg">
  <img src="diagram_tests/identity_composite.svg" width="288" height="174" alt="Identity contraption — theme-adaptive SVG">
</picture>

#### Test J — Larger Nested Contraption (`swap`: `forall A B, A * B -> B * A`)
*Observed: Renders on both GitHub and Antigravity. Shown below via `<img width="720" height="534">` so Antigravity preserves its natural `720×534` dimensions (keeping all text ≥12pt when scaled onto an 8.5×11 page).*

<img src="diagram_tests/swap_composite.svg" width="720" height="534" alt="Swap contraption — sized composite SVG">

### 3.3 Summary of Embedding Compatibility

| Test Candidate | GitHub | Antigravity | Visible `/* ... */` Labels | Per-Tile Hover Tooltips | Sizing & Layout Notes |
| --- | --- | --- | --- | --- | --- |
| **A1b / I / J: Relative `.svg` via `<img width height>` (or `<picture>`)** | **Yes** | **Yes** *(when copied into `.gemini`)* | Yes | Only when `.svg` is opened directly | **Recommended composite format**: crisp vector scaling, alpha transparency, exact pixel sizing, and ~90 bytes per diagram in `.md` (LLM-friendly). |
| **A1: Relative `.svg` via Markdown `![alt](...)`** | **Yes** | **Yes (oversized)** | Yes | Only when `.svg` is opened directly | Antigravity stretches Markdown `![...](*.svg)` to full page width; superseded by **A1b**. |
| **B1: Relative `.png` via Markdown `![alt](...)`** | **Yes** | **Yes** *(when copied into `.gemini`)* | Yes | Whole-image `title` only | **Strong raster fallback**: natural pixel size, 32-bit RGBA alpha, and LLM-friendly `.md` links. |
| **C2: Relative per-tile `<img width height align="top" title>` grid** | **Yes** | **Yes** *(when copied into `.gemini`)* | Yes (annotation tiles) | **Yes (every tile)** | **Viable hover-enabled alternative**, though a 20×15 diagram emits ~35 KB of `<img>` tags directly into the `.md` file. |
| **D: Relative HTML `<table>` tile grid** | **Yes (bordered)** | **Yes (bordered)** | If annotation row added | If `title` added | Reject; default table cell padding and borders break continuous wires and scope walls. |
| **A2, A3, B2, B3, C3: Absolute `/home/...` artifact paths** | **No (`404`)** | **Yes** | Yes | Yes in C3 | Reject for repository docs; local filesystem paths break on GitHub. |
| **G: Base64 `data:image/svg+xml;base64,...` on `<img>`** | **No (stripped)** | **Yes** | Yes | No (isolated `<img>`) | Reject; stripped on GitHub and bloats `.md` files with 15–100+ KB of base64 text per diagram (hostile to LLMs). |
| **C1, E: Unsized Markdown tile grid or `style="display:grid"`** | **Broken layout** | **Broken (giant stacked tiles)** | N/A | No | Reject; stripped `style` and missing `width`/`height` blow up tiles. |
| **F, H: Raw inline `<svg>` or `<script>`** | **No (stripped)** | **No (stripped)** | N/A | N/A | Reject; blocked by sanitizers in both viewers, and inline `<svg>` bloats LLM context. |

---

## 4. In-File ASCII Storage & Update Workflow

Because GitHub and Antigravity both strip `<script>` tags, each diagram stores its ASCII source inside a structured HTML comment block immediately above its rendered HTML `<img>` (or tile-grid) output:

```text
<!-- lambda-diagram: swap
@: puzzle "forall A B, A * B -> B * A"
c: case "pair" hover="Case branch matching the pair constructor"
p: const "pair" hover="Constant block outputting pair"
---
/* A B ab */
#@#i#i#i############
#      +           #
#      +M++++++++++o
#       . /*x   y*/#
#       c###i###i# #
#       #   +   +  #
#       #   +++ +  #
#       #     + +  #
#       #   ++%++  #
#       #   + +    #
#       #  pA+A++o #
#       ########## #
#                  #
####################
-->
<img src="diagrams/lambda_design/swap.svg" width="720" height="534" alt="Diagram: swap">
<!-- /lambda-diagram -->
```

HTML comments (`<!-- ... -->`) are invisible in both Antigravity and GitHub while remaining first-class text in Git diffs and code reviews. Pairing the opening `<!-- lambda-diagram: <id> ... -->` comment with a closing `<!-- /lambda-diagram -->` sentinel makes updates idempotent:

1. **First run**: If no `<!-- /lambda-diagram -->` sentinel immediately follows the opening comment, the tool renders `diagrams/<doc-stem>/<id>.svg` (or `.png`) and inserts the sized `<img ...>` tag plus `<!-- /lambda-diagram -->` right below the comment.
2. **Subsequent edits**: After an author edits the ASCII block inside the opening comment and re-runs the tool on the Markdown file, the tool regenerates the image file and overwrites only the managed span between `-->` and `<!-- /lambda-diagram -->`.
3. **Staleness check (`--check`)**: Passing `--check` re-renders diagrams in memory and exits non-zero if any image file or managed HTML span on disk is out of date, allowing `./test.sh` or CI to catch forgotten re-renders automatically.

---

## 5. Renderer Implementation Options *(Open Decision)*

The renderer scans `.md` files for `<!-- lambda-diagram: ... -->` blocks, parses each header and 2D grid, resolves scope colors and `/* ... */` annotations, and writes diagram output plus updated Markdown spans. Two implementation languages fit the repository best, followed by rejected alternatives.

### Option 1 (Recommended): C# Console Project in `lambda.slnx` (`diagram/diagram.csproj`)

Adding a small standalone C# console project alongside the existing `zip/zip.csproj` helper keeps the repository on a single language and toolchain. Every developer or CI runner working on `vs-lambda` already has the .NET SDK installed, and `./format.sh` formats all C# files uniformly. Unit tests for the diagram parser and renderer can also live directly inside `test/test.csproj` and run via `./test.sh`.

For **composite SVG** (or per-tile HTML `<img>`) output, C# needs zero external NuGet dependencies. Each tile icon lives as a `<g>` template under `diagram/tiles/` (or via `System.Xml.Linq.XElement`), giving crisp vector scaling and alpha transparency in ~300–400 lines of C#. If **PNG output** is needed, `SixLabors.ImageSharp` (or `SkiaSharp`) renders RGBA PNGs identically across Linux, Windows, and macOS without system packages.

A second advantage of C# is semantic validation. `Lambda.Network` is already decoupled from live Vintage Story chunks through `MemoryNodeAccessor` in the unit tests. A C# diagram tool can validate every documentation diagram against the real conduit-graph placement and compiler rules so documented solutions never drift from mod behavior.

### Option 2: Python 3 CLI Script (`tools/render_diagrams.py`)

Python 3 is the strongest lightweight scripting alternative. Using only the Python standard library (`re`, `pathlib`, `xml.etree.ElementTree`), a ~250-line script can scan Markdown comments, propagate 2D scope colors, and assemble SVG output without virtual environments or `pip` installs.

The main trade-offs compared to C# are repository consistency and duplicate logic. Python introduces a second language, separate formatting conventions, and a separate test runner alongside `./test.sh`. It would also approximate 2D scope propagation instead of sharing `MemoryNodeAccessor` and `TokenEmitter` validation with the C# test suite. Rasterizing to PNG in Python would likewise require third-party packages (`Pillow` or `cairosvg` + native `libcairo`).

### Other Languages Considered

#### ~~C++~~
Although C++ is highest in author familiarity, adding a C++ compiler/CMake build step and bundling cross-platform XML or PNG libraries (`lodepng`, `stb_image_write`, or `resvg`) into a C#/.NET repository adds build friction on Windows, macOS, and Linux without performance upside on 20×20 ASCII grids.

#### ~~JavaScript / Node.js~~
Node.js handles SVG/DOM strings well, but ranks lowest among the listed languages in familiarity and would introduce `package.json` / `node_modules` dependency management into a repository that otherwise has zero Node tooling.

#### ~~Java, Rocq, Bash, or Rust~~
Java duplicates C#'s role while requiring a separate JDK. Rocq and Bash are poorly suited to XML or image composition and maintainable CLI diagnostics. Rust (`cargo` + `resvg`) produces fast static binaries, but introduces an additional toolchain with no practical advantage over a `.NET` project already built by `lambda.slnx`.

---

## 6. Open Decisions for Review

1. **Output format & hover trade-off (Section 3.2)**: Comparing **Test A1b / I** (single composite `.svg` via `<img width height>`, ~90 bytes in `.md`), **Test B1** (composite `.png`), and **Test C2** (per-tile `<img width height align="top" title>` grid with in-page hover tooltips, 4–35 KB of `<img>` tags in `.md`), which output format do you want the renderer to emit?
2. **Annotation placement heuristic (Section 2.4)**: Do you prefer **Option 1 (priority neighbor-snapping heuristic on `/* ... */`)** alone, **Option 1 + optional `params=[...]` in the header** for tight inner scopes that have no empty row above `c#i#i`, or **Option 2 / Option 3**?
3. **Implementation language (Section 5)**: Do you prefer **Option 1 (C# `diagram/diagram.csproj` in `lambda.slnx`)**—including optional validation that every doc diagram compiles cleanly through `MemoryNodeAccessor`—or **Option 2 (zero-dependency Python 3 script)**?
4. **Header & symbol conventions (Sections 2.2–2.3)**: Are you happy with the `---` header divider, the custom symbol kinds (`puzzle`, `case`, `matchin`, `const`, `app`) with optional `hover="..."`, faint grid lines on empty cells, and keeping `i` / `o` for parameter and result ports?
