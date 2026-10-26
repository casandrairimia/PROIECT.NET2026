# Project instructions

These instructions apply across skills and use cases in this repository.
Read the requested skill and inspect the supplied project before generating code.
The user's explicit scope takes priority. Do not create commits, push changes,
open pull requests or publish review replies unless explicitly requested.

## Generation and iteration

For this assignment, production and test code is generated with Claude using the
team's skills. When an iteration reveals a problem, improve the relevant skill and
regenerate the affected code rather than manually patching generated C#.
If asked only to generate code, report ambiguous skill instructions instead of
silently rewriting the skill. Do not implement unrelated team members' tasks.

Keep a short PROMPTS.md journal with the exact prompt, skill used, generated result,
observed problems and actual checks. Preserve previous entries. Distinguish checks
run by Claude from checks run locally afterward. Record instruction improvements
and their reasons separately from later generation results; do not claim an
iteration happened before it did. Use the user's requested language for the journal.

## Claude Chat/Desktop ZIP delivery

When ZIP output is requested, include new and modified files with the same relative
paths and project root as the supplied archive. Exclude .git, bin, obj, TestResults
and unrelated local files.

An overlay ZIP cannot remove old files. If files must be removed or renamed, list
all obsolete paths in both the response and DELETED_FILES.txt at the project root
inside the archive. Paths in this list are relative to that root, for example
CampusCanteen/CampusCanteen.Api/Features/Resource/UseCase/OldEndpoint.cs.
If no deletions are needed, state that explicitly and do not add an empty list.
Do not claim files were removed from the user's copy merely by providing a ZIP.

Summarize the changes, remaining ambiguities and verification performed. If .NET
SDK execution is unavailable, state that build/tests were not run and what remains
to verify locally. Do not change project settings to conceal a missing runtime or
copy earlier test counts as results of a new generation.
