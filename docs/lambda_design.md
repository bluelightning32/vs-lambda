# Lambda — Vintage Story Mod Design Document (Working Draft)

> [!NOTE]
> **Working Draft Scope**: This document combines **how `vs-lambda` currently works** with **planned design changes** (terminology updates, better error diagnostics, evaluating a Rocq-to-Lean 4 / WASM backend, missing features, and progression balancing). Once finalized, the current-design material will be split out and checked into the git repository, and the Implementation Notes Appendix at the end will be removed.

---

## Planned Document Outline

1. **Purpose & Background** *(drafted below)*
2. **Overview** *(drafted below)*
3. **Proposed Terminology** *(drafted below)*
4. **Block Language & Conduit Graph** *(drafted below)* — How players express typed functions in 3D using scopes, ports, wires, and construct blocks, and how the live conduit graph tracks block connections across typed channels (currently scopes, pattern matches, and term wires, extensible to future item/fluid pipes).
5. **Compilation Pipeline & Targeted Error Attribution** *(planned)* — How the conduit graph is traced into a term graph, runs free-variable analysis, floating-term binding, and let insertion into an AST, emits proof-assistant code with a source map, and how to replace fragile error-message regexes with programmatic subexpression attribution.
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

In the early game, **function application** introduces players to combining terms. Today, basic terms drop passively across many routine survival activities such as harvesting reeds, panning, and hunting. In the planned redesign, only a few passive drops will remain to advertise the mod and supply initial crafts. Bulk term gathering will move to dedicated **Stone Age extraction** methods instead, keeping terms accessible without cluttering inventories.

Once players have a few terms, they load a function and a compatible argument into an **application jig**. Applying the two terms produces a new, reduced term item. That output term can feed into further applications or serve directly as an ingredient alongside ordinary materials in grid and barrel recipes. For example, combining a specific tuple term with a wooden pan crafts an enhanced pan.

In the mid game, **constructor destruction** lets players work in the reverse direction. Once a player has access to barrels and lambda trees, a **destruction jig** breaks compound values apart into their underlying constructor and arguments. Because several core constructors cannot be found directly in the world, destruction unlocks the building blocks needed for mid-game rewards.

In the mid-to-late game (currently a creative-mode preview), **visual inscription** scales the same ideas up into multi-block contraptions. The player places an item inside a **function block**, which displays the required type signature for an inscription recipe. Around that block, the player builds a 3D contraption of scopes, ports, wires, applications, and pattern-matching blocks to implement a function of that type. When the server's proof assistant confirms the contraption matches the required type, the input item transforms into the recipe output.

### System Architecture at a Glance

Behind those three mechanics sit three loosely coupled layers. The proof assistant runs only on the server, so game clients never need Rocq installed. Only visual state, block labels, error messages, and error highlights sync back to the client.

The **world blocks and gameplay layer** owns the Vintage Story blocks, block entities, items, recipes, and dialogs. It handles player interactions, jig crafting, item rendering, and displaying error messages and block highlights in the world.

The **conduit graph layer** *(currently called the "network" subsystem)* tracks how adjacent contraption blocks connect across independent channels—currently scopes, pattern-match attachments, and wires carrying terms. As a player places or breaks blocks, it incrementally maintains which construct owns each connected block and what color tint to display so nested scopes stay visually distinct. The same channel design is general enough to expand later to factory transport channels such as item and fluid pipes.

The **compiler pipeline and proof checker layer** *(currently called the "token" subsystem)* translates a contraption's connected blocks into an expression structure, resolves variable scoping and shared subexpressions, and generates code for the proof assistant. It runs verification asynchronously on a background thread and translates any reported type errors back onto the offending blocks in the world.

*(Working-draft roadmap note: four planned themes cut across these layers in later sections—adopting clearer compiler and game-design terminology, replacing brittle error-message regexes with programmatic subexpression error spans, evaluating a migration from Rocq to Lean 4 potentially bundled via WebAssembly or .NET, and designing a complete optional progression curve from the Stone Age through the Temporal Age.)*

---

## 3. Proposed Terminology

