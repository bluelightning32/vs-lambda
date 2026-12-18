# Writing Guide & Workflow (`vs-lambda`)

This document captures our agreed rules, writing style, and workflow. I will re-read it whenever the conversation context is compacted so these rules are not lost.

---

## 1. Agreed Writing & Design Guidelines

### Target Audience
Write for a reader who:
- Knows the **Vintage Story** game.
- Has ~**3 years of .NET** experience.
- Has ~**1 year of functional programming** experience.

### Workspace, Git Worktree, and Symlink Setup
- **Canonical files**: `/home/kyle/vintage_source/vs-lambda-doc/docs/lambda_design.md`, `/home/kyle/vintage_source/vs-lambda-doc/docs/diagram_tool_design.md`, and `/home/kyle/vintage_source/vs-lambda-doc/docs/writing_guide.md` (plus prototype diagram assets in `/home/kyle/vintage_source/vs-lambda-doc/docs/diagram_tests/`) live in a dedicated git worktree (`doc/design-draft` branch) separate from the main `vs-lambda` code tree. This isolates doc edits from code changes, gives native VS Code Git diffs, and makes reverting unwanted edits trivial—so edit these files directly without hesitating to keep the working tree clean.
- **Artifact symlinks**: All three Markdown files (and `diagram_tests/`) are symlinked into `/home/kyle/.gemini/antigravity/brain/11468331-d5a3-40f8-93cf-2f590f1a054f/` so Antigravity renders the Markdown and enables inline `+ Comment` review. In chat replies, **always link to the `.gemini` symlink paths** so clicking opens the rendered Artifact viewer.
- **Two strictly separated parts inside `lambda_design.md`**:
  1. **Main Document (User-Reviewed)**: High-level design prose covering how the mod currently works alongside planned changes (clearly marking current behavior vs. planned changes). Once mature, we will split this into a checked-in **Current Design** doc in `vs-lambda/docs/` and a separate **Planned Changes** roadmap. (`diagram_tool_design.md` will likewise become checked-in maintainer documentation for the 2D diagram tool, so write its specification and workflow sections in present tense as if the tool already exists, reserving tentative comparison language strictly for open-decision sections.)
  2. **Implementation Notes Appendix (Agent Reference)**: Placed at the end of `lambda_design.md`. Holds concrete source-code facts (files, classes, methods, data structures, edge cases) gathered from the codebase to prevent hallucinations. Keep source-code details out of the reviewed section unless the user explicitly asks about class names or internals.

### Prose, Abstraction Level, and Capitalization Rules
- **Progressive disclosure & section discipline**: Open with big-picture purpose and overview, then build into deeper detail in later sections. Match detail to the section's job: high-level sections explain *what* a mechanism accomplishes and *why* it exists, never step-by-step operating instructions or edge-case minutiae.
- **Short sentences & gradual concept buildup**: Favor short, single-thought sentences (typically **12–22 words**; split 35+ word semicolon, colon, or em-dash chains into separate sentences with periods). Introduce **one unfamiliar concept at a time**, showing what the player physically builds or sees before explaining the underlying data structure or invariant—matching the calm, step-by-step pacing of Gourmand, Haven, and Restaurant.
- **Prose first & paragraph length**: Explain ideas in coherent, connected prose, using bullet lists and tables sparingly. Every sentence in a paragraph must belong together, and successive paragraphs must build up a meaningful concept. Cap paragraphs at roughly **3–5 sentences**; if a walked example runs longer, split setup from dataflow.
- **Literal, third-person prose after the hook**: Reserve second-person ("you/your") for the opening hook paragraph only; use "the player" or system nouns everywhere else. Prefer precise literal verbs ("looking up a recipe", "loading into a jig") over conversational idioms that aren't literally true ("living in the handbook", "copying down a recipe") or weak verb+preposition phrases ("place together").
- **Standard English capitalization**: Do **not** Title-Case defined technical terms or mod blocks/items mid-sentence. Common nouns—including defined terms like *contraption*, *conduit graph*, *term graph*, *application jig*, *function block*, *hard gate*, and *survival reward*—stay lowercase in running prose (bold or italicize on first introduction for emphasis). Capitalize only proper nouns (*Vintage Story*, *Rocq*, *Lean 4*), named historical/progression eras (*Stone Age*, *Copper Age*, *Bronze Age*, *Iron Age*, *Steel Age*, *Temporal Age*), exact UI button labels (*Inscribe*), and actual PascalCase code identifiers (`ExprNode`).

