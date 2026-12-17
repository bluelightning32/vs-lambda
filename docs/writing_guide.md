# Writing Guide & Workflow (`vs-lambda`)

This document captures our agreed rules, writing style, and workflow. I will re-read it whenever the conversation context is compacted so these rules are not lost.

---

## 1. Agreed Writing & Design Guidelines

### Target Audience
Write for a reader who:
- Knows the **Vintage Story** game.
- Has ~**3 years of .NET** experience.
- Has ~**1 year of functional programming** experience.

### Document Locations & Architecture
- **Working design doc**: `/home/kyle/vintage_source/vs-lambda-doc/docs/lambda_design.md` (in the `doc/design-draft` git worktree so VS Code shows native Git diffs on every edit), symlinked into `/home/kyle/.gemini/antigravity/brain/11468331-d5a3-40f8-93cf-2f590f1a054f/lambda_design.md` (and `writing_guide.md`). In chat updates, always link to the `.gemini` symlink path so clicking it opens Antigravity's rendered Artifact viewer with `+ Comment`.
- **Two strictly separated parts**:
  1. **Main Document (User-Reviewed)**: High-level design prose covering how the mod currently works alongside planned changes (clearly marking current behavior vs. planned changes). Once mature, we will split this into a checked-in **Current Design** doc in the `vs-lambda` git repo (`docs/`) and a separate **Planned Changes** roadmap.
  2. **Implementation Notes Appendix (Agent Reference)**: Placed at the end of `lambda_design.md`. Holds concrete source-code facts (files, classes, methods, data structures, edge cases) gathered from the codebase to prevent hallucinations. Source-code details stay out of the reviewed section by default; if you ask about specific class names or internals, I will promote only those relevant parts into the reviewed section. You do not need to review this appendix and will likely delete it from the final checked-in doc.

### Prose & Structure Rules (Main Document)
- **Progressive disclosure**: Open with big-picture purpose and overview, then build into deeper conceptual detail in later sections.
- **Prose first**: Explain ideas in coherent, connected prose. Use bullet lists and tables sparingly.
- **Paragraph craft**: Every sentence in a paragraph must belong together, and successive paragraphs in a section must build up a meaningful concept worth conveying.

### Diagram Rules
- Assume every diagram renders on an **8.5 × 11 in page with standard Google Docs margins** (~6.5 in wide) with **no text smaller than 12pt**. Avoid wide horizontal (`LR`) chains that shrink text to fit the page width; prefer compact vertical (`TD`) layouts when a diagram is warranted.
- Keep diagrams tightly focused: a few conceptual nodes with short labels (2–4 words). Never stuff long bullet lists or prose into diagram boxes, and never draw a trivial linear chain that just repeats a bullet list.
- Only add a diagram when it clarifies a relationship or flow better than prose.

### Review Cadence
- **New sections**: Draft **1 to 5 pages** at a time, then pause for review.
- **Follow-up revisions**: Keep edits targeted in response to your inline comments.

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
   - **Checkpoint 2**: Routing Graph & Visual Block Language (current behavior + renames)
   - **Checkpoint 3**: Compilation Pipeline & Targeted Error Attribution (current Term Graph→AST→Rocq pipeline + diagnostic improvements)
   - **Checkpoint 4**: Proof Assistant Backend: Rocq vs. Lean 4, Portability (WASM / .NET), and Server Security
   - **Checkpoint 5**: Game Design, Reward Taxonomy, Age-by-Age Progression Pacing, and Skill Balance
   - **Checkpoint 6**: Missing Features & Future Roadmap (including optional vs. required-progression companion mod)
3. **Phase 3 (Split & Check In)**: Split `docs/lambda_design.md` into a checked-in **Current Design** document in `vs-lambda/docs/` (removing the Implementation Notes Appendix) and a separate **Planned Changes** roadmap.
