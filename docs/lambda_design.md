# Lambda — Vintage Story Mod Design Document (Working Draft)

> [!NOTE]
> **Working Draft Scope**: This document combines **how `vs-lambda` currently works** with **planned design changes** (terminology updates, better error diagnostics, evaluating a Rocq-to-Lean 4 / WASM backend, missing features, and progression balancing). Once finalized, the current-design material will be split out and checked into the git repository, and the Implementation Notes Appendix at the end will be removed.

---

## Planned Document Outline

1. **Purpose & Background** *(drafted below)*
2. **Overview** *(drafted below)*
3. **Proposed Terminology** *(drafted below)*
4. **Conduit Graph & Visual Block Language** *(drafted below)* — How in-world blocks connect across typed channels (currently scopes, pattern matches, and term wires, extensible to future item/fluid pipes), maintain single-source spanning trees, propagate scope styling, and represent functions, matches, and applications.
5. **Compilation Pipeline & Targeted Error Attribution** *(planned)* — How the conduit graph is traced into a term graph, runs free-variable analysis and let-insertion into an AST, emits proof-assistant code with a source map, and how to replace fragile error-message regexes with programmatic subexpression attribution.
6. **Proof Assistant Backend: Portability, Security, and Rocq vs. Lean 4** *(planned)* — Evaluating installation friction, Windows/macOS/Linux bundling (native vs. .NET ports vs. WASM-in-.NET), and multiplayer server security against arbitrary code/filesystem access.
7. **Game Design, Progression Pacing, and Skill Balance** *(planned)* — Balancing Lambda tooling, hard and soft progression gates, and survival rewards across Vintage Story's ages, principled challenge/repetition modeling, and balancing non-programmer walkthroughs against programming skill expression.
8. **Missing Features & Future Roadmap** *(planned)* — Remaining early-access gaps (survival recipes for inscription blocks, primitive destruct block, port type inspection, solution-block consumption, fixpoints, term-checking puzzles) and the far-off required-progression companion mod.
9. **Appendix: Implementation Notes (Agent Reference)** *(populated below — not for review; delete before check-in)*

---

## 1. Purpose & Background

Lambda is a Vintage Story mod where players wire 3D logic contraptions checked by a real mathematical theorem prover. You collect values and functions—called **terms**—combine them on stone jigs, and eventually assemble multi-block **contraptions** to transform ordinary items through **inscription**. Under the hood, a proof assistant verifies every construction, so the crafting rules are not arbitrary game logic—they are genuine type theory you can build with your hands.

Most sandbox tech mods offer deep crafting trees, yet their rules are bespoke inventions. Even when a mod borrows terminology from mechanical or electrical engineering, the underlying mechanics are too simplified for real-world intuition to carry over. Building anything new means pausing play, opening the in-game handbook, and looking up a recipe that could never be deduced from first principles. Lambda plays by real rules instead: because its crafting system rests on actual functional programming, players who understand types and functions can deduce new crafting paths rather than looking everything up.

At the same time, Lambda is built for multiplayer servers where many players have never written a line of code. An official walkthrough provides a concrete, step-by-step recipe for every required item, so non-programmers can progress smoothly from start to finish. Meanwhile, players who know functional programming can put that knowledge to work right away: instead of following a single fixed recipe, they can combine whatever compatible terms they have into alternative solutions that reach the same goal faster. Keeping that skill expression genuinely rewarding without making the mod feel unfair or "programmers-only" is a core balancing goal.

The current early-access build already runs the core loop of function application, term destruction, and block-based inscription on top of the Rocq prover (formerly Coq). However, four major shortcomings hold it back—and drive the planned changes throughout the rest of this document:

- **Inventory clutter**: Terms currently drop from so many routine survival activities that they fill players' inventories, even for players who ignore the mod.
- **Incomplete survival progression**: Inscription blocks are still creative-only, and the reward curve across Vintage Story's ages is unfinished.
- **Difficult installation**: Players and server hosts must install Rocq separately, which proved especially painful on Windows.
- **Unhelpful error highlights**: When a beginner miswires a single block, Rocq often blames the entire function definition, lighting up the whole contraption as broken instead of pointing to the one block that needs fixing.

---

## 2. Overview

Lambda's gameplay unfolds across three progressively deeper crafting mechanics, each building on the same notion of typed terms.

In the early game, **function application** introduces players to combining terms. Currently, basic terms drop passively across many routine survival activities such as harvesting reeds, panning, and hunting; in the planned redesign, a small set of passive drops will remain to advertise that the mod is installed and seed a player's first crafts, while bulk term gathering moves to dedicated **Stone Age extraction** methods that keep terms accessible without cluttering inventories. Players load a function and a compatible argument into an **application jig**, and applying the two terms produces a new, reduced term item that can feed into further applications or craft early rewards.

In the mid game, **constructor destruction** lets players work in the reverse direction. Once a player has access to barrels and lambda trees, a **destruction jig** breaks compound values apart into their underlying constructor and arguments. Because several core constructors cannot be found directly in the world, destruction unlocks the building blocks needed for mid-game rewards.