### Terminology & Citation Rigor
- **Search thoroughly for established terms first**: Before coining a custom name, actively research academic and industry literature (compilers, term-graph rewriting, type theory, security, game design). Do not take shortcuts: download primary sources and verify that (a) the quote literally contains the proposed term and (b) the source's domain assumptions match Lambda (e.g., typed vs. untyped lambda calculus).
- **Persistent downloaded website cache**: Store a local copy of every downloaded webpage or paper in `/home/kyle/.gemini/antigravity/brain/11468331-d5a3-40f8-93cf-2f590f1a054f/scratch/web_cache/` (never `/tmp`), and maintain the tab-separated mapping file `/home/kyle/.gemini/antigravity/brain/11468331-d5a3-40f8-93cf-2f590f1a054f/scratch/web_cache/index.txt` (`DATE<TAB>FILE<TAB>URL`). Before downloading any URL, check `index.txt` first so cached pages are never re-downloaded, and `grep` inside `web_cache/` to search already-downloaded pages for terms and quotes. Whenever a new webpage is downloaded, verify the file contains real page content (not an empty, rate-limited, or blocked response) and immediately append its `YYYY-MM-DD<TAB>filename<TAB>url` entry to `index.txt`.
- **Cross-domain reinforcement vs. collision**: Evaluate existing meanings in adjacent domains (C#/.NET, Rocq/Lean, Vintage Story lore, factory mods). Borrow terms when the outside meaning *reinforces* the concept (e.g., *conduit*, *let insertion*, *context*), and reject terms that *collide* confusingly (`IRNode` looking like a C# interface, `Extraction` colliding with Rocq/Lean code extraction, `Jonas Age` implying Jonas Falx's past era). Give concrete examples in the doc whenever a term could otherwise drift toward an unrelated domain (such as anchoring *block language* to Scratch and Blockly so it never drifts toward UX *design language*).
- **Terminology table lifecycle**: Keep verified URLs and verbatim one-sentence quotes directly inside Section 3's table while terminology is still evolving so agents stay honest and grounded. Once the terminology stabilizes, we will convert the table into a clean definition-style bullet list focused on the accepted terms.

### Diagram Rules
- Assume every diagram renders on an **8.5 × 11 in page with standard Google Docs margins** (~6.5 in wide) with **no text smaller than 12pt**. Avoid wide horizontal (`LR`) chains that shrink text to fit the page width; prefer compact vertical (`TD`) layouts when a diagram is warranted.
- Keep diagrams tightly focused: a few conceptual nodes with short labels (2–4 words). Never stuff long bullet lists or prose into diagram boxes, and never draw a trivial linear chain that just repeats a bullet list.
- Only add a diagram when it clarifies a relationship or flow better than prose.
- Never tag fenced code blocks containing literal Markdown or `<!-- ... -->` HTML comments with ```` ```markdown ```` (Antigravity renders ```` ```markdown ```` blocks as live Markdown by default, hiding comments); use ```` ```text ```` instead.

### Review Cadence
- **New sections**: Draft **1 to 5 pages** at a time, then pause for review. Do not advance to drafting brand-new chapters until the user asks to move forward.
- **Revisions & cross-cutting updates**: When revising based on comments, propagate agreed terminology, capitalization, and style rules consistently across the entire document, and feel free to proactively polish already-drafted sections the user has not reviewed yet (Git diffs in `vs-lambda-doc` make every edit easy to inspect or revert).

---

## 2. Author Writing Style Notes (From Gourmand, Haven, and Restaurant)

Studying your design docs for **Gourmand**, **Haven**, and **Restaurant** highlighted consistent patterns to match in `vs-lambda`:

- **Problem-first openings**: Start with *Purpose / Objective* and *Background* describing concrete Vintage Story gameplay tensions (early game vs. mid/late game, vanilla mechanics, and why existing mods or base-game loops leave a gap) before introducing the mod's mechanics.
- **Concrete walked examples**: Follow abstract rules immediately with a concrete player scenario (e.g., eating a fruit pie in Gourmand, or comparing two dishes in Restaurant) so the reader sees how the system plays before seeing the formal rules.
- **Explicit design rationale & anti-exploit thinking**: Explain *why* a rule exists in terms of player incentives and exploit prevention (e.g., why menu display cases apply accumulated rot on removal, why Gourmand has a death penalty, why Haven caps buildable plots).
- **Analytical balance over gut feel**: Model progression and balance quantitatively (piecewise curves, ratios, time targets, concrete examples) rather than saying a mechanic "just feels right."
- **Structured alternatives**: Use an *Alternatives Considered* pattern with **~~strikethrough headings~~** for rejected designs, stating concrete Pros/Cons or failure modes.
- **Ecosystem awareness**: Note how the mod interacts with or differs from popular Vintage Story mods (e.g., XSkills, A Culinary Artillery, Alchemy) and explicitly flag far-off ideas as reserved for future versions.
- **Voice**: Direct, plainspoken, definite engineering prose—short cohesive paragraphs (2–4 sentences each), no hedging ("we could maybe..."), no informal filler, and no adjective-stacking AI fluff. The opening 1–2 paragraphs of the document are the one place to bring genuine excitement so a programmer reading it wants to try the mod, while staying honest about the game and avoiding jargon unfamiliar to Vintage Story players.
- **Player-grounded problems**: When describing technical shortcomings (such as error reporting), connect them directly to what the player experiences in-game.

---

## 3. Execution Plan

1. **Phase 1 (Complete)**: Study Gourmand/Haven/Restaurant style, read `notes.txt`/`readme.md`/`docs/getting-started.md`, survey `src/`/`test/`/`resources/`, research Lean 4/WASM/security, populate the Implementation Notes Appendix, and draft **Checkpoint 1** (Outline, Purpose & Background, Overview, and Proposed Terminology) in `docs/lambda_design.md`.
2. **Phase 2 (Incremental Drafting — 1–5 pages per checkpoint)**: Draft each remaining section of `docs/lambda_design.md` one major topic at a time, pausing for review after each:
   - **Checkpoint 2**: Block Language & Conduit Graph *(drafted; under review)*
   - **Checkpoint 3**: Compilation Pipeline & Targeted Error Attribution (current Term Graph→AST→Rocq pipeline, `ExprNode`/`TermInput` hierarchy, + diagnostic improvements)
   - **Checkpoint 4**: Proof Assistant Backend: Rocq vs. Lean 4, Portability (WASM / .NET), and Server Security
   - **Checkpoint 5**: Game Design, Collectible & Gate Taxonomy, Age-by-Age Progression Pacing, and Skill Balance
   - **Checkpoint 6**: Missing Features & Future Roadmap (including factory pipes, runnable control programs, mandatory-progression companion mod, and graded dependent type theory)
3. **Phase 3 (Split & Check In)**: Split `docs/lambda_design.md` into a checked-in **Current Design** document in `vs-lambda/docs/` (removing the Implementation Notes Appendix) and a separate **Planned Changes** roadmap.
