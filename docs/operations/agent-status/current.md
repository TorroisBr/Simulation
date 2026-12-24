# Dungeon Studio Orchestrator — current status

Hosted run 51601221766 passed source/preflight, SDK selection, locked restore, Release build, the full unfiltered Headless suite (118/118), TRX reconciliation and self-contained Windows x64 publish. The final prerelease request failed with HTTP 403: “Resource not accessible by integration.” The workflow requests job-level contents:write and scopes GITHUB_TOKEN to the final trusted step; effective repository/organization permission settings remain unverified because the connected reader does not expose that endpoint. No tag, release, asset or Actions artifact exists. No retry occurred.

The API-created source/workflow commits remain on provenance HOLD because their raw author/committer metadata violates the approved nonpersonal CI identity policy. The original local reviewed candidate is preserved. No canonical promotion or native launch occurred; raw TRX has no approved non-Actions custody route and was not attached.