In the mid-to-late game (currently a creative-mode preview), **visual inscription** scales the same ideas up into multi-block contraptions. The player places an item inside a **function block**, which displays the required type signature of an inscription recipe, and builds a 3D contraption of scopes, ports, wires, applications, and pattern-matching blocks that implements a function of that type. When the server's proof assistant confirms the contraption matches the required type, the input item transforms into the recipe output.

### System Architecture at a Glance

Behind those three mechanics sit three loosely coupled layers. The proof assistant runs only on the server, so game clients never need Rocq installed; only visual state, block labels, error messages, and error highlights sync back to the client.

The **world blocks and gameplay layer** owns the Vintage Story blocks, block entities, items, recipes, and dialogs. It handles player interactions, jig crafting, item rendering, and presenting error messages and block highlights in the world.

The **conduit graph layer** *(currently called `network`)* tracks how adjacent blocks connect across independent typed channels—currently scopes, pattern-match attachments, and term wires, and general enough to expand later to factory transport channels such as item and fluid pipes. For each connected component, it maintains a single-source spanning tree so every block knows which construct owns it, what color tint to display, and how values or resources flow across the layout.

The **compiler pipeline and proof checker layer** *(currently called `token`)* traces the conduit graph starting at the function block, builds a term graph, resolves scoping and shared subexpressions, and emits validated proof-assistant code alongside a source map back to block positions. It runs the proof checker asynchronously on a background thread and maps any reported errors back onto the blocks in the world.

Four planned themes cut across these layers in the later sections of this document: adopting clearer compiler and game-design terminology, replacing brittle error-message regexes with programmatic subexpression error spans, evaluating a migration from Rocq to Lean 4 (potentially bundled portably via WebAssembly or .NET), and designing a complete, optional age-by-age progression curve from the Stone Age through the Temporal Age.

---

## 3. Proposed Terminology