Several names chosen during the original rush collide with unrelated concepts (such as "network" colliding with Vintage Story's client-server networking, or "token" colliding with lexical tokens in a compiler). Adopting standard compiler, functional-programming, and game-design terms—paired with concise C#-idiomatic method and class names—makes both the design doc and future code much clearer.

**Capitalization convention**: In English technical writing, defined domain terms and Vintage Story collectibles (*contraption*, *conduit graph*, *term graph*, *application jig*, *function block*, *hard gate*, *survival reward*) are **common nouns**, not proper nouns. They stay **lowercase** in running prose (bolded or italicized on first introduction for emphasis, and capitalized only at the start of a sentence or in Title Case headings). Only true proper nouns (*Vintage Story*, *Rocq*, *Lean 4*), named progression eras (*Stone Age* through *Temporal Age*, matching standard English capitalization like *Bronze Age* and *Iron Age*), exact UI button labels (*Inscribe*), and actual PascalCase code identifiers (`ExprNode`) are capitalized mid-sentence.

| Current Name / Gap | Proposed Term (and Short Code Name) | Origin & Verified Usage | Why This Term Fits Better |
| --- | --- | --- | --- |
| Spatial grammar of blocks, ports, and wires *(unnamed)* | **block language** | **Standard** ([AOSA: Blockcode](https://aosabook.org/en/500L/blockcode-a-visual-programming-toolkit.html)): *"In block-based programming languages, you write programs by dragging and connecting blocks that represent parts of the program."* / *"In contrast, a well-done block language can eliminate syntax errors completely."* | Names a programming language whose syntax elements are connectable blocks rather than typed text—like **Scratch**, **Blockly**, **Snap!**, or **MIT App Inventor** (unrelated to UX "design language"). Whereas 2D block languages snap puzzle pieces together on a flat canvas, Lambda's block language places 3D blocks, ports, and wires in the Vintage Story world; a **contraption** is one specific program built in that language. |
| Physical multi-block build *(unnamed)* | **contraption** | **Standard (sandbox games)** ([Minecraft Wiki: Tutorial:Redstone tips](https://minecraft.wiki/w/Tutorial:Redstone_tips)): *"Once you have finished your redstone contraption and gotten it working, look it over to make sure you understand how it's working now."* | Names one specific physical 3D program built out of Vintage Story blocks, ports, wires, and slotted items in the world—an instance written in Lambda's **block language**, distinct from the **conduit graph** (its live connectivity state) and the **term graph** (the compiler IR traced from it). |
| **Network** (`Scope`, `Match`, `Term` networks) | **conduit graph** with typed **channels** (`scope`, `match`, `term`, plus future `item`/`fluid` pipes) | Coined for Lambda (borrows *conduit* from factory/tech mods) | Avoids confusion with client-server networking and avoids implying dynamic packet pathfinding ("routing"), while naturally covering wires, scope frames, and future item/fluid pipes sharing block faces. |
| **Token** / **Token Graph** | **term graph** / **`ExprNode`** *(avoids `IRNode`, which looks like a C# interface)* | **term graph: Standard** ([Wikipedia: Term graph](https://en.wikipedia.org/wiki/Term_graph)): *"Term graphs are a more powerful form of representation than expression trees because they can represent not only common subexpressions (i.e. they can take the structure of a directed acyclic graph) but also cyclic/recursive subexpressions (cyclic digraphs)."* (`ExprNode` coined for C#) | In compilers, a *token* is a flat lexer unit, not an expression graph node. **Term graph** covers shared nodes and binder back-edges/cycles, while `ExprNode` fits all AST/graph nodes (including `Case` branches and let-anchor sites, examined further in Section 5) without an `I...` interface prefix. |
| `Process` (`""` stage) | **graph tracing** (`Trace`) | Coined for Lambda | Avoids colliding with Rocq/Lean 4 code `Extraction` or text parsing, and describes tracing wires, ports, and scopes outward from the function block to build the term graph. |
| `CollectConstructParameterParents` (`.parameters`) | **free-variable analysis** (`FindFreeVars`) | **Standard** ([UT Austin CS 378H Compiler Briefings](https://www.cs.utexas.edu/~sidchat/cs378h/lo5-feature-briefings.pdf)): *"The hard parts are free-variable analysis under arbitrary nesting, capture-by-value vs. capture-by-reference for mutable variables (which interacts with sharing semantics), and stack vs. heap allocation for non-escaping closures."* | Standard compiler term for computing which enclosing parameters each subgraph references, paired with a short verb for code. |
| `ScopeUnused` (`.unusedscoped`) | **floating-term binding** (`BindFloating`) | Coined for Lambda *(text-based languages already place unused `let`s inside a written scope; only a visual graph language has to compute a lexical scope for unconnected subgraphs)* | Borrows *floating* from circuit/node editors (an output pin not wired to a consumer) and *binding* from FP `let`-bindings: wraps unconnected subgraphs into unused `let` bindings inside the deepest scope binding their free variables so they still participate in type checking and type inference. |
| `ScopeMultiuse` (`.scoped`) | **let insertion** (`InsertLets`) | **Standard** — [Kiselyov & Yallop, arXiv:2201.00495](https://arxiv.org/abs/2201.00495): *"Let insertion in program generation is producing code with definitions (let-statements)."* (outputs an **abstract syntax tree (AST)**, [Wikipedia: Abstract syntax tree](https://en.wikipedia.org/wiki/Abstract_syntax_tree): *"An abstract syntax tree (AST) is a data structure used in computer science to represent the structure of a program or code snippet."*) | Standard functional-compiler term for hoisting shared term-graph nodes into `let`-bindings at their lowest common ancestor so the graph becomes a printable **AST**. |
| `CoqEmitter` | **code generator** (`CoqCodeGen`) + **source map** (`SourceMap`) *(planned split into two classes)* | **Standard** — [Wikipedia: Code generation (compiler)](https://en.wikipedia.org/wiki/Code_generation_(compiler)): *"In general, a syntax and semantic analyzer tries to retrieve the program's structure from the source code, while a code generator uses this structural information (e.g., data types) to produce code."* and [web.dev: What are source maps?](https://web.dev/articles/source-maps): *"Source maps are a crucial tool in modern web development that make debugging significantly easier."* | Separates backend-specific syntax printing from generic `(line, col) -> ExprNode` offset tracking so Rocq and a future Lean 4 backend can share the same `SourceMap`. |
| `CoqSanitizer` | **input validation** / **validator** (`CoqValidator`) | **Standard (security)** — [OWASP Input Validation Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Input_Validation_Cheat_Sheet.html): *"Input validation checks whether data meets an application's requirements before the application uses it."* / *"Use your framework's validators or a schema validator to enforce field rules."* | Framed at the proof-assistant boundary: validates the generated program as **input to Rocq/Lean** (applying both syntactic format rules and command/import allowlists, and rejecting rather than mutating), including forward-looking protection if players can type restricted expressions directly onto term items. |
| All Lambda-specific crafting/storage collectibles *(unnamed)* | **Lambda tooling** *(blocks and items)* | Coined for Lambda *(uses Vintage Story's **collectible** distinction between placeable **blocks** and inventory/droppable **items**)* | Covers all blocks and items used solely to store, extract, combine, or wire terms—jigs, contraption blocks, reagents like destruction fluid, the primitive term storage basket, and the planned searchable term tool—as distinct from **term** items themselves (the values/functions being manipulated) and **survival rewards**. |
| Bottleneck collectibles that unlock/accelerate Lambda tiers | **hard gates** and **soft gates** | **Standard (game design)** ([The Level Design Book: Gates](https://book.leveldesignbook.com/process/layout/typology/gates)): *"Hard gate: players must always complete the encounter with no shortcuts (e.g. wait until a timer elapses, defeat all enemies, loot a key from a defeated boss)"* / *"Soft gate: can potentially exit early, but must usually complete the encounter (e.g. exit mechanism requires staying in a vulnerable position, so most players clear the arena first)"* | Specifically names the difficult-to-produce bottleneck blocks or items that structure Lambda's tech tree—either mandatory unlocks (*hard gates*, such as destruction fluid + destruction jig for pure constructors) or major friction-reducers (*soft gates*, such as expanded term storage). |
| Collectibles that help vanilla survival | **survival rewards** *(blocks and items spanning vertical and horizontal progression)* | *survival rewards*: Coined for Lambda; **vertical and horizontal progression: Standard** ([Engadget: MMO Mechanics](https://www.engadget.com/2014-02-05-mmo-mechanics-comparing-vertical-and-horizontal-progression.html)): *"These two progression systems are described as vertical and horizontal progression: Traditional gearing or leveling is commonly described as a vertical climb, while wider choice-based progression is more often expressed as a non-linear journey."* | Separates blocks and items that reward the player in ordinary Vintage Story survival from **Lambda tooling** and **terms**. Covers both **vertical progression** (direct numerical/efficiency upgrades to existing tasks, like stronger gear, faster tools, +30% charcoal yield, or half-cost tool repair) and **horizontal progression** (new capabilities or alternative paths that broaden options without raising raw stats, like converting blue clay to fire clay in place or ore-finding tools). |
| Post-Steel late-game stage | **Temporal Age** | Coined for this doc *(covers the post-Steel Vintage Story endgame built around temporal gears and [Jonas parts](https://wiki.vintagestory.at/Jonas_part): *"Jonas parts and Jonas sub-assemblies are rare technological components that are used to craft advanced Jonas parts and devices such as rift ward, resonator, night vision mask, base return teleporter and terminus teleporter."*)* | Fits cleanly into the Stone Age → Steel Age → Temporal Age progression without sounding like Jonas Falx's historical era before the player awakens. |

*(Subsequent sections follow the capitalization convention above and note legacy names on first reference where helpful.)*

---

## 4. Block Language & Conduit Graph

Late-game inscription asks the player to build a physical function in the world. Rather than opening an in-game text editor, Lambda defines a **block language** in the tradition of Scratch, Blockly, and MIT App Inventor. Players place and wire 3D blocks and ports together in the world, and each finished build is a **contraption**. The next subsection introduces the block language through flat 2D diagrams, followed by how those symbols map onto 3D blocks in the world.

### 4.1 How Blocks Represent a Program

To see how connected blocks form a computer program, consider the polymorphic identity function `forall A, A -> A`, which takes a type `A` and a value `x` of type `A` and returns `x`. Every inscription contraption begins with a **function** tile holding an inscribable recipe item, which sets that target type signature. Starting from the function tile, a closed loop of **scope** tiles outlines the function's lexical scope.

Inputs and outputs cross that scope boundary through directional **ports** placed along the frame. Parameter ports introduce the function's bound inputs—here `A` and `x`—and emit them onto wires inside the scope. Because tiles carry no textual variable names, each scope sorts its parameter ports geometrically **left-to-right, then top-to-bottom**. A single result port on the frame collects the return expression, so running a **wire** from the `x` parameter port to the result port completes `fun A x => x`.

> [!NOTE]
> **2D Diagram Placeholder — Polymorphic Identity (`forall A, A -> A`)**: Replace this placeholder once the 2D diagram renderer (designed in `docs/diagram_tool_design.md`) is implemented. Render the following top-down 2D contraption (two parameter ports `A` and `x` on the top scope wall, with `x` wired to the result port on the right wall while `A` stays unwired):
> ```text
> <!-- lambda-diagram: identity
> @: puzzle "forall A, A -> A"
> ---
> /* A x */
> #@#i#i##
> #    + #
> #    ++o
> ########
> -->
> ```

Additional constructs transform values rather than passing an input directly to the output. **Wires** can branch from one output port to feed multiple consumers, and a **wire-crossing** icon lets two perpendicular wires cross paths on a 2D diagram without connecting, like a crossover in an electronic schematic. Inside a scope, **application** tiles apply a function (the *applicand*) to an argument through input ports and emit the result from an output port.

Each application tile also has an inventory slot that holds a term item as a constant. With no input ports attached, it acts as a pure constant and outputs its stored item directly. With one input port attached, the stored item supplies whichever input—applicand or argument—is left unwired.

To inspect inductive values such as pairs, sums, or lists, a wire feeds the value into a **match** tile's input port, and the chosen branch's result emerges from its output port. One or more **case** tiles attach to the match tile to define its branches. Placing a constructor item (such as `pair`, `inl`, or `inr`) inside a case tile selects that constructor and starts an inner scope frame whose parameter ports bind the constructor's fields and whose result port returns that branch's expression.

Two constructs support explicit dependent types when needed. A **forall** tile opens its own scope to build a dependent function type (`forall x : A, B`) rather than a value expression. A **match input and return type** tile (shortened to **match-in**) attaches to a match tile to supply an explicit dependent `in ... return ...` type annotation when the proof assistant cannot infer a match's return type automatically.

The swap puzzle `forall A B, A * B -> B * A` (currently shown as a 3D screenshot in [swap-and-solution.png](file:///home/kyle/vintage_source/vs-lambda/screenshots/swap-and-solution.png)) combines these constructs in a nested build. Its outer blue function scope binds three parameters from left to right—`A`, `B`, and `ab : A * B`—and routes `ab` into a match tile whose output feeds the outer result port. Attached to that match tile is a case tile holding the `pair` constructor, which opens an orange inner scope binding the pair's first and second elements.

Inside that orange scope, two chained application tiles apply the curried `pair` constructor in reverse order. Because the second element must reach the first application tile while the first element crosses over to the second application tile, their two wires cross through a wire-crossing icon without connecting. The second application tile emits the rebuilt `B * A` pair into the case scope's result port, returning it through the match tile as the function's output.

> [!NOTE]
> **2D Diagram Placeholder — Pair Swap (`forall A B, A * B -> B * A`)**: Replace this placeholder (and retire the 3D screenshot reference above if desired) once the 2D diagram renderer in `docs/diagram_tool_design.md` is built. Render the following top-down 2D contraption, showing the outer blue function scope, the `M` match block attached to the `pair` case block `c` with its orange inner scope, the non-connecting wire crossing `%` swapping the two pair fields, and the two curried `A` application blocks fed by the `pair` constant `p`:
> ```text
> <!-- lambda-diagram: swap
> @: puzzle "forall A B, A * B -> B * A"
> c: case "pair" hover="Case branch matching the pair constructor"
> p: const "pair" hover="Constant block outputting pair"
> ---
> /* A B ab */
> #@#i#i#i############
> #      +           #
> #      +M++++++++++o
> #       . /*x   y*/#
> #       c###i###i# #
> #       #   +   +  #
> #       #   +++ +  #
> #       #     + +  #
> #       #   ++%++  #
> #       #   + +    #
> #       #  pA+A++o #
> #       ########## #
> #                  #
> ####################
> -->
> ```

### 4.2 From 2D Diagrams to 3D Blocks and the Conduit Graph

In the 3D Vintage Story world, each 2D diagram icon maps onto placed blocks and face attachments. Construct blocks display their slotted item or type signature on a top label, scope frames are built from slab-shaped **scope blocks** and **scope corners**, and **ports** attach flat onto block faces like Vintage Story decor. There is no dedicated wire-crossing block in 3D. Whenever a 2D diagram shows a wire-crossing icon, the player routes one **wire** over or around the other in the third dimension.

Vintage Story already connects certain adjacent blocks into larger assemblies: fixed cuboid multiblocks forward interactions to a controller block, and mechanical power networks link windmills, axles, and gears across neighboring blocks. Lambda provides a comparable spatial connectivity layer—called the **conduit graph** (currently named the "network" subsystem)—tailored to nested lexical scopes and typed signal wires.

The conduit graph is responsible for two tasks. First, as the player places or breaks blocks one at a time, it drives immediate build-time feedback: tinting connected scope blocks with their owner's color, adjusting wire arms, and blocking invalid placements before a larger structure is built around a wiring mistake. Second, it maintains the validated connectivity graph that the compiler reads directly when the player clicks *Inscribe*.

That build-time feedback keeps nested contraptions readable in the world. Each scope-owning block type—**function**, **case**, **forall**, and **match-in**—propagates its own color tint along its scope frame, so an orange case scope stands out clearly inside a blue function scope and any unlinked block remains untinted. Likewise, placing a wire automatically links its arms to compatible neighboring term faces while skipping any neighbor that would create a source conflict, and breaking a neighbor prunes the removed arm immediately.

### 4.3 Typed Channels and Multi-Point Block Faces

In a contraption like swap, three distinct kinds of block-to-block connections sit adjacent to one another: scope frames, match-to-case links, and term wires. If every block participated in a single shared connectivity graph, touching blocks of different kinds would short-circuit one another, forcing players to leave empty air gaps throughout a build. Instead, the conduit graph separates connections into independent **channels** (**scope**, **match**, and **term**), and adjacent blocks connect only where they expose the same channel on touching faces.

A single block can participate in multiple channels simultaneously. For instance, a scope block carries a scope outline while also forwarding the match channel internally. In a multi-branch match (such as handling both `inl` and `inr` on a sum type), only the first case block needs to touch the match block directly. Additional case blocks placed further along the scope frame still reach the match block over the match channel while opening their own separate inner scopes.

Even with separate channels, whole-face connections are too coarse for nested scopes. In the swap build, the orange case scope sits directly inside the blue function scope, and a **double-sided scope** block can pack two opposing scope slabs into a single block space. Lambda keeps touching scopes separate by dividing each of a block's six faces into five contact points: one **face center** and four **border edges** (up, down, left, right). Wires, ports, and match links connect through face centers, while slab-shaped scope blocks connect only along matching border edges, allowing nested scopes to sit adjacent—or share a double-sided scope block—without merging.

### 4.4 Single-Source Spanning Trees and Online Propagation

Every connected component on a channel obeys one invariant: it may have **at most one source**. A function or case block is the source of its scope channel, a match block is the source of its match channel, and an output port is the source of its term channel. Whenever placing a block or port would bridge two different sources on the same channel, placement is rejected immediately so ambiguous wiring cannot exist when the player later clicks *Inscribe*.

Because the conduit graph must validate placements and update scope tinting as each block is edited—rather than producing a one-shot result only when *Inscribe* is clicked—it uses an incremental **online algorithm**. Each source maintains a directed **spanning tree** over its connected nodes, recording each node's owning source, upstream parent direction, and an integer **propagation distance** that increases by 10 per hop by default. Any child distance between 1 and 19 above its parent remains valid. That slack band absorbs local edits (such as adding a shortcut across a loop) within one or two hops instead of cascading distance updates across the entire contraption.

Removing a block requires healing loops in wires or scope frames. Neighbors that depended on the removed block are temporarily marked disconnected while still-connected neighbors around the gap expand first. If an alternate route around a loop exists, propagation reaches the orphaned nodes from the other side and repairs their upstream links, and any nodes still unreachable once expansion finishes are cleared back to an unowned, uncolored state. All propagation runs on the server and advances incrementally across main-thread ticks, syncing visual state to clients.

### 4.5 Planned Extensions

Because channels are already typed and maintain single-source directional trees, the same conduit layer can expand to drive **item pipes** and **fluid pipes**. Those channels will move term items and crafting fluids between persistent contraptions and survival processing blocks. Whether automated transport should run on Vintage Story's mechanical power or introduce electricity is evaluated in Section 8.

Under the planned *at-most-one-term-out* rule (Section 7), players will run useful contraptions repeatedly rather than solving each puzzle once. Application blocks will accept full stacks of consumable terms and consume one term per run. Likewise, the function block's single slot will split into separate input and output stacks so players can process batches without reloading every block manually.

### 4.6 Alternatives Considered

#### ~~One-shot scan at Inscribe time or full recomputation on every edit~~
Scanning connected blocks from scratch only when *Inscribe* is clicked would eliminate persistent spanning trees, while running a full breadth-first search on every block edit would avoid distance slack and deferred loop-healing checks.

- **Pros**: Simpler graph traversal with no incremental spanning-tree state to maintain.
- **Cons**: Waiting until *Inscribe* would leave scopes untinted while building and allow short-circuits to go unnoticed until the contraption was finished, whereas recomputing the entire component synchronously on every edit risks server tick spikes on large contraptions or future pipe networks.

#### ~~One channel per block across full faces~~
Limiting each block to a single channel and connecting across whole faces would eliminate per-face border edges and multi-channel blocks.

- **Pros**: Simpler block definitions and neighbor checks.
- **Cons**: Inner scopes could never touch outer scopes without merging, and scope frames could not forward match connections to sibling case blocks. Even small two-argument functions would balloon into bulky builds padded with empty air gaps.

---

## 5. Compilation Pipeline & Targeted Error Attribution
*(Planned for Checkpoint 3 — will cover:*
- *Graph tracing (`Trace`), free-variable analysis (`FindFreeVars`), floating-term binding (`BindFloating`), let insertion (`InsertLets`) via union-find ancestor tracking, and code generation + source maps (`CoqCodeGen` + `SourceMap`).*
- ***`ExprNode` hierarchy & `TermInput` naming decision**: Explain in full context how `Token` (`ExprNode`) currently branches into `Case` (a match arm `| ctor ... => ...`, not a standalone term), `TermInput` (a wrapper slot representing every grammar position where local `let` bindings may be spliced before an expression—either inlining a single-use value or referencing a `let`-bound name), and `TermSource` (`Parameter` and `ConstructRoot` subclasses `App`, `Constant`, `Function`, `Match`, `Forall`, `MatchIn`), and evaluate renaming `TermInput` to a clearer name such as **`LetSite`** or **`BindSlot`** once that background is laid out.*
- *The current Rocq error-span problem and regex heuristics, and programmatic subexpression attribution alternatives in Rocq/Ltac2 vs. Lean 4.)*

---

## 6. Proof Assistant Backend: Portability, Security, and Rocq vs. Lean 4
*(Planned for Checkpoint 4 — will cover current `coqc` process integration and `CoqSanitizer`, Windows/macOS/Linux distribution pain points, evaluating Lean 4 .NET ports vs. Rocq/Lean 4 compiled to WASM running inside a .NET WASM runtime like Wasmtime, and multiplayer server security against filesystem/arbitrary-code exploits without relying on OS-specific sandboxes.)*

---

## 7. Game Design, Progression Pacing, and Skill Balance
*(Planned for Checkpoint 5 — will cover:*
- *Fixing the early-game inventory flood by limiting passive survival term drops to a small teaser set and shifting most term acquisition to intentional, Stone-Age-accessible Lambda extraction mechanics.*
- *A dedicated term-storage & placement collectible equipped via the character dialog rather than consuming an inventory slot, opened via hotkey with search, holding hundreds of terms (and possibly construct blocks), and slotting terms directly into constant blocks—tiered from a primitive, smaller, non-searchable early-game version up to full late-game upgrades. Candidate names & framings to evaluate: physical-tool framing (**codex**, **cursor**, **pointer**, **IDE**, **term palette**) equipped in a character/clothing/satchel slot vs. mental-upgrade/skill framing (**context**, **context expansion**, echoing type theory's $\Gamma$ context) equipped in a dedicated character-dialog upgrade slot.*
- *Progressive extraction unlocks (random early terms → term-to-type conversion, type-to-destructor/induction-principle conversion, and type-to-random-constructor conversion) paired with a difficulty-ranked puzzle curriculum that gradually teaches both mod mechanics and functional programming.*
- *The **at-most-one-term-out** conservation rule (preventing trivial duplication, keeping terms valuable, and driving purposeful repetition), paired with reusable construct blocks that hold **stacks** of consumable terms (consuming one per craft), a **split input/output slot** function block supporting repeated crafts and batch recipes (e.g., 32 firewood → super firewood) with tunable crafting times, and persistent base layouts paving the way for future factory automation.*
- *Balancing hard gates and soft gates vs. survival rewards (vertical and horizontal progression), principled challenge & repetition modeling, an age-by-age pacing plan from the Stone Age through the Temporal Age (slight Stone Age upfront cost → Copper Age break-even → slight Bronze Age speedup → ~30% Iron Age speedup → Steel Age automation payoff → Temporal Age Lambda content), and balancing non-programmer walkthroughs against programmer skill expression.)*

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
     - `Manager` maintains per-source `SourcePendingUpdates` (`SortedSet<NodeQueueItem>` ordered by `PropagationDistance` + `HashSet<NodePos> Ejections`), with `Manager.Save()` / `Load(byte[])` ProtoBuf serialization implemented for unit tests (not yet wired into `NetworkSystem` world-save events; per-block `Node[]` state is persisted on block entities via `ToTreeAttributes`).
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
