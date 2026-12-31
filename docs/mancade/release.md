# Windows release handoff

Run the **Build and publish** workflow on the integration pull request. The build job compiles the .NET Framework 4.8 app, runs the core and WinForms suites, renders screenshots and launches the app with four pets for 20 seconds. The Screenshots artifact includes a mancade folder with menu sizes, all three games, pause and results. The Windows host test reports keyboard focus and GUI handle counts across 15 cabinet visits.

## Final desktop check

Use the executable from the same green workflow run on a Windows desktop. From the unlocked cottage, open the cabinet and play Floppy Cow, Banana Drop and Whack-a-Papa. Check a run with full motion and another with reduced motion. Try a physical keyboard and a pointer, switch away during play, return, then exit to the cottage. Check animation pacing, labels, the footer and focus at the display scales used by the recipient. CI varies the client area on a single virtual display. Record the tested Windows display scales and any visible defects in the pull request.

## Publication and rollback

Merging into main publishes the gift site and its downloadable executable. Obtain the owner's explicit approval for the reviewed revision and use a squash merge so the release has one rollback commit. Record its SHA in the pull request.

If a published release needs rollback, branch from current main and run `git revert <release-squash-sha>`. For a merge commit, verify its first parent is the prior main revision and use `git revert -m 1 <release-merge-sha>`. Resolve conflicts while preserving later unrelated changes. Open a rollback pull request, run Windows CI, and obtain approval before merging. Verify the restored executable is downloadable from the gift site after the Pages job succeeds.

Someone already running the affected executable can quit it and launch the restored download. Keep local state and mancade-scores.json in place. Floppy Cow retains the flappy-quacky score key.
