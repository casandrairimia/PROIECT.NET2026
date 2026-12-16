# Repository cleanup

## Local branch changes

The in-memory repositories used by unit tests live in
`CampusCanteen/CampusCanteen.Api.Tests/Fakes`, under the test project's namespace.
The API continues to register EF Core repositories. The unused duplicate
`Repositories/InMemoryDailyMenuRepository.cs` was removed. SDK-style projects
include the moved files automatically; no additional DI registration is needed
for tests that instantiate them directly. SQLite integration tests retain their
existing factory and persistence configuration.

Database backups and generated coverage reports were removed from the working
tree. The ignore rules include database backups and sidecars, test results,
Playwright reports, coverage reports and local dependency caches.

## Git history

Deleting files in a normal commit does not remove older versions.
A separate local mirror with sanitized history was prepared at:
`/Users/raul71/Documents/Codex/repository-cleanup-history/PROIECT.NET2026.git`.
It contains the committed history only, without the uncommitted changes on this
cleanup branch. Database files and generated results were removed from all refs
in that mirror using git-filter-repo. This mirror is not a replacement for the
working checkout and has not been published.

The original working checkout and GitHub history have not been rewritten.
Publishing a repository-wide history cleanup requires coordination with the team,
a temporary stop on pushes, incorporation of the final cleanup commit, and an
explicitly authorized force update of the affected remote branches and tags.
Do not publish the old mirror with `git push --mirror`: it predates the cleanup
commit and could replace or delete unrelated remote refs. Instead prepare a fresh
mirror from the agreed final remote state, repeat the filtering, inspect its refs,
and publish only the agreed branches and tags. Teammates should then reclone or
carefully realign their clones to avoid reintroducing removed objects. Copies in
forks and cached pull-request views may require separate removal by their owners
or GitHub support. A public repository's prior copies cannot be recalled.

Filtering used in the prepared local mirror:

```sh
git filter-repo --force --invert-paths \
  --path-glob '*.db*' --path-glob '*.sqlite*' \
  --path-glob '*.trx' --path-glob '*.coverage' \
  --path-regex '(?i)(^|/)(coverage|coverage-report|CoverageReport|TestResults|test-results|playwright-report)/'
```

Run history rewriting only in the disposable mirror, not in the working checkout
with uncommitted changes.

## Exposed accounts

The tracked backup contained six account records with password hashes, OTP data,
a profile and orders. No account values or hashes were copied into this document.
A password hash is still sensitive; removing the backup does not revoke a password.
It is not possible to determine whether the passwords were real from their hashes.

If these were real or reused passwords, their owners must reset them through the
authentication provider/application and change any reused passwords elsewhere.
Any exposed SMTP or other service credential must be rotated at its provider.
Existing sessions should also be invalidated using the actual authentication
system's supported mechanism; do not assume resetting a password revokes JWTs.
No external account credentials or existing local accounts were changed by this
cleanup. Their owners and affected services must be identified first.