Several names chosen during the original rush collide with unrelated concepts (such as "network" colliding with Vintage Story's client-server networking, or "token" colliding with lexical tokens in a compiler). Adopting standard compiler, functional-programming, and game-design terms—paired with concise C#-idiomatic method and class names—makes both the design doc and future code much clearer.

**Capitalization convention**: In English technical writing, defined domain terms and Vintage Story collectibles (*contraption*, *conduit graph*, *term graph*, *application jig*, *function block*, *hard gate*, *survival reward*) are **common nouns**, not proper nouns. They stay **lowercase** in running prose (bolded or italicized on first introduction for emphasis, and capitalized only at the start of a sentence or in Title Case headings). Only true proper nouns (*Vintage Story*, *Rocq*, *Lean 4*), named progression eras (*Stone Age* through *Temporal Age*, matching standard English capitalization like *Bronze Age* and *Iron Age*), exact UI button labels (*Inscribe*), and actual PascalCase code identifiers (`ExprNode`) are capitalized mid-sentence.

| Current Name / Gap | Proposed Term (and Short Code Name) | Origin & Verified Usage | Why This Term Fits Better |
| --- | --- | --- | --- |
| Physical multi-block build *(unnamed)* | **contraption** | Standard sandbox/modding noun | Names the physical 3D arrangement of Vintage Story blocks, ports, wires, and slotted items in the world—distinct from the **conduit graph** (its live face-connectivity state) and the **term graph** (the compiler IR traced from it). |
| **Network** (`Scope`, `Match`, `Term` networks) | **conduit graph** with typed **channels** (`scope`, `match`, `term`, plus future `item`/`fluid` pipes) | Coined for Lambda (borrows *conduit* from factory/tech mods) | Avoids confusion with client-server networking and avoids implying dynamic packet pathfinding ("routing"), while naturally covering wires, scope frames, and future item/fluid pipes sharing block faces. |
| **Token** / **Token Graph** | **term graph** / **`ExprNode`** *(avoids `IRNode`, which looks like a C# interface)* | **term graph: Standard** ([Wikipedia: Term graph](https://en.wikipedia.org/wiki/Term_graph)): *"Term graphs are a more powerful form of representation than expression trees because they can represent not only common subexpressions but also cyclic/recursive subexpressions."* (`ExprNode` coined for C#) | In compilers, a *token* is a flat lexer unit, not an expression graph node. **Term graph** covers shared nodes and binder back-edges/cycles, while `ExprNode` fits all AST/graph nodes (including `Case` branches and let-anchor sites, examined further in Section 5) without an `I...` interface prefix. |
| `Process` (`""` stage) | **graph tracing** (`Trace`) | Coined for Lambda | Avoids colliding with Rocq/Lean 4 code `Extraction` or text parsing, and describes tracing wires, ports, and scopes outward from the function block to build the term graph. |
| `CollectConstructParameterParents` (`.parameters`) | **free-variable analysis** (`FindFreeVars`) | **Standard** ([UT Austin CS 378H Compiler Briefings](https://www.cs.utexas.edu/~sidchat/cs378h/lo5-feature-briefings.pdf)): *"The hard parts are free-variable analysis under arbitrary nesting, capture-by-value vs. capture-by-reference for mutable variables (which interacts with sharing semantics), and stack vs. heap allocation for non-escaping closures."* | Standard compiler term for computing which enclosing parameters each subgraph references, paired with a short verb for code. |
| `ScopeUnused` (`.unusedscoped`) | **orphan anchoring** (`AnchorOrphans`) | Coined for Lambda *(text-based languages already place unused `let`s inside a written scope; only a visual graph language has to compute a lexical scope for unconnected subgraphs)* | Concise 2-word name clarifying that unconnected subgraphs are anchored into unused `let` bindings inside the deepest scope binding their free variables so they still participate in type checking and type inference. |
| `ScopeMultiuse` (`.scoped`) | **let-insertion** (`InsertLets`) | **Standard** — [Kiselyov & Yallop, arXiv:2201.00495](https://arxiv.org/abs/2201.00495): *"Let insertion in program generation is producing code with definitions (let-statements)."* (outputs an **AST**, [Wikipedia: Abstract syntax tree](https://en.wikipedia.org/wiki/Abstract_syntax_tree): *"An abstract syntax tree (AST) is a data structure used in computer science to represent the structure of a program or code snippet."*) | Standard functional-compiler term for hoisting shared term-graph nodes into `let`-bindings at their lowest common ancestor so the graph becomes a printable **AST**. |
| `CoqEmitter` | **code generator** (`CoqCodeGen`) + **source map** (`SourceMap`) *(planned split into two classes)* | **Standard** — [Wikipedia: Code generation (compiler)](https://en.wikipedia.org/wiki/Code_generation_(compiler)): *"In computing, code generation is part of the process chain of a compiler, in which an intermediate representation of source code is converted into a form that the target system can readily execute."* and [web.dev: What are source maps?](https://web.dev/articles/source-maps): *"Source maps are a crucial tool in modern web development that make debugging significantly easier."* | Separates backend-specific syntax printing from generic `(line, col) -> ExprNode` offset tracking so Rocq and a future Lean 4 backend can share the same `SourceMap`. |
| `CoqSanitizer` | **input validator** (`CoqValidator`) | **Standard (security)** — [MDN: Input validation](https://developer.mozilla.org/en-US/docs/Web/Security/Defenses/Input_validation): *"We can distinguish two types of input validation: syntactic validation, which checks that input is in the correct format."* / *"semantic validation, which checks that the content of the input is within expected bounds."* | Framed at the proof-assistant boundary: validates the generated program as **input to Rocq/Lean** (applying both syntactic format rules and command/import allowlists, and rejecting rather than mutating), including forward-looking protection if players can type restricted expressions directly onto term items. |
| All Lambda-specific crafting/storage collectibles *(unnamed)* | **Lambda tooling** *(blocks and items)* | Coined for Lambda *(uses Vintage Story's **collectible** distinction between placeable **blocks** and inventory/droppable **items**)* | Covers all blocks and items used solely to store, extract, combine, or wire terms—jigs, contraption blocks, reagents like destruction fluid, the primitive term storage basket, and the planned searchable term tool—as distinct from **term** items themselves (the values/functions being manipulated) and **survival rewards**. |
| Bottleneck collectibles that unlock/accelerate Lambda tiers | **hard gates** and **soft gates** | **Standard (game design)** ([The Level Design Book: Gates](https://book.leveldesignbook.com/process/layout/typology/gates)): *"Hard gate: players must always complete the encounter with no shortcuts (e.g. wait until a timer elapses, defeat all enemies, loot a key from a defeated boss)"* / *"Soft gate: can potentially exit early, but must usually complete the encounter (e.g. exit mechanism requires staying in a vulnerable position, so most players clear the arena first)"* | Specifically names the difficult-to-produce bottleneck blocks or items that structure Lambda's tech tree—either mandatory unlocks (*hard gates*, such as destruction fluid + destruction jig for pure constructors) or major friction-reducers (*soft gates*, such as expanded term storage). |
| Collectibles that help vanilla survival | **survival rewards** *(blocks and items spanning vertical and horizontal progression)* | *survival rewards*: Coined for Lambda; **vertical / horizontal progression: Standard** ([Engadget: MMO Mechanics](https://www.engadget.com/2014-02-05-mmo-mechanics-comparing-vertical-and-horizontal-progression.html)): *"Vertical progression places an emphasis in strengthening the equipment at your disposal rather than applying the equipment differently or using alternative gear or abilities to succeed at various scenarios."* / *"Traditional gearing or leveling is commonly described as a vertical climb, while wider choice-based progression is more often expressed as a non-linear journey."* | Separates blocks and items that reward the player in ordinary Vintage Story survival (vertical gear/yield upgrades and horizontal processing/utility options) from **Lambda tooling** and **terms**. |
| Post-Steel late-game stage | **Temporal Age** | Coined for this doc *(covers the post-Steel Vintage Story endgame built around temporal gears and [Jonas parts](https://wiki.vintagestory.at/Jonas_part): *"Jonas parts and Jonas sub-assemblies are rare technological components that are used to craft advanced Jonas parts and devices such as rift ward, resonator, night vision mask, base return teleporter and terminus teleporter."*)* | Fits cleanly into the Stone Age → Steel Age → Temporal Age progression without sounding like Jonas Falx's historical era before the player awakens. |

*(In subsequent sections of this working draft, we follow the capitalization convention above and note legacy code names on first reference where helpful.)*

---

## 4. Conduit Graph & Visual Block Language

To let players build functions out of blocks in 3D space, Lambda needs a layer that understands which blocks are logically connected before the compiler ever runs. In the current codebase this subsystem is called the `network` layer; going forward, this document refers to it as the **conduit graph**.

### 4.1 Typed Channels and Multi-Point Faces

A single inscription contraption weaves together three distinct kinds of spatial relationships: colored frames that define lexical scopes, structural links that attach pattern-matching cases to a `match` block, and wires that carry terms from producers to consumers. If every block could participate in only one global graph, players would constantly need empty air gaps to prevent a scope wall from short-circuiting a wire or a neighboring nested scope.

To avoid that clutter, the conduit graph separates connections into independent **channels**—currently **scope**, **match**, and **term**. A single block can host multiple logical nodes on different channels at once, and two adjacent blocks only connect where they expose matching channels on opposite faces.

Connectivity is also finer-grained than whole block faces. Each of a block's six faces exposes five distinct contact points: the **face center** plus its four **border edges** (up, down, left, right). Wires and ports connect through face centers, while scope outlines and nested double-scope blocks connect along border edges. Because border edges are matched symmetrically across adjacent faces, two nested scopes can run right beside each other—even sharing a single double-scope block—without merging their channels.

### 4.2 Single-Source Spanning Trees and Incremental Propagation

Every connected component on a channel obeys one strict rule: it may have **at most one source**. A function block is the source of its scope channel; a match block is the source of its match channel; a parameter port or application output is the source of its term wire channel. Whenever a player tries to place a block or attach a wire that would bridge two different sources on the same channel, placement is rejected immediately with a conflicting-sources error. Enforcing this rule at placement time prevents ambiguous wiring before the player ever clicks Inscribe.

To enforce that rule quickly and tell every block which source owns it, the conduit graph maintains a **spanning tree** rooted at each source. Every connected node stores its owning source, its inherited scope type, the edge pointing back toward its parent (upstream toward the source), and an integer **propagation distance** starting at `0` at the source. When a new block is placed next to an already-connected neighbor, it adopts that neighbor's source and scope and sets its distance to the parent's distance plus a default step of `10`.

Using a default step of `10` instead of `1` creates a symmetric **distance slack band** of `10 ± 9` (a child remains valid as long as its distance stays between `1` and `19` greater than its parent's). Suppose a player adds a shortcut wire to a loop or breaks a middle block so traffic reroutes slightly shorter or longer: because downstream nodes usually remain within `[parent + 1, parent + 19]`, distance updates stop after a few local hops instead of rippling across the entire contraption.

When a player breaks a connected block, any neighbor whose parent pointed into the broken block is marked disconnected (infinite distance) and placed on both a propagation queue and a deferred **ejection** set. Connected neighbors around the gap are queued to expand first—if an alternate path around a loop still exists, the spanning tree heals itself through those neighbors and updates the affected nodes' parents. Only after the propagation queue for that source drains completely does the manager process the ejection set, clearing any nodes that are still unreachable back to an unconnected state.

All propagation runs on the server (clients simply receive synced node state for rendering and tooltips). Updates advance incrementally on the server's main thread rather than blocking in one unbounded loop, and pending queues are persisted with the world save so an in-progress propagation resumes cleanly across restarts.

### 4.3 Visual Feedback, Ports, and Auto-Connecting Wires

Because a contraption can nest functions inside match cases inside outer functions, players need immediate visual confirmation of which scope owns each block. Whenever a node inherits a scope type—**function**, **case**, **forall**, or **match-in**—the client tints the block's base textures with that scope's color overlay and caches the resulting mesh keyed by the block's active scope combination. Looking at a contraption, a player can immediately see a blue outer function frame containing an orange case frame, and any uncolored block stands out as disconnected from its scope.

Rather than forcing players to craft separate directional variants for every possible input/output face combination, Lambda uses **ports** placed as decor onto existing block faces. Right-clicking an out port or in port onto an eligible face dynamically activates a directional term-channel node on that face (turning a scope wall into a parameter port or result port, or enabling inputs and outputs on an application or match block) while keeping the port flush against the block.

**Wires** use auto-connect behavior when placed: they first link toward the face the player clicked (or the player's facing direction if unattached) and then automatically connect to any other compatible adjacent term-channel faces—skipping any neighbor whose source would conflict with the wire's existing source. Breaking a wire or neighbor automatically prunes the now-dangling edge so the visual wire mesh always matches the live conduit graph.

### 4.4 The Visual Block Language

Built on top of those three channels, the visual language provides five core block constructs that map onto dependently typed functional programming:

| Construct Block | Channels Used | Role in the Visual Language |
| --- | --- | --- |
| **Function** *(or Puzzle)* | scope (source), term (optional output, parameter, result) | Defines a `fun ... => ...` abstraction. When holding an inscription recipe item, acts as the top-level **puzzle** whose type signature must be satisfied. |
| **Forall** | scope (source), term (output, parameter, result) | Defines a dependent function type (`forall ... , ...`) when a contraption needs to construct a type expression explicitly. |
| **Match** | match (source), term (input, output) | Pattern-matches on an inductive value arriving at its input port and emits the result on its output port. |
| **Case** *(and **MatchIn**)* | match (member), scope (source), term (parameters, result) | Attaches to a match block's match channel. A **case** block holds a constructor item (such as `pair`) and opens a scope binding that constructor's arguments; **match-in** specifies an explicit dependent `in ... return ...` clause when type inference needs help. |
| **Application / Constant** | term (optional applicand, argument, output) | Applies a function to an argument. Its single inventory slot doubles as a **constant**: with no input ports it outputs its slotted term directly; with one input port open, its slotted term fills the missing applicand or argument. |

Because visual blocks do not require players to type variable names, parameter order must be unambiguous from geometry alone. Any scope that binds parameters—a function, forall, case, or match-in—sorts its parameter ports **left-to-right, then top-to-bottom** relative to the construct block's front face. This lets players arrange parameters across one or more rows on a scope wall and read their order directly like lines of text.

To see how a contraption comes together in practice, consider the swap puzzle `forall A B, A * B -> B * A` (shown in [swap-and-solution.png](../../../vs-lambda/screenshots/swap-and-solution.png)). Placing the recipe's input item into a function block displays that target signature on top and tints its connected scope frame blue. Along the blue frame, three out ports bind the parameters `A`, `B`, and `ab : A * B` in left-to-right order, while a single in port receives the function's final result.

To deconstruct and swap `ab`, a wire carries `ab` into a match block whose match channel connects to a case block holding the `pair` constructor. That case block opens an orange inner scope with two out ports—receiving the pair's first and second elements—and an inner result in port. Inside the orange scope, two curried application blocks rebuild the pair in reverse order: the first holds `pair` in its inventory and takes the second element on its argument port, wiring its partially applied output into the second application block's applicand port; the second takes the first element and wires the completed `B * A` pair out through the case and match blocks to the function's result port.

### 4.5 Planned Extensions

Two planned changes build directly on this layer without altering its core spanning-tree design:

- **Generalizing to factory transport pipes**: Because the conduit graph is already channel-typed and supports single-source directional spanning trees, the same machinery can later drive **item pipes** and **fluid pipes** between persistent contraptions and vanilla processing blocks (for example, feeding term stacks into constant blocks or moving crafted outputs to storage). Whether factory automation should integrate with Vintage Story's native mechanical power or introduce electricity is left as an open design trade-off in Section 8.
- **Multi-stack ergonomics**: Under the planned *at-most-one-term-out* conservation rule (Section 7), players will run the same contraption repeatedly rather than rebuilding it once. Application/constant blocks will accept **stacks** of consumable terms (consuming one per inscription), and the function block's single slot will split into separate **input** and **output** stacks so players can batch-process items without reloading every block by hand.

### 4.6 Alternatives Considered

#### ~~Recomputing the whole conduit graph on every block edit~~
Walking the entire connected component with a fresh breadth-first search whenever a player places or breaks a block would be simpler to write than maintaining propagation distances and deferred ejection queues.

- **Pros**: No per-node parent pointers or distance fields to keep consistent; no saved queue state.
- **Cons**: Breaking a wire on a large contraption (or a future factory pipe network) would force a full synchronous traversal on the server's main thread, causing lag spikes on multiplayer servers and preventing single-step in-game debugging of propagation bugs.

#### ~~One channel per block~~
Restricting each block to a single channel and connecting only across full block faces would simplify block definitions and eliminate per-face contact points.

- **Pros**: Simpler adjacency checks and fewer JSON block properties.
- **Cons**: Nested scopes (like a case inside a function) could never touch without merging, and wires could not pass through scope boundaries cleanly, bloating even simple 2-argument puzzles into sprawling, hard-to-read 3D builds.

---

## 5. Compilation Pipeline & Targeted Error Attribution
*(Planned for Checkpoint 3 — will cover:*
- *Graph tracing (`Trace`), free-variable analysis (`FindFreeVars`), orphan anchoring (`AnchorOrphans`), let-insertion (`InsertLets`) via union-find ancestor tracking, and code generation + source maps (`CoqCodeGen` + `SourceMap`).*
- ***`ExprNode` hierarchy & `TermInput` naming decision**: Explain in full context how `Token` (`ExprNode`) currently branches into `Case` (a match arm `| ctor ... => ...`, not a standalone term), `TermInput` (a wrapper slot representing every grammar position where local `let` bindings may be spliced before an expression—either inlining a single-use value or referencing a `let`-bound name), and `TermSource` (`Parameter` and `ConstructRoot` subclasses `App`, `Constant`, `Function`, `Match`, `Forall`, `MatchIn`), and evaluate renaming `TermInput` to a clearer name such as **`LetSite`** or **`BindSlot`** once that background is laid out.*
- *The current Rocq error-span problem and regex heuristics, and programmatic subexpression attribution alternatives in Rocq/Ltac2 vs. Lean 4.)*

---

## 6. Proof Assistant Backend: Portability, Security, and Rocq vs. Lean 4
*(Planned for Checkpoint 4 — will cover current `coqc` process integration and `CoqSanitizer`, Windows/macOS/Linux distribution pain points, evaluating Lean 4 .NET ports vs. Rocq/Lean 4 compiled to WASM running inside a .NET WASM runtime like Wasmtime, and multiplayer server security against filesystem/arbitrary-code exploits without relying on OS-specific sandboxes.)*

---

## 7. Game Design, Progression Pacing, and Skill Balance
*(Planned for Checkpoint 5 — will cover:*
- *Fixing the early-game inventory flood by limiting passive survival term drops to a small teaser set and shifting most term acquisition to intentional, Stone-Age-accessible Lambda extraction mechanics.*
- *A dedicated term-storage & placement tool (working names: "Cursor" / "Pointer" / "IDE" / "Term Palette" / "Context") equipped via the character dialog rather than consuming an inventory slot, opened via hotkey with search, holding hundreds of terms (and possibly construct blocks), and slotting terms directly into constant blocks—tiered from a primitive, smaller, non-searchable early-game version up to full late-game upgrades.*
- *Progressive extraction unlocks (random early terms → term-to-type conversion, type-to-destructor/induction-principle conversion, and type-to-random-constructor conversion) paired with a difficulty-ranked puzzle curriculum that gradually teaches both mod mechanics and functional programming.*
- *The **at-most-one-term-out** conservation rule (preventing trivial duplication, keeping terms valuable, and driving purposeful repetition), paired with reusable construct blocks that hold **stacks** of consumable terms (consuming one per craft), a **split input/output slot** Function Block supporting repeated crafts and batch recipes (e.g., 32 firewood → super firewood) with tunable crafting times, and persistent base layouts paving the way for future factory automation.*
- *Balancing Mod-Internal Gates (Hard Gates and Soft Gates) vs. Survival Rewards (vertical and horizontal progression), principled challenge & repetition modeling, an age-by-age pacing plan from Stone Age through the Temporal Age (slight Stone upfront cost → Copper break-even → slight Bronze speedup → ~30% Iron speedup → Steel automation payoff → late-game Lambda content), and balancing non-programmer walkthroughs against programmer skill expression.)*

---

## 8. Missing Features & Future Roadmap
*(Planned for Checkpoint 6 — will cover:*
- *Remaining early-access items from `readme.md` such as survival recipes for inscription blocks, primitive destruct block, port type inspection, term-checking puzzles, and fixpoints.*
- *Player-authored restricted Rocq/Lean term expressions typed directly onto term items (relying on the input validator to block escapes when embedded into jigs or contraptions).*
- *Factory automation linking persistent puzzle contraptions via item and fluid transport pipes built on the conduit graph, plus weighing Vintage Story's native mechanical power vs. adding electricity.*
- ***Runnable control programs**: Compiling proven Lean 4 functions to efficient .NET (e.g., via `lean2il` / Lean-to-.NET extractors) so player contraptions actually process inputs and control machines at runtime rather than only type-checking. Must evaluate server security and solve the "Minecraft Redstone gimmick" problem (where contraptions like automated doors are decorative rather than saving meaningful progression time)—for example, via a **temperature-sensitive oven/firepit/furnace/forge** that accepts a control program to hold narrow temperature ranges automatically instead of tedious manual fuel babysitting (similar to the heating plate in Probably Stolen, except earned by programming the controller rather than buying a module). Also evaluate the extra development cost of in-game runtime debugging tools and how to preserve the balance goal where programming skill helps without being mandatory.*
- *The far-off companion mod making Lambda progression mandatory for vanilla milestones.*
- *Far-off research into **graded dependent type theory** to model linear crafting resources—such as copper nuggets, charcoal, and reusable tools like crucibles—directly as typed functions without allowing item duplication, noting open problems around error messages, modeling time as an input, and function reuse vs. termination checking.)*

---

## Appendix: Implementation Notes (Agent Reference — Delete Before Check-In)

*This appendix records concrete codebase and research facts gathered during Phase 1 so the main document stays accurate without leaking source details.*

### A. Codebase Structure (`src/`, `resources/`, `test/`)
- **Solution**: `lambda.slnx` contains `src/lambda.csproj`, `storytest/src/storytest.csproj` (git submodule), `test/test.csproj` (88 MSTest tests), and `zip/zip.csproj`.
- **Three main systems** (per `notes.txt` & source survey):
  1. **VS Game Objects** (`blockbehaviors/`, `blockentities/`, `blockentitybehaviors/`, `blockentityrenderers/`, `blocks/`, `collectiblebehaviors/`, `gui/`, `items/`, `patches/`, `InscriptionSystem.cs`, `CoreSystem.cs`).
  2. **Spatial Circuit (`src/network/`)**:
     - `NetworkType`: `Placeholder = 0`, `Match = 1`, `Scope = 2`, `Term = 3`.
     - `Scope`: `None = 0`, `Function = 1`, `Case = 2`, `Forall = 3`, `Matchin = 4` (encoded in 3 bits per textured node for mesh/texture cache keys via `BlockNodeTemplate.GetTextureKey`, tinted with `EnumColorBlendMode.ColorBurn`).
     - `Manager` maintains per-source `SourcePendingUpdates` (`SortedSet<NodeQueueItem>` ordered by `PropagationDistance` + `HashSet<NodePos> Ejections`), serialized via ProtoBuf.
     - Single-source spanning tree invariant: `NodeTemplate.CanPlace` rejects placement with `"conflictingsources"` if two distinct sources would connect.
     - Distance slack band: `_distanceIncrementVariance = 18` (`MinDistanceIncrement = 1`, `DefaultDistanceIncrement = 10`, `MaxDistanceIncrement = 19`), minimizing cascade updates on local reroutes.
     - Removal sets disconnected nodes to `InfDistance`, enqueues connected neighbors to attempt reconnection, and only runs `EjectIfDisconnected` once the propagation queue for that source empties.
     - Block template subclasses registered in `Manager`: `BlockNodeTemplate`, `ScopeTemplate`, `FunctionTemplate`, `AppTemplate`, `MatchTemplate`, `CaseTemplate`, `MatchInTemplate`, `ForallTemplate`.
     - Contact points (`Edge` enum): 30 directional edges = 6 faces × 5 points (`Center`, `Up`, `Down`, `Left`, `Right`) plus `Edge.Source = 31`; `EdgeExtension.GetOpposite` mirrors horizontal left/right across opposite faces while preserving up/down.
     - `AutoStepManager`: schedules incremental `Step()` callbacks via `Api.Event.EnqueueMainThreadTask(..., "lambdanetwork")` unless `SingleStep` debug mode is enabled; caches parsed `BlockNodeTemplate`s in `ObjectCacheUtil` under `"lambda-properties"` keyed by `(JsonObject, occupiedPorts, connectFaces)`.
     - `AutoConnect` block behavior: connects newly placed wires to preferred clicked/facing face first, then all other compatible faces (unless `singleConnect` is set), blocking conflicting sources and pruning edges on neighbor change/break.
     - `Port` block behavior (inherits `BlockBehaviorDecor`): delegates placement onto a parent block entity implementing `IAcceptPort`, activating `DirectIn` / `DirectOut` ports dynamically via `occupiedPorts` bitmask (3 bits per face).
     - `AppTemplate` dual role: emits a bare `Constant` if neither applicand nor argument port is attached; otherwise emits `App` and fills whichever input port is unattached with a `Constant` from the block's inventory term.
     - Debug chat commands registered in `NetworkSystem`: `/debug <name> togglesinglestep|pending|step`.
  3. **Compiler Pipeline & Coq Integration (`src/token/`)**:
     - `Token` hierarchy: `Case`, `TermInput` (anchor site where `let` bindings can be emitted; holds `Value` and `_anchored` list), `TermSource` (`Parameter`, `ConstructRoot` → `App`, `Constant`, `Function` → `Puzzle`, `Match`, `Forall`, `MatchIn`).
     - `ParameterList`: orders parameters spatially via `TokenComparer(constructFace)` (left-to-right, top-to-bottom relative to construct face).
     - `TokenEmitter`:
       - `Process(start)`: iteratively calls `BlockNodeTemplate.Emit` using `_prepared` dict + `_pending` stack (`_pendingSources` dedup); test overload shuffles `_pending` randomly and asserts `VerifyInvariants()` to guarantee order-independence.
       - `PostProcess()` runs 4 phases (optionally dumping Graphviz `.dot` files when `GRAPHVIZ` env var is set):
         1. Raw graph (`""`)
         2. `CollectConstructParameterParents()` + `ReverseEdges()` (`.parameters`) — computes free `Parameter`s referenced by each unreferenced `ConstructRoot` (memoized for multi-use constructs; detects cycles).
         3. `ScopeUnused()` (`.unusedscoped`) — anchors unreferenced roots onto `Parameter` nodes (via `target.AddAnchor(p)`) as deep as possible, prioritizing non-main unreferenced roots before `_main`.
         4. `ScopeMultiuse()` (`.scoped`) — uses `AnchorPoint` (a union-find / path-compressed tracker created per `TermInput`) to find the lowest common ancestor `TermInput` of every `ConstructRoot` with `IncomingEdgeCount > 1` and attaches it to `_anchored` for `let`-emission.
     - `CoqEmitter`: wraps a `StreamWriter` (via `BlockStreamFlush`), assigns unique identifiers (`_tokenNames` / `_nameToToken`), tracks `_lineOffsets` and `_ranges` (`(Start, Token)`), deduplicates `Require Import`s, and supports binary-search `FindOverlapping(startLine, startCol, endLine, endCol)` to map error byte spans back to `Token`s (and then via `Manager.ConvertErrorLocations` to `BlockPos`es).
     - `CoqSanitizer`: finite-state character scanner allowing only ASCII, specific operators, allowlisted commands (`Definition`, `Check`, `Goal`, plus `Ltac2` / `Require` / `From`), and an explicit `AllowedImports` list (`Coq.Lists.List`, `Coq.Reals.Reals`, `Coq.ZArith.ZArith`, `Ltac2.{Ltac2,Message,Constr,Constructor,Printf}`). Blocks `Drop`, `Redirect`, `Cd`, `Ltac2 @ external`, `Locate File`, `Extraction`, etc.
     - `CoqSession`: writes temp `.v` files to `_config.CoqTmpDir`, runs `CoqSanitizer.Sanitize`, spawns `coqc` process (timeout 600s) for three operations:
       1. `ValidateCoq(TokenEmitter)` — emits `Definition puzzle ...` and parses `File "...", line N, characters A-B:` errors. Has a regex special-case (`ParseUnresolvedParameterType`) to narrow Coq's whole-expression "unresolved implicit arguments" error back to a single parameter token by looking up its generated name in `CoqEmitter.GetTokenByName`.
       2. `GetTermInfo(pos, imports, term)` — runs embedded `Ltac2` script (`get_info open_constr:(...)`) returning `(type, cbn-reduced term, kind [constructor/inductive/sort/prod/unknown], is_function)` parsed via regex.
       3. `GetDestructInfo(pos, imports, term)` — runs embedded `Ltac2` script (`destruct_term (Std.eval_hnf open_constr:(...))`) returning constructor + arguments list; has version-specific regexes (`ParseLtac2Error_8_20_1` vs `ParseLtac2ErrorOld`) showing Ltac2 output instability across versions.

### B. Current Gameplay Items, Jigs & Recipes
- **Jigs**:
  - `ApplicationJig` (2 slots: applicand + argument): constructs an in-memory `App(Constant, Constant)` token, calls `CoqSession.GetTermInfo` on `TyronThreadPool`. On error, ejects slot 1 back into the world. Triggered by hammer hits or drop-crafting (grooved cobblestone + 3 sticks support + cobblestone slab + 3 sand/gravel).
  - `DestructionJig` (slot 0 liquid `ItemSlotLiquidOnly` + slot 1 term): requires 5L destruction fluid; calls `CoqSession.GetDestructInfo`. On error, renders red error liquid mesh without consuming fluid. On success, turns fluid into water; hammering/drop-crafting spawns constructor (stripping implicit arguments via `Term.GetImplicitArguments` when `@`-prefixed) and argument terms.
- **FunctionContainer** (inscription block entity):
  - Single inventory slot matched against `InscriptionSystem` recipes (`recipes/inscription/cobblestone.json`: 9 progressive puzzles from `A -> A` up to `(A*B)*C -> A*(B*C)`; `recipes/inscription/stick.json`: `A*B -> B*A` turning stick into pine plank).
  - Runs `TokenEmitter.Emit()` on main thread, then `PostProcess()` + `CoqSession.ValidateCoq()` on `TyronThreadPool`, respects recipe `ProcessTime`, highlights error blocks via `Api.World.HighlightBlocks(..., MultiblockStructure.HighlightSlotId, ...)` + spawns particles when `< 5` error blocks.
- **Existing Non-Term Rewards / Utility Items** (from `docs/getting-started.md` & `recipes/`):
  - `termstorage` (Stone Age basket as large as a chest, terms only)
  - `pan-enhanced` (crafted with `(3, 12, 5)`: +100% copper nugget drop chance / ~30% total, +200% sphalerite / 6% total)
  - `treeseed` (Lambda tree seed, crafted with walnut seed + `(pair, S)`, or wild near acacia; tree seed duplication recipe usable once per seed)
  - `fireclayconverter` (converts blue clay + neighbors to fire clay)
  - `sealant` + `paintbrush` (needs `3 :: nil` + 10L sap in barrel; boosts charcoal pit yield up to +30%)
  - `metalglue` (needs `inl 3 :: inr (2, tt) :: nil`; repairs tools in crafting grid at half metal cost)
  - `denaturedterm` (cooked unwanted terms in firepit; weak emergency fruit satiety)

### C. External Research Findings (For Later Sections)
- **Lean 4 .NET Ports**: No full native .NET/C# port of the Lean 4 compiler/elaborator/kernel exists (`lean2il` / "Lean to .NET" only compiles proven Lean functions *out* to .NET IL, not running Lean's elaborator inside .NET).
- **WASM-in-.NET (Portable Bundling & Sandboxing)**:
  - Both **Lean 4** (`lean4-wasm-in-browser`, `@live-codes/lean-wasm`) and **Rocq** (`jsCoq` / OCaml-to-WASM) have WebAssembly compilation paths, though Lean 4's C/C++ runtime + standard `.olean` precompiled core makes WASI compilation a real engineering task (memory footprint & startup latency matter).
  - **Wasmtime .NET SDK (`Wasmtime` NuGet)** embeds Bytecode Alliance's Wasmtime inside .NET on Windows, macOS, and Linux with capability-based WASI isolation: a WASI module literally cannot touch the host filesystem or network unless the .NET host explicitly grants a preopened directory.
- **Lean 4 Security**: Lean 4 is a full general-purpose language with `IO.FS`, process spawning, and metaprogramming executed *during elaboration* (`#eval`, macros, elaborators, `initialize`). It has **no built-in sandbox**; securing untrusted Lean code requires either a strict surface-syntax sanitizer (blocking `import`, `#eval`, `macro`, `elab`, `syntax`, `initialize`, `unsafe`, `extern`, etc.) AND/OR an external sandbox (OS sandbox or WASI capability sandbox), or separating elaboration from a pure kernel checker (`lean4checker`).
- **Lean 4 Error Spans**: Lean 4's elaborator tracks `Syntax` + `SourceInfo` per subexpression and exposes machine-readable LSP diagnostics (`Lean.Lsp.DiagnosticWith` with 0-indexed `range` `{start, end}` and `fullRange?`) pointing directly at the offending argument/subterm rather than whole definitions—making block-level error attribution substantially more precise and programmatic than regexes over `coqc` stderr.
- **Vintage Story Ages Reference**: Community progression checklist (`r/VintageStory/comments/1vaqys1/i_made_a_progression_checklist_for_every_age/`) covers Stone → Copper → Bronze → Iron → Steel (plus late-game Jonas tech).
