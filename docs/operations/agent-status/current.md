# Dungeon Studio Orchestrator — current status

The original reviewed candidate remains local and unchanged. API-reconstructed source/workflow objects match the reviewed trees, but a raw Git commit-object check found personal legal-name metadata in API-created author and committer fields. This conflicts with the public CI identity policy despite the connector's normalized response omitting those names. No CI ref was created or moved, and no build, test, tag or release ran. Release and Infrastructure were notified; a connector route capable of approved raw nonpersonal commit metadata is not yet established.

The workflow uses no Actions artifacts or cache, gates release packaging on the unfiltered 118-case Headless suite, and would publish one source-bound ZIP as a prerelease asset after passing tests. Raw TRX is reconciled and hashed but omitted because no approved non-Actions custody route is available. Accepted Dungeon evidence remains preserved; no application launch occurred.
