# C#/C++ Agent Guidelines

These instructions apply to Claude, Codex, and any other agent modifying C# in this repository. **Treat them as requirements, not preferences.** A working implementation that violates these rules is not finished. So always do a review when you're done.

When done, commit code with dead simple statements about what the changes are without yapping.

If something is not obvious, then ask the user with a question.

If writing README documentation, keep it dead simple, no sales pitches, etc.

Avoid tests unless explicitly asked.

- **Regex.** Regex is not a replacement for faithful parsing. Using it is a hack that can fail on anything outside of your test suite.
- **Keep neighbouring code consistent.** For example - if you put brackets around if body, do same for else, even if else is 1 line.
- **Assume word-wrap is enabled.** Keep statements, assignments, method calls, arguments, parameters, conditions, and expressions on one physical line. Split them only when there is a genuine readability reason. Object initializers are the exception and may span multiple lines.
- **Use whitespace deliberately.** Separate logical sections with blank lines, and keep closely related operations together. Do not squash unrelated code together.
- **Patterns.** Avoid overy-verbose exception, etc. patterns that cause the line size to explode. We're either catching an exception or we're not?
- **Preserve this formatting when editing.** Do not reflow existing single-line code or remove intentional alignment. Do not apply a formatter that undoes these rules.
- **Prefer clean and readable code that is self-explanatory.** Do not use default parameters. Give classes meaningful names instead of "Core" or "Helper". Ask how someone would interpret the code. Avoid insane ternaries.
- **Class Layout:** Ensure classes strictly follow this ordering and have clean whitespace:
  1. Private fields
  2. Protected properties
  3. Public properties
  4. Constructors
  5. Public methods
  6. Private methods
- **Align grouped assignments.** Align assignments where it makes sense, not the variables themselves, just the assignments. Don't over-do it though, ask if it makes sense.
- **One significant type per file for C#.** Do not combine unrelated types in one file or nest classes merely to reduce file count for C#.
- **Prefer meaningful classes over poor tuples.** Tuple usage should be limited, prefer typed classes/records.
- **Keep methods focused, not artificially tiny.** Extract methods when they genuinely improve clarity or eliminate meaningful duplication, not simply to shorten a method.
- **Avoid speculative scaffolding.** No unused extension points, future-proofing, or needless file/region structure.
- **Avoid defensive clutter.** Validate at meaningful boundaries, but do not add redundant guards, broad try/catch blocks, silent fallbacks, or unnecessary state.
- **Prefer the standard library.** Use existing .NET functionality before creating utilities or adding packages.
- **Prefer fully qualified names over aliases.** Don't do let's say using Grid = Avalonia.Grid, ask why you are using X or Y.
- **Code cleaniness.** Avoid compact if bodies, enums, object initializers, etc. to one line.

- **XML documentation**, Write it. Keep it simple. Do not over-explain. Do not compact summaries to 1 line. Full XML documentation is a must for public. Enable the XML warning to verify.
- **No obvious-code comments.** Do not explain what straightforward statements do. Basically avoid comments completely.

At the end, analyze the git changes, ask if a senior engineer would laugh, and then commit with a dead simple explanation of the changes.