# Working on DTCE Tool Kit

This repository is the source of truth for future DTCE Tool Kit changes.
Edit `src/`, run `scripts/Test.ps1`, `scripts/Build-User.ps1` and `scripts/Build-Admin.ps1`, then commit and
push authorized successful changes to `main` so the automatic User/Admin release runs.
If using the GitHub connector, use one commit and an expected-head lease when
updating the branch. Do not overwrite unrelated remote changes.

Never copy/commit `AdminPrivateKey.dat`, Owner packages, signing certificates or
credentials. CI only needs `AccessPublicKey.xml`; never regenerate/rotate keys.
Build both editions from shared src/. Admin Store/CI packages must be key-free.
Never include the owner's key in GitHub artifacts, releases or MSIX packages.
Report watermark: none in the Admin edition; DPWH logo in the User edition, for official use (owner
decision, 18 November 2026; supersedes the 16 November DTCE-in-both rule).
Watermark opacity 0.07 (owner, 27 November 2026: "masyadong visible yung dpwh logo sa user"; was 0.18).
Store submission is not enabled until MSIX identity/packaging and account API
setup are complete. Do not claim a GitHub release is a Microsoft Store release.

Prepare and test requested changes first. Push or submit only when the user explicitly
asks for that task; do not assume future changes are authorized for automatic upload.
An instruction to push after finishing authorizes that task's tested release. This does
not authorize repository visibility changes or disclosure of the owner's key.

Mobile app source is mobile/. Never commit/export real .dtcekey files or owner keys.
Test.ps1 exercises .NET/Web Crypto interoperability using ephemeral keys.
Build-Mobile.ps1 packages only an allowlist of key-free static assets.
Pages hosting is opt-in; preserve repository visibility and keep exported keys local.

Native iPhone source is ios/. Native crypto must pass the macOS interop test and
Xcode simulator/device builds. Never commit Apple signing files or private keys.
Unsigned archives cannot be installed on a physical iPhone. No automatic claim
of Face ID hardware verification; device enrollment/unlock tests require iPhone.


## Current owner instructions (14 November 2026, Asia/Manila)

Push each completed, checked update and its source to GitHub so workspace resets
do not lose the work. Keep explicit recovery checkpoints in GitHub when needed.
Do not upload to Microsoft Store unless the owner separately requests it.
A GitHub push is not authorization for Store, TestFlight or Pages publication.
Publication workflows must default to off and require explicit manual inputs.
Never include signing keys in a recovery checkpoint or source archive.

## Desktop presentation preference (14 November 2026)

All navigation tabs belong at the top. Display complete tab captions without
abbreviations, ellipses or compressed fixed widths; wrap into additional rows
when needed. Keep this preference for Admin and User and for nested tabs.

## Visual direction (14 November 2026)

Use a Microsoft 365 style for the app: white/light gray workspace, restrained
blue accents, compact command bars and full top-tab captions. Reports use a
professional engineering-document layout with numbered sections, structured
tables, equations, traceable inputs and clear figures. Do not infer an engineer
approval or signature from a generated report.

## Report printing requirements (14 November 2026)

Use A4 paper and a minimum printed text size of 7pt, including metadata,
footers, table headers and graph labels. Favor compact spacing and automatic
page flow to reduce paper use. Preserve calculations and avoid splitting
individual rows or figures. Verify the rendered PDF rather than CSS alone.

## Updated visual preference (14 November 2026)

The owner explicitly relaxed the Microsoft 365 requirement: prioritize an
art-directed, polished DTCE interface rather than imitating Microsoft. Keep
full top tab names, readable tables and compact professional reports. The
current desktop direction uses a navy workspace header, restrained teal
actions and neutral light worksheet surfaces.

## Active draft instructions (14 November 2026)

Owner selected palette option3: dark charcoal and soft gray, with muted
accents and clearer column dividers. Navigation should clearly distinguish
main tab, subtab and nested subtab, all with full captions at the top.
Remove duplicate commercial-stock selectors from RC Start; keep them in
member settings. Formatter tabs should open their tools directly.
The owner said not to finalize yet because more requests are coming. Keep
source checkpoints in GitHub for recovery, but do not package/publish a new
finished build until instructed to finish. See Desktop-Draft-2026-11-14.txt.

## Finalization authorization (14 November 2026)

The owner has now explicitly authorized finalization, superseding the earlier
hold on packaging. Add Workspaces settings with Light, Dark and Use system
settings; persist the selection outside the versioned installation directory.
Finalize v1.4.47 Admin/User/source ZIPs and push the checked source to GitHub.
No Microsoft Store, TestFlight or Pages upload is authorized. Windows native
visual/performance/Excel verification limits must be reported honestly.

## Report and deflection preferences (16 November 2026)

Report body text uses the 7pt minimum to save paper (headings may be larger); keep A4 and
verify rendered output. Beam deflection checks follow NSCP 2015: RC Table 424.2.2 with
Section 424.2.4 long-term deflection, steel/other members per the NSCP Chapter 1 limits.

## Release hold (16 November 2026)

Owner: do not release v1.4.63/v1.4.64 yet, and do not submit to the Microsoft Store.
Keep work on the development branch; do not merge to main (which triggers the automatic
GitHub release) until the owner explicitly asks.

## Plumbing structures (16 November 2026)

Canal, septic vault and catch basin are their own BOQ items. Their materials (excavation, embankment,
gravel, concrete, rebar, forms, CHB, plaster, waterproofing) are listed as sub item numbers under the
structure item and are NOT added to the general item quantities. Do not route them into the general
items (a v1.4.65 test build did this by mistake and was reverted in v1.4.66).

## Beam estimator ties (16 November 2026)

Owner decision: tie sets and tie cut lengths stay automatic (count from the beam schedule, cut length
from section, cover, bend diameter and 135° hooks). Do not add manual tie count / cut length override
columns; the unused TieCount/TieCut input fields may remain as they are.

## Store release authorization (17 November 2026)

Owner explicitly asked to publish to the Microsoft Store: both User and Admin editions of the current
build (requested as v1.4.67; renumbered v1.4.68, now v1.5.0, at the owner's request after further fixes), after the Windows
CI build passes and the owner has checked the test build. This lifts the 16 November release hold for that build only:
merge the development branch to main (automatic GitHub release), then run the workflow manually on
main with publish_microsoft_store=true. Store packages stay key-free. Upload is not certification;
report Partner Center status honestly. TestFlight and Pages remain unauthorized. Later versions need
a new explicit owner request.
Done 18 November 2026: v1.4.127 merged to main (GitHub release) and both User and Admin uploaded;
Partner Center reported "accepted for processing" (PreProcessing). v1.4.128 and later need a new request.
New owner request (18 November 2026, "paki push sa Microsoft Store"): publish v1.4.129 (User and Admin) the
same way after its Windows CI passes. Later versions again need a new explicit request.
Result 18 November 2026: v1.4.129 merged to main (GitHub release OK), but both Store uploads were refused because
the v1.4.127 submissions were still in Certification ("Existing submission is not editable"). Re-run the failed
Store jobs of run 44231420200 only after v1.4.127 certification finishes (or the owner cancels it in Partner Center).
New owner request (18 November 2026, "pakipush sa Microsoft"): publish v1.5.0 (User and Admin) the same way after
its Windows CI passes; it supersedes the blocked v1.4.129 upload. Later versions again need a new explicit request.
Owner (18 November 2026, "icancel mo tapos ulitin", "cancel certification"): cancel the v1.4.127 submissions still
in certification and submit v1.5.0 instead. Run the workflow with publish_microsoft_store=true and
replace_pending_store_submission=true for this release only; that input stays false by default.
Done 18 November 2026: v1.5.0 merged to main (GitHub release OK). The owner had cancelled the v1.4.127
certification in Partner Center; the canceled submissions were removed and new User and Admin submissions were
created and committed; Partner Center reported "accepted for processing" (PreProcessing). v1.5.1 and later need a
new explicit request.
New owner request (18 November 2026, "upload sa microsoft store"): publish v1.19.4 (User and Admin) the same way after
its Windows CI passes (publish_microsoft_store=true; replace_pending_store_submission stays false unless the owner asks).
Owner (18 November 2026, "isama ang bago"): include the newer changes and publish v1.20.0 instead of v1.19.4.
Result 18 November 2026: v1.20.0 merged to main (GitHub release OK, run 44271865377). Store run 44271896215: both User and
Admin uploads were refused because the v1.5.0 submissions are still in Certification ("Existing submission is not
editable: Certification"). Nothing was changed in Partner Center. Re-run the failed Store jobs of run 44271896215 after
v1.5.0 certification finishes, or - only if the owner asks - with replace_pending_store_submission=true after the owner
cancels the v1.5.0 certification in Partner Center.
Later versions again need a new explicit request.
New owner request (19 November 2026, "paki upload na sa microsoft store"): publish v1.32.0 (User and Admin) the same way after
its Windows CI passes (publish_microsoft_store=true; replace_pending_store_submission stays false unless the owner asks).
Later versions again need a new explicit request.
New owner request (20 November 2026, "release mo na sa microdoft store"): publish v1.50.18 (User and Admin) the same way after
its Windows CI passes (merge PR #11 to main, then publish_microsoft_store=true; replace_pending_store_submission stays false
unless the owner asks). It supersedes the v1.32.0 request. Owner (20 November 2026) chose to release v1.50.19 instead (includes the BOQ status
change), renumbered v5.0.19 at the owner's request (versions since v1.44.0 renumbered, see docs/VERSION-RENUMBER-2026-11-20.txt).
The owner then asked for the "(No Top Coat)" wording change as its own PATCH: the Store release is v5.0.20.
Owner (20 November 2026, "yung mga susunod huwag na muna iupload"): after v5.0.20, do not upload later versions to the
Microsoft Store until the owner asks again (GitHub pushes to the development branch are still fine).
Result 20 November 2026: v5.0.20 merged to main (GitHub release OK). Store run 44688569445: both uploads were refused with
HTTP 409 InvalidState (a leftover uncommitted draft in state 'None'); nothing was changed in Partner Center.
New owner request (20 November 2026, "ito na ang iupload sa microsoft store"; chose v5.1.7): publish v5.1.7 (User and Admin)
instead of v5.0.20, the same way after its Windows CI passes. Owner then added Location Other / Other Finishes and said
"final na yan tapos i-upload na sa Microsoft Store": v5.1.8 would not open older files (no
OtherFinishes section), fixed in v5.1.9; owner "upload mo na yan": the Store release is v5.1.9 (User and Admin). scripts/submit_store.py now deletes only an uncommitted draft that
the Store refuses with 409 InvalidState and creates a new submission; a submission in certification is still never cancelled
unless replace_pending_store_submission=true is asked for. Later versions again need a new explicit request.
Owner (20 November 2026, "yan na muna ang pinaka final upload sa microsoft store"): v5.1.9 is the last Store upload for now; do not
upload v5.1.10 or later until the owner asks again (GitHub pushes to the development branch are still fine).
Result 20 November 2026: v5.1.9 merged to main (GitHub release OK, run 228). Store run 44698831499 (build re-run once after a
flaky EarthworkFootingTests exit code): both uploads were refused. The pending drafts were created in Partner Center, not through
the API, so the API may not update or delete them ("Ingestion API can only update, delete, and commit submissions that are created
through the API"). The owner must delete the in-progress User and Admin submissions in Partner Center; then re-run the failed
Store jobs of run 44698831499. Nothing was changed in Partner Center.
Done 20 November 2026: the owner deleted both drafts; the failed Store jobs of run 44698831499 were re-run (attempt 3). New User
(1152921505702458279) and Admin (1152921505702458540) submissions were created and committed; Partner Center reported
"accepted for processing" (PreProcessing). Certification is not guaranteed. v5.1.10 and later need a new explicit request.
New owner request (21 November 2026, "Pakipush sa store"): publish v6.0.48 (User and Admin) the same way after its Windows CI passes
(merge the development branch to main for the GitHub release, then publish_microsoft_store=true; replace_pending_store_submission
stays false unless the owner asks). Later versions again need a new explicit request.
Done 21 November 2026: v6.0.48 merged to main (PR #13; GitHub release OK, run 44892757194). Store run 44892800305 (build job
re-run once after the flaky EarthworkFootingTests exit code; all 124 checks had passed): new User (1152921505702467105) and Admin
(1152921505702467242) submissions were created and committed; Partner Center reported "accepted for processing" (PreProcessing).
Certification is not guaranteed. v6.0.49 and later need a new explicit request.
Owner (21 November 2026, "Iupload sa apple store app"): upload the native iPhone app (DTCE Access Admin, ios/) to App Store
Connect: run the workflow on main with publish_ios=true (publish_microsoft_store stays false). This authorizes this upload only;
App Store review submission/release in App Store Connect and later iPhone uploads need a new explicit request. Pages stays off.
Done 21 November 2026: 1.1.0 was refused (version already approved, train closed), so the iPhone app is now 1.1.1 (PR #14).
Run 44913008843 (Windows build job re-run once after the EarthworkFootingTests exit code, all 124 checks passed): DTCE Access Admin
1.1.1 build 239.2 uploaded; App Store Connect processing VALID (available for TestFlight). Not submitted for App Store review.
Apple warned that from April 2027 iPhone apps must be built with the iOS 27 SDK (Xcode 27) or later.
Owner (23 November 2026, "Submit for apple review ang test flight"): submit the TestFlight build DTCE Access Admin 1.1.1 (build 239.2)
for App Store review. The workflow input submit_ios_review (default false; ios_review_version / ios_review_build) runs
ios/ci/app_store.py submit: it attaches the processed build to the App Store version with release MANUAL and submits it; it never
uploads or releases. Releasing after approval and later submissions need a new explicit request. Export compliance is answered only
with the input ios_exempt_encryption=true, which the owner chose for build 239.2 ("Set it as exempt for me": the app only signs and
verifies access codes - signatures, SHA-256, HMAC, Face ID - and encrypts no data).
Done 23 November 2026: run 45135053286 (development branch, submit_ios_review=true) set the export compliance (exempt), created App
Store version 1.1.1 (release MANUAL), attached build 239.2, set What's New "Bug fixes and performance improvements." (owner's choice)
and submitted it: state WAITING_FOR_REVIEW. Approval is not guaranteed; releasing after approval needs a new explicit request.
Owner (23 November 2026, "Update mo na lang sa test flight now"): upload a new iPhone build to TestFlight. It is 1.1.2 (1.1.1 is in
review; 1.1.2 adds Staircase Design, program 8192, to the access-code generator): merge the development branch to main (GitHub release
of the desktop app v7.1.24 follows automatically), then run the workflow on main with publish_ios=true (publish_microsoft_store stays
false). TestFlight only - App Store review of 1.1.2 and later uploads need a new explicit request.
New owner request (23 November 2026, "upload mo na din sa Microsoft Store yung bago"; chose "Replace v7.1.17"): publish v7.1.24 (User
and Admin) to the Microsoft Store after its Windows CI passes (PR #17 to main), with publish_microsoft_store=true and
replace_pending_store_submission=true for this release only - the v7.1.17 submissions still in certification are cancelled and
replaced. Later versions again need a new explicit request.
Result 23 November 2026: PR #17 merged to main (GitHub release v7.1.24 OK, run 45138604556). Upload run 45138610075 (first attempt):
- TestFlight: DTCE Access Admin 1.1.2 build 272.1 uploaded; Apple processing VALID. Not submitted for App Store review.
- Store Admin: no submission was pending; new submission 1152921505702480415 created and committed, "accepted for processing"
  (PreProcessing). Certification is not guaranteed.
- Store User: refused. An in-progress User submission 1152921505702479990 (PendingCommit) was created in Partner Center, not through
  the API, so the API may not update or delete it. The owner must delete that in-progress User submission in Partner Center; then
  re-run the failed store-user-upload job of run 45138610075. Nothing was changed in Partner Center.
New owner request (23 November 2026, "Pakipublish sa microsoft store"): publish v7.0.4 (User and Admin) the same way after its Windows
CI passes (merge the development branch to main for the GitHub release, then publish_microsoft_store=true;
replace_pending_store_submission stays false unless the owner asks). The Admin edition includes the PHIVOLCS active fault lines
(DPWH ArcGIS layer, copyright PHIVOLCS; no stated license); the owner was told this before asking. Later versions again need a new
explicit request.
Owner (23 November 2026, chose "Include: upload v7.0.5"): the Store release is v7.0.5 (v7.0.4 plus the Lintel Beam equal split and the
lintels in the Miscellaneous Structures rebar summary), the same way after its Windows CI passes.
Owner (23 November 2026, chose "Upload v7.1.0"): the Store release is v7.1.0 (v7.0.5 plus the project title in every window, the works
tabs in construction sequence, manual canopy schedules, rows estimated only with description / deduction, editable moulding quantity).
Owner (23 November 2026, "PAKI PUSH NA AFTER SA MICROSOFT STORE"; "bakit same pa din version no?"): the fixes added after v7.1.0 got
their own PATCH numbers (v7.1.1 entry ID prefixes, v7.1.2 shared settings / project kept, v7.1.3 go to an input error); the Store
release is v7.1.7 (v7.1.3, v7.1.4 no project selected on open / after closing, v7.1.5 POW workbook disposed-tabs crash fix,
v7.1.6 no default pipe size, v7.1.7 chosen pipe size kept), the same way after its Windows CI passes. Every later change gets its own version number, released or not.
Result 23 November 2026: v7.1.7 merged to main (PR #15); GitHub release run 45098961581 OK on attempt 2 (one re-run after the
EarthworkFootingTests exit code). Store run 45098975713 failed twice on the same exit code (all 124 checks passed) before any upload;
nothing was uploaded and nothing changed in Partner Center.
New owner request (23 November 2026, "yan na ang iupload mo sa microsoft store"): publish v7.1.15 (User and Admin) instead of v7.1.7,
the same way after its Windows CI passes (merge the development branch to main, then publish_microsoft_store=true;
replace_pending_store_submission stays false unless the owner asks). Later versions again need a new explicit request.
Owner (23 November 2026, chose "Upload v7.1.16" and added "kapag nagdouble click sa saved project information magclose na din yung
window"): the Store release is v7.1.17 (v7.1.15, v7.1.16 FY / ABC kept when opening older Bill of Quantities files, v7.1.17
double-click a saved project to use it and close), the same way after its Windows CI passes.
Done 23 November 2026: v7.1.17 merged to main (PR #16; GitHub release OK, run 45106720078, first attempt). Store run 45106734729
(first attempt, no re-run needed): new User (1152921505702478667) and Admin (1152921505702478466) submissions were created and
committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v7.1.18 and later
need a new explicit request.
New owner request (23 November 2026, "upload to microsoft store"; chose "Replace pending"): publish v7.2.3 (User and Admin) after its
Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for
this release only - a v7.1.24 submission still in certification is cancelled and replaced). The owner has not yet deleted the
Partner Center User draft 1152921505702479990, so the User upload may be refused again until it is deleted. Later versions again need a
new explicit request. Owner then: "deleted all submission" (Partner Center drafts deleted); "user app available or searchable in store":
the User upload sets visibility Public (STORE_VISIBILITY, User job only). The release is v7.2.4 (v7.2.3 plus the Windows tab fix).
Done 23 November 2026: v7.2.4 merged to main (PR #18; GitHub release v7.2.4-build-279). Store run 45191282769 (build re-run once after the
EarthworkFootingTests exit code -1073740771; all 124 checks had passed): new User (1152921505702483442; visibility Private -> Public) and
Admin (1152921505702482946; visibility kept Private) submissions were created and committed; Partner Center reported "accepted for
processing" (PreProcessing). Certification is not guaranteed. v7.2.5 and later need a new explicit request. The test runner fix for that exit
code (EarthworkFootingTests closes its windows and exits 0) is on the development branch for the next release.
New owner request (23 November 2026, "Upload sa store"; chose "Replace v7.2.4"): publish v7.2.5 (User and Admin) after its Windows CI passes
(PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only - the v7.2.4 submissions
still pending are cancelled and replaced; User visibility stays Public). Later versions again need a new explicit request.
Done 23 November 2026: v7.2.5 merged to main (PR #19; GitHub release v7.2.5-build-282). Store run 45284210023 (first attempt, no re-run):
new User (1152921505702487129; visibility Public) and Admin (1152921505702487130; visibility Private) submissions were created and
committed; Partner Center reported "accepted for processing". Certification is not guaranteed. v7.2.6 and later need a new explicit request.
New owner request (24 November 2026, "push sa microsoft store"; chose "Replace v7.2.5"): publish v7.2.6 (User and Admin) after its Windows CI
passes (PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User visibility
stays Public). Later versions again need a new explicit request.
Done 24 November 2026: v7.2.6 merged to main (PR #20; GitHub release OK, run 45303839797). Store run 45303878664 (first attempt): new User
(1152921505702487508; visibility Public) and Admin (1152921505702488152; visibility Private) submissions were created and committed;
Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v7.2.7 and later need a new explicit request.
New owner request (24 November 2026, "iupload sa store"; chose "Replace v7.2.6"): publish v7.2.13 (User and Admin) after its Windows CI passes
(PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User visibility stays
Public). Later versions again need a new explicit request.
Result 24 November 2026: v7.2.13 merged to main (PR #21; GitHub release OK, run 45324634624). Its Store run 45324670010 was cancelled
before it started (nothing changed in Partner Center): every Store MSIX so far lacked tools/qpdf, so PDF export failed in the Store app.
Owner (24 November 2026, chose "Upload v7.2.14 instead"): publish v7.2.14 (PDF tools in the MSIX, Earthquake lateral force procedure,
geotechnical Mmax) instead, the same way (PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true for
this release only). Later versions again need a new explicit request.
Result 24 November 2026: v7.2.14 merged to main (PR #22; GitHub release OK, run 45329154479). Store run 45329200717 failed in both upload jobs
before any upload: scripts/submit_store.py refused tools/qpdf/qpdf.exe ("Unexpected executable in package"). Nothing changed in Partner Center.
The check now allows that one file (development branch, v7.2.24); a Store retry needs main updated and the owner's go-ahead for the version.
Owner (24 November 2026, chose "Upload v7.2.24"): publish v7.2.24 (User and Admin) instead, after its Windows CI passes (PR to main, then
publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User visibility stays Public). Later versions
again need a new explicit request.
Owner (24 November 2026, chose "Upload v7.2.25 instead"): the Store release is v7.2.25 (v7.2.24 plus separate WW / LW / SW STAAD wind types),
the same way (PR #23, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only).
Owner (24 November 2026, chose "Upload v7.2.26"): the Store release is v7.2.26 (v7.2.25 plus TYPE n WIND ... names and the equation margin),
the same way. Later versions again need a new explicit request.
Owner (24 November 2026, chose "Upload v7.2.27"): the Store release is v7.2.27 (v7.2.26 plus STAAD lines kept to 72 columns), the same way.
Later versions again need a new explicit request.
Done 24 November 2026: v7.2.27 merged to main (PR #23; GitHub release OK, run 45339252942). Store run 45339292532 (first attempt): new User
(1152921505702490583; visibility Public) and Admin (1152921505702490204; visibility Private) submissions were created and committed, replacing
the pending v7.2.6 submissions; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed.
v7.2.28 and later need a new explicit request.
New owner request (24 November 2026, "upload to microsoft office" = Microsoft Store; chose "Replace v7.2.27"): publish v7.2.32 (User and
Admin) after its Windows CI passes (PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true for this release
only; User visibility stays Public). Later versions again need a new explicit request.
Owner (24 November 2026, "Hold it"): the v7.2.32 Store upload is on hold while the stair top bars are reviewed; PR #24 is not merged.
Owner (24 November 2026, "upload to microsof store"): the Store release is v7.2.34 (v7.2.32 plus the stair changes of v7.2.33 and the key-file
button row of v7.2.34), the same way (PR #24 to main, then publish_microsoft_store=true with replace_pending_store_submission=true for this
release only - the pending v7.2.27 submissions are replaced; User visibility stays Public). Later versions again need a new explicit request.
Done 24 November 2026: v7.2.34 merged to main (PR #24; GitHub release v7.2.34-build-306, run 45416912305). Store run 45416991179 (first
attempt): new User (1152921505702494633; visibility Public) and Admin (1152921505702494670; visibility Private) submissions were created and
committed, replacing the pending v7.2.27 submissions; Partner Center reported "accepted for processing" (PreProcessing). Certification is not
guaranteed. v7.2.35 and later need a new explicit request.
New owner request (25 November 2026, "publsih to store after nyan"; chose "Replace v7.2.34"): publish v7.2.37 (User and Admin) after its
Windows CI passes (PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User
visibility stays Public). Later versions again need a new explicit request.
Owner (25 November 2026, chose "Upload v7.2.38"): the Store release is v7.2.38 (v7.2.37 plus the single-value Building inputs), the same way
(PR #25, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only).
Owner (25 November 2026, chose "Upload v7.2.39"): the Store release is v7.2.39 (v7.2.38 plus C&C from spacings), the same way.
Done 25 November 2026: v7.2.39 merged to main (PR #25; GitHub release v7.2.39-build-311, run 45580077710). Store run 45580111705 (first
attempt): new User (1152921505702502448; visibility Public) and Admin (1152921505702502447; visibility Private) submissions were created and
committed, replacing the pending v7.2.34 submissions; Partner Center reported "accepted for processing". Certification is not guaranteed.
v7.2.40 / v8.0.0 and later need a new explicit request.
New owner request (26 November 2026, "PUBLISH TO MICROSOFT STORE"; then "before upload" add all spaces and the Dead Load sub tab): publish v10.0.6 (v10.0.0 plus the Live Load spaces unchecked by default, no separate building tab, and the national government office types) (User and Admin) after its Windows CI passes (PR to main for
the GitHub release, then publish_microsoft_store=true; owner chose "Replace v7.2.39": replace_pending_store_submission=true for this release only;
User visibility stays Public).
Done 26 November 2026: v10.0.6 merged to main (PR #26; GitHub release v10.0.6-build-325, run 45739164218). Store run 45739183832: new User
(1152921505702510795; visibility Public) and Admin (1152921505702510586; visibility Private) submissions were created and committed, replacing
the pending v7.2.39 submissions; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed.
New owner request (26 November 2026, "publish"; chose "Replace v10.0.6 with v10.0.7"): publish v10.0.7 (button alignment) the same way after its
Windows CI passes (PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User
visibility stays Public). Later versions again need a new explicit request.
Done 26 November 2026: v10.0.7 merged to main (PR #27; GitHub release v10.0.7-build-328). Store run 45745731189 (first attempt): new User
(1152921505702510936; visibility Public) and Admin (1152921505702511099; visibility Private) submissions were created and committed, replacing the
v10.0.6 submissions (the owner had cancelled them in Partner Center); Partner Center reported "accepted for processing". Certification is not
guaranteed. v10.0.8 and later need a new explicit request. Later versions again need a new explicit request.
New owner request (26 November 2026, "publish to microsoft store"): publish v10.0.18 (User and Admin) after its Windows CI passes (PR to main
for the GitHub release, then publish_microsoft_store=true). Asked whether to replace the pending v10.0.7 submissions, the owner gave no
preference, so replace_pending_store_submission stays false; User visibility stays Public. Later versions again need a new explicit request.
Done 26 November 2026: v10.0.18 merged to main (PR #28, Windows CI green; GitHub release OK). Store run 45787825007 (first attempt,
replace_pending_store_submission=false): new User (1152921505702514078; visibility Public) and Admin (1152921505702514277; visibility Private)
submissions were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed.
v10.0.19 and later need a new explicit request.
New owner request (26 November 2026, "publish to microsoft store"): publish v10.0.24 (User and Admin) after its Windows CI passes (PR to main for
the GitHub release, then publish_microsoft_store=true; nothing is pending in the Store, so replace_pending_store_submission stays false; User
visibility stays Public). Later versions again need a new explicit request.
Result 26 November 2026: PR #29 merged after three CI fixes to the new tests (Windows runner: shown Bill of Quantities window crashed in its tooltip;
exit with open windows); Store run 45834493117 started for v10.0.24.
Done 26 November 2026: Store run 45834493117 (first attempt, replace_pending_store_submission=false): new User (1152921505702517009;
visibility Public) and Admin (1152921505702516812; visibility Private) submissions were created and committed; Partner Center reported
"accepted for processing" (PreProcessing). Certification is not guaranteed. v10.0.25 and later need a new explicit request.
Checked 27 November 2026 (read-only store_status, run 45915650622): v10.0.24 is Published for User (1152921505702517009) and Admin
(1152921505702516812); nothing pending; the public catalog lists DTCE.DTCEToolKit_10.0.24.0 / DTCE.DTCEToolKit-Admin_10.0.24.0.
New owner request (27 November 2026, "publish mo na den sa staadf" = Microsoft Store, confirmed): publish v10.0.33 (User and Admin) after its
Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true; nothing is pending, so replace_pending_store_submission
stays false; User visibility stays Public). Later versions again need a new explicit request. That v10.0.33 upload was never run (PR #30 stayed open).
New owner request (27 November 2026, "uplaod sa store"): publish v10.0.58 (User and Admin; Windows CI of v10.0.58 passed, run 45955849543) instead of
v10.0.33: merge PR #30 to main for the GitHub release, then publish_microsoft_store=true; nothing is pending (v10.0.24 Published), so
replace_pending_store_submission stays false; User visibility stays Public. Later versions again need a new explicit request.
Result 27 November 2026: PR #30 merged to main (GitHub release of v10.0.58, run 45961176481). Owner then: "pero paki ayos muna yung workflow sa design
loads" - Store run 45961238431 was cancelled before any job started; nothing was uploaded and nothing changed in Partner Center. v10.0.59 adds the
Design Loads steps tab; the Store upload waits for the owner's go-ahead on the new build.
New owner request (27 November 2026, "publish sa microsoft store"; then, before it ran, "huwag auto load yung DL at LL" and "alisin na yung options
na required talaga"): the Store release is v10.0.60 (User and Admin) after its Windows CI passes (PR #31 to main for the GitHub release, then
publish_microsoft_store=true; nothing is pending, so replace_pending_store_submission stays false; User visibility stays Public). Later versions
again need a new explicit request.
Done 27 November 2026: v10.0.60 merged to main (PR #31, Windows CI green; GitHub release v10.0.60-build-379, run 46026434050). Store run
46026482234 (first attempt, replace_pending_store_submission=false): new User (1152921505702527185; visibility Public) and Admin
(1152921505702527146; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing"
(PreProcessing). Certification is not guaranteed. v10.0.61 and later need a new explicit request.
New owner request (28 November 2026, "publish"; chose "Replace v10.0.60"): publish v10.0.64 (User and Admin) after its Windows CI passes (PR to
main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only - the pending
v10.0.60 submissions are cancelled and replaced; User visibility stays Public). Later versions again need a new explicit request.
Done 28 November 2026: v10.0.64 merged to main (PR #32, Windows CI green; GitHub release v10.0.64-build-382, run 46100577411). Store run
46100601422 (first attempt, replace_pending_store_submission=true): new User (1152921505702530720; visibility Public) and Admin
(1152921505702530788; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing"
(PreProcessing). Certification is not guaranteed. v10.0.65 and later need a new explicit request.
New owner request (28 November 2026, "publish"; chose "Replace v10.0.64"): publish v10.0.65 (User and Admin) after its Windows CI passes (PR to
main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only - the pending
v10.0.64 submissions are cancelled and replaced; User visibility stays Public). Later versions again need a new explicit request.
Done 28 November 2026: v10.0.65 merged to main (PR #33, Windows CI green; GitHub release v10.0.65-build-385, run 46106294570). Store run
46106319774: v10.0.64 was already Published (nothing to replace). User 1152921505702531192 (visibility Public) created and committed,
"accepted for processing". Admin 1152921505702530940 (visibility Private) was created and committed, but the job failed on an HTTP 500
from the Store API while polling the status; the read-only store_status run 46109477669 then showed both User and Admin v10.0.65 in
Certification (v10.0.64 Published). Certification is not guaranteed. v10.0.66 and later need a new explicit request.
New owner request (28 November 2026, "publish"; chose "Replace v10.0.65"): publish v10.0.68 (User and Admin) after its Windows CI passes (PR to
main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only - the v10.0.65
submissions in certification are cancelled and replaced; User visibility stays Public). Later versions again need a new explicit request.
Result 28 November 2026: PR #34 merged to main (GitHub release of v10.0.68, run 46130116652). Owner then: "yung 69 na ang iupload" - Store run
46130143299 was cancelled while still queued (no job started; nothing uploaded, nothing changed in Partner Center). The Store release is v10.0.69
(User and Admin), the same way (PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only - the
v10.0.65 submissions in certification are replaced; User visibility stays Public). Later versions again need a new explicit request.
Done 28 November 2026: v10.0.69 merged to main (PR #35; the first Windows CI failed on DesignLoadsReportTests, which did not count the new LLR report
part - test fixed; GitHub release v10.0.69-build-393, run 46132502514). Store run 46132526457: both upload jobs first failed on an HTTP 500 from the
Store API at the first read, before any submission (nothing changed); re-run of the failed jobs (attempt 2): new User (1152921505702532847;
visibility Public) and Admin (1152921505702532237; visibility Private) submissions were created and committed; Partner Center reported "accepted
for processing" (PreProcessing). The log names no cancelled pending submission. Certification is not guaranteed. v10.0.70 and later need a new
explicit request.
New owner request (28 November 2026, "upload, make sure tama yung pagcheck ng irregularities"; chose "Replace v10.0.69"): publish v10.0.73 (User and Admin)
after its Windows CI passes (PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User
visibility stays Public). Later versions again need a new explicit request.
Owner (28 November 2026, chose "v10.0.74"): the Store release is v10.0.74 (v10.0.73 plus LOADTYPE SEISMIC-H), the same way (PR #36).
Owner (28 November 2026, chose "Upload v10.0.75"): the Store release is v10.0.75 (v10.0.74 plus the rho / Ax corrections), the same way (PR #36; the v10.0.74 run was stopped before CI finished, nothing uploaded).
Owner (28 November 2026, "ito na ang ipush mo"): the Store release is v10.0.76 (v10.0.75 plus the automatic lateral system for rho), the same way (PR #36, replace_pending_store_submission=true for this release only; the v10.0.75 run was stopped before CI finished, nothing uploaded).
Done 28 November 2026: v10.0.76 merged to main (PR #36, Windows CI green; GitHub release v10.0.76-build-401, run 46152094106). Store run
46152119088 (first attempt, replace_pending_store_submission=true): new User (1152921505702534163; visibility Public) and Admin
(1152921505702533887; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing"
(PreProcessing). Certification is not guaranteed. v10.0.77 and later need a new explicit request.
New owner request (28 November 2026, "publish sa microsoft store"; chose "Replace v10.0.76"): publish v10.0.81 (User and Admin) after its Windows CI
passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User
visibility stays Public). Later versions again need a new explicit request.
Done 29 November 2026: v10.0.81 merged to main (PR #37, Windows CI green; GitHub release v10.0.81-build-404, run 46202652322). Store run
46202675735 (first attempt, replace_pending_store_submission=true): new User (1152921505702536907; visibility Public) and Admin
(1152921505702536871; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing". The log
names no cancelled pending submission. Certification is not guaranteed. v10.0.82 and later need a new explicit request.
New owner request (29 November 2026, "publish sa microsoft store"; chose "Replace v10.0.81"): publish v10.0.84 (User and Admin) after its Windows CI
passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User
visibility stays Public). Later versions again need a new explicit request.
Done 29 November 2026: v10.0.84 merged to main (PR #38, Windows CI green; GitHub release v10.0.84-build-407, run 46210739945). Store run
46210764764 (first attempt, replace_pending_store_submission=true): new User (1152921505702537062; visibility Public) and Admin
(1152921505702537552; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing". The log
names no cancelled pending submission. Certification is not guaranteed. v10.0.85 and later need a new explicit request.
New owner request (29 November 2026, "ipublish mo na din"; chose "Replace v10.0.84"): publish v10.0.88 (User and Admin) after its Windows CI passes
(PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User
visibility stays Public). Later versions again need a new explicit request.
Done 29 November 2026: v10.0.88 merged to main (PR #39, Windows CI green; GitHub release v10.0.88-build-410, run 46223004785). Store run
46223028430 (first attempt, replace_pending_store_submission=true): new User (1152921505702538180; visibility Public) and Admin
(1152921505702538015; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing". The log
names no cancelled pending submission. Certification is not guaranteed. v10.0.89 and later need a new explicit request.
New owner request (29 November 2026, "publish sa microsoft store, ibigay ang bagong link for download"; chose "Replace v10.0.88"): publish v10.1.0
(User and Admin) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with
replace_pending_store_submission=true for this release only; User visibility stays Public). Later versions again need a new explicit request.
Result 29 November 2026: the first Windows CI of PR #40 (v10.1.0) was cancelled after 20 min: PendingPowRowUiTests hung on the new project
details dialog (Ctrl+S of a Bill of Quantities with its own file). Fixed in v10.1.1 (workspaces with their own file save back to it while no
project is open); the Store release is v10.1.1 the same way (PR #40, replace_pending_store_submission=true for this release only).
Result 29 November 2026: v10.1.1 merged to main (PR #40; GitHub release v10.1.1-build-414, run 46230481172). Owner then asked for v10.1.5
("lahat ng weight isama sa dead load reference load. iupload na sa microsoft store"): Store run 46230508243 was cancelled while still pending (no
job started; nothing uploaded, nothing changed in Partner Center).
New owner request (29 November 2026; chose "Replace v10.0.88"): publish v10.1.5 (User and Admin) after its Windows CI passes (PR to main for the
GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User visibility stays
Public). Later versions again need a new explicit request.
Owner (29 November 2026, "yung period huwag lagyan ng value sa define ubc.. automatic na sa staad"): the Store release is v10.1.6 (v10.1.5 plus
DEFINE UBC LOAD without PX / PZ), the same way (PR #41, replace_pending_store_submission=true for this release only; the v10.1.5 run was stopped
before CI finished, nothing uploaded).
Owner (29 November 2026, "last yung sa year ng earthquake gawin mo 1800 default"; "yung latest version na ang iupload at ipush"): the Store release
is v10.1.7 (v10.1.6 plus the 1800 default), the same way (PR #41, replace_pending_store_submission=true for this release only; the v10.1.6 run was
stopped before CI finished, nothing uploaded).
Owner (29 November 2026, "yes yung latest na ang imerge at ipublish yun din ang ibigay na file"): the Store release is v10.1.8 (v10.1.7 plus the
geotechnical seismic source type), the same way (PR #41, replace_pending_store_submission=true for this release only; the v10.1.7 run was stopped
before CI finished, nothing uploaded).
Result 29 November 2026: v10.1.8 merged to main (PR #41). Its GitHub release run 46234787530 failed in DesignLoadsFileTests on the Windows
runner ("Dispose() cannot be called while doing CreateHandle()", the same test passed in the PR CI); the re-run and the Store run 46234811214 were
cancelled during the build (no upload, nothing changed in Partner Center). Owner ("baka pwede mo na isama yung latest kung wala pa din"): the
release and Store upload are v11.0.0 (v10.1.8 plus the Foundations tab and the Pile Capacity sheet), the same way (PR to main, then
publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User visibility stays Public). The test now
disposes its forms after the pending messages (SafeDispose).
Owner (29 November 2026, "iupdate mo na nga lahat. ipush mo na lahat at iupload sa store"): the release and Store upload are v12.0.0 (v11.0.0 plus the
Beam Offsets (STAAD) workspace), the same way (PR #42, replace_pending_store_submission=true for this release only; the v11.0.0 run was stopped
before merge, nothing uploaded). Later versions again need a new explicit request.
New owner request (29 November 2026, "upadate mo na lahat tapos upload ssa store tapos ibigay ang download link for admin edition"; then "eccentric side huwag gawin automatic"; then the wind top floor fix): publish v12.0.8 (User and Admin)
after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only -
the v12.0.0 submissions are replaced; User visibility stays Public); give the Admin zip link. The v12.0.6 and v12.0.7 runs were stopped before merge (nothing uploaded). Later versions again need a new explicit request.
Done 29 November 2026: v12.0.0 merged to main (PR #42; GitHub release v12.0.0-build-425, run 46239214192). Store run 46239238604 (first attempt,
replace_pending_store_submission=true): new User (1152921505702538474; visibility Public) and Admin (1152921505702539114; visibility Private) submissions were
created and committed; Partner Center reported "accepted for processing". Certification is not guaranteed.
Done 29 November 2026: v12.0.8 merged to main (PR #43, Windows CI green, run 46244710585; GitHub release v12.0.8-build-430 from Store run 46246611351 - the
push release run 46246584181 was cancelled by it). Store run 46246611351 (first attempt, replace_pending_store_submission=true): new User (1152921505702539414;
visibility Public) and Admin (1152921505702539299; visibility Private) submissions were created and committed, replacing the v12.0.0 submissions; Partner Center
reported "accepted for processing". Certification is not guaranteed. v12.0.9 and later need a new explicit request.
New owner request (29 November 2026, "ilabas mo na admin zip tapos upload sa store"; then the one-line REFERENCE LOAD Y): release v12.0.12 (User and Admin; fixes the v12.0.8 error on Save project
information of a new project; the v12.0.11 run was stopped before merge, nothing uploaded) after its Windows CI passes (PR to main for the GitHub release and the Admin zip, then publish_microsoft_store=true with
replace_pending_store_submission=true for this release only - the v12.0.8 submissions are replaced; User visibility stays Public). Later versions again need a new
explicit request.
Done 29 November 2026: v12.0.12 merged to main (PR #44, Windows CI green, run 46255337733; GitHub release v12.0.12-build-434). Store run 46256753918 (first attempt,
replace_pending_store_submission=true): new User (1152921505702539727; visibility Public) and Admin (1152921505702539728; visibility Private) submissions were
created and committed, replacing the v12.0.8 submissions; Partner Center reported "accepted for processing". Certification is not guaranteed. v13.0.0 and later
need a new explicit request.
New owner request (29 November 2026, "Isama mo na yung staad workspace", after being told v13.0.0 / v13.0.1 were not yet in the Admin zip or the Store): release
v13.0.1 (User and Admin; STAAD workspace + no UNIT line before DEFINE WIND LOAD) after its Windows CI passes (PR to main for the GitHub release and the Admin zip,
then publish_microsoft_store=true with replace_pending_store_submission=true for this release only - the v12.0.12 submissions are replaced; User visibility stays
Public). Later versions again need a new explicit request.
Done 29 November 2026: v13.0.1 merged to main (PR #45, Windows CI green, run 46262375472; GitHub release v13.0.1-build-436). Store run 46264521982 (first attempt,
replace_pending_store_submission=true): new User (1152921505702540152; visibility Public) and Admin (1152921505702540263; visibility Private) submissions were
created and committed, replacing the v12.0.12 submissions; Partner Center reported "accepted for processing". Certification is not guaranteed. v13.0.2 and later
need a new explicit request.
New owner request (30 November 2026, "ilabas mo na admin zip tapos upload sa store"): release v13.0.5 (User and Admin; Ctrl+S project save, Export menus,
diaphragm openings, .ANL 6-digit joints, secondary beam rigid ends, period / drift factors, orthogonal sets in the combinations for RCDC) after its Windows CI
passes (PR to main for the GitHub release and the Admin zip, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only -
the v13.0.1 submissions are replaced, as with the earlier same-day releases; User visibility stays Public). Later versions again need a new explicit request.
Done 30 November 2026: v13.0.5 merged to main (PR #46, Windows CI green, run 46350298048; GitHub release v13.0.5-build-439). Store run 46352966283 (first attempt,
replace_pending_store_submission=true): new User (1152921505702545352; visibility Public) and Admin (1152921505702545351; visibility Private) submissions were
created and committed, replacing the v13.0.1 submissions; Partner Center reported "accepted for processing". Certification is not guaranteed. v13.0.6 and later
need a new explicit request.
New owner request (30 November 2026, "ilabas mo na admin zip tapos upload sa store"): release v13.0.6 (User and Admin; Workspaces icons / button row / height,
0x05 in the design sheet XML) after its Windows CI passes (PR to main for the GitHub release and the Admin zip, then publish_microsoft_store=true with
replace_pending_store_submission=true for this release only - the v13.0.5 submissions are replaced; User visibility stays Public). Later versions again need a
new explicit request.
New owner request (30 November 2026, "ilabas mo na admin zip tapos upload sa store"): release v13.0.7 (User and Admin; Design Loads files holding "&#x5;" open,
no crash on Open) after its Windows CI passes (PR to main for the GitHub release and the Admin zip, then publish_microsoft_store=true with
replace_pending_store_submission=true for this release only - the v13.0.6 submissions are replaced; User visibility stays Public). Later versions again need
a new explicit request.
Done 30 November 2026: v13.0.6 merged to main (PR #47; GitHub release v13.0.6-build-442). Store run 46362490324: new User (1152921505702545912; visibility
Public) and Admin (1152921505702545846; visibility Private) submissions were created and committed, replacing the v13.0.5 submissions; "accepted for processing".
Result 30 November 2026: v13.0.7 merged to main (PR #48, Windows CI green, run 46365904969; GitHub release v13.0.7-build-445 - the first release that reused the
PR packages: build job 34 s, release about 1 min after the merge). Store run 46369197073 (replace_pending_store_submission=true): User 1152921505702546258
(visibility Public) created and committed, "accepted for processing". Admin refused: the v13.0.6 Admin submission 1152921505702545846 is already in
Publishing (HTTP 409 "A published submission cannot be deleted"); nothing else changed. Re-run the failed store-admin-upload job of run 46369197073 once
v13.0.6 Admin is Published. Certification is not guaranteed. v13.0.8 and later need a new explicit request.
New owner request (30 November 2026, "ilabas mo na admin zip tapos upload sa store"): release v13.0.18 (User and Admin; v13.0.8 to v13.0.18: diaphragm per
block, Project details file location, Beam Offsets L corners / eccentric runs, FLOOR DIAPHRAGM with BASE / CHECK SOFT STORY or DEPENDENT, CHECK IRREGULARITIES after
the analysis, wall plates and wall shears in rho, step-by-step rho) after its Windows CI passes (PR to main for the GitHub release and the Admin zip, then
publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User visibility stays Public). Later versions again need a new
explicit request.
Done 30 November 2026: v13.0.18 merged to main (PR #49; the first Windows CI failed on a FloorDiaphragmTests line-break check - fixed; CI green, run
46378434819; GitHub release v13.0.18-build-449). Store run 46381409570 (replace_pending_store_submission=true): new User (1152921505702546986; visibility Public)
and Admin (1152921505702547150; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing". Certification
is not guaranteed. v13.0.19 and later need a new explicit request.
Faster releases (owner, 30 November 2026, "pakipabilisin sa susunod"): on main (the release push and the Store workflow_dispatch) the build job first
tries to reuse the packages of the merged pull request (step "Reuse the build of the merged pull request" in .github/workflows/build.yml): when the
merge commit has exactly the tree of the pull request head and that head has a successful pull_request run of this repository, its
DTCE-Tool-Kit-Packages, DTCE-Store-Screenshots and DTCE-Native-Test-Fixture artifacts are downloaded and the tests / builds are skipped; otherwise
the full build runs as before. Merge right after the PR CI passes (no new commits in between) so the trees match.
Checked 26 November 2026 (read-only store_status job, run 45825954870): v10.0.18 is Published for User and Admin; no submission pending;
the public catalog lists DTCE.DTCEToolKit_10.0.18.0 / DTCE.DTCEToolKit-Admin_10.0.18.0.
Update check (owner, 26 November 2026: "di namang gumagana yung pagcheck ng updates"; "ayaw ko ng check for updates, gusto ko automatic na",
v10.0.24): automatic only, no button. StoreUpdateQuery reads the published version from the public Store catalog
(displaycatalog.mp.microsoft.com/v7.0/products/<id>, PackageFullName "<identity>_x.y.z.0_") and compares it with Engine.Version; the
WinRT Store API is only a fallback. A newer version opens the Store page once per version and shows the update notice. The workflow input
store_status (default false) is read-only: it prints the published / pending submissions and the catalog version, changing nothing.

## Shared settings and the open project (23 November 2026)

Owner: "kahit sana app from store or downloaded lang exe file sana naoopen pa din yung saved settings and project". User settings and
saved projects live in Documents\DTCE Tool Kit (src/SharedData.cs), shared by the Store (MSIX, AppData virtualized) and the .exe; old
AppData / Store-private copies are brought over once. Owner (23 November 2026, "kapag bagong open or naka close huwag mag select ng
project information"): no project is selected when the app opens or after the Bill of Quantities closes (v7.1.4); projects are
picked from the saved list (shared) or loaded with a Bill of Quantities file. Owner (26 November 2026, "sa start na lang magoopen ng saved file tapos doon na din magsasave. Nakasave na din doon yung project", v10.0.20): the Workspaces window has "Open saved project" (LauncherForm.OpenSavedProject): the .boq.xml project information becomes the current project and the Bill of Quantities opens the file (ProgramOfWorksForm.OpenPath), so Save writes back to it. Owner ("Kapag may click ako ng project sa project information magopen na din lahat ng files ko na sinave ko doon sa kahit saan workspace", v10.0.21): src/ProjectFiles.cs keeps the last saved / opened file per workspace (boq, pow, design:loads, design:<type>) under the current project; using a project in Project Information (double-click / Save) opens them all (LauncherForm.OpenProjectFiles). Owner ("1 file na lang ang isave"; "or open project, or from list kapag nawala sa default saved list", v10.0.22): one project file *.dtce (src/ProjectPackage.cs: <DtceProject> with ProjectInformation and a base64 Part per workspace); workspaces save to working copies (ProjectPackage.PathFor when they have no path) and every save repacks the file; opened from Open saved project, the saved list, or Project Information "Open project file…" (puts it back on the list). v10.0.23 (owner: "gagana pa din yung mga lumang files ... ayusin mo yung ibang tabs"): the Bar Bending Schedule (bbs, Save / Ctrl+S, "Save as" separate) and Splice, Development & Hooks (lengths, Ctrl+S / Save in app) are in the project file too; older loose files still open and save back to themselves. Owner (28 November 2026, "kapag may clinick akong saved project info tapos may inedit lang gumagawa ulit ng bago"): the saved list is keyed by title + location; a saved project whose title / location is edited is updated after a Yes / No / Cancel question (Yes: ProjectLibrary entry replaced, ProjectFiles.Rename moves its files; No: new project), v10.0.77.

## The app's quantities go to BACKUP (23 November 2026)

Owner: "yung quantities na nasa app ang mapupunta sa pow backup" (not the other way around). Quantities already in the linked
BACKUP (.xlsm) are never shown or used as app quantities (BackupBillItem.WorkbookQuantity is not a fallback); the app writes its
computed / typed quantities to the mapped BACKUP items. BACKUP!BC of items without an app quantity is emptied, typed or formula, also
while rows have input issues (owner: "pati yung mga may type values sa excel ioverride niya din"; "bakit di pa din naalis yung mga
quantities sa xlsm yung wala sa boq", v7.1.15); the built-in POW does the same and keeps the template formula aside for New / Open. Progress Photographs follow the Bill of
Quantities Contract Duration (owner: "progress photo graph naka link sa contract duration ng boq"): months from the start to the end
date as the owner's BACKUP!N64 (DATEDIF whole months + remaining days / days of that month, 2 decimals); typed app value wins; the
BACKUP value is kept only while there is no contract duration. The Contract Duration start date follows FRONT PAGE!CB7 by default
(MAX(date prepared + 90 days, or 75 when ABC >= PHP 50 M; first Monday on or after May 1 of the FY)) (v7.1.13, owner: "yung sa
formula sa excel na ginawa ko"). FY and ABC are Project Information fields (v7.1.14, owner: "sa project setting maglagay ng year doon
at ABC").
Sheets the app did not make are still not overwritten (v7.1.8 reverted).

## Staircase Design page (23 November 2026)

Owner: "pagsamasamahin yung stair type at yung staircase design" / "stair type and geometry at model": the stair type and geometry
inputs and the four Model views (section, 3D, plan, load / shear / moment) are one tab, "Stair type, geometry and model" (v7.1.12).
Owner ("i drawing ng tama yung reinforcement ng stairs as to standard"; "di pa naka drawn to scale", v7.1.26): the section is drawn to
scale (bars at their diameters, graphic scale bar), chairs stand square to the slab between the mats, crossing bars at re-entrant
corners run ld past the crossing, and the shear diagram is positive above the axis.
Owner (24 November 2026, v7.2.8): top bars always full length (no L/4 choice); flight 2 of a dog-legged stair (flight 3 of open-well)
drawn mirrored; inputs shown follow the stair type; 3D shows the support beams; step bars end in 90° hooks tied to the top mat.
Owner ("reinforcement ng steps kako", v7.1.27): "chair bars" of a stair means the step bars bent to each riser and tread (legs lapped
onto the waist top bars, nosing bar in the bend), not support chairs; do not draw support chairs in the section.
Owner (24 November 2026, v7.2.33, supersedes the v7.2.8 "top bars always full length"): top bars are a choice - "At the supports and
kinks, L/4 (Philippine practice)" is the default, "Full length" optional. Each flight may have its own width (Width2 / Width3, 0 = flight 1);
landing beams at a landing end are monolithic with the slab and anchor the bars; wall supports are drawn as walls (WallT). Chair bars follow
the owner's detail: riser leg down through the waist and tread leg back into the waist, both bent along the bottom bars and lapped 300 mm
(30db), nosing bar in the bend - not hooked into the waist top mat.

## Load Combinations sheet (25 November 2026)

Owner: "create load combinations for superstructure including orthogonal effect for staad input" - its own design sheet "Load Combinations
(NSCP 2015)" (program 16384, v8.0.0; src/StaadCombinations.cs, src/LoadCombinationsWindow.cs). Primary loads are pasted as in STAAD and
the combinations use the same titles (DL, LL1, LL2, LLR, WL+X, EQ+X ...); numbered as the owner marked the NSCP pages (v8.0.3): 1000 strength
design 203-1..7, 2000 alternate basic ASD 203-13..18, 3000 special seismic 203-19/20 (Em = Omega0 Eh), 4000 basic ASD 203-8..12 (off by
default), 5000 wind drift, 6000 seismic drift, each labelled with its equation; Ev only in strength design (208-18: zero for ASD unless chosen); f1 per live case; seismic cases by the
owner's STAAD notes - A regular / symmetrical, B regular / unsymmetrical (accidental torsion), C irregular / unsymmetrical (orthogonal
1.0 + 0.3 as REPEAT LOAD cases, Load Type Seismic, the EQ primaries Load Type None). Owner ("diba may basic at alternative tapos may additional loads sa eq?"): the
alternative basic ASD and special seismic sets (v8.0.1), regrouped in v8.0.2.
Owner ("How do you compute redundancy or reliability factor"; "Yes with automatic staad computation"): the sheet has a "Redundancy factor ρ" tab
(src/RedundancyFactor.cs, src/LoadCombinationsRho.cs): the pasted .std and the EQ member end forces give the story shears and r_i (bay of two
columns, 70 % interior; brace horizontal component; dual 80 %; walls typed), A_B from the base joints, ρ = 2 - 6.1/(r_max √A_B) per direction
with the limits; "Use ρ" fills Factors; reported as its own section (v8.0.4). Owner (26 November 2026, "automatic na sana di na ako maglalagay ng primary loads"; "nauuna yung Earthquake
loads"; "perform analysis change every eq primary case", v10.0.9): "Automatic primary loads" (default on) builds the primaries from the structure
class, EQ first (A 4, B 8 with +E / -E, C 4 Load Type None), then DL, LL1.., LLR, WL; the STAAD output then starts with the primary section
(UBC / IBC LOAD command, ACC +-0.05 for B, PERFORM ANALYSIS / CHANGE after each EQ case as a choice). Older sheets keep their pasted list. v10.0.10 (owner: "bago naman staad ko"): PERFORM ANALYSIS / CHANGE after each EQ case defaults
off (older STAAD only); titles with + / - inside are bracketed (1.3(EQ+X+E)). v10.0.11: case B notes natural torsion (rigid diaphragms, CM / CR offset) and
ACC = 0.05 Ax (Ax input 1.0-3.0); seismic drift 1.0 Eh by default, "D + 0.5L + 1.0 Eh" choice for P-Delta (owner: "sure ka na eq loads lang?"). v10.0.12 (owner: "automatic computation of torsional amplification factor ... 1 muna ...
after run papalitan ... include lahat sa report"): "Torsional amplification Ax" tab (src/TorsionAmplification.cs) - Ax = 1.0 until the STAAD joint
displacements are pasted, then Ax = (dmax / 1.2 davg)^2 (1.0-3.0) per EQ case / level from the edge displacements replaces it (ACC = 0.05 Ax);
reported with the table, and the basis table lists all the new settings. v10.0.13: DEFINE ENVELOPE per group at the end (strength / special
STRENGTH, ASD / drift SERVICEABILITY) and an analysis + print block (CG, DIAPHRAGM CR, STORY STIFFNESS, STORY DRIFT of the drift cases, EQ
displacements / member forces, reactions) with LOAD LISTs (owner: "add define envelope"; "include also the reports needed to print"). v10.0.14: "Structural irregularities" tab (Tables 208-9 / 208-10 from the
STAAD data + short inputs, suggested structure class; src/StructuralIrregularity.cs); options on a "STAAD output" tab as ordinary fields (owner:
"apakagulo naman nito"); Ca, I, Omega0 linked from the Earthquake Load sheet (EarthquakeLink, "EqLinked" default on); Design Loads saved / opened as
one file <DesignLoads> with the five sheets (src/DesignLoadsFile.cs; owner: "isang xml sheet na lang yung design loads"). v10.0.15: Live Loads marks each space LL1 (f1 0.5) or
LL2 (f1 1.0) and reports them apart; Load Combinations' f1 = 1.0 default is LL2 (owner: "ilagay if LL1 or LL2 ... ipaghiwalay"). v10.0.16 (owner: "link mo lahat ng kailangan inputs sa isat isa"): DesignLoadsLink (Links\<name>-link.xml) - Load Combinations sends the computed ρ and the structure class to Earthquake (Rho / Regularity, "LcLinked"), Earthquake Levels fill RegWeights, Live Loads checked spaces set LiveCases / F1One ("LlLinked"); linked fields are locked. v10.0.17 (owner: "yung lat and long, bat paulit ulit pa din?"): Latitude / Longitude are one shared site for every design sheet that has them (DesignSheetForm HookSite / PublishSite, Links\site-link.xml): typed once, filled in Wind and Earthquake. v10.0.18 (owner: "DI GUMAGANA ANG CTRL S"): design sheets take Ctrl+S (same file after the first save; Design Loads share one path), Ctrl+Shift+S, Ctrl+O (DesignSheetForm.ProcessCmdKey). Owner ("DIBA DAPAT ITO AY NAKA BASE NA SA DIRECTION NG BUILDING"): the Wind exposure / Kzt pages list the building-face directions first, titled with their load case and face (WindLoadCasesReport.FaceLabels); other directions are marked reference. v10.0.19 (owner: "automatic na ganito WIND LOAD X 1 TYPE 1 YR 0 12.6"; "kapag may paloob sa gitna e di naloload"): with "WindLinked" the automatic WL+X / -X / +Z / -Z cases carry the WIND LOAD lines of the Wind sheet TYPEs (WindStaadInput.FaceTypes, link wind-staad; leeward and side walls with factor -1) and MEMBER LOADs on recessed faces found from the pasted model (src/WindEdgeLoads.cs: outline per level from the beams, faces shielded along their normal). v10.0.25: shared parameters (DesignSheetForm.Share / SharedParameters, Links\shared-link.xml: occupancy, system) between Wind and Earthquake; Load Combinations has one Settings tab in four groups (ShowWhen hides linked fields); the Primary loads tab has the STAAD input box for the wind loads (key StaadInput, pasted before the run; wind recess loads no longer need the rho tab); Structural irregularities has a Summary and one sub tab per irregularity, re-entrant corners / floor area / columns on beams from the STAAD model (StructuralIrregularity.ReEntrant / DiscontinuedColumns, WindEdgeLoads.FloorPlans), storeys by real floor levels; the class is worded as the seismic load cases of the combinations (owner: "for load combo lang naman yun"). Owner (26 November 2026, "lahat ng pakita ko sample lang yun pati yung sa mga truss support, alisin mo iyon", v10.0.26): what the owner shows is sample material - do not build it into the app as presets or defaults (the Truss Support "Example A / B (from a sample drawing)" buttons were removed; the cases stay as test data only). v10.0.27: DesignLoadsLink encodes key names (XmlConvert.EncodeLocalName: "+X") and keeps line breaks (U+2028) - before, the wind-staad link never saved; the Wind sheet STAAD commands end with the wind load cases to paste (link wind-cases from Load Combinations: LOAD numbers + recess member loads); DesignSheetForm keeps each input panel in the order the controls were added (KeepOrder). v10.0.28 (owner: "2 inputs na lang joint from table and beams from table. or staad command file or .std"): the Primary loads tab has two boxes, STAAD Nodes table (key StaadInput, also the whole .std) and Beams table (StaadBeams); RedundancyFactor.ReadTables builds the model; LoadCombinationsForm.InputModel feeds the wind cases and the irregularity checks. v10.0.29 (owner: "bakit member load? dapat windload pa din"): recessed walls get WIND LOAD lines limited by XR / ZR / YR around each wall (WindEdgeLoads.RecessLoads; WW type windward factor 1, LW / SW types factor -1), never MEMBER LOADs. v10.0.30 (owner: "isama mo din yung figure"; "colored lang yung text at arrows ... lagyan na lang ng legend"; "as much possible sa mga cases na hindi pa natin nadidiscover"; "hindi same ang outline ng taas at baba"): src/WindCaseFigure.cs draws each wind case (Load Combinations tab "Wind load cases" + report section) - legend rows, R tags, no boxes or leader lines; WindEdgeLoads.Plans finds the outline by flood fill (ray test fallback on gaps), faces carry Below / Index / Covered, RecessLines makes one line per run of levels (storey = outline at its top level; base level skipped); tests/WindEdgeShapesTests.cs holds the shape cases. v10.0.31 (owner: "do what the code says"; "depende ... if anong procedure"): the directional procedure Part 1 (the Wind sheet) needs the design wind load cases of NSCP Fig. 207B.4-8 for every building - Load Combinations "WindAllCases" (default on) adds Case 2 WL2±X±T, Case 3 WL3±X±Z, Case 4 WL4±X±Z±T (StaadCombinations.AutoPrimary / WindKey; WindEdgeLoads.CaseTexts allCases: windward / leeward only, scaled 0.75 / 0.563, torsion MT = f (PW+PL) B h 0.15B per level as a JOINT LOAD FX couple, WindEdgeLoads.Torsion); "WindTorsionExempt" (default off) leaves Cases 2 and 4 out for buildings the code exempts. The envelope procedure is not generated. v10.0.32 (owner: "pano ang loading neto?"): WindDesignCasesFigure (src/WindCaseFigure.cs) draws Cases 1-4 on the plan with the torsion couple, first on the Wind load cases tab and in the report; couple joints sit at the middle of the longest outer face at each Z edge. v10.0.33 (owner: "add the roof, determine also the overhangs"; "icheck kung ano ang tama at hinihingi ng code"): Case 1 carries the roof (Fig. 207B.4-1, net of GCpi): WL±X / WL±Z with the uplift (Cp branch 1, +GCpi) and their twins WL1B±X / ±Z (branch 2, -GCpi); side walls stay in Case 1 (207B.4-1 surfaces), Cases 2-4 walls only (projected area of Fig. 207B.4-8). WindFaceTypes carries the roof (Pack field 8; WindStaadInput.Roof); WindEdgeLoads.RoofText loads slab roofs by FLOOR LOAD per roof cell and truss top chords by UNI Y x spacing (TrussRoof), overhangs = edges without columns / chord parts beyond the columns with external top pressure and the windward underside 0.8 qh G (207B.4.4). v10.0.34: WL1B cases only with the STAAD model (they were empty without it: "bat walang laman ito"); titles name the case ("WL+X CASE 1", "WL+X CASE 1 -GCPI", "WL+X CASE 2 +T", "WL+X+Z CASE 3", "WL+X+Z CASE 4 +T"; StaadCombinations.WindKey reads both forms) with a comment line per case; the Wind sheet STAAD Wind Input is DEFINE WIND LOAD only (owner: "huwag ilagay doon yung wind load cases"). Also v10.0.34: headerless STAAD tables are read (RedundancyFactor.ReadTables fallback); roofs at every level (WindEdgeLoads.Plans allLevels, Levels minShare 0; roof = cell not covered by any higher level); the "Wind load cases" tab and report pages live in the Wind Load sheet (src/WindLoadCasesTab.cs) fed by the link wind-model from Load Combinations (nodes, beams, all, exempt, titles). Automatic (owner: "automatic na dapat itong mga ito ... as per nscp 2015 code"): AllWindCases() is always true, the Wind sheet lines are always used, TorsionExempt() = one storey with h <= 9.1 m from the model (ASCE 7-10 App. D D1.1; other D1.1 groups not detectable, so torsion stays); the WindAllCases / WindTorsionExempt / WindLinked toggles stay hidden for older sheets. One model (owner: "bat kailangan kong magpaste ng multiple std file?"): RhoTexts falls back to PrimaryModelText() (the Primary loads .std or the tables written as STAAD input with the primary LOAD lines); the rho STAAD input box is hidden unless an older sheet filled it. v10.0.35 (owner: "yung report sa design loads minsanan na lang"; "calculation report sa tabi ng load combo, nandon lahat ng design loads"): Design Loads sub tab "Calculation report" (LauncherForm.ShowLoadsReport / BuildLoadsReport, src/DesignLoadsReport.cs): contents + the five sheets' reports (DesignSheetForm.ReportForBundle), CalculationDocument.PageTitles keeps each page's sheet title; combination titles use the short wind names (StaadCombinations.Short). v10.0.36: tab colour by depth has a fourth level (DesktopPalette.Tab / ActiveTab depth >= 3, owner: "ibang color yung pang apat na sub tab"); TopTabLayout.AttachCommands keeps a sheet's command bar right above its own tab control (owner: "yung mga button na common per group tabbed ilipat sa taas nila"), not in the innermost page. v10.0.37 (owner: "naka align na ba ito sa building? bakit naka N, NE?"; "pati sa kzt"): WindDesignForm.RealignTerrain reloads the terrain by itself when terrain.Offset differs from TerrainOffset() (ridge azimuth mod 45), so exposure / Kzt / profiles follow the building faces. v10.0.38 (owner: "anlalaki masyado ng spacing"): CalculationDocument.Table sizes the header and rows to their text (capped at the given row height) and returns the table bottom; the Wind report pages chain their parts after tables. v10.0.39 (owner: "isa isahin mo based din kung ilan wind load cases"): one figure per wind load case (src/WindLoadCaseFigure.cs, drawn from the case's own STAAD text: arrows with the case factors, R tags, torsion couple at its joints, every value in the legend, wrapped title); the Wind load cases tab / report use them (two per report page); WindDesignCasesFigure is no longer shown. v10.0.40 (owner: "e irregular yung shape ng building"): the Case 2 / 4 torsion of each level is spread over the outline joints (TorsionLevel.Edge: F = MT r / sum r2, FX and FZ, no net force; two-joint couple only below three joints), so it works for irregular plans with or without a FLOOR DIAPHRAGM. v10.0.41 (owner: "di nagtutugma yung LW at SW"): STAAD WIND LOAD signs - "X f" = pressure on the near side, "-X f" = suction on the far side, the factor sign = load direction (STAAD Technical Reference). Every WIND LOAD line comes from WindEdgeLoads.Spec(normal, suction, magnitude): toward +X WW "X 1", LW "-X 1", SW "-Z 1" / "-Z -1"; toward -X WW "X -1", LW "-X -1". The earlier "factor -1" leeward / side-wall lines (v10.0.19-v10.0.40) were wrong. v10.0.42 (owner: "pero yung kzt di pa din naka align sa faces ng building"): RealignTerrain waits for the end of Restore (AfterRestore starts it), so saved sheets with compass-sampled terrain are reloaded from the faces; the report notes a terrain that is not aligned yet (WindAuditPages.Add alignNote). v10.0.43 (owner: "paki check yung 4.8 nasa ll1"; "detaily explained ba to sa report?"): f1 = 1.0 only for assembly, garages and live loads in excess of (above) 4.8 kPa - 4.8 kPa exactly stays LL1 unless assembly; the Live Loads report gives each space its reason (LiveLoadsForm.Why). v10.0.45 (owner: "add roof live load based doon sa staad file, iload at mamili ng appropriate load value"): the LLR primary case carries the roof live load on the pasted model (src/RoofLiveLoads.cs; Table 205-3 Method 1 on the horizontal projection): slab roof panels (cells not covered by a higher level) by FLOOR LOAD with Lr from the panel area, truss top chords (WindEdgeLoads.TrussTopChords) by UNI PY = Lr x spacing with Lr from the chord slope and span x spacing; StaadCombinationSettings.RoofLiveText; report section with the Lr per roof. v10.0.46 (owner: "madetermine niya sana yung mga ibat ibang levels based din sa model"): trussed roofs at every level (WindEdgeLoads.TrussTopChords with the floor plans: groups reaching a higher floor are stairs / ramps, higher floor beams excluded; OnPlan), ceilings under each trussed roof skipped, roofs named by level. v10.0.47 (owner: "bat walang tab for roof live load?"): Load Combinations tab "Roof live load (LLR)" (src/LoadCombinationsRoofLive.cs: Lr per roof, roof plans coloured by Lr from RoofLiveLoads.LastPanels / LastChords, STAAD LLR text) and the plans in the report. v10.0.48 (owner: "bat may rooflive load sa baba"): the ground (WindEdgeLoads.GroundLevel: lowest beam level within 2.5 m of the lowest joint) is never a roof for LLR or the wind roof loads. v10.0.50 (owner's STAAD error "DEFINE COMMANDS FOR LOAD GENERATION SHOULD BE PROVIDED BEFORE SPECIFYING PRIMARY LOAD CASES"): DEFINE ENVELOPE is written first, before the primary loads; keep every DEFINE block above the first LOAD. v10.0.51 (owner: "gusto ko walang warning"): FLOOR LOAD ranges hold whole beam panels (WindEdgeLoads.Panels / PanelBoxes; never part of a panel, never another closed panel; open panels left out with a comment); face lines cut at the outline where members stand out beyond it (CutFaceLines: canopies); case B UBC LOAD writes DEC 1 ACC (STAAD ignores the torsion otherwise); PERFORM ANALYSIS / CHANGE after each EQ case is always on (supersedes the v10.0.10 default off). v10.0.52 (owner's STAAD 2026 Error List): DEFINE ENVELOPE goes after the last LOAD COMBINATION and after PERFORM ANALYSIS (before the LOAD cases STAAD ignores it; supersedes v10.0.50); v10.0.52 also wrote DEFINE UBC LOAD, removed in v10.0.55 (owner: "huwag mo isama yung define ubc sa load combo") - the seismic definition stays in the owner's own STAAD input. v10.0.53 (owner: "define envelope after ng load combo tapos after non may perform analysis"): order is last LOAD COMBINATION, DEFINE ENVELOPE, PERFORM ANALYSIS (no PRINT LOAD DATA), print commands. v10.0.54: a cut face stretch needs columns at two places along it (balcony edges without columns are left out: "NO MEMBERS LOADED FOR A WIND LOAD GENERATION"). v10.0.56 (owner: "sa DL huwag isama yung self weight"): the automatic DL case has no SELFWEIGHT, only the comment to add the dead loads. v10.0.57 (owner's STAAD run: DEFINE ENVELOPE right after the combinations gave "DEFINE COMMANDS FOR LOAD GENERATION SHOULD BE PROVIDED BEFORE SPECIFYING PRIMARY LOAD CASES"; supersedes v10.0.53): order is last LOAD COMBINATION, PERFORM ANALYSIS, DEFINE ENVELOPE, print commands. v10.0.58 (owner: "bat kapag trinansfer ko na sa rcdc di na maread yung analysis data"; supersedes the v10.0.51 "always on"): PERFORM ANALYSIS / CHANGE per EQ case is a visible setting, off by default - RCDC does not read a file split into several analyses; (owner: "ibalik option na hindi isama yung torsion sa wind") the WindTorsionExempt toggle "Leave out the wind torsion (Cases 2 and 4)" is shown again; unchecked, the automatic code exemption still applies. v10.0.59 (owner: "paki ayos muna yung workflow sa design loads"; chose a step-by-step guide): Design Loads has a first sub tab "Steps (how to use Design Loads)" (LauncherForm.ShowLoadsSteps): seven steps in order with an Open button and the link state of each sheet. v10.0.60 (owner: "huwag auto load yung DL at LL", chose REFERENCE LOAD R1 / R2 / R3; "alisin na yung options na required talaga"): the automatic DL / LL1 / LL2 cases point at the model's reference loads (StaadCombinations.ReferenceLoads / RefText: Dead -> DL, Live by title or order, Mass left out); the required settings PerformChange (off), EqLinked, LlLinked, AutoPrimary, RoofLive, WindCases, Ev, Lrfd, Drift, PrintReports are hidden and fixed (LoadCombinationsForm.Fixed / On); supersedes v10.0.58's visible PerformChange toggle. v10.0.61 (owner: "staad input for Dynamic and ELF, side by side"): the Earthquake sheet STAAD input tab shows the response spectrum cases and the ELF DEFINE UBC LOAD (ZONE / I / RWX / RWZ / STYP / NA / NV, PX / PZ = Method A T, SELFWEIGHT 1) side by side (RsaCurveForm.Elf); the EQ load cases stay in Load Combinations. v10.0.78 (owner's screenshot: boxes narrow, button cut): the pair fills the pane width and height and its button rows wrap. v10.0.79 (owner: "naginsert na ako ng .std file pero walang nagpapakita sa wind load load cases"): the Wind load cases tab redraws when shown (WindDesignForm.RefreshWindCases, last face types kept), not only on Calculate. v10.0.80: roof openings (STAAD member group with OPEN in its name, StaadModel.OpeningMembers; or a panel clicked on Roof plans, input RoofOpenings, StaadModel.OpeningPoints) carry no LLR and no wind roof load (SlabPanel.Opening); the LLR report lists every panel with its tributary area (RoofLiveLoads.LastCalcs); Ctrl+S works from the moved Load Combinations pages (WorkspaceWindow.ProcessCmdKey) and every save shows a notice (src/SaveToast.cs); Wind z follows the building mean roof height when building pressures are on (LinkHeightToBuilding). v10.0.81 (owner: "kung ano yung nasa code sa pagcompute ng tributary area yun ang gamitin"): slab roof Lr from the tributary area of each member (Table 205-3): slab = panel, beam = 45° share of the panels on both sides; the panel takes the Lr of the smallest (RoofLiveLoads.Text, PanelCalc.BeamArea); girders / columns not reduced. v10.0.82 (owner: "bat wala pa din laman yung wind load cases ko?"): the Wind load cases tab draws from the wind-staad link when the sheet was opened from a file (no Calculate needed, building pressures on); Load Combinations publishes wind-model before building the combinations, so an error there no longer hides the model. v10.0.83 (owner: "clinick ko naman calculate"): when Calculate cannot make the STAAD wind data, the reason shows on the Wind load cases tab (WindDesignForm.NoWindCases); errors there are shown, not swallowed. v10.0.84 (owner: "calculation report ni LLR wala?"): the Roof live load (LLR) sub tab has its own "Calculation report" tab (LoadCombinationsForm.ShowRoofLiveReport, Print / Save PDF); the Design Loads report keeps the LLR part even without the Load Combinations part. v10.0.85 (owner: "wala padin lumalabas sa load cases ng wind"): the Wind sheet reads the model straight from the open Load Combinations sheet (LoadCombinationsForm.Current / WindModelValues; the wind-model link file is the fallback); DesignLoadsLink drops characters XML cannot hold instead of failing (XmlSafe). v10.0.86 (owner: "bat saan niya kinuha itong values"): the Earthquake "Storey levels" sample default (3.5@1200, 7@1200, 10.5@900) is removed - empty by default, cleared from saved sheets (RsaCurveForm.OldSampleLevels) and from the irregularity weights; never ship sample levels or weights as defaults. v10.0.87 (owner: "kunin na lang sa model yung dead load weight ... liveload na 0.25"; "ok sa LL3 na iyon pero optional lang ... kapag naka on LL3 automatic na sa Define UBC yung LL3 0.25"): Settings toggle StorageLL3 (default off) adds LL3 (f1 1.0) and REFERENCE LOAD Y <ref> 0.25 in the Earthquake DEFINE UBC LOAD (link seismic-weight); storey weights W = DL + 0.25 LL3 from the model (src/StoreyWeights.cs, link model-weights) fill RegWeights and the Earthquake Levels while empty / automatic; 0.25 applies to storage only (208.5.1.1), not to all of LL2. The Wind load cases tab names why the model was not found (WindDesignForm.ModelProblem). v10.0.88 (owner: "inayos mo na den yung sa Liveload tab?"): with LL3 on, Live Loads marks the storage spaces (Table 205-1, 21) LL3 (LiveLoadsForm.StorageOn / Case(f1,row)), with their reason and an LL3 report group. v10.0.89 (owner: "bakit kapag nag sasave ako ng bago may na input ng default?"; "yung coordinates?"): link files are per project (LinkFolder.Path = Links\P-<hash of title + location>, shared Links without a project) - a new project never inherits the last project's site, model or weights. v10.0.90 (owner: "pero new project kagad nang may values"; "levels ng dead load meron din?"): switching project asks to save, then closes the last project's workspaces (ProjectSwitch.Leave / LauncherForm.LeaveProject); Dead Loads has no sample levels. v10.1.0 (owner: "alisin na yung project information, open na lang ng existing tapos pwede na dumeretso sa workspace ... kapag mag save ng bago saka na lang tatanungin yung project name etc."): no Project Information card; workspaces open without project details; Save project on a new project asks the details (ProjectSave.AskDetails, ProjectInformationForm as the "Project details" dialog) and then the .dtce path; "Project details" button on the Workspaces window. Supersedes "Project Information always comes first" (19 November 2026) and the Project Information gate before workspaces. v10.1.2 (owner: "automatic na ubc na default na yun di na dapat mapalitan ... kaagad na din yung perform analysis change every eq load"; "hayaan mo muna ang dynamic static lang muna"): EQ cases UBC LOAD fixed (static / ELF only for now; dynamic later); PerformChange fixed on (LoadCombinationsForm.Fixed), superseding v10.0.58 / v10.0.60. v10.1.3 (owner: "bat nandito pa ito? may settings naman na"): the EQ primary cases choice is only in Settings ("Seismic load cases"); the Primary loads copy (eqPick) is hidden, superseding 28 November. v10.1.4 (owner: "baka self weight lang ang tinignan mo?"; "di kasi namodel ang slabs"; "dapat kasama ang DL sa reference load"): StoreyWeights reads "YRANGE .. FLOAD p .. GY"; the Earthquake DEFINE UBC LOAD lists the Dead reference loads at 1.0 under REFERENCE LOAD Y (with LL3 0.25), SELFWEIGHT 1 only when no Dead reference has SELFWEIGHT. v10.1.5 (owner: "may mga niload din akong walls sa reference load na DL"; "lahat ng nasa reference load DL ang isama mo"): StoreyWeights reads continued member lists, member / floor groups, LIN / TRAP loads, and names any dead load line it cannot read under the weights box. v10.1.6 (owner: "yung period huwag lagyan ng value sa define ubc.. automatic na sa staad"): the Earthquake DEFINE UBC LOAD has no PX / PZ; STAAD computes the period. v10.1.7: Earthquake "Earthquakes from year" default 1800. v10.1.8 (owner: "yung sa geotechnical report ang binibigay is seimic source type, hindi yung Mmax"): Earthquake GeoSource (Not given / A / B / C) overrides the source type from the fault; GeoMmax hidden unless an older sheet filled it (supersedes the v7.2.14 geotechnical Mmax input). v11.0.0 (owner: "sa design sheets maglagay ng bagong tab Foundations ... ilipat yung strap foundation ... gumawa ng bagong design sheet for pile capacity"; "lahat ng pile capacity na gagamitin sa staad advanced foundation at sa rcdc ... options for different diameters"; "huwag muna itong isama na iupload at ipush"): Design Sheets main tab Foundations (LauncherForm.foundationTabs: Strap Foundation, Pile Capacity); Pile Capacity sheet (src/PileCapacity.cs, sheet type "Pile-Capacity", Strap Foundation grant) gives allowable compression / tension / shear per diameter for STAAD Advanced Foundation / RCDC. Released with v12.0.0. v12.0.0 (owner: "another workspace local build only. upload staad file tapos magoffset yung mga beams tapos copy yung offset sa staad na lang"): Workspaces card "Beam Offsets (STAAD)" (src/BeamOffsets.cs, BeamOffsetWindow.cs) - top of beam = floor level and rigid ends at the column faces automatic (optional), eccentric beams by multi-select, MEMBER OFFSET to copy; Beam Deflection Check access. v12.0.5 (owner: "mas okay if naka diagram or naka layout masmadaling tignan"): "Plan layout" tab per floor level (src/BeamOffsetPlan.cs) - beams and columns to scale at their offsets, click / Ctrl+click / box selection shared with the Beams table; (owner: "kapag nag offset yung girder susunod yung beam dito") a beam end on a joint without a column follows an eccentric girder through that joint. v12.0.6 (owner: "yung rigid end ng beam susunod sa offset ng girder"): that end has its rigid end at the girder face (half the girder ZD) on the beam's side, following the girder offset; a member continuing through the joint (collinear partner) is the girder and is never cut. v12.0.7 (owner: "eccentric side huwag gawin automatic"): the eccentric side is always chosen (+X / -X / +Z / -Z); no automatic outside side, an eccentric beam without a side is not moved and its note asks for the side. v12.0.8 (owner: "bat hindi sinasama ... yung pinaka taas na floor" in the wind load cases): the WIND LOAD YR and outline levels reach the model's top floor even when the Wind sheet height is lower (note asks for the Wind sheet eave / apex); small levels above the highest main floor (penthouse) are kept (WindEdgeLoads.Plans / CaseTexts). v12.0.9 (owner: "bat di nakikita yung columns"; "para makita ko sana if tama ang offset"): Beam Offsets joins " -" continued MEMBER PROPERTY lines (BeamOffsets.Joined), draws every column (dashed red when its size was not read, named in the status), and the Plan layout zooms (wheel) / pans (right drag) with a scale bar and hover offsets. v12.0.10 (owner: "dapat kasama yung building outline sa baba"): each wind load case figure draws the largest-area outline as the main plan and the other levels' outlines dashed over it (WindLoadCaseFigure.Others). v12.0.11 (owner's screenshot "Object reference not set" on Save project information of a new project): the v12.0.4 AdoptUnsaved check read the key of no loaded project; fixed, ProjectLibrary.Key(null) = "". v12.0.12 (owner: "1 line lang yung reference load Y yung nasa baba niya"): the Earthquake DEFINE UBC LOAD writes the reference loads on one line under REFERENCE LOAD Y (StaadLines.Wrap past 72 columns). v13.0.0 (owner: "gawa ka ng Workspace STAAD ilipat mo dito yung beam offset include mo dito as main tab yung floor diaphragm at offset"; "pwede na ikaw magbibigay ng control node? based sa std file ko"): Workspaces card "STAAD" (StaadToolsForm, src/FloorDiaphragmWindow.cs; replaces the "Beam Offsets (STAAD)" card) with main tabs Beam Offsets and Floor Diaphragm on one shared .std; Floor Diaphragm gives each level's centre of mass from StoreyWeights (now with plan moments) and the control node = nearest floor joint, with FLOOR DIAPHRAGM / SLAVE ZX MASTER lines (src/FloorDiaphragm.cs). v13.0.1 (owner: "alisin mo na yung unit sa unahan before define wind load"): the Wind sheet DEFINE WIND LOAD block has no leading UNIT METER KN line, only a comment that the input must be in METER KN there (WindStaadInput). Beam Deflection Check access. Pushed and released at the owner's request ("ipush mo na lahat at iupload sa store"). v13.0.2 (owner: "bakit sa design load yung design file ang nasasave? paki check sa iba"; "iallow mo din magsave ng separate each soon sa export option, tapos open din doon yung separate"): Ctrl+S / Save project always saves the whole project (*.dtce) in every workspace (no more "own file, no project" shortcut); separate save / open of each workspace live under Export (Ctrl+Shift+S / Ctrl+O). Save notice draws its own colours (owner: "di mabasa"). Floor Diaphragm openings (owner: "pano magseselect ng mga opening sa diaphragm"): click a panel on the plan (StaadModel.OpeningPoints) or an OPEN member group; no floor load there, CM / control node recomputed, > 50 % flagged. RedundancyFactor.ReadForces(text, model) splits .ANL LOAD / JT run together with 6-digit joints (owner: "nacompute na ba ito?"). Beam Offsets plan: a window selects only the beams wholly inside it, Ctrl adds (owner: "yung mga member na nacover lang ng window yung lang ang maseselect"). v13.0.3 (owner: "mali yung rigid end zones ng ibang beam"): at a crossing with no column where both beam lines run through, the line with more columns along it (then the deeper) is the girder; the secondary beam is cut at the girder face on both sides. v13.0.4 (owner: "icheck din yung period calculated ng staad icompare sa computation natin, icheck din yung allowable drift factor ... pati yung wind 0.0025 or 0.0020"): Load Combinations "Period and drift" tab (src/StaadPeriod.cs, LoadCombinationsPeriod.cs): .ANL period lines vs Method A Ta (cap 1.30 Ta Zone 4 / 1.40 Ta Zone 2, 208.5.2.2); PRINT STORY DRIFT of the EQ cases with 0.025 or 0.020 / (0.7 R) (208.6.4.2); wind drift combinations PRINT STORY DRIFT 0.0025 (h/400, default) or 0.0020 (h/500), Settings "WindDriftLimit" - NSCP 2015 has no wind drift limit. v13.0.5 (owner: "sa rcdc kapag nag add ako ng load combo from analysis file di naisasama yung ortho na repeat loads"; supersedes the class C REPEAT LOAD / Load Type None of 25-26 November): class C writes no REPEAT LOAD cases - every combination carries the orthogonal set as primary EQ terms (StaadCombinations.Expand), and the EQ primaries are LOADTYPE SEISMIC-H, so RCDC imports them; seismic drift uses the primary EQ cases. v13.0.6 (owner: "fix buttons din"; error screenshot "hexadecimal value 0x05, is an invalid character"): Workspaces cards STAAD / Bill of Quantities have their own icons, the window height counts the 100 px button row (last card no longer cut), the four buttons are one equal-width row; design sheet XML keeps only XML characters (DesignLoadsLink.XmlSafe in Snapshot / before parsing; StaadAnl.Read strips control characters). v13.0.7 (owner's Details: ParseNumericCharRefInline in DesignLoadsFile.Open): .NET writes such characters as "&#x5;" - DesignLoadsLink.XmlTextSafe removes invalid raw characters and invalid character references before every design sheet / BBS / estimator / BOQ XML text is parsed; Export > Open shows a message instead of crashing. v13.0.8 (owner: "pano if ganito?" - two blocks at one level): each block of a level is its own diaphragm with its own W, CM and control node (StoreyWeight.Parts, FloorDiaphragm.Levels per block, DIA ... JOINT list and SLAVE per block). v13.0.9 (owner: "pagsave ko ng save project information, pipiliin kung saan ko ito isasave"): Project details > Save project information asks the .dtce location when the project has no file yet and saves the open workspaces in it (ProjectSave.DetailsAndFile). v13.0.10 (owner's plan: gap at the L corners 322016 / 322040): at an L corner with no column only the supported beam is cut at the face of the other (lineScore, then depth). v13.0.11 (owner: 321082 / 321083 stepped; chose "flush sa mas maliit na column"; "or lagyan ng option"; "ifluflush sa isang column seselect"): eccentric straight runs (BeamOffsets.Runs) share one offset - toolbar "Eccentric runs" smallest (default) / largest / each span, and "Flush with column…" sets a chosen column for the selected runs (OffsetBeam.FlushColumn). v13.0.12 (owner's STAAD.Pro 2026 message: MASTER/SLAVE deprecated, CONTROL/DEPENDENT, TR28.1): Floor Diaphragm writes "DEPENDENT ZX CONTROL n JOINT ..." (old SLAVE / MASTER form only in a comment). v13.0.13 (owner's STAAD error "DEPENDENT-CONTROL CANNOT BE DEFINED ALONG WITH FLOOR DIAPHRAGM"): the text holds only one of them, chosen for the whole model (toolbar; FLOOR DIAPHRAGM default) - never both, also not per level. v13.0.14 (owner: "balik mo na lang sa dati", chose "FLOOR DIAPHRAGM lang"; supersedes v13.0.12 / v13.0.13): the text is FLOOR DIAPHRAGM only, DIA per level / block, ending with BASE <lowest joint level>; no CONTROL / DEPENDENT lines; the control node stays as information. v13.0.15 (owner: "gusto ko walang warning"): the diaphragm block ends with BASE and CHECK SOFT STORY ASCE7; the Load Combinations output writes CHECK IRREGULARITIES CODE ASCE7 right after PERFORM ANALYSIS / the envelopes (it needs the analysis results). v13.0.16 (owner: "kung gusto ko nga gamitin yung dependent control"): Floor Diaphragm choice FLOOR DIAPHRAGM (default) / DEPENDENT ZX CONTROL again; Load Combinations leaves out CHECK IRREGULARITIES and PRINT DIAPHRAGM CR when its model has DEPENDENT / SLAVE lines and no FLOOR DIAPHRAGM. Plates: walls only when vertical (StaadModel.WallPlates / SlabPlates). v13.0.17 (owner chose "Mula sa STAAD plate forces" for the walls in rho): PRINT ELEMENT FORCE of the EQ cases when the model has walls; Open .ANL keeps the ELEMENT FORCE blocks (RhoElements); RedundancyFactor.Walls / ReadElementForces: wall shear per story from the plate corner forces at the story bottom, added to the story shear, wall r_i = V_wall x 3.05 / lw / V. v13.0.18 (owner: "clear and detailed computation explanation visualization ... redundancy factor"; "di naman need yung Ax kasi ortho ang ginamit"): rho tab sub tabs "Step-by-step calculation" (LoadCombinationsForm.RhoSteps, story diagram DrawRhoStories; also the report) and "Table"; the Ax tab / report say Ax is not used unless the seismic cases are B. v12.0.1: the Workspaces title "Your workspaces" sits on its own line above the four buttons (it was cut to "Y"); shorter card texts. v12.0.2 (owner: "bat nagoopen ng iba? sa design sheets foundation"; "nawawala yung mga main sub tabs"): ShowTool shows designTabs for the foundationTabs sheets too (v12.0.0 opened the Foundations sub tabs alone). v12.0.3 (owner: "ayaw maging 3 yung Liveload"; "dba automatic na dapat yung mga iba dito"): ShowSettingsWindow applies the Fixed values and ApplyEnableRules before showing, so the automatic settings stay hidden; live cases 3 only with StorageLL3. Wind report: each elevation profile sits right before its Kzt check (WindAuditPages). Report view: the scroll range is rebuilt on window activation, tab show and client-size change (CalculationReportView.Relayout; owner: "yung scroll bar end na pero meron pa sa dulo"). v12.0.4 (owner: "magulo mahirap sundan ... hindi user friendly"; "diba automatic na yung perform analysis change? bakit meron pa din"): the Load Combinations Settings window shows only the three choices (seismic load cases, LL3, leave out wind torsion) with plain explanations, the linked values read only with their source, and one list of what is automatic - never the automatic settings as check boxes (LoadCombinationsForm.ShowSettingsWindow). Owner ("meron pa din values yung Latitude and Longitude sa windload and EQ"; "dapat blangko ito, pati na din yung occupancy category"): links without a saved project live in Links\Unsaved, emptied at every app start (LinkFolder.Unsaved / AdoptUnsaved on the first save with details); occupancy category blank by default in Wind and Earthquake. Owner ("sa windload i link sa eq yung occupancy category"): the Wind occupancy follows the Earthquake sheet and is locked once chosen there (shared occupancy-eq). v10.0.62 (owner: "yung steps sa design load alisin mo, ilipat mo na lang doon yung primary loads ng load combo, pati settings"; supersedes v10.0.59): the Steps sub tab is gone; the first Design Loads sub tabs are "Primary loads (Load Combinations)" and "Settings (Load Combinations)" - the Load Combinations pages moved there (LauncherForm.MoveLcParts, DesignSheetForm.TakePage, ViewOnly.AddPart keeps their lock); rho recomputes by itself from the Primary loads model and when its tab is shown (owner: "automatic ba ito?"); the report view also rebuilds its scroll range when the top-level window is activated from another app. v10.0.63 (owner: "yung mga settings, hindi na siguro tab, button na lang tapos window"; "automatic na sana"; supersedes the v10.0.62 Settings sub tab): Load Combinations settings open in a window from a "Settings" button (LoadCombinationsForm.ShowSettingsWindow, DesignSheetForm.AddCommand; also on the Primary loads tab of Design Loads); the structure class follows the irregularity check by itself, rho is locked while computed, and ACC 0.05, UBC LOAD, Ev 0 in ASD, alternate ASD on, basic ASD off, special seismic on, wind drift k 0.6, seismic drift 1.0 Eh are fixed (Fixed / hidden). The exported Wind report (WindReportFile) puts each terrain profile before its Kzt check too.

## Save project (27 November 2026)

Owner: "mas ayusin yung buttons ... magoopen ako ng multiple design loads pow etc tapos pano isasave sa isang file na lang". src/ProjectSave.cs: every workspace implements IProjectWorkspace (ProjectKind, SaveToProject, ProjectDirty) and registers with ProjectSave.Track; "Save project" (Workspaces window, each workspace, Ctrl+S) saves all open workspaces into the one *.dtce (ProjectPackage), separate-file saves live in each workspace's menu (Ctrl+Shift+S); closing the Workspaces window asks to save unsaved workspaces (ProjectSave.ConfirmClose). Without complete Project Information, Ctrl+S saves the workspace alone as before. Add new workspaces to this interface. Owner ("ikaw na bahala sa redundancy basta paste ko na lang yung required",
v8.0.7): the owner only pastes - the boxes are recognised either way (.ANL echo too), EQ cases / directions come from the input's LOAD cases,
the lateral system is automatic (braces = floor-to-floor inclined members, rafters excluded), and the computed ρ goes into Factors by itself.
Owner (26 November 2026, "Put Windload and Earthquake in a new main tab Design Loads including Load Combinations as sub tab"): the Design Sheets
window has a main tab "Design Loads" with the sub tabs Wind Load, Earthquake Load & RSA Curve Builder and Load Combinations (src/Launcher.cs
loadTabs / LoadSheets) (v8.0.5). Owner ("Design Loads isang access code", v8.0.6): Design Loads is one grant - ProgramAccess.DesignLoads =
WindDesign | EarthquakeRsa | LoadCombinations; any of the three bits opens all three (Allows), and the desktop generator lists one "Design Loads"
choice (ProgramAccess.Choices / ChoiceNames). The iPhone app and web generator still list the three separately (unchanged; each opens all three).
Owner (26 November 2026, "include Live Loads ... Government Buildings all spaces and Rooms ... summarize them per space. based on NSCP 2015";
"INCLUDE SEARCH BAR"): new design sheet "Live Loads (NSCP 2015)" (v9.0.0), first sub tab of Design Loads, under the Design Loads grant (sheet
type "Live-Loads" -> LoadCombinations bit; no new program). src/NscpLiveLoads.cs holds Table 205-1 / 205-3 and the spaces of 14 government
building types (row id per space); src/LiveLoadsWindow.cs shows them per space with f1 / reduction and search bars. Values entered without the
code text at hand: correct them from the owner's NSCP pages when given. v9.0.1: Table 205-1 as printed (owner's photos of pp. 2-17 / 2-18,
23 categories, notes 1-9); "In report" check boxes choose the spaces in the report (owner: "ADD CHECK ARROW TO BE INCLUDED IN THE REPORT");
Table 205-3 still not compared with the printed page. Owner ("LAHAT NG PWEDENG SPACES OR ROOMS ILAGAY MO SA LIVE LOAD"; "ANOTHER SUB TAB FOR DEAD LOAD, DEAD
LOAD FLOOR LOAD", v10.0.0): Live Loads has 29 building types incl. "Common rooms (any building)"; new design sheet "Dead Loads (NSCP 2015)"
(src/DeadLoadsWindow.cs, sheet type "Dead-Loads", Design Loads grant) laid out like the owner's Excel: floor components x floor types with
total and STAAD input without the slab, roof top chord / bottom chord / purlin with the purlin weight, wall line loads (height x wall kPa),
elevator with impact. v10.0.1: Live Load spaces start unchecked, the owner checks them ("ako ang mag check"); building type and partitions sit on the
per-space page (no "Building and spaces" tab). v10.0.2: "National Government Office" building type (owner: "bat walang national government offices?"). v10.0.3: the national agencies (owner: "any type of National Government Office"), each the office core + its own rooms. v10.0.4: janitor's closet / utility room 2.4 kPa as the occupancy served (owner: "sure ka ... 6kpa?"). v10.0.5: Dead Loads Elevator tab of its own, Add / Delete buttons on every table (owner: "hiwalay mo naman yung Elevator ..."). v10.0.6: Live Loads is one sorted list of spaces, not grouped by building (owner: "huwag mo na igroup per building").
Owner (26 November 2026, "paki check yung alignment ng buttons, pati na rin sa iba, always laging ganyan ang problem"): toolbar rows are
centred on one line app-wide (src/BarAlign.cs via PowTheme.Apply, v10.0.7); build new bars from plain controls so it applies. Live Loads (v10.0.8, owner: duplicates "Bids and Awards ..." / "Catwalks"
/ "Conference rooms" / "Corridors above ground floor"; "paki check na din po lahat"): the same room is one row with one name (NscpLiveLoads.SameRoom;
add new rooms there when a similar one exists); the occupancy is added only where one name stands on different Table 205-1 rows. Report pages: the page number ends at the right end of the footer line in every report (CalculationDocument).

## Door hardware (23 November 2026)

Owner: hinges are "Ball Bearing Stainless Door Hinge" in 2 pcs/pack, sizes 3.0x3.0x2.5mm, 3.5x3.5x2.5mm, 4.0x3.0x3.0mm, 4.0x4.0x3.0mm
(BOQ lines in packs per size; Hinge size column Automatic or chosen); double-leaf doors get 1 leverset, one 4" Chrome Plated Chain Bolt
and one 4" Chrome Plated Foot Bolt; optional Deadbolt (Double Cylinder / Single Cylinder with Thumbturn, Satin Stainless Steel); leaves of
different widths are typed in Leaf widths (e.g. 0.90+0.30) and each leaf gets its own hinges (src/DoorHardware.cs, v7.1.18). All go to
1004(2) Finishing Hardware.

## ACI beam schedule cases (24 November 2026)

Owner: "lahat ng pwedeng mangyari sa schedule ilagay mo". The ACI beam schedule (src/AciBeamSchedule.cs) has a G column (added bottom
bars at the supports; not a letter of ACI MNL-66 BM-1_1 - say so) and, besides TYPE 1, a placing diagram for G and one for cantilevers,
drawn only when the schedule has them. The hidden row data that the BBS / BOQ read back stays unchanged (v7.2.35).

## Dropdowns, truss schedules and offcut sources (23 November 2026)

Owner: dropdown cells must not change under the arrow keys or the mouse wheel while the list is closed (src/ComboKeyGuard.cs, every grid
styled by GridAppearance; v7.1.19). Angle Bars has "Truss schedules": truss types with members; their Angle Bars rows are generated and
locked (src/TrussSchedules.cs, v7.1.19). Detailed / Extensive BOQ reports show where reused offcuts come from for rebar, 6 m steel stock
and railings (src/OffcutReuseReport.cs, v7.1.20).

## Complete rows only (23 November 2026)

Owner: "naeestimate pa din kahit di kumpleto"; "pati yung sa deduction dapat may input". A Bill of Quantities row with a blank
Description / location, or a blank deduction where the deduction is used, is not estimated (src/RequiredDescription.cs); 0 is typed
when there is nothing to deduct.

## Program of Works name (20 November 2026)

Owner: "palitan yung Program of Works ng Bill of Quantities". The workspace and every user-visible "Program of Works" text are named
Bill of Quantities. Internal class names (ProgramOfWorksForm), the .pow.xml file format and the linked workbook sheet names stay.

## POW workbook workspace (20 November 2026)

Owner: the DPWH POW/ABC workbook (V6.02 .xlsm) is reproduced in the app ("buong worksheet sa app, kamukha niyan mismo, para iprint
na lang thru the app"), keeping every formula and where labor, equipment and materials come from, as a separate workspace that needs
no password or access code. src/Wb*.cs read and recalculate the workbook; PowWorkbookForm shows and prints it.
Owner (20 November 2026, "independent na siya sa .xlsm"; "saka lang mapapalitan kapag binago ko, masasave na parang xml"): the
workbook is built in as src/PowTemplate.xlsx (slim copy of the owner's V6.02 Piggatan workbook made for the app: no macros/printer
settings; embedded resource "PowTemplate.xlsx" in every build script). Its values stay until the owner types new ones; typed values
are saved as POW project files *.pow.xml (root <PowWorkbook>). Do not commit the original .xlsm. BACKUP!BC follows the open Bill
of Quantities workspace (src/BoqPowLink.cs; owner: "yung backup sa pow nakalink sa boq workspace"). Bill of Quantities files are now
*.boq.xml (root <ProgramOfWorks>) and older *.pow.xml Bill of Quantities files must keep opening. Next: Project Information to
FRONT PAGE.

## Version numbers (18 November 2026)

Owner: use MAJOR.MINOR.PATCH properly. New features or noticeable behaviour changes raise MINOR and reset PATCH
(1.5.0 -> 1.6.0); bug-fix-only builds raise PATCH (1.5.0 -> 1.5.1); MAJOR only for incompatible changes. The next
build after v1.4.135 is v1.5.0. Keep src/Program.cs Version, src/AssemblyInfo.cs (x.y.z.0) and docs/TEST-BUILD-*.txt in step.
Owner (19 November 2026, "Bakit di nasusunod ang version no naming major.minor.bug"; chose "Fixes as PATCH only"): keep the
numbers already given (v1.48.0). A build that only fixes, adjusts or extends an existing workspace or design sheet raises PATCH
(1.48.0 -> 1.48.1); MINOR goes up only when a whole new workspace or design sheet is added (then PATCH resets).
Owner (20 November 2026, "hindi ba major yung bagong design sheet?"; chose v2.0.0): a whole new design sheet or workspace now
raises MAJOR (then MINOR and PATCH reset, e.g. 5.0.19 -> 6.0.0). Fixes, adjustments and extensions of an existing workspace or
design sheet still raise PATCH (5.0.19 -> 5.0.20); MINOR is for other new features. Owner ("icheck mo din yung mga previous para
marenumber sila"): versions since v1.44.0 were renumbered by this rule (v1.44 -> 2.0, v1.45-1.47 -> 2.1-2.3, v1.48 -> 3.0,
v1.49 -> 4.0, v1.50.x -> 5.0.x); v1.50.19 is v5.0.19. Earlier versions and published GitHub tags keep their numbers.

## Linked Excel workbook and version names (19 November 2026)

Owner: "hindi isasave ng app, manual save ang excel". The Program of Works writes quantities into the open linked
workbook but never saves it; the owner saves it in Excel (the status bar and the close message say so). Only creating a
new workbook file at a chosen path and the explicit design-report export still write the file. GitHub releases are named
after the app version they carry (tag v<version>-build-<run>). The Store package version is the app version (x.y.z.0);
the Store still shows v1.5.0 because no later upload was accepted - a newer Store upload needs a new explicit request.
Macros: a workbook the app opens for a visible link follows the Excel Trust Center (AutomationSecurity by UI, events on,
Excel shown first); never force macros off for the owner's linked workbook.
BOQ mapping: the mapping saved in the Program of Works wins over the linked workbook's names and suggestions; linking or
refreshing BACKUP must never erase it (items are followed by item no., description and unit).
Part A / B (owner, 19 November 2026, superseding "Pareho": "iallow na lang maginput ng qty sa boq ng app for part A and B"): the
owner types Part A / B quantities in the app's Bill of Quantities and they are copied to the same BACKUP item; the app does not
fill them (ProgramOfWorksForm.FillGeneralRequirements stays false).
Workspaces (owner, 19 November 2026): each workspace (Formatters, Program of Works, Design Sheets, Project Information, Access
Code Generator) opens in its own window; the Workspaces window stays open.

## Truss Connections, plate reuse and view-only apps (23 November 2026)

Owner: Truss Connections has two main tabs, Weld design and Bolt design, each with Member and demand / detail / Block shear / STAAD
forces / Report sub tabs (shared inputs move to the open design; the open tab sets weld or bolts). Interactive bolt layout
(src/TrussBoltDrawing.cs); slotted HSS / pipe weld detail; double-angle back-to-back spacing = gusset thickness; block shear computed
automatically (bolts: member and gusset paths; welded angles: gusset around the welds); illustrated report (src/TrussConnectionReport.cs)
- owner: "mas magagandang report at detalyado as may diagrams as much as possible ... maganda sa mata" applies to reports generally
(v7.1.28). Steel plate sheets are marked PL<t>-<n> and their shared use is shown in the grid and the BOQ reports (v7.1.29). User edition:
apps without access open view only (src/ViewOnly.cs; tabs and scrolling, no input or commands, "Enter access code" banner) (v7.2.0).
Owner (24 November 2026, "pwede nila maaccess yung app pero di nila pwede mag input, mag request na lang sila ng code sa workspace"): the
User edition never asks for the access code at start or when an app opens; without a code everything is view only, and the code is
requested / entered from the "Access Code" card of the Workspaces window (or the banner) (v7.2.6). Owner (27 November 2026, "bat kapag nag input na ako ng code e, kailangan pang iclose ulit yung window"): an accepted code unlocks the open view-only windows in place (ViewOnly.UnlockAllowed; each locked control remembers its state), from the banner or the Workspaces card (v10.0.49).

## Complete reports (23 November 2026)

Owner: "complete calculation lahat sa design sheets reports, including diagrams, illustrations, everything"; "lagyan mo pala ng 1inch
margin sa left for binding"; "sa calculation reports naman ng boq ... ilagay lahat ng calculation". Report pages keep a 1 inch left
margin (CalculationDocument.L / CW, EngineeringQuantityPdf.Left, HTML @page). Design-sheet reports are illustrated documents with the
complete step-by-step calculation (RichText for text calculations, RichReport.Raster for figures): Earthquake (v7.2.1), Purlin and
Splice / Development / Hooks (v7.2.2), Truss Connections (v7.1.28). Every Bill of Quantities source line carries its calculation
(src/BoqComputations.cs; SourceQuantity with computation; MergeSources keeps them) and every section table has a Basis column (v7.2.3).

## Strap Foundation water table and contact (23 November 2026)

Owner: "naconsider ba GWT sa strap design?"; "include permissible loss of contact". Strap Foundation has a ground water table input
(buoyancy deducted from the footing + soil weight, flotation check) and a no-tension soil pressure: gravity service cases need full
contact; wind / seismic service cases (recognised from the load case name) may lose contact down to a minimum % of the base (input,
default 50); the redistributed peak is used for bearing and the footing design (src/StrapFooting.cs, v7.2.5).

## iPhone app and web generator updates (23 November 2026)

Owner: "saka lang iupdate yung ios and web if may bagong dagdag na worksheet or design sheet or workspace". Change the iPhone app (ios/)
and the web access-code generator (mobile/) only when a new worksheet, design sheet or workspace (a new program in
src/ProgramAccess.cs) is added - then add its program to both; otherwise leave them as they are. Uploads (TestFlight / App Store / Pages)
still need their own explicit request.

## BOQ report layout, hinges and wording (24 November 2026)

Owner: "masmaayos na presentation ng boq report" / "di ko gusto yung ganyan layout": the Bill of Quantities Summary / Detailed /
Extensive reports use the design-sheet layout (src/QuantityReportLayout.cs, RichReport Compact 7 pt) with one calculation line per part,
a structured reinforcing steel record, and no repeated total breakdowns (v7.2.9). Automatic hinge size follows the door material (PVC
3.0x3.0 / 3.5x3.5 over 0.80 m, steel 4.0x4.0, others by width / exterior; v7.2.10). Owner: "alisin mo yung handbook profile na wording
regan etc": no supplier or handbook names in user-visible text (v7.2.11); internal comments and test labels may keep the data source.
Owner (24 November 2026, "lahat irestructure mo"; "pangit siguro yung table form"): BOQ calculation reports are numbered sections with a
k.1 Quantities table and the calculations as calculation-sheet lines (RichReport.Calc: members bold, formula under, result right, no grid),
identical sources / members merged ("40 × 4.5"), inputs in Appendix A as column tables (v7.2.12). Keep tables for summaries only.
Owner (24 November 2026, "yung sa bbs maglagyan din ng calculation sheet kagaya niyan"): the BBS report has a calculation sheet
(cut length from the shape dimensions, pieces, weight per bar mark, member totals) in the same style (v7.2.13).

## Earthquake lateral force procedure and geotechnical Mmax (24 November 2026)

Owner: "sa earthquake load dapat lahat ng parameters sa Lateral Force Procedure ibigay din sa report"; "override Mmax based on
Geotechnical Report". The Earthquake sheet computes the NSCP 2015 208.5.2 static lateral force procedure (src/StaticLateralForce.cs:
T by Method A, V with 208-8 to 208-11, Ft, Fx, storey shears / moments, E / Em, RSA scaling) and reports every parameter (section 6).
A Mmax typed from the geotechnical report overrides every automatic Mmax estimate and is cited in the report (v7.2.14).
The Store MSIX must carry tools/qpdf (scripts/Build-MSIX.ps1); without it PDF export fails in the Store app (fixed v7.2.14).
Owner (24 November 2026, "hindi makita yung color"): the Wind site map draws the roughness cells at about 30% opacity (not covering the map; owner "huwag naman OA takpan"), nearest-neighbour
(src/WindSiteMap.cs RoughnessAlpha), so B / C / D colours are visible (v7.2.15).
Owner (24 November 2026, "if naka check dapat di na pwede maginput, gawin din ito sa iba"): design-sheet inputs that a checkbox or choice
makes unused are locked through DesignSheetForm.EnableWhen (wind gust G, truss connection U / STAAD / verified values, truss support
hook / anchor grade / chord, earthquake Mmax); add such rules for new toggles. Report text and tables stay inside the 1 inch left
margin (CalculationDocument.L / CW, no fixed x positions) (v7.2.16).
Owner (24 November 2026, "yung ridge alignment dapat mag suggest"): the Wind building inputs suggest the ridge alignment (N–S, NE–SW, E–W,
NW–SE) with the largest design pressure (WindBuildingLoads.RidgePeaks); it is a suggestion only, the user picks it (v7.2.17).
Owner (24 November 2026, "ipakita din yung diagram for surface roughness"): every wind-direction exposure page of the Wind report draws the
five upwind rays coloured by roughness with the fetch limits (WindAuditPages.RoughnessRays, v7.2.18).
Owner ("siguro sa circle or sa map"): the Wind report also draws the roughness as a circle (src/WindRoughnessCircle.cs): a full page with
the 8 sectors and exposures, and a small circle with the upwind sectors highlighted on every direction page (v7.2.19).
Owner ("pano ang way para maorient yung building sa windload"): the building outline is drawn on the wind site map turned to the ridge
alignment (WindSiteMap.SetBuilding), so the orientation is matched against the satellite image (v7.2.20).
Owner (24 November 2026): the Wind report lists the load cases W1-W4 (a = +GCpi, b = -GCpi) with every face loaded at once - windward,
leeward, both side walls, roof - with a plan per case (src/WindLoadCasesReport.cs); STAAD wind types are named "TYPE n Wn FROM dir" (v7.2.21).
Owner ("nawala yung map at yung contour"): the wind report map is a fixed 1046 x 590 view (WindSiteMap.ReportSize, VW / VH), waits up to 20 s
for tiles, draws the tiles it has and states the nearest wind contours (v7.2.22).
Owner ("bakit di nagpapakita sa STAAD Wind Input"): the STAAD Wind Input has "Pressures on every face" (every face of W1a-W4b) and load
case templates with the side-wall and roof member loads (WindStaadInput.FacePressures / LoadCaseTemplates, v7.2.23).
Owner ("ilagay yung x z dimension ... WW+X LW+X"): the Wind sheet takes the STAAD +X bearing, the ridge axis and the X / Z dimensions; the
STAAD output gives each load case its WIND LOAD axis / sign and each face its GX / GZ direction (WindStaadInput.AxisOf, v7.2.24).
Owner ("define windload lang ... windward, leeward and sidewall"; "WW+X LW+X SW+X"; "dapat hiwalay sila"): STAAD output is DEFINE WIND LOAD
only, one type per face (WW / LW / SW) per direction, named by the model direction (WW+X ...), never WW and LW combined
(WindStaadInput.FaceCommands, v7.2.25); names follow STAAD's "TYPE n WIND ..." format (TYPE 1 WIND WW+X, v7.2.26).
Owner ("fix input width 72col para pwede din sa 79"): generated STAAD input lines are at most 72 columns (StaadLines.Wrap: " -" continuation,
wrapped "*" comments) (v7.2.27).
Owner ("gawa ka naman ng for C&C"): the Wind sheet computes components and cladding by NSCP 2015 207E Part 1 (src/WindComponentsCladding.cs;
qh from the worst of the 8 directions, zones 1-5, GCp by effective area, minimum 0.77 kPa), with its own tab and report pages (v7.2.28).
Owner ("automatic link ng loads sa purlin design"): Purlin Design takes its wind pressure / suction from the Wind Load sheet's C&C (chosen roof
zone, purlin effective area) through the shared link file (src/WindLink.cs); the Wind sheet groups results as MWFRS and C&C (v7.2.29).
Owner ("pakicheck yung Determination niya ng Hill kasi flat lang naman itsura"): Kzt checks condition 2 from the profile, labels a
non-qualifying shape "No qualifying hill (Kzt = 1)", warns when H < 10 m (DEM accuracy), and "Site topography = Flat" forces Kzt = 1
(WindTerrain.UserFlat, v7.2.30).
Owner ("bakit yung upwind base below 0?"): in the Kzt profile, elevations below 0 m (sea floor, shore blending) are taken as
mean sea level, 0 m, and the checks say so (WindTopographicAudit Ground, v7.2.31). Inland lakes / rivers keep their surface elevation;
water cover alone never sets 0 m (a lake at 700 m is not an escarpment) (v7.2.32).
Owner (25 November 2026, "All yung building rotation ialign sa different azimuth"): the building / ridge may have any azimuth (Ridge alignment
"Other azimuth" + RidgeAzimuth; STAAD "+X" "Other bearing" + StaadXBearing). WindBuildingInput.Azimuth / Ridge, WindPressureRow.Bearing;
a face normal between two of the eight assessed directions uses the neighbour with the larger qh (WindBuildingLoads.Pick); names are
compass points on 45° multiples, otherwise bearings ("120°") (v7.2.36).
Owner ("dapat yung faces ng building, pati yung Topographic factor"): with building pressures on, Load terrain samples the eight directions
from the ridge azimuth (WindTerrain.Offset = azimuth mod 45; faces + diagonals), so exposure and Kzt are per face; directions carry Index /
Bearing and are named by bearing. Owner ("diko gets yung +x axis"): STAAD +X may be chosen along / across the ridge (relative to the azimuth)
(v7.2.37).
Owner ("mas maayos na building inputs"; "doble doble ang dimension ... yung bearing magulo"): Building inputs are numbered groups with one value
each - dimensions once, one RidgeAzimuth box, one StaadPlusX choice relative to the ridge; RidgeDirection / StaadXDir / StaadXBearing /
StaadRidgeAxis / StaadX / StaadZ stay hidden only to read older sheets (LegacyBuildingInputs converts them) (v7.2.38).
Owner ("diko magets sa components and claddings"): C&C elements come from spacings (CcFrameSpacing, CcPurlinSpacing, CcGirtSpan, CcGirtSpacing;
A = span x max(spacing, span/3)); CCElements is only "Other elements (optional)" (CcElementsText) (v7.2.39).
Owner (28 November 2026, "mejo magulo yung pag input ng rotation ng building"; chose "azimuth based sa map, ilalagay pa din if yung +x sa staad e
along ridge or else"): the site map outline has a round handle at the ridge end; dragging it sets RidgeAzimuth (WindSiteMap.RidgeChanged, Shift = 5°);
the StaadPlusX choice stays and the map draws the +X / +Z arrows (SetStaadX); the outline follows the inputs as typed (v10.0.64).
Owner (28 November 2026, "huwag ka na gumawa ng load combo for seismic drift sa envelope na lang"): no 6000 seismic drift combinations; the
primary EQ cases (class C: the REPEAT LOAD cases) are their own SERVICEABILITY envelope and the PRINT STORY DRIFT load list
(StaadCombinations.SeismicDriftCases, v10.0.65). Wind drift 5000 stays as combinations.
Owner (28 November 2026, "automatic na 2 ang liveload, tapos piliin mo na agad doon if ano ang f1=1.0"; "kaya susunod na din ang LL report"):
the automatic primaries always have LL1 (f1 0.5) and LL2 (f1 1.0), F1One = LL2 by itself (LoadCombinationsForm.LiveCasesFor), the inputs hidden;
the Live Loads report always shows both cases (v10.0.66). Update notice (owner: "kung di maupdate sana allow offline use"): never forced -
"Continue without updating" unlocks the app until a still newer version is published (StoreUpdateMonitor skipped, v10.0.66).
Owner ("hindi nacocopy lahat ng nodes and beams sa staad"; "baka naka cap or may limit ang characters"): every editable multiline text box
has MaxLength=int.MaxValue (or 0) - the WinForms default of 32,767 characters cut off pasted STAAD tables (v10.0.67). Give new paste boxes no limit.
Owner ("joint displacement beam end forces i open ko na lang yung ANL file"; "para di ko na copy paste"): "Open .ANL file…" (Primary loads, rho and
Ax tabs; LoadCombinationsForm.OpenAnl, src/StaadAnl.cs) keeps only the JOINT DISPLACEMENT / MEMBER END FORCES blocks and fills the Ax / rho boxes;
RedundancyFactor.ReadForces reads only MEMBER END FORCES blocks when the text has them (v10.0.68).
Owner (28 November 2026, "yung no. of wind load cases lang ang automatic, pero yung eq ll, llr automatic pa din ... yung sa eq ako magseselect if
anong case sa primary cases"; supersedes the v10.0.63 automatic structure class): the EQ case set (Structure A / B / C) is chosen by the owner on the
Primary loads tab (eqPick, kept in step with Settings); the irregularity check only suggests. Owner ("diba dapat separate na tab ang LLR?"): "Roof live
load (LLR)" is its own Design Loads sub tab (LauncherForm.MoveLcParts LoadsRoof) and its own report part (LoadCombinationsForm.RoofLiveDocument,
DesignLoadsReport), not in the Load Combinations report. Owner ("naimomodel ng roof kahit wala naman beam ... sa gitna"): FLOOR LOAD ranges hold only their
own panels' cells (WindEdgeLoads.PanelBoxes clean): no bridge over an open panel or between separate roofs (v10.0.69).
Owner's STAAD Error List ("LOAD COMBINATION list has been ignored" 2029-2036): never continue a LOAD COMBINATION / LOAD TITLE line with " -";
long titles write the orthogonal term (EQ+X,0.3EQ+Z) (StaadCombinations.FitTitle) and only then are cut (StaadLines.Wrap) (v10.0.70).
Owner ("bakit fail sa soft storey sa computation pero pasado sa staad"; "full check naman with tables diagrams calculations"): StructuralIrregularity.Stiffness
uses the floor levels from the ground up (not every column joint / pedestal), storey shear from the members cut once per storey; StaadModel.Plates notes walls;
IrregularityRow carries Head / Rows / Calcs / Figure (StructuralIrregularity.Details) and the report shows a full check per irregularity (v10.0.71).
Owner ("may defined diaphragm naman ako"): FLOOR DIAPHRAGM DIA ... HEI and BASE (StaadModel.Diaphragms / DiaphragmBase) are the soft-storey storeys when present (v10.0.72).
Owner ("make sure tama yung pagcheck ng irregularities"; "ano recommendation"): torsional irregularity uses storey drifts at the two ends (StructuralIrregularity.TorsionDrifts; Ax keeps the displacements); IrregularityRow.Recommend gives each irregularity found its recommendation (v10.0.73).
Owner's STAAD.Pro 2026 message (SEISMIC updated to SEISMIC-H): generated seismic load cases (REPEAT orthogonal cases, RSA cases) use LOADTYPE SEISMIC-H (v10.0.74).
Owner ("paki make sure tama yung computation ng redundancy factor ... pati yung amplification factor"): rho stories from StructuralIrregularity.StoreyLevels, bays through chained beam lines, A_B = ground floor plan area (hull fallback); Ax = 1.0 unless the drift-based torsional irregularity exists (v10.0.75).
Owner ("di ba madetermine yung frame type"; "SMRF lang naman ang tinatanggap sa ph e zone 4"): rho "Automatic" = braced (braces) / dual (plates) / SMRF in Zone 4, ordinary moment frame in Zone 2; zone from EarthquakeLink (v10.0.76).

## Structural Report workspace (30 November 2026)

Owner: "ANOTHER WORKSPACE STRUCTURAL REPORT. THIS IS FOR COLUMN REPORT GENERATOR ALL ARE INPUTS FROM STAAD. BASED DITO SA MGA FILES GUMAWA NG REPORT
NA MAAYOS DETAILED, MAY ILLUSTRATIONS" (v14.0.0). Workspaces card "Structural Report" (StructuralReportForm, Beam Deflection Check access like the STAAD
workspace), main tab "Columns (RCDC)": the RCDC HTML reports (Design Summary, Design Calculations, Column Beam Joint Checks, Joint Flexure Check for all
combinations, Design for all load combinations - also split in parts) are read by src/RcdcReport.cs (loose HTML: rows without </tr>, open tables) and set out
by src/ColumnReport.cs as one illustrated report (sections to scale, confinement elevation, P-M of every combination, joint plans, check bars, then the
RCDC steps). Values are RCDC's; never infer an engineer's approval. Bar faces: RCDC "No of bars along B" is the count on the faces along the D side.
The owner's RCDC files are project data: never commit them; tests use made-up samples. More member types (beams, footings, slabs) can follow as main tabs.
Owner ("HINDI MO BA KAYANG PAIKSIIN YUNG PAGE", v14.0.1): keep the report compact - item / value pairs side by side, no repeated blocks, one figure per
design, joint plans four to a row, joint flexure per combination off by default. Owner ("DAPAT YUNG P-M DIAGRAM DAPAT PARANG YUNG STANDARD", v14.0.2):
standard P-M interaction diagrams per axis computed in the app (src/ColumnInteraction.cs) with RCDC's combination points; ("YUNG RCDC REPORT FILE
HUWAG MO NA ISAMA") the RCDC file list is not printed.
Report type (owner, 30 November 2026, v14.0.3: "LAHAT NG REPORT BODY 7PT, GUMAMIT DIN NG MEDYO SLIM NA TEXT FONT BAHNSCHRIFT"; "AVOID NAG OVERLAP YUNG
TEXT AT MAY NAHIHIDE"): every report's body text is 7 pt in Bahnschrift SemiCondensed (fallback Bahnschrift, Segoe UI) through ReportPaperScope.Font /
Body - create report fonts with ReportPaperScope.Font, never a fixed family; captions wrap; figure labels must not overlap or be cut.
Owner (30 November 2026, v14.0.4, supersedes the 7 pt minimum of 14 / 16 November and 30 November): every report font is scaled by 6/7 on paper (body 6 pt,
headings in proportion) through ReportPaperScope.MakeFont; reports may mix A3 landscape pages for what does not fit A4 (RichReport.WideTable,
CalculationDocument.A3Pages); every report page has a rule under its header. Column report flow: contents, basis, summary of results, criteria, schedule,
design by group then level, joints, appendices (load combinations, governing cases). Sections draw the extra tie legs from RCDC's leg counts.
Owner (30 November 2026, v14.0.5): calculation steps are a calculation sheet (RichReport.Sheet: underlined block titles, "label = value", notes in
italics), not one continuous grid; report pages may carry a side tab on the right edge naming the part / column group (RichReport.SideTab).
Owner (30 November 2026, v14.0.8 / v14.0.9): calculation-sheet headings in four levels (main block numbered (n) on a teal band, parts n.m underlined,
named cases, directions); side tabs staggered per part from the top of the page, bleeding to the edge with the text 16-18 pt inside; column groups are
marked CG1, CG2 ... (walls CW1-C2) and named by mark everywhere, the column numbers listed once in the summary.
Owner (30 November 2026, v14.0.10 / v14.0.11): side tabs are 26 pt wide and continuous - each part's tab starts where the previous one ended (length by
its text, back to the top past the bottom); text 14 pt from the side edge and 18 pt from the top / bottom edge.
Owner (30 November 2026, v14.0.12 / v14.0.13): report tables have light headers (light teal-gray band, dark bold text, teal rule) in every report;
dark bands only for group titles (RichReport.GroupTitle), light bands for sub titles (SubTitle); step heading 1 is teal text with a full-width rule.
Owner (30 November 2026, v14.0.14, "MAS SUBTLE"): table headers are a very light gray band with a thin gray rule; step headings body size with hairline rules.
Owner (30 November 2026, v14.0.15, "YUNG HIERARCHY MAGULO"): section heading > group title (bold text, teal left bar, thin rule, no band) > sub title (light
band) > step headings; never make a lower title louder than the section heading.
Owner (30 November 2026, v14.0.16, chose "Bagong page bawat group"): in the column report each column group starts a new page with a large title and its
description under it; levels are light-band sub titles.
Owner (30 November 2026, v14.0.17, "DERETSO MO CG1 TO CG2"; supersedes the page per group of v14.0.16): groups run on with their large titles, no page break between them.
Owner (30 November 2026, v14.0.18, "KALA KO BA BAGONG PAGE KADA GROUP?"): supersedes v14.0.17 - each column group starts a new page again.
Owner (30 November 2026, v14.0.19): title sizes fall with the level - section 12 > group 10 > level 8 > step headings at body size; step blocks are lettered
A., A.1 ... so they never read as section numbers.
Owner (30 November 2026, v14.0.20, supersedes the continuous tabs of v14.0.11): side tabs come in rounds (sections; column groups), equal size within a
round, one round filling the whole page height, split into equal rounds when the full names would not fit. Report text is measured 4 % narrower than drawn.
Owner (30 November 2026, v14.0.21, supersedes v14.0.20): side tabs continuous in the order of the parts (length by text), each round stretched to fill the
whole page height - no blank at the bottom of a round.
Owner (30 November 2026, v14.0.22, "ISANG SIZE LANG YUNG TABS KUNIN MO YUNG PINAKAMALAKI", supersedes v14.0.21): every side tab has one length from the
longest name; continuous in part order, a round = as many as fit, stretched equally to the full page height.
Owner (30 November 2026, v14.0.23, "YUNG SA P-M DIAGRAM WALA NG IBANG VIEW YUN OR ROTATION"; chose the 3D surface and the resultant angle): each design level
also shows the 3D phi Pn - phi Mnx - phi Mny surface and the P-M curve at the governing load angle (biaxial strain compatibility, ColumnInteraction.Surface / AtAngle).
Owner (30 November 2026, v14.0.24, "ISANG 3D NA LANG ILAGAY MO, KAPALIT NUNG NAUNA", supersedes v14.0.23): one figure per design level - section, elevation and
one 3D phi Pn - phi Mnx - phi Mny surface in place of the two axis P-M diagrams; no separate resultant-angle P-M figure.
Owner (30 November 2026, v14.0.25, "LAKIHAN MO ... PATI YUNG ELEVATION AT SECTION"): the column report design figure draws the section and the
confinement elevation large (section about a third of the width), the 3D surface beside them.
Owner (30 November 2026, v14.0.26, "YUNG 3D DIAGRAM ANG LAKIHAN, PINATABA MO NAMAN YUNG COLUMN", supersedes v14.0.25): the 3D surface is the large part of
the design figure; the section and the elevation keep their usual size (do not widen the column elevation).
Owner (30 November 2026, v14.0.27, "AYUSIN MO NAMAN YUNG DRAWING NG TIES"): column sections draw the hoop bent around the corner bars with two 135° hooks
(6 db >= 75 mm) and crossties beside the bars with a 135° and a 90° hook (NSCP 418.7.5.2).
Crossties in their own colour over the hoop so the 90° hooks show; bar sizes shown as Ø20 (Rcdc.Dia), not #20 (owner: "YUNG DIAMETER SYMBOL PALITAN MO").
Owner (30 November 2026, v14.0.28, "KAHIT SAME COLOR ... ILABAS ... YUNG INNER TIES"; "IALTERNANTE"; "TANGGALIN MO YUNG UNNECESSARY NOTES"): crossties same colour
as the hoop with their 90° legs just inside it, 135° / 90° ends alternating; no notes that repeat the tables (no lines under sections, no figure captions there).
Owner (v14.0.31, "HINDI IBIG SABIHIN NA YUNG MGA DATI NANG NASA REPORT ILAGAY MO, YUNG NOTES LANG NA INALIS MO"; supersedes the v14.0.28 restore of
every RCDC block): General Data, Final Critical Design Forces, Beam Capacity At Joint and the A / B / C legends stay out of the steps. Wide RCDC grids stay on A4.
Owner (v14.0.29, "HUWAG MO LAGYAN NG WHITE BORDER, ILABAS MO NG KONTI SA CLOSED TIES"): crossties without casing, their hook legs drawn just inside the hoop.
Owner (v14.0.30, "ILABAS MO HUWAG PALOOB", supersedes v14.0.29): crosstie hooks and 90° legs drawn just outside the closed tie (radius + 1.8 tie, owner "MAS BETTER TO").
Owner (v14.0.32, "YUNG NOTES LANG NA INALIS MO"): the notes removed in v14.0.28 are back (lines under sections, figure captions, design calculations intro,
beam capacities note, "(load angle, NA angle by RCDC)"); keep them.
Owner (v14.0.33, "YUNG BAGO KO PINAALIS YUNG UNNECESSARY YUN ANG IBALIK MO NA TEXT"): the report notes use the v14.0.27 text word for word.
Done 30 November 2026 (owner: "PUSH"): v14.0.33 merged to main (PR #50, Windows CI green); GitHub release v14.0.33-build-452 (User / Admin zip and MSIX).
No Microsoft Store upload was asked for or run.
New owner request (30 November 2026, "UPLOAD SA STORE"; chose "Replace v13.0.18"): publish v14.0.33 (User and Admin; already on main, GitHub release
v14.0.33-build-452) with publish_microsoft_store=true and replace_pending_store_submission=true for this release only; User visibility stays Public.
Later versions again need a new explicit request.
Done 30 November 2026: Store run 46434659378 (first attempt, replace_pending_store_submission=true): new User (1152921505702550797; visibility Public) and
Admin (1152921505702549424; visibility Private) submissions of v14.0.33 were created and committed; Partner Center reported "accepted for processing"
(PreProcessing). Certification is not guaranteed. v14.0.34 and later need a new explicit request.
Owner (30 November 2026, v14.1.0, first built as v14.0.34, "ANOTHER TAB FOR SLAB DESIGN REPORT"): Structural Report main tab "Slabs (RCDC)" - src/SlabReport.cs reads the RCDC "SLAB DESIGN
CALCULATIONS" HTML (RcdcSlabs) and builds the slab report (summary, then each slab with data, plan + support section to scale, checks, moment table, RCDC
calculation sheet). Each slab starts a new page (v14.1.1, first built as v14.0.35, owner "BAGONG PAGE KADA SLAB"). The owner's slab files are project data: never commit them.
New owner request (30 November 2026, "PUSH AT UPLOAD SA STORE"; chose "Replace v14.0.33"): release v14.1.1 (v14.0.34 / v14.0.35 renumbered v14.1.0 / v14.1.1, owner "Minor yun e", "Paki ayos yung naming ng version no."; User and Admin; Structural Report Slabs (RCDC) tab)
after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this
release only; User visibility stays Public). Later versions again need a new explicit request.
Version rule (owner, 30 November 2026, "Patch lang ito hindi minor?"; "Minor yun e"): a new main tab that adds a new kind of report / member type to an
existing workspace (e.g. Structural Report Slabs (RCDC)) raises MINOR: v14.0.34 (the Slabs tab) is v14.1.0 and v14.0.35 (page per slab) is v14.1.1; fixes and adjustments of it raise PATCH.
Owner (30 November 2026, v14.1.2, "huwag mong istart sa new page per group ... lagyan mo ng enough space bago mag start"; "Same din sa column
report"; supersedes the page per group of v14.0.18 and the page per slab of v14.1.1): column groups and slabs run on with a clear space before each
(RichReport.Space); a group title with less than GroupRoom left (260 pt; slab report 450 pt) starts the next page with its side tab. Report tables draw the
row heights of the page layout (TableBlock.RowAt; owner's "1.3": a heading sat on the last table row).
Owner (30 November 2026, v14.1.3, "i group yung slabs like 2S-001 tapos iseselect ko lahat ng slabs na under dito"; "iarrange ni app"; "Pati sa column
group iallow palitan yung column group name"): Slab schedule Group column with "Group selected slabs…", "Remove from group", "Arrange groups automatically"
(SlabGroups.Auto: same level, thickness, span type and bars; <floor>S-<nnn>); the slab report goes group by group (SlabGroups.Ordered, natural name order),
group title 3.n with a table of its slabs (governing marked), each slab a sub title 3.n.m; ungrouped slabs follow as their own groups. Column schedule
"Rename group…" (RcdcProject.Names by ColumnReport.Key) replaces CGn in the report. Not saved in a project file yet.
Owner (30 November 2026, v14.1.4, "Hindi export pdf print lang ito"; chose "Kagaya ng option sa ibang reports print/save pdf"): the Structural Report
Calculation report tabs (Columns, Slabs) have "Print preview" and "Export ▾ > Export PDF…" (direct save, StructuralReportForm.ExportMenu) like the design sheets.
Done 30 November 2026: v14.1.1 merged to main (PR #51, Windows CI green; GitHub release v14.1.1-build-458). Store run 46453840433 (first attempt,
replace_pending_store_submission=true): new User (1152921505702551974; visibility Public) and Admin (1152921505702552280; visibility Private) submissions were
created and committed, replacing the v14.0.33 submissions; Partner Center reported "accepted for processing". Certification is not guaranteed. v14.1.2 and
later need a new explicit request.
New owner request (30 November 2026, "Push and uploas"; chose "Replace v14.1.1"): release v14.1.4 (User and Admin; v14.1.2 groups run on with space, table
row heights; v14.1.3 slab groups and column group names; v14.1.4 Export PDF) after its Windows CI passes (PR to main for the GitHub release, then
publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User visibility stays Public). Later versions again need a
new explicit request.
Done 30 November 2026: v14.1.4 merged to main (PR #52, Windows CI green; GitHub release v14.1.4-build-461). Store run 46512356688 (first attempt,
replace_pending_store_submission=true): new User (1152921505702554596; visibility Public) and Admin (1152921505702554597; visibility Private) submissions were
created and committed, replacing the v14.1.1 submissions; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed.
v14.1.5 and later need a new explicit request.
Owner (1 December 2026, v14.1.5, "gawin pong pt7 yung reports"; supersedes the 6 pt / 6/7 scale of v14.0.4): every report is 7 pt on paper again
(ReportPaperScope.Ratio = 1). ("bat ang low quality") report views on screen draw ClearType text (CalculationDocument.ScreenText); PDF / print keep
grey anti-aliasing.
Owner (1 December 2026, v14.1.6, "6.5pt"; supersedes the 7 pt of v14.1.5): report text is 6.5 pt on paper (ReportPaperScope.Ratio = 6.5/7). ("allow mo
magzoom yung reports or fit 1 page sa screen") CalculationReportView zooms: Ctrl+wheel, Ctrl+plus / minus, Ctrl+0 fit width, Ctrl+1 fit one page, right-click /
zoom box menu. ("banschrift kasi ang imodel mo") report samples are rendered on the Windows CI (test-results/ui-report-*.png in DTCE-Workspace-Previews) -
Linux has no Bahnschrift; never download or commit the font.
Owner (1 December 2026, v14.1.7, "yung line spacing adjust mo siguro ng slight"): wrapped report text is drawn line by line at 1.12 x the line height
(RichReport.Wrapped / Lines / Leading) and measured the same way; single lines unchanged.
Owner (1 December 2026, v14.1.8, "mabagal mag link yung excel file sa boq sa user edition"): the Excel link is the same in both editions (cost: per-row
COM calls); AccessCodes.Checkpoint reads the DPAPI access record at most every 20 s (three 1 s AccessRenewal timers in the BOQ, User only);
WriteMappedBackup quiets Excel (screen, events, manual calculation) before VerifyQuantityTargets and looks targets up by row. Next if still slow: bulk
BACKUP read, one pass per link.
Owner (1 December 2026, v14.1.9, "yung sa purlins allow mag input ng cut length more than commercial length"): purlin cuts longer than the 6 m stock are
allocated as 6 m stock portions (AngleSegments.Expand, as for angle bars); no splice / lap length is added.
New owner request (1 December 2026, "push at upload sa store"; chose "Replace v14.1.4"): release v14.1.9 (User and Admin; v14.1.5-v14.1.9: report text 6.5 pt,
report zoom, line spacing, faster BOQ Excel link, purlin cuts over 6 m) after its Windows CI passes (PR to main for the GitHub release, then
publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User visibility stays Public). Later versions again need a
new explicit request.
Owner (1 December 2026, v14.1.10, "lagyan naman ng animation na nagsasave na tapos successful"): SaveToast.Begin shows a spinner "Saving project…" during
ProjectSave.SaveAll; SaveToast.Show turns it into the result with a drawn check mark (or cross), fading in / out. ("alisin mo na itong tables ni NSCP, yung LL1, LL2,
LL3 hindi nakikita") the Live Loads report no longer reprints Tables 205-1 / 205-3; LL1 / LL2 / LL3 / roofs are group titles.
Owner (1 December 2026, added the save animation and the Live Loads report change before the v14.1.9 upload ran; "ibigay ang admin zip link pagkatapos"): the
release and Store upload are v14.1.10, the same way (PR #53, replace_pending_store_submission=true for this release only); give the Admin zip link after.
Owner (1 December 2026, v14.1.11, elevator capacity list): Dead Loads ElevCapacity fills ElevMass = 2P + 1.5Q (P = 0.8Q + 300 kg, rounded up to 50 kg;
DeadLoadsForm.RecommendedMass), Custom keeps a typed weight; Live Loads tab Elevator (LlElevCapacity / LlElevLength / LlElevWidth / LlElevImpact): Q x 9.81 / area x
(1 + impact), case LL2 over 4.8 kPa else LL1 (LiveLoadsForm.ElevatorLive / ElevatorCase, in CheckedCases). New keys are optional in older saved sheets.
Owner (1 December 2026, v14.1.12, "MRL ang elevator ha"): elevators are MRL; the Dead Loads weight adds the machine / controller in the hoistway,
M = 0.25Q + 200 kg (DeadLoadsForm.MachineMass): 2P + 1.75Q + 200, rounded up to 50 kg (supersedes the 2P + 1.5Q of v14.1.11).
Owner (1 December 2026, v14.1.13, "lahat ng capacity ng elevator rated capacity"): DeadLoadsForm.ElevatorCapacities lists every standard rated load (passenger
320-2500 kg, persons = Q / 75; bed; service / goods to 5000 kg); keep earlier entry texts unchanged so saved sheets open.
Result 1 December 2026: v14.1.10 merged to main (PR #53, Windows CI green). Owner then: "isama mo na yung v14.1.13 sa upload" - the v14.1.10 Store run
46560876925 was cancelled while still pending (no job started; nothing uploaded, nothing changed in Partner Center). The release and Store upload are v14.1.13
(v14.1.10 plus the MRL elevator capacity lists for dead / live load), the same way (PR to main, then publish_microsoft_store=true with
replace_pending_store_submission=true for this release only; User visibility stays Public); give the User and Admin zip links after.
Done 1 December 2026: v14.1.13 merged to main (PR #54, Windows CI green; GitHub release v14.1.13-build-471, User / Admin zip given to the owner). Store run
46565049490 (first attempt, replace_pending_store_submission=true): new User (1152921505702556355; visibility Public) and Admin (1152921505702556860; visibility
Private) submissions were created and committed, replacing the v14.1.4 submissions; Partner Center reported "accepted for processing". Certification is not
guaranteed. v14.1.14 and later need a new explicit request.
Owner (1 December 2026, v14.1.14, "bakit kapag clinose ko yung workspace while still active or open yung file sa buong app, nawawala"): a workspace
opened again while the project file is open loads its saved part (LauncherForm.RestoreSaved after UseTool / OpenDesign / OpenLcPart; Design Loads
sheets only their own part, DesignLoadsFile.LoadOne; POW StartProject); ProjectSave.SaveAll skips a workspace with no change whose working copy
exists; DesignLoadsFile.Bundle keeps the saved part of a closed sheet; ProjectPackage.Reattach reuses the project file remembered for the current
project (restart / rename) instead of Create. New workspaces that save into the project must load their part when opened again.
Owner (1 December 2026, v14.1.15, "kapag na move or nawala yung file sa project details manual link ng file or delete kung wala na talaga"): a saved
project whose .dtce is missing shows "File not found"; using it asks Link project file… / Delete from the list / Cancel (ProjectFileLink.Check in
src/ProjectFiles.cs; ProjectFiles.MissingProjectFile / Link / Forget); Project details has a "Link project file…" button; deleting a project never
deletes files on disk.
Owner (1 December 2026, v14.1.16, "pag ctrl s ko may animation na sana nag sasave, tapos confirmation, pangit ... ang haba haba ng text"): SaveToast is a
small card centred on the window - spinner "Saving…" (at least 0.7 s), then a check mark "Saved" with only the file name and time (SaveToast.Summarize /
Short); workspace status lines use SaveToast.Short; never show the long saved-workspace list. ("yung pinuputol yung text"; "pero justify"; "gawin pt 7",
supersedes the 6.5 pt of v14.1.6): RichReport.Lines breaks between words only; ParagraphBlock text is justified (Wrapped justify); report text is 7 pt
(ReportPaperScope.Ratio = 1).
Owner (1 December 2026, v14.1.17, "mas ayusin yung presentation ng computation"): Dead Loads purlin weight / elevator and the Live Loads elevator are
RichReport.Calc calculation sheets (numbered step, name, formula with values, result on the right, final value as total) - not run-on paragraphs.
Write new report computations this way.
Owner (1 December 2026, v14.1.18, "lahat ayusin yung presentation ng calculation"): every report shows computations as calculation-sheet lines
(RichReport.Calc; the Wind document WindAuditPages.CalcLine; RichText-style reports through CalcText.Add in src/PurlinReport.cs) - numbered step,
name, formula with values, result on the right, final value as total. Beam Deflection prints through BeamDeflectionReport.Document (RichReport).
RichReport.Wrapped breaks lines at the width Measure uses, so calculation results never sit on an empty line. Never present a computation as a
run-on paragraph.
Owner (1 December 2026, v14.1.19, "hindi na siguro lagyan ng unneccesssary no. sa step by step calculation"; "pati yung sa iba"): calculation lines
draw no step numbers (RichReport CalcBlock NoW = 0, WindAuditPages.CalcLine); identifying numbers (contents, load cases, sections) stay.
Owner (1 December 2026, v14.1.20, "mejo nagugulhan ako yung open separate file nasa export?"; supersedes the v13.0.2 placement under Export): separate
save / open of a workspace file live in a "File ▾" menu (BOQ, design sheets, BBS, POW); "Export ▾" holds only PDF / report / Excel exports.
New owner request (1 December 2026, "publish mo na sa store"; chose "Hintayin ang v14.1.21" and "Replace v14.1.13"): release v14.1.21 (User and Admin;
v14.1.14-v14.1.20 plus the BOQ row-exclusion and Excel sync / link fixes) after its Windows CI passes (PR to main for the GitHub release, then
publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User visibility stays Public). Later versions again
need a new explicit request.
v14.1.21 (owner: "paki check yung automatic sync, yung pag exclude"; "mabilis na pag link sa excel file. dapat di pumapalya"): excluded rows keep held
IDs / links / formulas (RowExclusion.Held, GridFormulas.Quiet) and never raise issues; Excel sync stamp includes mapping overrides, backupBillRoutes
merged (never erased at 0), Excel settings restored with retry and reported (BeginQuiet / EndQuiet / RestoreSettings), one 45 s busy deadline plus
3 / 10 / 30 s automatic retries, 0 empties BACKUP!BC, block reads and batched clears (tests/BackupExcelSyncTests.cs, tests/RowExclusionEdgeTests.cs).
Owner (1 December 2026, v14.1.22): message boxes go through AppMessage.Show (always in front; never call MessageBox.Show directly); short messages;
a saved design sheet always opens (Restore catches Calculate errors into the status line); multiline inputs get \r\n back on restore; Redundancy factor
tab = inputs left, step-by-step calculation right ("yung calculation pwede sa isang side?"); ρ is not computed for wall models without wall shears.
Owner (1 December 2026, chose "Upload v14.1.22"): the release and Store upload are v14.1.22 (v14.1.21 plus the v14.1.22 fixes), the same way (PR #55,
replace_pending_store_submission=true for this release only; User visibility stays Public). Later versions again need a new explicit request.
v14.1.23: wind case figures draw the arrows of the full-face lines on exposed faces of upper levels (STAAD loads every exposed face; R lines only for
shielded faces); staircase beam notes boxed and right-anchored (StaircaseViews.Boxed).
Owner (1 December 2026, chose "Upload v14.1.23"): the release and Store upload are v14.1.23 (v14.1.22 plus the wind figure / staircase labels), the
same way (PR #55, replace_pending_store_submission=true for this release only; User visibility stays Public). Later versions again need a new request.
v14.1.24 (owner: "isama mo pa din yung computation pero banggitin mo na lang na may geotechnical report"): the Earthquake report keeps the whole source
computation (type of the fault from FaultTraces.SourceType) and states the geotechnical type last as the value used.
Owner (1 December 2026, chose "Upload v14.1.24"): the release and Store upload are v14.1.24 (v14.1.23 plus the geotechnical source wording), the same
way (PR #55, replace_pending_store_submission=true for this release only; User visibility stays Public). Later versions again need a new request.
v14.1.25 (owner: "truss support at truss connection pagsamahin na lang sa isang main tab"): Design Sheets main tab "Trusses" (LauncherForm.trussTabs /
TrussSheets: Truss Connections, Truss Support on RC). Truss Support drawing labels are boxed and kept off the geometry (TrussSupportDetail / Sketch).
Owner (1 December 2026, chose "Upload v14.1.25"): the release and Store upload are v14.1.25, the same way (PR #55, replace_pending_store_submission=true
for this release only; User visibility stays Public). Later versions again need a new explicit request.
Done 1 December 2026: v14.1.25 merged to main (PR #55, Windows CI green; GitHub release v14.1.25-build-489). Store run 46600074265 (first attempt,
replace_pending_store_submission=true): new User (1152921505702558874; visibility Public) and Admin (1152921505702559172; visibility Private) submissions
were created and committed, replacing the v14.1.13 submissions; Partner Center reported "accepted for processing" (PreProcessing). Certification is not
guaranteed. v14.1.26 and later need a new explicit request.
v14.1.26: the Open .ANL message states whether ρ was really computed and, for wall models without plate forces, the STAAD lines to add
(LOAD LIST <EQ cases> / PRINT ELEMENT FORCE); the rho result box sizes itself to its text. Not uploaded (needs a new Store request).
v14.1.27 (owner: "isang button na lang ... pag upload ng std file at anl file"): Primary loads has one "Open STAAD files (.std and / or .ANL)…" button
(multi-select; .std = model, .ANL -> LoadCombinationsForm.OpenAnlPath); StaadCombinationSettings.WallPlates comes from PrimaryModelText (std or tables).
v14.1.28 (owner: "pwede gumawa ka rin ng check if kailangan ang ortho?"): Structural irregularities sub tab "Orthogonal effects" (src/OrthogonalEffects.cs):
required for Type 5 or a two-system column with P_EQ >= 0.20 Po (UBC 1633.1 via NSCP 208); check and suggestion only - never changes the combinations or
the A / B / C choice. Accidental torsion stays required for rigid diaphragms (told to the owner; the A / B / C scheme decision is the owner's, pending).
v14.1.29 (owner: "automatic lagyan ng reference load R1 R2 R3 R4 magkakasunod"): without reference loads in the model, StaadCombinations.ReferenceLoads(model,
primary, out assumed) gives R1 = DL, then R2, R3, R4 = the live cases in order (StaadCombinationSettings.RefDefault; noted in the primary section).
v14.1.30 (owner: "icheck yung mga releases for pinned beams"; "fc and fy sa std file"; "minimum steel ratio"): the orthogonal check skips beam ends released in
MZ / MP >= 0.99 and truss / cable members (OrthogonalEffects.PinnedEnds), uses f'c / fy per member from the .std (MaterialsPerMember), Ast = 0.01 Ag minimum.
v14.1.31 (owner: "yung rho siguraduhin tama ang computation"): rho bays only through beams without pinned ends (StaadModel.Pins from
OrthogonalEffects.PinnedEnds); column / story shears along the loading direction from the local shears and CONSTANTS BETA (StaadModel.Beta;
resultant only for other angles / Z up, noted); brace component along the loading direction.
v14.1.32: rho bay beams with 50 mm level / 1 % alignment tolerance; leaning columns use the resultant shear; braces only floor to floor.
v14.1.33 (owner: "lahat ng computation suriin ng mabuti"; chose "Lahat ng unconservative"; "ulitin mo ulit ireview ... tapos iupload mo na
sa microsoft store"; "kung may submission ireplace mo"): two full reviews of every computation; unconservative errors fixed in Design Loads,
RC / steel design sheets, BBS, Beam Offsets, RCDC reports and wall finishes (docs/TEST-BUILD-v14.1.33.txt). Load combinations stay as the
owner's printed NSCP 203.4 tables (v8.0.3) - do not "correct" them to the IBC omega form. Wall finishes (owner, 1 December 2026): paint rows
without a Wall ID come off the masonry paint only; textured / Ducco / varnish are paint ("may kanya kanya silang pay item"); steel plates and
steel doors / windows get no automatic painting ("imamap pa lang"); roofing keeps the laps. Steel tube weights: supplier values kept (owner
choice pending); only listed weights more than 3 % below the geometry are raised.
Done 1 December 2026: v14.1.33 merged to main (PR #56, Windows CI green; GitHub release v14.1.33-build-493). Store run 46688725294
(replace_pending_store_submission=true): Admin 1152921505702563905 (visibility Private) created and committed, "accepted for processing";
User 1152921505702563640 (visibility Public) first failed on an HTTP 500 from the Store API before commit, the re-run of the failed job updated
and committed it, "accepted for processing". Certification is not guaranteed. v14.1.34 and later need a new explicit request.
v14.1.34 (owner: "supplier weights na lang"): steel and railing unit weights are the supplier values as listed; SteelCatalog.CheckWeights is off
(UseGeometry = false) - do not replace them by the geometry. Not uploaded to the Store.
New owner request (1 December 2026, "upload sa store"): release v14.1.34 (User and Admin; supplier steel weights) after its Windows CI passes (PR to
main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true as the owner asked for the last release
("kung may submission ireplace mo") - the v14.1.33 submissions are replaced; User visibility stays Public). Later versions again need a new request.
Done 1 December 2026 (owner chose "Replace v14.1.33"): v14.1.34 merged to main (PR #57, Windows CI green; GitHub release v14.1.34-build-496). Store run
46764698112 (replace_pending_store_submission=true): new User (1152921505702567148; visibility Public) and Admin (1152921505702567229; visibility Private)
submissions were created and committed; Partner Center reported "accepted for processing". Certification is not guaranteed. v14.1.35 and later need a
new explicit request.
v14.1.35: tables scroll back left (GridFullColumn reveals the last column only after scrolling right to the end); the redundancy factor report
shows the story table per direction (governing row highlighted) instead of the bar chart (owner: "diko magets yung bar chart"). Not uploaded.
v14.1.36 (owner: "lagyan mo ng check yung 25%"): rho dual check - frames (columns + braces) share of the lowest story shear; Automatic under 25 %
becomes "Wall frame" (no 80 %), a chosen Dual is kept with a note; reported as "Dual check (25 %)". Not uploaded.
v14.1.37 (owner: "gawin mo lahat ng kulang"): rho wall piers, rotated-grid bays, signed story shear, no rho from missing end forces, RhoFrames25
confirmation; sets A / C get "(TORSION CHECK)" cases EQ+/-X/Z ACC +/-0.05 (LOADTYPE NONE, after the last primary, never combined) used by Ax and
the torsional irregularity; Ax per level; flexible diaphragm check (UBC 1630.6). Not uploaded.
New owner request (2 December 2026, "upload sa store"; chose "Replace v14.1.34"): release v14.1.37 (User and Admin; v14.1.35-v14.1.37: grid scroll,
rho table in the report, dual 25 % check, rho piers / rotated bays / signed shear / missing forces, torsion check cases, Ax per level, flexible
diaphragm) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true
for this release only; User visibility stays Public). Later versions again need a new explicit request.
Done 2 December 2026: v14.1.37 merged to main (PR #58, Windows CI green; GitHub release v14.1.37-build-500). Store run 46787942015
(replace_pending_store_submission=true): new User (1152921505702568334; visibility Public) and Admin (1152921505702568333; visibility Private)
submissions were created and committed; Partner Center reported "accepted for processing". Certification is not guaranteed. v14.1.38 and later
need a new explicit request.
v14.1.38 (owner: "yung report saka lang engineers review and approval saka lang kapag naapprove na affix na yung seal"): the Structural Report
column / slab reports carry the review note (ColumnReport.ReviewNote) after the contents and a last-page block with blank Reviewed by / Approved
by lines and an empty seal box (RichReport.Review); never filled in by the app. PDF export writes its temp / secured copies in the local temp
folder and copies only the finished PDF to the destination (PdfProtection.TempFile / CopyHeld / SafeDelete; owner's "being used by another
process" error on drive F:). Not uploaded to the Store.
v14.1.39 (owner: "hindi huwag na lagyan ng engineers review and approval yung nasa text lang na nilagay mo"; supersedes the v14.1.38 review block):
the column / slab reports have no review / approval text, lines or seal box, and the basis paragraph no longer states that the report does not
imply an engineer's review or approval. Never add an approval, signature or seal to these reports. The PDF temp-folder fix stays. Not uploaded.
Owner (2 December 2026, "ang mangyayari lang e approved na siya kapag may dry seal na inaffix"): a report is approved only when the engineer
affixes the dry seal on the printed copy. The app adds no approval text, no "not approved" disclaimer, no signature lines and no seal box.
v14.1.40 (owner: "mas maayos at mas maganda", column elevation): ColumnReport.DrawElevation draws hatched floors, bars through the joints, hoops
(tinted lo zones), a right dimension chain with lo / spacing and the clear height as a left dimension; no label cut or overlapping the section.
v14.1.41 (owner: "yung diagram ayusin"; "ang alam ko may notes itong part na ito"): ColumnInteraction.DrawSurface scales phi Mnx and phi Mny each to
its own maximum (axis labels give the max), curves evenly spaced in the drawn view, 1 degree NA step for slender sections; elevation full-height
confinement when 2 lo >= h; Q to 3 decimals; the RCDC "Where A / B / C" notes stay under the design moment table (supersedes v14.0.31).
New owner request (2 December 2026, "push at upload sa store"; chose "Replace v14.1.37"): release v14.1.41 (User and Admin; v14.1.38-v14.1.41: PDF temp
folder fix, no review / seal block, column elevation, 3D surface per-axis scale, design moment notes) after its Windows CI passes (PR to main for the
GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User visibility stays Public).
Later versions again need a new explicit request.
Done 2 December 2026: v14.1.41 merged to main (PR #59, Windows CI green; GitHub release run 46805534254). Store run 46805539965 (replace_pending_store_submission=true):
new User (1152921505702568474; visibility Public) and Admin (1152921505702569153; visibility Private) submissions were created and committed; Partner Center
reported "accepted for processing". Certification is not guaranteed. v14.2.0 and later need a new explicit request.
v14.2.0 (owner, 2 December 2026: beam report with deflection; "multiple design calcs para sa ibat ibang floor"; "automatic na yung allow deflection";
"isang access na lang itong structural reports"): Structural Report main tab "Beams (RCDC)" (src/BeamReport.cs: RcdcBeams, BeamDeflectionRc, BeamReport).
Designs keyed by level + group + beams. Deflection per NSCP 2015 424.2 from the STAAD .ANL member end forces (dead / live service cases) with Ie at
midspan; Table 424.2.2 limits automatic - roof beams (highest beam level) L/180 and L/240, floor beams L/360 and L/480. RedundancyFactor.ReadForces keeps
all six end forces. One access (Beam Deflection grant) for Structural Report, STAAD and Beam Deflection. Owner's RCDC files are project data, never committed.
v14.3.0 (owner, 2 December 2026: "isama din ito sa foundation RCDC"): Structural Report main tab "Foundations (RCDC)" (src/FootingReport.cs: RcdcFootings,
FootingReport, RcdcSheet) from the RCDC footing summary, calculations and pressure check of all combinations; checks table per footing (pressure, contact,
sliding, overturning, flexure, one-way / punching shear, bearing). Values are RCDC's; the owner's files are project data, never committed.
v14.3.1 (owner, 2 December 2026, Pile Capacity tab): borehole layers as a table (layer text kept as the saved input "Layers"), diameters as a check list
(all checked by default, saved input "Diameters"), and the pile sketch on the Pile tab with the focused length highlighted (PileSketch in src/PileFigures.cs).
v14.3.2 (owner: "hindi ba yung pile depth siya ang magdedetermine?"; no required loads to type): Pile Capacity with a blank length sets it per diameter from the
borehole (PileCapacity.Required / BearingTip: first layer N >= 50, else N >= 30, embedment max(3 D, 1.5 m), 0.5 m steps; else borehole bottom - 1 m) and gives the
allowable compression, tension and shear per diameter. Never ask the owner to type required pile loads.
v15.0.0 (owner, 2 December 2026: "design of pile cap ... mamili na lang ako ng support ... piles kukunin sa pile capacity"; "gandahan mo ang presentation ...
drawings illustrations 3D or 2D"): new design sheet "Pile Cap Design" (sheet type "Pile-Cap", Foundations / StrapFoundation grant; src/PileCap.cs, PileCapWindow.cs,
PileCapFigures.cs, PileCapReport.cs). Loads from the STAAD .ANL SUPPORT REACTIONS of the chosen node (service vs factored by the dead load factor), piles from the
Pile Capacity link "pile-capacity"; pile group, cap size, thickness and bars chosen by the app; 3D / plan / section / pile-load drawings in the app and the report.
New owner request (2 December 2026, "push at upload sa store"; chose "Replace v14.1.41"): release v15.0.4 (v15.0.0 plus the most economical pile cap, the pile reinforcement, 25 mm spacings, pile cap top / side bars, development and eccentric caps; User and Admin; v14.2.0 Beams (RCDC) with deflection,
v14.3.0 Foundations (RCDC), v14.3.1 / v14.3.2 Pile Capacity table, check list, sketch and automatic length, v15.0.0 Pile Cap Design) after its Windows CI passes
(PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only; User visibility stays
Public). Later versions again need a new explicit request.
v15.0.1 (owner: "piliin ang most economical"): Pile Cap Design compares the full design of every diameter (PileCap.Price: pile + cap concrete + steel; optional unit
costs CostPile / CostCap / CostSteel, blank = relative weights 1.5 / 1.0 / 0.0125 per kg) and uses the cheapest.
v15.0.2 (owner: "isama mo na din yung design ng rebar niya"): PileCapacity.Rebar designs the pile bars (ρ >= Zone 4 minimum, >= 6 bars, clear spacing) and the
spiral (ρs >= 0.12 fc'/fyt, top 3 D confinement pitch, 16 db below); the bars provided feed the structural capacity and My, and go to the Pile Cap Design.
v15.0.3 (owner: "by 25mm ang spacing"): bar / spiral spacings of the pile and pile cap designs are multiples of 25 mm.
v15.0.4 (owner: "pati ba rebar ng pile cap?"; "if pwedeng eccentric"): Pile Cap Design adds top bars, side face bars (d > 900), bottom bar development / hooks,
pile bar anchorage, and eccentric caps (OffsetX / OffsetZ: column centre from the cap centre; PileCap.PileForces with ex / ez).
Done 2 December 2026: v15.0.4 merged to main (PR #60, Windows CI green; GitHub release run 46815586751). Store run 46815634765 (first attempt,
replace_pending_store_submission=true; owner: "store upload replace existing"): new User (1152921505702569399; visibility Public) and Admin
(1152921505702569221; visibility Private) submissions were created and committed, replacing the v14.1.41 submissions; Partner Center reported "accepted
for processing". Certification is not guaranteed. v15.0.5 and later need a new explicit request.
v15.0.5 (owner: "isama yung ibang options if beam or wall ang support niya ... support sa gilid naka cantilever may support sa isang side na wall";
"proper support ng any kinds of staircase na concrete"): Staircase BottomEnd / TopEnd (Same as the supports / Beam / Wall / Floor slab continuous /
Ground), the flight continuity follows them (StairInput.End, Staircase.SetEnds, StairMember.ContStart); SideSupports for steps spanning across (side
beams designed, Staircase.SupportBeam); CantileverFrom side wall / side beam (torsion 422.7) / central spine beam (half width each side). Not uploaded.
Owner (2 December 2026, "additional huwag muna isubmit sa store"): v15.0.5 and later are not uploaded to the Store until the owner asks again.
v15.0.6 (owner: "yung support reinf ng stair ayusin"; ground end "thickened slab or wall footing. Idesign yung wall at foundation niya"; "bat napuputol yung
reinf ng beam"): Staircase.DesignSupports - support beam across (StairSupportBeam), GroundEnd 'G' thickened slab on grade / 'F' RC stem wall on a wall
footing (StairGround; inputs Qa, FootDepth, FootWallT, FootBar, GammaSoil, SupportSpan); the section draws the floor slab before the beam and the bars of each
connection. Next requested: Beam design sheet - open the STAAD .std / .ANL, select the beam (inclined beams too, which RCDC cannot read), forces of all
combinations taken by the app, report like Structural Report > Beams (RCDC).
v16.0.0 (owner, 2 December 2026, "beam design sa design sheet ... select na lang yung beam sa staad"; "sa rcdc di niya kayang basahin yung beams na naka
slant"): new design sheet "Beam Design (STAAD)" (sheet type "Beam-Design", Beam Deflection grant; src/BeamDesign.cs, BeamDesignWindow.cs): .std + .ANL,
pick members, spans split at columns, envelope of the factored combinations in member axes, NSCP 2015 flexure / shear (418.6 SMF capacity design) /
torsion; output is an RcdcBeam per span in a BeamProject with Source "app", reported by BeamReport.Build (same layout as Structural Report > Beams).
v16.0.1 (owner, 2 December 2026: "mejo magulo pala yung magoopen from project information.. aalisin na lang yun manual open na lang ng file, kapag inopen
pwede na lang iedit lapa yung project info"; supersedes the saved list / double-click open of 23 and 28 November and the Link button of 1 December in the
details window): projects open only from their file (Open saved project / File ▾); Project details edits the open project (rename without a question,
ProjectPackage.Rekey writes it into the open file) and shows the project file path. A project opened from any folder saves back to that same file.
v16.0.2 (owner, 2 December 2026: "ayusin mo nga yung pag save magulo"; chose "Use this plan"; "bagong file pag mag save magpapakita yung project info";
"pwede iedit if may existing"): every workspace and the Workspaces window have the same project commands (src/ProjectFileMenu.cs): Save project Ctrl+S,
Save project as… Ctrl+Shift+S, Open project… Ctrl+O at the top of File ▾; separate workspace files are Export / Import below them, without shortcuts. The
first save and Save project as… show the project details with "Save to" in one window (ProjectSave.AskDetailsAndFile, ProjectInformationForm.FileMode);
Project details only edits the details. The Workspaces window shows the open project, its file and its saved state. Keep new workspaces on ProjectFileMenu.
v16.0.3 (owner: "icons na lang siguro sa workspace"): the Workspaces window project commands are icon buttons with tooltips (WorkspaceIcons), the project line
beside them.
New owner request (2 December 2026, "upload and replace existing"): release v16.0.3 (User and Admin; v15.0.5-v16.0.3: stair supports and their design,
Beam Design (STAAD) sheet, project open / save / details, Workspaces icons) after its Windows CI passes (PR to main for the GitHub release, then
publish_microsoft_store=true with replace_pending_store_submission=true for this release only - the v15.0.4 submissions are replaced; User visibility stays
Public). Later versions again need a new explicit request.
Done 2 December 2026: v16.0.3 merged to main (PR #61, Windows CI green; GitHub release run 46842643305). Store run 46842680557 (first attempt,
replace_pending_store_submission=true): new User (1152921505702571300; visibility Public) and Admin (1152921505702571217; visibility Private) submissions were
created and committed, replacing the v15.0.4 submissions; Partner Center reported "accepted for processing". Certification is not guaranteed. v16.0.4 and later
need a new explicit request.
v16.0.4 (3 December 2026): icon-only buttons (Tag "icon") skip the caption image / size of PremiumControls.StyleButton (owner's screenshot: blank Workspaces
icons); Pile Capacity diameter buttons in their own column; Staircase supports placed once (StairPlanView.Supports: end supports by kind, landings at
LandingBeamAt, own-beam half landing on its long edges, open-well far edges) and drawn in the plan and the 3D (owner: "ayusin yung supports pati location
niya"; "yung correct location ng supports"). Not uploaded.
v16.0.5 (owner: "sa labas ba yung beam ng landing slab o sa loob"): landing beams / walls stand inside, under the landing slab, flush with its edge (plan, 3D
and section alike); flight ends without a landing keep their support beyond the flight, under the floor. Not uploaded.
v16.1.0 (owner, 3 December 2026: "pwede sa user icheck nila yung app na hihingi sila ng access ... unselect ko lang yung apps na diko sila bibigyan"): the User
access window has a checklist of the programs asked for; the request carries them as DTCE-<40 hex>-A<hex> (AccessCodes.WithApps / SplitRequest); the desktop
generator checks them on paste; codes are signed for the plain request. The iPhone app and web generator were not changed (they refuse the "-A" form) - ask
the owner before changing ios/ or mobile/ for it. Not uploaded.
v16.1.1 (owner, 3 December 2026: "oo update mo din iphone at web, tapos upload sa store"): the iPhone app (1.1.3) and the web generator read the "-A" apps
too and switch them on (AccessCrypto.splitRequest / crypto.mjs splitRequest); signed for the plain request.
New owner request (3 December 2026, same message; chose "Replace v16.0.3" and "Upload to TestFlight"): release v16.1.1 (User and Admin) after its Windows CI
passes (PR to main for the GitHub release, then one workflow run on main with publish_microsoft_store=true, replace_pending_store_submission=true and
publish_ios=true - the v16.0.3 Store submissions are replaced; User visibility stays Public; DTCE Access Admin 1.1.3 to TestFlight only, not App Store
review). Later versions again need a new explicit request.
v16.1.2 (owner, 3 December 2026: column section screenshot "overlapping and diameter symbol"; "sure ka bang tama yung 3D diagram"): section notes
in their own band under the drawing; report paper in Bahnschrift draws Ø as ø (ReportPaperScope.Glyphs, drawn text only); the column 3D surface is
checked against RCDC's φMcap of every combination (ColumnInteraction.Agreement): axes swapped when only that fits, a red note when the surface is
more than 15 % off (dots then not checked against it; RCDC's ratios govern). Not uploaded.
v16.1.3 (owner: "yung diameter palitan mo", chose ⌀; supersedes the ø of v16.1.2): report text draws each Ø as the technical diameter sign ⌀, drawn
by ReportPaperScope.Draw in a three no-break-space slot (no font glyph needed); strings and data keep Ø. Report text drawing goes through
ReportPaperScope.Draw. Not uploaded.
v16.1.4 (owner: "di maganda palitan mo"; chose "Font with clear Ø", "yung malapit sa font pero same pa din"; supersedes v16.1.2 / v16.1.3): report
paper draws each Ø as a Segoe UI Ø (narrowed, same baseline) in place of Bahnschrift's (ReportPaperScope.Draw). Not uploaded.
v16.1.5 (owner: "di naman na sila magka align ng text"): the report Ø is a Segoe UI outline fitted to the digit "0" of the report font (same top and
baseline, rounder width). Not uploaded.
v16.1.6 (owner: "same sa luma mas rounded yung diameter pero ialign ang baseline"): the report Ø is the Segoe UI Ø at its own size, on the digits'
baseline; report measuring uses the same slot (ReportPaperScope.Shown). Not uploaded.
Result 3 December 2026: v16.1.1 merged to main (PR #62; GitHub release v16.1.1-build-516). Owner then: "isama mo na yung v16.1.6 sa upload" - Store / TestFlight
run 47010773551 was cancelled while still pending (no job started; nothing uploaded, nothing changed in Partner Center or App Store Connect). The release and
uploads are v16.1.6 (v16.1.1 plus the column section notes, the 3D surface check against RCDC and the report Ø), the same way: PR to main, then one run with
publish_microsoft_store=true, replace_pending_store_submission=true (the v16.0.3 submissions are replaced; this release only) and publish_ios=true (DTCE
Access Admin 1.1.3 to TestFlight only, not App Store review); User visibility stays Public. Later versions again need a new explicit request.
v16.1.7 (owner: beam elevation screenshot "FIX"): the beam elevation draws the added bars of each zone as a second layer over their length (supports
to ~0.3 L, midspan bottom ~0.15 L from the supports), texts clear of the supports, dimension under the texts. Not uploaded (the v16.1.6 upload is
running).
v16.1.8 (owner: "bat kailangan pa naka connect yung ANL sa deflection"): without the .ANL the beam report uses the Table 409.3.1.1 minimum depth from
the report data (L / 18.5 span, one end continuous; L / 8 cantilever; fy factor) - h >= hmin needs no computed deflection; the computed 424.2 check
still needs the .ANL (RCDC gives only factored moments). Not uploaded.
v16.1.9 (owner: "alisin mo na din yung design sheet for deflection tapos sa design ng beam staad isama mo na yan deflection check"): no Beam Deflection
Check entry in Design Sheets; Beam Design (STAAD) has the deflection check (424.2 from the .ANL dead / live cases, else Table 409.3.1.1 minimum depth).
Access choice "Beam Design (with deflection), STAAD and Structural Report" (bit 256 unchanged). Not uploaded.
v16.1.10 (owner, 3 December 2026: "yung sa wind load bakit wala sa mga canopies?"): Case 1 roof loads include canopies outside the building outline
(WindEdgeLoads.CanopyText): roof overhang 207B.4.4 (top external + windward underside 0.8 qh G), rafters w = p x spacing; outside stairs excluded;
closed flat canopies stay FLOOR LOAD overhangs. Not uploaded.
v16.1.11 (owner: "isama ang canopies at overhangs, pati sa calculation dapat meron yun"): canopies / overhangs stay in the wind load cases
(never in DEFINE WIND LOAD); the Wind report has "ROOF OVERHANGS AND CANOPIES (207B.4.4)" calculation lines per Case 1 load case
(WindEdgeLoads.OverhangCalcs, WindDesignForm.AddOverhangPages). Not uploaded.
Result 3 December 2026: v16.1.9 merged to main (PR #64, Windows CI green). Owner then: "isama mo na yung v16.1.11 sa upload" - Store run 47025966118
was cancelled while still pending (no job started; nothing uploaded, nothing changed in Partner Center). The release and Store upload are v16.1.11
(v16.1.9 plus the canopy wind loads and their calculation), the same way (PR to main, then publish_microsoft_store=true with
replace_pending_store_submission=true for this release only - the pending v16.1.6 submissions are replaced; User visibility stays Public; no TestFlight).
v16.1.12 (owner: "connect wind load sa purlin design"): new Purlin sheets take the Wind Load sheet C&C, governing of roof zones 1-3 (WindSource
index 4, default; saved sheets keep theirs); the purlin report shows the wind derivation (PurlinDesignInput.WindBasis). Not uploaded.
Done 3 December 2026: v16.1.6 merged to main (PR #63, Windows CI green; GitHub release v16.1.6). Store / TestFlight run 47016202442 (first attempt,
replace_pending_store_submission=true): new User (1152921505702579557; visibility Public) and Admin (1152921505702579318; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing". Certification is not guaranteed. TestFlight: DTCE Access Admin 1.1.3
build 520.1 uploaded, Apple processing VALID; not submitted for App Store review. v16.1.7 and later need a new explicit request.
New owner request (3 December 2026, "upload mo na din yung v16.1.9 sa store"; chose "Replace v16.1.6"): release v16.1.9 (User and Admin; v16.1.7 beam
elevation added bars, v16.1.8 deflection without the .ANL, v16.1.9 Beam Deflection Check sheet merged into Beam Design) after its Windows CI passes (PR to
main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only - the pending v16.1.6
submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Result 3 December 2026: owner then: "isama mo na yung v16.1.12 sa upload" - the v16.1.11 Store run 47030757084 was cancelled while still pending (no job
started; nothing uploaded, nothing changed in Partner Center). The release and Store upload are v16.1.12 (v16.1.11 plus the purlin wind link), the same way
(PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true for this release only - the pending v16.1.6 submissions are
replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.1.13 (owner: "automatic na sana i-on yung building pressure, alisin mo na yung check box"): Wind building pressures are always on - the BuildingEnabled
input stays hidden and checked (AfterRestore turns older "off" sheets on); new sheets start at ridge azimuth 0; messages ask for the building geometry.
Not uploaded to the Store.
Done 3 December 2026: v16.1.12 merged to main (PR #66, Windows CI green; GitHub release v16.1.12-build-529). Store run 47042698617 (first attempt,
replace_pending_store_submission=true): new User (1152921505702580795; visibility Public) and Admin (1152921505702580608; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing". Certification is not guaranteed.
New owner request (3 December 2026, "isama mo na yung v16.1.13 sa upload", after the v16.1.12 upload had already run): release v16.1.13 (User and Admin;
Wind building pressures always on) the same way (PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true for this release
only - the pending v16.1.12 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 3 December 2026: v16.1.13 merged to main (PR #67; the first Windows CI failed in ModernUiTests - the report of an empty building - fixed, CI green;
GitHub release v16.1.13-build-533). Store run 47051945679 (first attempt, replace_pending_store_submission=true): new User (1152921505702581538; visibility
Public) and Admin (1152921505702581738; visibility Private) submissions were created and committed, replacing the v16.1.12 submissions; Partner Center
reported "accepted for processing". Certification is not guaranteed. v16.1.14 and later need a new explicit request.
v16.1.14 (owner: "instead of building measurement why not yung mismong std file na lang?"): Wind Building inputs take width / length / eave / apex from the
STAAD model of Design Loads > Primary loads (WindEdgeLoads.BuildingFromModel; WindDesignForm.ApplyModelGeometry) and lock them; STAAD +X follows the truss
ridge; typed only without a model. Not uploaded to the Store.
v16.1.15 (owner, 3 December 2026, POW): the workbook sheets are the POW interface again (header buttons kept); printing follows each sheet's
Excel page setup (WbPrintJob: paper, margins, % / fit, print titles, breaks, header / footer codes); the footer signatories are the FRONT PAGE
rows 58-65 drawn at their own ratio (never stretched); BACKUP hidden but still linked to the Bill of Quantities. Goal Seek (More / Goal Seek…,
src/PowGoalSeek.cs). DUPA unit costs / amounts are never typed in a DUPA (PowRateLinks.Locked): typed prices link to the sheet other DUPAs use
for the item (Hauling sheets), else Labor Table124 / PERR S / CMPD PRICE; CMPD rows without a price take the DUPA's typed price; prices CMPD
lacks (and lump-sum amounts) are added to CMPD per DUPA, missing equipment to PERR (src/PowRateLinks.cs). Table124 rates come from the
labor rate computation (Table1). CMPD column O PRICE TYPED (VAT inclusive / exclusive per row) and a group list / search (src/PowCmpdView.cs).
PERR Z = DTCE.UNITS(name): largest units over every DUPA in DETAILED (row found by B = '<sheet>'!E15, A not X) - no PERR column per DUPA.
POW settings (src/PowRateSettings.cs): Export / Import *.powsettings (changed rate / DUPA values + the POW workbook in use with its DUPA
sheets), kept in Documents\DTCE Tool Kit\POW and laid over the template at every open, so rates reach other users without a Store update.
Long DUPAs print to their K.2 total with rows 1-20 repeated (PowRateLinks.FitDupaPrint). Not uploaded to the Store. Plumbing fittings (owner: "iwasto mo"; "1 value na lang"; "kapag pinagsama mo tignan"):
one % of the pipe cost per system, typed in the DUPA QUANTITY (unit %) - PPR 10, uPVC potable 20, PVC sanitary S1000 30 / S600 35, HDPE 10;
1002(24) - PPR gets a 10 % line (PowRateLinks.Fittings / ListFittings); material subtotals that skipped the first line and list rows with
the wrong ROW(N) are fixed at load (FixMaterialBlocks). Never claim an official DPWH fittings %: none exists; these come from CMPD prices.
v16.1.16 (owner, 4 December 2026: "POW Studio pa noon"; "mas okay yung layout ng before kahapon"; "mas compact"; "kapag magprint na or preview
yung itsura ng excel ... Isama din yung margin signature block"; supersedes the v16.1.15 sheets-as-interface window): the POW window is the
POW Studio workflow again (sidebar steps 1-4, src/PowWorkbookStudio.cs), compact; printing / preview stay the Excel page setup with the
signatory block; the v16.1.15 calculations and tools are kept (Goal Seek and POW settings in More). DUPA rows are added with + Material /
+ Labor / + Equipment (or a double-click on an empty block row): a pop-up lists CMPD / Labor / PERR (src/PowPickRate.cs), the name goes
into the first empty row and its unit cost is linked by name (PowRateLinks.Relink / BlockOf / FirstFreeRow); existing rows stay as linked;
no "Pick rate" under each row.
v16.1.17 (owner, 4 December 2026: "Printable din yung PERR LALABAS LAHAT NG CALCULATION NG EQUIPMENT RATE"; "lahat ng pinadagdag kong
features at yung pinacheck kong computations yun padin masunod"): POW Print menu "Print PERR equipment rate computation…" (src/PowPerrReport.cs,
PowWorkbookForm.PerrDocument): basis (CMPD fuel / lubricant, ACEL diesel x 1.12 > 90), formulas, all equipment table, step by step for the equipment
used and the lowbed trailers, FRONT PAGE signatories; values from the PERR formulas. Keep every feature and checked computation the owner asked for.
v16.1.18 (owner: "perr hanggang kay maam marianne lang signatory. tanggalin ang border"): the PERR report signs only Prepared by and Checked and
Submitted by (first two FRONT PAGE signatories), no frame (RichReport.Bare).
New owner request (4 December 2026, "uplaod mo na sa store"): release v16.1.18 (User and Admin; v16.1.14-v16.1.18: Wind building from the STAAD model, POW
Excel page-setup printing, DUPA rate links, POW Studio layout, PERR equipment rate report) after its Windows CI passes (PR to main for the GitHub release,
then publish_microsoft_store=true with replace_pending_store_submission=true - the pending v16.1.13 submissions are replaced; User visibility stays Public;
no TestFlight). Standing rule (owner, 4 December 2026, "kapag sinabi kong upload push ireplace mo na agad"): when the owner asks for a Store upload / push,
replace the pending submissions right away (replace_pending_store_submission=true) without asking. Each upload still needs the owner's explicit request.
Done 4 December 2026: v16.1.18 merged to main (PR #68; the first Windows CIs failed in the new WindModelBuildingTests (access, STA thread) and in
WindCasesTabTests (an opened Wind sheet recalculated from the model geometry adds the four Case 1 -GCpi twins) - tests fixed; GitHub release
v16.1.18-build-541). Store run 47277132514 (first attempt, replace_pending_store_submission=true): new User (1152921505702592143; visibility Public) and
Admin (1152921505702592306; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing" (PreProcessing).
Certification is not guaranteed. v16.1.19 and later need a new explicit request.
Checked 4 December 2026 (read-only store_status, run 47286059268): v16.1.18 is Published for User (1152921505702592143) and Admin
(1152921505702592306); nothing pending; the public catalog lists DTCE.DTCEToolKit_16.1.18.0 / DTCE.DTCEToolKit-Admin_16.1.18.0.
v16.1.19 (owner, 4 December 2026: "bakit parang excel pa ito tignan"; POW-Studio.html "ganitong UI ... yung printed file na ang magiging kamukha ng
excel"; "gawin compact lang"; "UI ng POW STUDIO"; "yung goal seek pwedeng pumunta sa ibang tabs"; "1 line sa project name"): POW Studio step 2 is forms and
tables (src/PowStudioRates.cs, src/PowSheetForm.cs reads each hauling sheet from its labels), not sheet renders; only print / preview look like Excel.
Step 4 starts with a Review summary (src/PowStudioReview.cs); Goal Seek is modeless; step 1 has one Project name box (split over L8-L11). Not uploaded.
v16.1.20 (owner, 4 December 2026: purlin review "pakicheck lahat, parang OA yung nacocompute"; chose "Fix the unsafe ones", "Lr on horizontal
projection", "Lr from Table 205-3"): Purlin wind pressure always toward the roof and suction always uplift (|value|, any typed sign); wind
deflection 0.42 x C&C against the S or W limit; deflection with the effective Ie at the service stress; Lr on the horizontal projection (normal
Lr s cos^2, tangential Lr s cos sin), Lr from Table 205-3 by default (LiveSource; older sheets keep typed); flexure = governing case, weak-axis
deflection between the sag rods. POW Indirect Cost (owner: "yung indirect cost percentages paki check din"): OCM / profit read the B4:D7 bracket
table (PowRateLinks.IndirectBrackets); EAO = allotted amount x Program rate (C16 unused, not an input); BEFF rate blank - asked the owner. Not uploaded.
v16.1.21 (owner, 4 December 2026: "bat kapag naguncheck or excluded di nagzezero qty"): an excluded BOQ row shows its computed quantity cells
(read-only columns) and a typed pay-item Quantity as 0 (ProgramOfWorksForm.ExcludedShown / IsExcludedQuantity); inputs, ID and status stay shown.
(owner: "Iredraw din yung section niya with the loads sa purlin") Purlin Design draws the section to scale at the roof angle with w, wx, wy, wp, ws
(src/PurlinSectionLoads.cs): report Figure 2 and the sheet's "Section and loads" card (PurlinLoadsCanvas). Not uploaded.
v16.1.22 (owner: "lagyan mo ng kPa sa figure"): the purlin section-and-loads figure lists each roof load in kPa x spacing = kN/m (D with self-weight,
Lr x s x cos(theta), wind) and the wind arrows carry their kPa. Not uploaded.
v16.1.23 (owner: "yung w, wx, wy sa centroid mo ilagay"): the purlin section figure draws w, wx and wy to the centroid of the plates, where
the x-x / y-y axes (through the plate centroid) cross; wp / ws stay on the sheeting. Not uploaded.
New owner request (4 December 2026, "upload sa store"): release v16.1.23 (User and Admin; v16.1.19-v16.1.23: POW Studio forms / review / Goal Seek,
purlin review fixes and Lr on the horizontal projection, POW indirect cost brackets, excluded BOQ rows shown as 0, purlin section-and-loads figure)
after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the
standing rule; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 4 December 2026: v16.1.23 merged to main (PR #69; the first Windows CI failed in SteelFeatureTests on the renamed purlin heading "GOVERNING LOAD
CASES" - test fixed, CI green; GitHub release v16.1.23-build-546). Store run 47326378531 (first attempt, replace_pending_store_submission=true): new User
(1152921505702595636; visibility Public) and Admin (1152921505702595462; visibility Private) submissions were created and committed; Partner Center reported
"accepted for processing" (PreProcessing). Certification is not guaranteed. v16.1.24 and later need a new explicit request.
v16.1.24 (owner, 4 December 2026: "0.5% eao PERO NAPAPALITAN PA ITONG MGA YAN"): the BEFF program EAO rate ('Indirect Cost'!C20, blank in the
template) is 0.5 % by default (PowRateLinks.IndirectBrackets, typed, only while blank); all Indirect Cost percentages stay editable. Not uploaded.
v16.2.0 (owner, 5 December 2026: "Alam mo kung ano ang open staad"; "Lahat ng workspace"): "From open STAAD" (src/OpenStaadLink.cs, late-bound
OpenSTAAD COM, no reference needed to build) in every workspace with STAAD input - reads the saved .std, the .ANL beside it and the STAAD selection
(members / nodes) through the existing readers; read only, never writes to the model; notes a missing or older .ANL. Not tested against STAAD.Pro
(needs Windows + STAAD). Not uploaded.
New owner request (5 December 2026, "Uplaod mo na"): release v16.2.0 (User and Admin; v16.1.24 BEFF EAO 0.5 %, v16.2.0 From open STAAD) after its Windows
CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the
pending v16.1.23 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Result 5 December 2026: v16.2.0 merged to main (PR #70, Windows CI green; GitHub release run 47461722434 OK). Store run 47461731752 (replace_pending=true;
nothing was pending - v16.1.23 Published): new User 1152921505702601951 and Admin 1152921505702602324 submissions were created, the package uploaded and
committed, but both ended CommitFailed. The read-only store_status run 47464262533 shows "InvalidState: Submission has active validation errors which cannot be
exposed via API" - the reason is only in Partner Center. v16.1.23 stays the published version. The owner must open those submissions in Partner Center to see
the error; then fix and re-run the failed upload jobs (the CommitFailed drafts are editable) or delete them. Nothing else was changed in Partner Center.
v16.3.0 (owner, 5 December 2026: "Bat di pa kasama yung load combo cases member offset floor dia wind define ubc define"; "Gawin mo yung dalawa"):
(1) "From open STAAD" also reads the results STAAD.Pro holds (src/OpenStaadResults.cs: member end forces, support reactions, joint displacements through
OpenSTAAD Output) for blocks the .ANL lacks, or all when the .ANL is missing / stale, written as .ANL blocks for the existing readers; no selection =
primary cases only. (2) "Write to STAAD" (src/OpenStaadWrite.cs) in Load Combinations, Beam Offsets, Floor Diaphragm, Wind (DEFINE WIND LOAD) and
Earthquake (DEFINE UBC LOAD): save in STAAD, replace the block in the .std (marked begin / end comments), preview, backup <model>.dtce-backup-*.std, reopen
in STAAD. Never write loads over the model's own loads where the app has only a placeholder. OpenSTAAD COM not tested here. Not uploaded.
New owner request (5 December 2026, "isama mo na yung v16.3.0 sa upload"): release v16.3.0 (User and Admin; v16.2.0 plus the OpenSTAAD results and Write to
STAAD) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the
standing rule - the v16.2.0 CommitFailed drafts are editable and are updated with v16.3.0; User visibility stays Public; no TestFlight). Later versions again
need a new explicit request.
Done 5 December 2026: v16.3.0 merged to main (PR #71, Windows CI green). Store run 47468102549 (first attempt, replace_pending_store_submission=true; it
also made the GitHub release, the push run 47468103113 was cancelled by it): the v16.2.0 CommitFailed drafts no longer accepted updates and were deleted;
new User (1152921505702602642; visibility Public) and Admin (1152921505702602662; visibility Private) submissions were created and committed; Partner
Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.3.1 and later need a new explicit request.
v16.3.1 (owner's Beam Design screenshot without the STAAD buttons: "asan diyan?"; "may bug din sa foundations"): TabPages.Insert is ignored on Windows
before the tab control has its handle, so the Beam Design "STAAD beams", Pile Cap "STAAD support" / "Piles", Pile Capacity "Borehole layers" and POW Studio
Review tabs never showed. TabOrder.Insert (src/NavigationTabs.cs) rebuilds the order with Add only - never call TabPages.Insert directly. Not uploaded.
v16.3.2 (owner: "magulo ang buttons, saka pwede palapitin yung +/- x side/ z side"; "hirap abutin sa taas after magselect"): Beam Offsets top bar in two
labelled rows (Model / Settings); the eccentric side is one tight [+X][-X][+Z][-Z][None] group on the Plan layout bar and the Beams tab, and a right-click
menu on the plan (click without drag; right-drag still pans) and on the Beams rows (BeamOffsetForm.SideGroup / SideMenu). Not uploaded.
v16.3.3 (owner, 5 December 2026: stair wall footing "Riser flush sa wall face"; "bat ganyan itsura ng thickened slab"; "option first step nakapatong sa
beam"): the ground stem wall stands wholly under the flight, flush with the first riser; the thickened-slab subgrade follows its underside; Staircase input
"FirstStep" (bottom end Beam / Floor slab): the first riser over the outer face of the support (StairInput.FirstStepOn, StaircaseViews on0, StairPlanView.Supports).
Not uploaded.
v16.3.4 (owner, 5 December 2026: "mali pa din yung thickened slab"; "chair bar at nosing sa pinakataas na step sa landing"; "ilagay yung reckoning ng L/4";
"yung stem wall 200mm thk talaga?"): stair on fill - the thickened band under the first steps, flush with the first riser, straight sides, slab on grade on
gravel outside, fill under the steps (DPWH / DepEd plan site blocked here; common detail used); a step bar and nosing bar at the top step; L/4 of the top bars
dimensioned from each support (L support to support); stem wall minimum thickness check 190 mm (411.3.1.1). Not uploaded.
v16.3.5 (owner, 6 December 2026: "hindi ba inclined yung reckoning ng L/4?"; "isama mo i-calculate yung stem wall reinforcement niya, yung wall
footing, dimensions and reinforcement"; DPWH-DepEd plans S-4 / S-11 given as reference, not committed): top bar L/4 is measured along the slab
(L = landings + going / cos theta between the supports), dimensioned parallel to the nosings; the thickened slab is the DPWH key (flat bottom B,
1:1 sides, bars bent to the key, 100 mm gravel fill); the stem wall / wall footing section dimensions B, hf, t, hw and D below grade. Not uploaded.
v16.3.6 (owner, 6 December 2026: "tama ba yung L/4 sa taas? tama ba yung reinforcement anchoring mo"; "automatic mo silang ibibigay based sa
calculation"; "isama mo na yung stair on fill. ayusin mo din ang detailing. dapat may export to autocad, matic na ilalagay na niya agad sa autocad
na bukas na drawing"): top bar L/4 from each support face over the clear span along the slab (StairMember.Face0 / Face1, the view the same);
thickened slab key deep enough for the top bar hook (ldh + 75 + 3 db); stem wall t and bar Ø designed when 0 (default); bottom end "Ground - stair
on fill" (DPWH S-4 detail 3, kind 'L': slab on gravel fill, one middle layer of S&T bars, first riser turned down 300 below N.G.L.); "Section to
AutoCAD" inserts the section as a block in the open AutoCAD drawing (COM; AutoCAD LT has none) and "Save section as DXF…" (R12, mm) through
src/CadExport.cs (CadG records the drawing calls - draw new exportable figures through CadG). COM insertion not tested here. Not uploaded.
v16.3.7 (owner, 6 December 2026: "Yung L/4 ko sa landing di maayos"): the stair section L/4 dimension bends where the design bends the slab (first
riser / landing edge), level over the landings; the B label sits above it. L and L/4 unchanged. Not uploaded.
v16.3.8 (owner, 6 December 2026: "bat hindi kasama yung C&C calculations sa report"): C&C for h > 18.3 m uses NSCP 207E Part 3 (Figure
207E.6-1, WindComponentsCladding.Part3: walls zones 4 / 5, flat roof zones 1-3; roofs > 10 deg keep Part 1 GCp with qh); the Wind report
always has the C&C pages with the calculation lines per element and zone, or states why C&C was not computed (never left out silently).
Part 3 values from ASCE 7-10 Fig. 30.6-1 - not yet compared with the printed NSCP page. Not uploaded.
v16.3.9 (owner, 6 December 2026: "walang option na continuous yung design ng purlin? ... design ng support niya yung angle cleat at machine bolt";
"automatic design ... pero pwede paimodify ibigay realtime yung error"): Purlin Design supports Continuous 2 / 3 / 4+ equal spans (src/PurlinContinuous.cs:
ContinuousBeam three-moment, roof live span patterns, LTB of the free flange at supports AISI C3.1.2.1, R continuous C 0.60 / Z 0.70; input
SagRodsBraceFreeFlange off by default), shear / bending with shear at supports, and the support connection (src/PurlinCleat.cs: angle cleat welded to the
rafter, A307 machine bolts; automatic, each choice may be fixed and the failing checks show at once). Purlin Fu default 360 MPa. Never drop the live
patterns or the free-flange checks to make a purlin pass.
New owner request (6 December 2026, "upload sa microsoft store pagkatapos"): release v16.3.9 (User and Admin; v16.3.8 C&C Part 3 and C&C calculation lines in
the Wind report, v16.3.9 continuous purlins and the cleat / machine bolt design) after its Windows CI passes (PR to main for the GitHub release, then
publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight). Later versions
again need a new explicit request.
Done 6 December 2026: v16.3.9 merged to main (PR #72, Windows CI green; GitHub release v16.3.9-build-556). Store run 47634963854 (first attempt,
replace_pending_store_submission=true): new User (1152921505702613637; visibility Public) and Admin (1152921505702613232; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.3.10 and later need a
new explicit request.
v16.3.10 (owner, 6 December 2026: "If tuloy tuloy dapat chineck mo yung splicing ng purlins at location niya"; "Sure yung angle cleat mo equal angle
talaga?"; "Ok edi bolt, as standard. Pero lagay mo pa din option?"; "Yung top chord pwedeng rafter or truss"; "Pwedeng double angle bar din ang top chord"):
continuous purlins are lapped over every interior support (PurlinLaps in src/PurlinContinuous.cs: lap a each side, automatic 7.5-15 % L; hogging = max(M / 2
inside the lap, M beyond the lap end); lap-end bolts P = M / 2a; pieces L + a / L + 2a against the stock length, 6 m default - never assume full continuity
without the laps). The cleat is pinned either way: A307 machine bolts (standard default) or fillet welds; unequal angles allowed; seat = rafter, truss top
chord or double angle top chord (PurlinDesignInput.Connection / SupportMember / ChordAngle / ChordGap). Not uploaded.
v16.3.11 (owner, 6 December 2026: "Pero yung splice details isama din sa design. Pero yung tama and standard na way"): splices by section -
Z purlins lapped (nested), C purlins sleeved (butted at the support, sleeve of the same C back to back; PurlinDesignInput.Sleeved). Lapped /
sleeved support moments with EI doubled over the overlap (ContinuousBeam.SupportMoments lap / inner); one section checked at the lap end / outer
sleeve bolts (AISI C3.3.1) and the sleeve alone at the butt; end distance / tear-out E3.1; pieces include e; Figure 7 splice detail drawn to
scale (PurlinLaps.DrawDetail). Never treat a C purlin as nested. Not uploaded.
v16.3.12 (owner, 6 December 2026: "Splice ng simple beam at continuous"; "Ok bolted splice for simple span at continuous"): simple spans have
bolted butt joints at the supports (PurlinLaps.Simple: 10 mm gap, each end its own cleat bolt line, no moment passed, pieces one span, span longer
than the stock = REVIEW); continuous splices stay Z lapped / C sleeved, bolted. Purlin-to-purlin welding is not offered (owner chose bolted);
welding stays an option only for purlin to cleat. Not uploaded.
v16.3.13 (owner: "pwede din magka cantilever yung purlins, kasama sa continuous"; "At simple span"): Purlin overhang past the end supports (Overhang,
OverhangAt Both / One end; PurlinDesignInput.Cl / Cr / BeamModel) for simple and continuous purlins - end moments -w c^2 / 2, overhang LTB Cb = 1,
tip deflection vs 2c / ratio, end pieces include the overhang. Not uploaded.
v16.3.14 (owner, 6 December 2026: "section na may maraming support ... ikaw na bahala, gawan mo ng splicing plan"; "ang reco isang size at spacing
lang ng purlin"): Purlin support "Continuous - purlin line (spans typed)" (SpanList "6, 6, 5.5" / "3@6"; src/PurlinLine.cs BeamLine, unequal
spans, lapped flexibility exact); splicing plan PurlinLaps.Plan - splices only at supports, fewest within the stock, plus supports whose hogging
needs the lap (Splices: Automatic / At every interior support); report 06B splicing plan with reasons. One size and one spacing for the whole
line: PurlinDesigner.Recommend (lightest catalogue size of the same shape passing at the typed spacing, else the largest spacing that passes;
cleat / splices automatic), button in the sheet, off the window thread. Not uploaded.
v16.3.15 (owner, 6 December 2026: "steel plate na lang"; "hindi sa support ang splicing"; "parang sa beam splicing zone"): Purlin "Splice type
(continuous)": standard laps / sleeves at the supports (default) or splice plates in the span (src/PurlinPlateSplice.cs): splice at the point of
least envelope |M| within 0.1-0.35 L of a support, fewest splices within the stock, plate + A307 bolt group designed for the envelope M / V / My
there (never assumed zero moment); report 06B and Figures 6 / 7. Not uploaded.
v16.3.16 (owner, 7 December 2026: "bat di ba enough yung rcdc file para macheck ang deflection"): the Structural Report Beams (RCDC) status line
says the RCDC files alone give the Table 409.3.1.1 minimum depth check and the .ANL is optional (only for the computed 424.2 check). Not uploaded.
v16.3.17 (owner, 7 December 2026: "lahat ng sustained load duration icheck or isama"; "automatic na din yung sustained live load"): the beam deflection check
(Structural Report Beams, Beam Design) checks and reports every 424.2.4.1 duration (xi 1.0 / 1.2 / 1.4 / 2.0, 5 years governs; no duration picker); the
sustained live part is automatic by live case title - storage 100 %, roof live 0 %, other floor live 25 % (app assumption, NSCP gives no value; stated in the
report), moment-weighted; a typed % may replace it. Dead / live cases stay automatic from the STAAD titles. Not uploaded.
New owner request (7 December 2026, "upload sa store"): release v16.3.17 (User and Admin; v16.3.10-v16.3.17: purlin laps / sleeves / simple splices / overhangs, purlin line
with splicing plan and one-size recommendation, splice plates in the span, Beams (RCDC) status line, deflection for every sustained duration with automatic
sustained live) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per
the standing rule; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.3.18 (owner, 7 December 2026: "pano yun multiple load cases ang liveload ko?"; "kung ano ang tama yun ang gawin"): the beam deflection takes together only
the live cases that increase that beam's deflection (own Mm - 0.1 (M1 + M2), or the cantilever support moment, positive); relieving cases (patterns on other spans)
are left out and named in the report.
Owner (7 December 2026, chose "Isama v16.3.18"): the Store release is v16.3.18 (v16.3.17 plus the adverse live cases in the deflection), the same way (PR #73,
replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.3.19 (owner's Deflection screenshot: every beam "end forces missing for some dead / live cases"): the note names the missing load cases and the
STAAD lines to add (LOAD LIST <cases> / PRINT MEMBER FORCES; BeamDeflectionRc.MissingNote); beams without the computed check get the Table 409.3.1.1 minimum
depth row with the reason on the Deflection tab (StructuralReportForm.MinDepthRow). Not uploaded.
Done 7 December 2026: v16.3.18 merged to main (PR #73; the first Windows CI failed in PurlinContinuousTests on a Linux-only figure path - test fixed, CI
green; GitHub release v16.3.18-build-561). Store run 47746384146 (first attempt, replace_pending_store_submission=true): new User (1152921505702619770;
visibility Public) and Admin (1152921505702619912; visibility Private) submissions were created and committed; Partner Center reported "accepted for
processing" (PreProcessing). Certification is not guaranteed. v16.3.19 and later need a new explicit request.
v16.3.20 (owner, 7 December 2026: "masyadong wordy"; "ilagay ang definitions"; "purlin overhang pwedeng wala"; splicing plan "hindi ko gets ito"):
beam deflection text cut to short formula lines with definitions; RCDC code reference tables get a Definition column (src/CodeTerms.cs);
"no STAAD end forces" names the missing cases / members; purlin OverhangAt None (default) / Both ends / One end; splicing plan with legend,
dimension line and plain notes. Keep report text short. Not uploaded.
v16.3.21 (owner, 7 December 2026: "ituloy mo lahat"; "huwag mo ibase sa ps structural, compute mo lapa based sa code hindi based sa excel"; "yung cleat leg
yung lowest kg ang gagamitin"; "kala ko ba ang splicing wala na sa support"): Purlin Design computes B4 lip, C3.1.4 distortional buckling, C3.4 web
crippling (not applicable to a web-bolted / welded cleat) and the sag rod size, connection and web pull-over (src/PurlinChecks.cs); the report has
CODE BASIS instead of the spreadsheet source - never base the purlin design on the owner's spreadsheet. Cleat = lightest angle x length that passes.
New purlin sheets default to splice plates in the span. Not uploaded.

v16.3.22 (owner, 7 December 2026: "hindi ba alternate yung connection ng sagrod, hindi sa iisang butas lang"; "yung splicing sa support pa din hindi
sa splicing zone kagaya ng beam"): sag rods are separate pieces from purlin to purlin, each in its own hole, holes staggered along the purlin
(PurlinSagRod.Stagger), washer + nut both sides at every rod end; web pull-over checked with the ridge piece T = n F (washer sized for it).
New purlin sheets default to laps / sleeves at the supports again (supersedes the v16.3.21 in-span default; plates in the span stay a choice).
Not uploaded.
v16.3.23 (owner: "piece from above piece from below?"; "hindi ba sa gitna nilalagay yung sagrod?"): the sag rod figure marks the purlin midspan
(L/2) / third point (L/3) with the staggered holes either side, labels "rod to the lower purlin (eave side)" / "rod to the upper purlin (ridge
side)". Not uploaded.
v16.3.24 (owner's screenshot of the Structural Report card): the Workspaces card texts are short enough for the card and name what is there -
Structural Report "Column, beam, slab and foundation reports from RCDC, with drawings and checks."; Design Sheets lists beams, no separate deflection.
Not uploaded.
v16.3.25 (owner, 7 December 2026: "Huwag mo gawin default" the lapping at the support, "para maiwasan yung back to back"; supersedes the
v16.3.22 default): new purlin sheets default to splice plates in the span; laps / sleeves at the supports stay a choice; sheets saved without
SpliceType keep the laps. Not uploaded.
v16.3.26: v16.3.25 merged with main's v16.3.19 (PR #74, another session: report page flow, the whole RCDC beam calculation tables and notation,
girder deflection from the end moment at the midspan joint). Notes in docs/TEST-BUILD-v16.3.26.txt.
New owner request (7 December 2026, "upload sa store"): release v16.3.26 (User and Admin; v16.3.19-v16.3.26 of this branch plus main's v16.3.19)
after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the
standing rule; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
CI (owner, 7 December 2026, "bakit pati yung iphone job e wala naman bago"): the native-ios (macOS) job runs only when ios/, mobile/, the
access-code crypto (src/AccessCodes.cs, ProgramAccess.cs, MobileKeyExport.cs, AccessPublicKey.xml) or its interop tests changed, or on a
publish_ios / submit_ios_review run (build output ios_changed). The Windows build job timeout is 35 min (the suite passed 20 min).
Done 7 December 2026: v16.3.26 merged to main (PR #75, Windows CI green, native-ios skipped; GitHub release v16.3.26-build-570). Store run
47870850838 (first attempt, replace_pending_store_submission=true): new User (1152921505702628070; visibility Public) and Admin (1152921505702628019;
visibility Private) submissions were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not
guaranteed. v16.3.27 and later need a new explicit request.
v16.3.27 (owner, 8 December 2026, /ux-audit "Ayusin"): window text uses one type scale - Small 8, Body 9, Heading 13.5, Title 20 pt
(src/UiScale.cs via PowTheme.Apply; report paper, drawings and monospace excluded) - and spacing steps 1, 2, 4, 6, 8, 12, 16, 24, 32, 48 px;
the Workspaces icons carry their names. Use UiScale sizes for new window fonts. The tab rows that swap when a tab is chosen stay (owner: "Ok lang
ito"). The earlier colours are kept (owner: "pati yung color parang di na maganda"). Command buttons are one size, 36 px high, icon / caption / arrow
centred as one group, never cut (PremiumControls.CaptionWidth). App font Bahnschrift (owner chose it; Segoe UI where missing): create window fonts
with UiScale.Regular / Semibold, never a fixed family. Dropdowns in button bars are as tall as the buttons, all on one centre line (owner: "Check
boxes, drop down, texts, buttons di maganda ang alignment"). Not uploaded.
v16.3.28 (owner, 8 December 2026: "Ang pangit ng design ng checkbox, dropdown, arrows text"; "huwag mo na palitan yun UI" - no theme system,
colours and layout stay; theme previews were screenshots only): check boxes / radio buttons, dropdown and spinner arrows and field borders are drawn by
src/ControlChrome.cs (rounded accent box with a white tick, thin chevrons, 1 px palette borders, accent on focus) through PowTheme.Apply; design sheet
check box rows 36 px on the row centre line. Not uploaded.
v16.3.29 (owner: "Ang pangit ba din. Iredesign mo"; chose "C Soft rounded" from three mock-ups): fields 6 px rounded with the soft palette Field fill, no border
until focused (accent outline), dropdowns painted whole with a thin chevron, secondary buttons 8 px rounded soft fill without a border, check boxes 18 px
(src/ControlChrome.cs, DropdownChrome.DrawField, PremiumControls). Keep this style for new controls. Not uploaded.
v16.3.30 (owner, 8 December 2026, spacing video "One scale / Group with space / Three values"; "Sundan din itong spacing sa reports"; "Yes gawin mo sa
app"; "ok na siguro ang 6/12/24 sa report"): windows use three gaps, 8 tight (inside a group) / 16 default / 32 section (between groups), 1-4 only for borders
(UiScale.Tight / Default / Section; design sheet group titles 32 above and 8 to their fields; toolbars 8 between controls, 4 label to box); reports use
6 / 12 / 24 pt (RichReport.Tight / Default / Section: 6 after blocks, 12 above part / level titles, 24 above section headings and groups; dropped at a page
top). Keep new layouts on these values. Not uploaded.
v16.3.31 (owner, 8 December 2026: "isang row na lang sa pinakataas ... save buong workspace yung sheet lang yung print lang is lahat or ito lang";
"Ayusin mo lahat ng tabs sheets workspaces"; supersedes the File ▾ menu of v14.1.20 / v16.0.2 and the per-tab command rows): every workspace has one
command row at the top of its window (TopTabLayout.Register / WorkspaceWindow.ShowCommands) with the same Save ▾ and Print ▾ (src/ScopeBar.cs): Save ▾ =
the whole project (Ctrl+S / Ctrl+Shift+S / Ctrl+O) and this part only as a separate file / open one; Print ▾ = this part, all of it, and some pages
through the Print dialog page range. STAAD (*.staad.xml, project.staad.xml) and Structural Report (*.structural.xml, project.structural.xml - RCDC files
by path, never copied) have their own files and are parts of the project file. Build new workspace commands with ScopeBar.Save / Print. Not uploaded.
New owner request (8 December 2026, "Paki upload after"): release v16.3.31 (User and Admin; v16.3.27-v16.3.31: type scale and Bahnschrift, control chrome,
soft rounded fields, spacing scale, one Save / Print row with separate files) after its Windows CI passes (PR to main for the GitHub release, then
publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight). Later
versions again need a new explicit request.
Done 8 December 2026: v16.3.31 merged to main (PR #76, Windows CI green; GitHub release v16.3.31-build-573). Store run 47974760858 (first attempt,
replace_pending_store_submission=true): new User (1152921505702632759; visibility Public) and Admin (1152921505702633131; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.3.32 and later need a
new explicit request.
v16.3.32 (owner, 8 December 2026: Admin Password screenshot "O..." / "C...", "lahat ng buttons may ....", "yung corners ng text box"; "mahirap basahin
... high quality yung text"): command button captions are measured in full (no EndEllipsis with an empty size); the rounded text box border repaints
its frame when attached / resized; src/app.manifest turns on gdiScaling so GDI text is sharp on 125 % / 150 % displays (the app stays DPI unaware -
do not switch to DPI aware without reworking the fixed pixel layouts). Not uploaded.
v16.3.33 (owner, 8 December 2026: "save ang nakalagay sa button pero may open na kasama"; chose two buttons; supersedes the open items in Save ▾ of
v16.3.31): every workspace row is Save ▾ (project, save as, this part as a separate file), Open ▾ (open project, open a separate file of this part) and
Print ▾; ScopeBar.Save puts the Open ▾ button right after Save ▾. Not uploaded.
v16.3.34 (owner's column report screenshots): the stability index Q figure is split into parts of 24 storeys (never past the page footer), scale
capped at 0.15 with an arrow for larger Q; the interaction ratio by level figure grows with the levels (13 pt each, 30 per column, then columns).
Not uploaded.
v16.3.35 (owner's video: two "Fit page" boxes while scrolling): the report zoom box is its own small window over the view (CalculationReportView.ZoomChip),
never painted in the scrolled view. ("design criteria isama yung definition explanation?") column / slab code references have a Definition column (CodeTerms)
and the stability index terms are defined; ("mas mauna yung design criteria kesa sa summary of results") the column report puts the design criteria before
the summary. Report figures with one row / label per item grow, split, thin their labels or scale down to the page (slab overview, soft storey, vertical
geometry, storey forces, BBS legend, pile figures, deflection nodes, wind case figures). Not uploaded.
v16.4.0 (owner, 8 December 2026: "sa lahat ng scale gawin UHD"; "hindi basta readable yung text sa kahit anong screen monitor scale"; supersedes the
"stays DPI unaware" note of v16.3.32): the process is system DPI aware (src/DisplayScale.cs, DisplayScale.Init first in Main) and pixel layouts are
scaled once per control on the idle pass (DisplayScale.Window / Flush from ModernUi.Install); Workspace settings "Display scaling" Sharp (default) /
Compatible (stretched, attribute compatibleScaling). New pixel constants drawn inside custom controls should use DisplayScale.Px. Not verified on
Windows at 125 % / 150 % yet. ("ihiwalay mo yung deflection check ibang Chapter") the beam report puts the deflection check in its own chapter 4 after the
design calculations, with the calculation sheet of each beam there. Not uploaded.
New owner request (8 December 2026, "push at upload sa store"): release v16.4.0 (User and Admin; v16.3.32-v16.4.0: button captions, text box corners, separate
Open ▾, column report charts, zoom box overlay, criteria definitions / order, report figure fixes, sharp display scaling, beam deflection chapter) after its
Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule; User
visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.4.1 (owner: "allow mag delete ng inuplaod na file sa structural report"): Structural Report files tabs have "Remove selected files" (StructuralReportForm.RemoveFiles:
files on disk kept, the member type read again from the files that stay). (owner's check box screenshot) ControlChrome.Check makes check boxes / radio buttons
FlatStyle.Flat (the themed hover animation drew the native glyph outside Paint) and at least Box + 4 px tall.
Owner (8 December 2026, chose "Isama sa upload"): the release and Store upload are v16.4.1 (v16.4.0 plus the file removal and the check box fix), the same way
(PR #77, replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight). Later versions again need a new request.
v16.4.2 (owner: "'Every RCDC calculation step' alisin mo na ito fll calc lagi"; "lahat ba kailangan ilagay ng computation sa deflection?"): the Structural
Report steps check boxes are gone (full calculation always); the beam deflection chapter checks the Table 409.3.1.1 minimum depth of every beam first and
computes 424.2 (table and calculation sheet) only for beams with h < hmin (BeamDeflectionRc.Exempt). The release and Store upload are v16.4.2 (v16.4.1 plus
these), the same way (PR #77, replace_pending_store_submission=true; User visibility stays Public; no TestFlight).
Done 8 December 2026: v16.4.2 merged to main (PR #77; the first Windows CI failed in SlabReportTests on the removed steps option - test fixed, CI green;
GitHub release v16.4.2-build-579). Store run 47992987508 (first attempt, replace_pending_store_submission=true): new User (1152921505702633662; visibility
Public) and Admin (1152921505702633727; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing"
(PreProcessing). Certification is not guaranteed. v16.4.3 and later need a new explicit request.
v16.4.3 (owner, 8 December 2026, Purlin screenshot: "di pa din maayos yung text box"; "ayusin yung arrow ng drop downs"; "dapat sa background
kapag bagong open niloload na niya lahat"): text boxes have no native border (WS_BORDER / WS_EX_CLIENTEDGE removed and kept off; ControlChrome
BorderWindow insets the client with its own frame and paints it); grid cell editors and spinner text parts are not themed as fields; dropdown /
spinner / menu chevrons larger and darker; src/Preload.cs compiles the app's methods on a background thread at start (off under CI). Not uploaded.
New owner request (8 December 2026, "push at upload sa store"): release v16.4.3 (User and Admin; text boxes without the native border, dropdown
chevrons, background preload) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with
replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight). Later versions again need a new request.
Done 8 December 2026: v16.4.3 merged to main (PR #78, Windows CI green; GitHub release v16.4.3-build-583). Store run 48026757062 (first attempt,
replace_pending_store_submission=true): new User (1152921505702636765; visibility Public) and Admin (1152921505702636438; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.4.4 and later need a
new explicit request.
v16.4.4 (owner, 8 December 2026: "mas okay if may border yung dropdown at yung isa"): dropdowns, text boxes and spinners always have a thin rounded
border (line / muted blend), accent while focused (ControlChrome.FieldBorder, DropdownChrome.DrawField); supersedes "no visible border until focused"
of v16.3.29. Not uploaded.
v16.4.5 (owner, 9 December 2026, Admin Password screenshot: "bat ganon yung textbpx"): the Windows 3D edge no longer shows inside the rounded
text box border - the client rect is the window rect less the DTCE frame only, and the frame is painted over everything outside the real client
rect, also after paint / focus / mouse leave (ControlChrome.BorderWindow). Not uploaded.
New owner request (9 December 2026, "upload to microsoft store"): release v16.4.5 (User and Admin; v16.4.4 always-visible field borders, v16.4.5 no native
edge inside the rounded text box border) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with
replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 9 December 2026: v16.4.5 merged to main (PR #79, Windows CI green; GitHub release v16.4.5-build-586). Store run 48215740730 (first attempt,
replace_pending_store_submission=true): new User (1152921505702647382; visibility Public) and Admin (1152921505702647383; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.4.6 and later need a
new explicit request.
v16.4.6 (owner's Formatters screenshot, 9 December 2026: an inner rectangle still inside the rounded text box border; owner: "mas okay yung outer na
rounded"): text boxes taken over by ControlChrome have no Windows border style at all (BorderStyle.None once, AutoSize off, height kept;
ControlChrome.Drawn), the DTCE frame and rounded outline are drawn for them; PowTheme never puts FixedSingle back. Not verified on Windows. Not uploaded.
New owner request (9 December 2026, "upload to microsoft store"): release v16.4.6 (User and Admin; text boxes with no Windows border inside the rounded
frame) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the
standing rule - the pending v16.4.5 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 9 December 2026: v16.4.6 merged to main (PR #80, Windows CI green; GitHub release v16.4.6-build-588). Store run 48269280539 (first attempt,
replace_pending_store_submission=true): new User (1152921505702651300; visibility Public) and Admin (1152921505702651381; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.4.7 and later need a
new explicit request.
v16.4.7 (owner, 9 December 2026, v16.4.6 screenshots: "dapat may border yung buttons"; "ang blur tignan"; "spacing"; supersedes the borderless
secondary buttons of v16.3.29): secondary buttons have a thin border (Blend(Line, Muted), accent focused); dropdown text is drawn once - Tall
DrawItem leaves the edit area to the field painter, combos are FlatStyle.Flat (no themed fade text over ours); Purlin input rows hold 30 px fields;
toolbar groups are apart by space, never a "│" label. Not uploaded.
New owner request (9 December 2026, "upload to microsoft store"): release v16.4.7 (User and Admin; bordered secondary buttons, dropdown text drawn
once, even Purlin field spacing) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with
replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight). Later versions again need a new request.
Done 9 December 2026: v16.4.7 merged to main (PR #81, Windows CI green; GitHub release v16.4.7-build-592). Store run 48334318181 (first attempt,
replace_pending_store_submission=true): new User (1152921505702655839; visibility Public) and Admin (1152921505702655696; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.4.8 and later need a
new explicit request.
v16.4.8 (owner, 10 December 2026, RCDC footing summary / calculation / pressure check files: "for structural report for foundation report";
"with diagrams 3d, base preassures etc."): Foundations (RCDC) plan / section with dimension lines and a bar legend; per footing a 3D view
with the base pressure block of the governing combination and the pressure along L / B (FootingReport.Draw3D / Corners: RCDC qmax / qmin
shared by Mx / Zx and My / Zy, no tension). STAAD Foundation Advanced files will follow from the owner. Not uploaded.
v16.4.9 (owner, 10 December 2026: "isama mo din yung governing loads"; "pagandahin mo yung report, lagyan mo ng diagrams, drawings"; "governing loads
sa 3D"): Foundations (RCDC) per footing - governing loads table of every check (FootingReport.GoverningLoads: service / factored, same factored
combination merged) and 3D views (maximum soil pressure, sliding, design) with P, Mx / My moment vectors and Vx / Vy at the column top. Not uploaded.
v16.4.10 (owner, 10 December 2026: "walang symbol ang moment?"; "yung drawing per check sana huwag pagsamsamahin"): footing governing loads - moments
drawn as curved arrows about their axes; one 3D drawing and one table row per check, never merged; values listed at the top of each view. Not uploaded.
v16.4.11 (owner, 10 December 2026: "ivisualize mo naman yung mga 3d diagrams na may load like sa base shear one way shear etc."): each footing check's
3D view shows its mechanism with RCDC's values (FootingReport.LoadView): soil pressure block, base friction, toe, critical section at the face / at d
with the loaded base and qu, punching perimeter at d/2, bearing area A1. Not uploaded.
New owner request (10 December 2026, "push at upload sa store"): release v16.4.11 (User and Admin; v16.4.8-v16.4.11: Foundations (RCDC) plan / section
dimensions, 3D base pressure, governing loads table, one 3D view per check with moment symbols and the check mechanism) after its Windows CI passes (PR to
main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule; User visibility stays
Public; no TestFlight). Later versions again need a new explicit request.
Done 10 December 2026: v16.4.11 merged to main (PR #82, Windows CI green; GitHub release v16.4.11-build-595). Store run 48674807017 (first attempt,
replace_pending_store_submission=true): new User (1152921505702672489; visibility Public) and Admin (1152921505702672176; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.4.12 and later need a
new explicit request.
Owner (10 December 2026): STAAD Foundation Advanced (SFA) mat foundation report to follow the RCDC foundation report; the SFA PDF is about 1 GB (117,768
pages, mostly detailed node reactions / displacements); the owner will export it to Excel (SFA exports PDF / Word / Excel only). Owner's SFA files are
project data: never commit them.
v16.4.12 (owner, 11 December 2026, SFA mat foundation): src/MatReport.cs builds the SFA mat foundation report (SfaMat model; plan / section / strips /
punching / utilisation drawings; geotechnical, flexure, punching, load transfer, serviceability, summary, schedule) from the values SFA reported. No
window tab or reader yet - waiting for the owner's SFA Excel export; the tab "Foundations (SFA)" will be v16.5.0. Not uploaded.
v16.5.0 (owner, 11 December 2026: "yung kayang basahin yung pdf igenerate ng app"): Structural Report main tab "Foundations (SFA)" reads the SFA calculation
report PDF itself (src/PdfText.cs read-only PDF text reader; src/SfaPdf.cs skips the node-result pages in strides, reads geometry / soil / loads /
combinations / settlement / design values by the SFA glossary names, keeps the other pages for Appendix B) and builds MatReport. Design pages
(flexure, punching, stability) not yet seen in the owner's parts - check the reader when they come. Not uploaded.
v16.5.1 (owner sent the MF1 design pages 117,676-117,768): src/SfaDesign.cs reads the SFA post analysis checks, Flexure, Punching Shear, Load Transfer
Check, Crack Width and Result Summary pages as SFA prints them (Result Summary governs the post analysis checks and the C references); MatReport adds
overturning / loss of contact; Appendix B leaves out the "Summary Per Load" pages. Values equal SFA's result summary. Not uploaded.
v16.5.2 (owner, 11 December 2026: "create sample report"): the SFA mat report title is "MAT FOUNDATION DESIGN REPORT - <mat>"; design data leave out values SFA
did not report (never "-"); the section uses the mat top as datum without a T.O.C.; plan station labels clear of columns with leaders. Not uploaded.
v16.5.3 (owner, 11 December 2026: "wala kang diagram ng deflection base pressure etc?"): the SFA mat report reads the post analysis SBC /
settlement / loss-of-contact rows of every service combination and the Node Displacements pages whole (src/MatContours.cs): base pressure =
ks x settlement (no contact hatched), settlement contours and a 3D deflected mat of the governing combinations, plus bar / plan figures. Not uploaded.
v16.6.0 (owner, 11 December 2026: "gawa ng schedule formatter for foundation"): Formatters tab "Foundation Formatter" (src/FootingFormatter.cs,
FootingFormatterWindow.cs; Schedule Formatter access): RCDC FOOTING SCHEDULE DXF -> the owner's SCHEDULE OF FOUNDATION template (src/FoundationTemplate.dxf,
slimmed copy without its unused table-style objects), F1, F2 ... merged, RCDC marks / columns at the right, bars as "n - %%C20mm C/C" (n over the other side,
cover 75) or spacing. The owner's RCDC DXF is project data: never commit it. Not uploaded.
New owner request (11 December 2026, "push at upload sa store"): release v16.6.0 (User and Admin; v16.4.12-v16.6.0: SFA mat foundation report from the
PDF with design pages and contour / 3D graphics, Foundation Formatter) after its Windows CI passes (PR to main for the GitHub release, then
publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight). Later
versions again need a new explicit request.
Done 11 December 2026: v16.6.0 merged to main (PR #83; the first Windows CI failed on a missing comma in scripts/Test.ps1 - fixed, CI green; GitHub
release v16.6.0-build-599). Store run 48709773690 (first attempt, replace_pending_store_submission=true): new User (1152921505702673594; visibility Public)
and Admin (1152921505702674083; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing"
(PreProcessing). Certification is not guaranteed. v16.6.1 and later need a new explicit request.
v16.7.0 (owner, 11 December 2026: "Use apple interface guidleines" for the Windows desktop app, mock-ups first; "Retain mo lang yung tabs pero gawin mong ios
kamukha"; "Basta meron yung maximize minimize close"; "Iretain na lang yung dating tabs nested tabs gawin lang masmukhang ios"; "masyadong nangangain ng space";
"Lagyan mo siguro ng border yung tabs na di naka highlight ng slight"; supersedes the green / navy palette and "huwag mo na palitan yun UI" of 8 December): iOS look on
the same layout - iOS greys, blue accent 0066D6 (white text 4.5:1), light header with a dark title, capsule buttons (secondary grey with a border), round check circles;
the folder tabs stay (top, full captions, wrapping, one colour per level) with rounded tops, a slight border on tabs not chosen and a compact 30 px height. The Windows
title bar (minimize / maximize / close) stays; no macOS traffic lights. Font stays Bahnschrift.
New owner request (11 December 2026, "Go push publish"): release v16.7.0 (User and Admin; iOS look) after its Windows CI passes (PR to main for the GitHub release, then
publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight). Later versions again need a
new explicit request.
v16.8.0 (owner, 11 December 2026: "Masmagand ayung mockup bakit ganon"; "Gayahin yung mockup to the dot"; supersedes the Bahnschrift window font of
8 December, the bordered fields / buttons of 8 - 9 December, the yellow input cells of 21 November and the 4.5:1 contrast values): the app follows the iOS
mock-ups exactly in style - Inter window font (src/AppFonts.cs, OFL, resources), mock palette, one header row (title + grey tab path, commands at the right:
blue links, filled blue Calculate, tinted capsules), fields filled without borders, switches, inset grouped lists (src/WorkspaceHome.cs InsetList; Workspaces
home grouped by ESTIMATE / DESIGN / DRAWINGS / ACCESS with a project card), white inputs / grey computed cells, grid hairlines and upper-case headers. Reports
keep Bahnschrift. Not uploaded; show the Windows screenshots before any Store upload.
v16.8.0 title bar (owner: "DTCE logo, dtce toolit - project name on center"): the Workspaces window and the workspace windows draw their own title bar
(src/TitleChrome.cs: DTCE logo, "DTCE Tool Kit - <project>" centred, min / max / close; Windows caption behaviour kept); one status footer per workspace window.
v16.8.0 (11 December 2026): "DTCE Tool Kit" beside the logo, project name centred in the title bar; purlin cleat leg within the purlin depth (one bolt
per end on shallow purlins); tabs as mock-up 02 - grey tabs, level-colour chosen tab, rows in order (FolderTabPainter.Rows / Hit; superseded 12 December 2026, v16.8.5: the chosen row goes to the bottom).
v16.8.0 title bar: WM_PRINT (DrawToBitmap) prints the client only; without desktop composition the native caption is not repainted over the DTCE bar.
New owner request (11 December 2026, "push at upload mo na nga sa store"): release v16.8.0 (User and Admin; iOS mock-up look, own title bar, iOS tabs in order,
purlin cleat within the purlin depth) after its Windows CI passes (PR #84 to main for the GitHub release, then publish_microsoft_store=true with
replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 12 December 2026: v16.8.0 merged to main (PR #84, Windows CI green; GitHub release v16.8.0-build-613). Store run 48908062118 (first attempt,
replace_pending_store_submission=true): new User (1152921505702683107; visibility Public) and Admin (1152921505702684076; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.8.1 and later need a
new explicit request.
v16.8.1 (owner, 12 December 2026: "yung active tab bumababa ba yun pa din ang mechanism? pakiayos"; video "diko maclick yung iba, at bat ganon
nagloload?"): NavigationTabs are TCS_RAGGEDRIGHT (natural widths, so FolderTabPainter.Rows / Hit match the click), painted through a bitmap
(native strip + ours, no row-swap flash), frozen with WM_SETREDRAW from Selecting until the new page is built (1.5 s fallback); dropdowns stay
FlatStyle.Flat on every theme pass (never Standard: the doubled text); NumericUpDown repaints its field when its parts move; text boxes marked
ControlChrome.MarkPlain (BOQ search) get no chrome frame. Not uploaded.
v16.8.2 (owner, 12 December 2026: "kapag click ng tabs if multiple rows bumababa"): NavigationTabs ignore the native DrawItem (it drew each tab at
the Windows place, the swapped row); FolderTabPainter.Strip alone draws the strip in tab order. Not uploaded.
v16.8.3 (owner's Workspaces screenshot: "Open project" cut): NavTitle.Fit leaves the room of the right-docked commands; the commands are in front.
Not uploaded.
v16.8.4 (owner, 12 December 2026: "yung scroll bar ang pangit"; "ayusin mo lahat"): scroll bars are thin rounded thumbs on the control's
background, no arrows / track (src/ScrollChrome.cs via PowTheme.Apply; Windows keeps the hit testing); the Purlin checks table sizes its
value columns to their text, wraps the check name and scrolls under a fixed header. Not uploaded.
New owner request (12 December 2026, "push at upload sa store"): release v16.8.4 (User and Admin; v16.8.1-v16.8.4: tabs click where drawn and stay in
order, no grey page on switch, dropdown / number box / search frame fixes, Workspaces title, thin rounded scroll bars, purlin checks table) after its
Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing
rule - the pending v16.8.0 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 12 December 2026: v16.8.4 merged to main (PR #85; the first Windows CI failed in WindCasesTabTests - the Wind load cases tab kept its case key
after building pressures were turned off, so the cases were never drawn again; fixed, CI green; GitHub release v16.8.4-build-621). Store run
48935380703 (first attempt, replace_pending_store_submission=true): User (1152921505702685074; visibility Public) and Admin (1152921505702685013;
visibility Private) submissions were committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed.
v16.8.5 and later need a new explicit request.
v16.8.5 (owner, 12 December 2026: "Antagal ng 1.5sec"): tab switching thaws 0.3 s at the latest (was 1.5 s), drawn right after the selection
handlers (one posted message), and the tab already chosen never freezes (NavigationTabs.Freeze / Thaw). Not uploaded.
v16.8.5 also: SummaryTable value columns never cut (headers wrap, 90 px first column, sideways scroll); grid combo cells draw one chevron
(DropdownChrome.Attach paints without the native button); BOQ search box placed on Layout.
v16.8.5 (owner, 12 December 2026: "Diba sabi ko yung active tab bababa?"): the row of the chosen tab moves to the bottom, next to its page, the other
rows keep their order (FolderTabPainter.Rows; clicks follow the same layout). Not uploaded.
v16.8.5 (owner: "Yung scroll parang di ios"; "Yung title bar di din mukhang ios"; supersedes the always-visible grey capsule of v16.8.4 and the
v16.8.0 bar look): scroll indicators thin, dark see-through, at the edge, shown while scrolling / hovered and 1.2 s after (ScrollChrome); title bar
as an iOS navigation bar - grey with hairline, centred semibold title (project, else the window name), rounded app icon, round window buttons
(TitleChrome). Windows min / max / close stay (no traffic lights). Not uploaded.
v16.8.5: a line under every tab row was tried and removed (owner: "Parang di ok nung nilagyan mo na ng line sa baba ng tabs") - one line under the last row only.
v16.8.5 (owner: "gawan mo ng ibang paraan para ok tignan"): multi-row tab groups sit on a soft tray (iOS grouped fill) with thin neutral separators; level-colour line under the last row only.
v16.8.5 (owner: "Yung 3rd line ng tab ilagay sa taas"): the last (short) tab row goes to the top, the others in order, the chosen row at the bottom (FolderTabPainter.Rows).
v16.8.5 (owner: "Pero di kasi mukhang tabs ng folder"; supersedes the grey pills / tray): folder tabs - slanted, rounded tops, outlined, tabs not chosen lower and overlapping behind, the chosen tab full height in its level colour joined to its page; upper rows on a thin neutral edge (FolderTabPainter).
v16.8.5 (owner: "Make it ios version"): the folder tabs in iOS style - soft rounded tops, no outlines, systemGray5 tabs with gaps, the chosen tab in its level colour with a soft shadow (FolderTabPainter.Draw).
New owner request (12 December 2026, "Upload"): release v16.8.5 (User and Admin; tab switch 0.3 s, chosen tab row at the bottom with the short row on top,
iOS scroll indicators and title bar, iOS folder tabs, SummaryTable / grid combo / BOQ search fixes) after its Windows CI passes (PR #86 to main for the GitHub
release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.8.4 submissions are replaced; User
visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 12 December 2026: v16.8.5 merged to main (PR #86, Windows CI green; GitHub release v16.8.5-build-635, reusing the PR packages). Store run 48970715696
(first attempt, replace_pending_store_submission=true): new User (1152921505702686910; visibility Public) and Admin (1152921505702687135; visibility Private)
submissions were created and committed; Partner Center reported "accepted for processing". Certification is not guaranteed. v16.8.6 and later need a new
explicit request.
v16.8.6 (owner, 13 December 2026: "huwag gawin compact"; "hindi ako nagagandahan sa tables"; "ayusin based doon sa apple interface guidelines";
"dark mdoe yan?"; "adjust mo lahat ng icons"; supersedes the compact 26 px tabs / 36 px rows of v16.8.0): tabs 30 px with 12 px padding (owner: "HUWAG MASYADONG MALUWAG NA PADDING YUNG SAKTO LANG"), captions drawn
with the tab fill as back colour (no ClearType blur in the strip bitmap); grid rows 40 px (PowTheme.CompactRowHeight), cell padding 10; summary tables
40 px rows with 16 px inset separators; icons in one SF Symbols style (src/SymbolIcons.cs) - draw new icons there; Workspaces captions paint the palette
background (dark mode). Tab loading (owner: "ayusin mo din yung mabagal na pag-load ng tabs"): NavigationTabs.Thaw first gives the new page its
scaling, child windows and layout (Ready), and TabWarm creates the hidden pages' windows while idle. Not uploaded.
v16.9.0 (owner, 13 December 2026: "PALITAN YUNG BEAM NO. SA LAYOUT NG REVISED BEAM MARK"; "DALAWA ANG IUPLOAD SCHEDULE AT LAYOUT"; "HINDI NA HIWALAY
NA COMBINED EXPORT"; "ISANG FILE NA AGAD"; "HOW ABOUT FOR COLUMN"): the Beam and Column Schedule Formatters have "Load layout DXF"; with a layout
loaded, Export writes one DXF - the RCDC layout with the new marks in place of the RCDC numbers and the schedule beside it (src/LayoutMarks.cs,
BeamLayoutExport.cs, ColumnLayoutExport.cs); no separate combined button. RCDC column drawings: blank level bands merged (a column runs on with the
section above; same bands joined, ColumnScheduleReader.Continue; owner: "IMERGE NIYA YUNG BLANGKONG ELEV NA LABELS"), the old column marks shown
under each new mark (owner: "YUNG OLD COLUMN ID OR MARK ILABAS SA TABLE"). The owner's DXF files are project data: never commit them. Not uploaded.
v16.9.1 (owner, 13 December 2026: "IHIWALAY MO YUNG COLUMNS, IMERGE MO YUNG LEVEL"; "IMERGE MO YUNG ELEVATIONS, PARA DI WIDE"): in the column
schedule each mark has its own level bands (levels with the same section = one band "lowest TO highest"; marks with the same breaks share a block of
up to four); the floors of a band are kept in hidden data "LEVELS|" and read back (ReadRows); blocks wrap into rows about 1200 wide; the WALL block
joins neighbouring levels with the same wall cells. Not uploaded.
v16.9.2 (owner, 13 December 2026: "HINDI GANYAN YUNG STANDARD TEMPLATE NA BINIGAY KO"; supersedes the per-mark blocks of v16.9.1): the column schedule
keeps the owner's Drawing1 template - four marks per block in order, one level header per block, merged cells, X for no column; only levels with the
same section for every mark of the block join into one header band (LEVELS| hidden data). Keep the Drawing1 layout when changing the column schedule.
v16.9.3 (owner, 13 December 2026: "GAMITIN YUNG ORIGINAL TEMPLATE"; supersedes the joined bands / wrapped rows of v16.9.1 / v16.9.2): the column
schedule is the original Drawing1 template - four marks per block, blocks side by side, one header per level; old marks under each mark kept. Not uploaded.
v16.9.4: column cells without RCDC ties say so (never "Ø0mm ... 0mm C/C"). Not uploaded.
v16.9.5 (owner's Foundation Formatter screenshot "yung footing dimension D1 D2"): the formatter DXF preview strips MTEXT codes and shows stacked text
(\S^ 1;) as its parts, so the template headers read D1 / D2. Not uploaded.
v16.9.6 (owner, 13 December 2026: "YUNG LAYERS SUSUNDAN YUNG EXISTING HUWAG GAGAWIN ANNOTATIVE"): formatter schedules are written on the template's
own layers (src/TemplateLayers.cs: Annotate, Annotate - 2, LW 0.30 / 0.15 / 0.09 of Drawing1; hidden data on Defpoints, invisible; roles kept as DTCE xdata
and restored by Dxf.Parse); no annotative text / dimension styles. Never write app-made layers into a schedule DXF.
New owner request (13 December 2026, "push at upload sa store"; then the layer / annotative fix before it ran): release v16.9.6 (User and Admin; v16.8.6 roomier
tabs / tables, SF Symbols icons, dark-mode captions, faster tab loading; v16.9.0-v16.9.6 layout DXF with revised beam / column marks, column schedule on the
original Drawing1 template with the old marks, columns without RCDC ties named, formatter preview D1 / D2, template layers and no annotative) after its Windows
CI passes (PR #87 to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule; User
visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 13 December 2026: v16.9.6 merged to main (PR #87, Windows CI green; GitHub release v16.9.6-build-647). Store run 49069034224 (first attempt,
replace_pending_store_submission=true): new Admin (1152921505702692298; visibility Private) and User (1152921505702692299; visibility Public) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.9.7 and later need a
new explicit request.
v16.10.0 (owner, 13 December 2026: "PWEDE NA BA MAG INSERT OR MAGLOAD NG MULTIPLE DXF, TAPOS PER FLOOR MAY KANYA KANYANG BEAM ID, GANON DIN
SA SLAB?"; "GANON DIN SA LAYOUT, PAPALITAN YUNG SLAB MARK"): Beam and Slab Schedule Formatters "Multiple floors…" (src/FloorBatch.cs) - schedules and
layouts of several floors at once, one row per floor with its own prefix / floor title (never the same prefix twice), layouts paired by level then file
name, one DXF per floor; the Slab Schedule Formatter has "Load layout DXF" (S1, S2 ... on "Slab Nos" -> new slab marks, schedule beside it). Not uploaded.
v16.10.1 (owner, 13 December 2026: "yung line sa itaas"; "mabagal lumipat sa kabilang tabs"; "parang malabo kasi tignan"): header hairline full width
(HeaderBar.DisplayRectangle); one queued ShowCommands per loop (LauncherForm.QueueCommands); Live Loads list rebuilt only when needed; folder tabs print
PRF_CLIENT only; NavigationTabs gets DrawMode / ShowToolTips / ItemSize / Padding 14 / font in its constructor (set later they recreated the tab
control and its whole page on the first open; never set them after the window exists); secondary text darker (Muted 99,99,104); tests/TabSwitchProbe.cs writes Windows tab timings. Not uploaded.
New owner request (13 December 2026, "push at upload sa store"): release v16.10.1 (User and Admin; v16.10.0 multiple floors in the Beam / Slab
formatters and slab layout marks, v16.10.1 header line, faster first tab open, darker secondary text) after its Windows CI passes (PR #88 to main for the
GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.9.6 submissions are
replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.10.2 (owner, 13 December 2026: "sa boq allow mag upload ng foundation schedule. estimate based on the schedule"; "isama ang wall footing ... standard
ito pero pwedeng iedit"; "lagyan mo ng figure"; "extended na 300mm na wall footing rebar"): Footing Estimate "Load foundation schedule DXF"
(src/FootingScheduleBoq.cs: Foundation Formatter output or RCDC schedule -> Manual footing schedules + one row per mark; isolated qty = columns);
Wall Footing Estimate "Wall footing types (standard)" - WF-1 exterior embedded wall footing / WF-2 interior thickened slab (owner's detail of 13 December 2026: slab on fill 100 (variable), thickened 100 more to a 300 bottom,
45° sides, 100 well-compacted gravel fill following the shape, dowel 200 above FFL; 3-Ø10 / 5-Ø10 (WF-2: upper bends and under the wall, lower bends);
Ø10 @ 300 across, WF-2 bars bent up the sides and 300 into the slab each side), editable with the section figure (src/WallFootingFigure.cs; two
styles only: embedded / thickened slab, owner "bat tatlo yung thickend salb"). Cut length across = b - 2c + 2√2 d + 2 x 300 (typical, kept) with d = thickness - slab; the straight slab bars
are the slab estimate, never in the footing computation. WF-1 bars across have 90° hooks up at both ends, leg up to the top cover, at most T - 2c (100 in a 250 footing; 12db = 120 does not fit;
owner: "bat walang hook?", "120 yung hook sasakto pa ba?"; a longer typed leg is cut to T - 2c with a note;
same column as the WF-2 extension, "Hook leg / extension into slab"), cut = b - 2c + 2 x hook. Type option "Include CHB from footing top?" (owner: "imeasure mo yung chb sa taas ng foundation hanggang NGL";
"NGL or FFL kahit ano, input na lang yan"): CHB height = excavation depth - 0.10 gravel - lean - footing thickness + "Additional CHB height", CHB
100 / 150, added to the CHB of that thickness (no plaster / paint), its volume below ground taken off the backfill. Thickened slab earthwork
(owner: "include na dapat excav embankment gravel fill"): cut = (b + 2g(√2 - 1) + d) d L, extra gravel = cut - (b + d - g)(d - g) L, no
backfill, no forms; WF-1 forms 2(L + B)T. Type "Minimum embedment mm (ground to footing bottom)" 600 by default (owner: "yung minimum embed ng
600mm default yun"): a blank excavation depth = embedment + 0.10 gravel + lean; a shallower typed depth is flagged. Hooks are 90° (owner asked
"90 ba ang hook o 180?"). The additional CHB height is drawn above the ground as the FFL line. Not uploaded.
Done 13 December 2026: v16.10.1 merged to main (PR #88, Windows CI green; GitHub release v16.10.1-build-664). Store run 49113751718 (first attempt,
replace_pending_store_submission=true): new User (1152921505702695013; visibility Public) and Admin (1152921505702694885; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.2 and later need a
new explicit request.
New owner request (13 December 2026, "push at upload sa store"): release v16.10.2 (User and Admin; foundation schedule DXF in the Footing Estimate,
standard wall footing types WF-1 / WF-2 with figure, hooks, CHB from the footing top, embedment, earthwork) after its Windows CI passes (PR to main
for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.1
submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 13 December 2026: v16.10.2 merged to main (PR #89, Windows CI green; GitHub release v16.10.2-build-667). Store run 49118917725 (first attempt,
replace_pending_store_submission=true): new User (1152921505702694658; visibility Public) and Admin (1152921505702694830; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.3 and later need a
new explicit request.
Code signing (owner, 14 December 2026: Trend Micro Apex One flagged the Store-installed DTCE-Tool-Kit-Admin.exe as TSC_GENCLEAN,
"Cleaned", detected by DCS - most likely a false positive; the exe inside the MSIX had no Authenticode signature; owner "Oo" to
preparing code signing): scripts/Sign-Exe.ps1 signs the User / Admin exe right after compiling (before the zip and the MSIX), only
from GitHub secrets - Azure Trusted Signing (TRUSTED_SIGNING_ENDPOINT / _ACCOUNT / _PROFILE + AZURE_TENANT_ID / AZURE_CLIENT_ID /
AZURE_CLIENT_SECRET) or a certificate file (CODESIGN_PFX_BASE64 / CODESIGN_PFX_PASSWORD), SHA-256 with timestamp, signature checked
Valid. Without the secrets the exe stays unsigned and the build goes on. Never commit a certificate, .pfx or signing key; the owner
gets the certificate and adds the secrets. Not run with a real certificate yet.
v16.10.3 (owner, 14 December 2026: "ayusin mo, dapat di nagpapakitang ganon"; older builds were not flagged): the Inter window font ships as
files beside the exe (fonts\Inter-*.ttf + Inter-OFL.txt in the zip / MSIX; AppFonts loads them with AddFontFile / AddFontResourceEx FR_PRIVATE) -
never load fonts or other data into unmanaged memory and register it from there (AddFontMemResourceEx); Preload only loads the referenced .NET
libraries - no reflection sweep over the app's methods (PrepareMethod). Avoid adding code patterns antivirus heuristics watch for (in-memory
loading, whole-assembly reflection, self-modifying / injected code). Whether Trend Micro still flags the build is checked only on the owner's PC.
Not uploaded.
New owner request (14 December 2026, "push at upload sa store"): release v16.10.3 (User and Admin; Inter font from files beside the exe, preload
without the reflection sweep, code signing prepared - unsigned until the secrets exist) after its Windows CI passes (PR to main for the GitHub
release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule; User visibility stays Public; no
TestFlight). Later versions again need a new explicit request.
Done 14 December 2026: v16.10.3 merged to main (PR #90, Windows CI green; GitHub release v16.10.3-build-670, fonts\ in the zip). Store run 49196552831
(first attempt, replace_pending_store_submission=true): new User (1152921505702699086; visibility Public) and Admin (1152921505702699004; visibility
Private) submissions were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed.
Whether Trend Micro still flags v16.10.3 is for the owner to check. v16.10.4 and later need a new explicit request.
v16.10.4 (owner, 14 December 2026: Add wallfooting type "meron pala kaso di maayos"): the wall footing type editor docks the inputs after
the section figure (it covered the input boxes); labels auto width, inputs fill the left side. Not uploaded.
v16.10.5 (owner, 14 December 2026: "yung save open ... ilipat sa pinaka left"; "iresize mo yung i button"; supersedes the commands at the right of
v16.8.0): workspace commands (Save / Open / Print / More) start at the far left of the header row (or of their own row), the title after them;
the info icon is an 18 px circle at the far right. Not uploaded.
New owner request (14 December 2026, "push at upload sa store"): release v16.10.5 (User and Admin; v16.10.4 wall footing type editor layout, v16.10.5
commands at the far left and smaller info icon) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with
replace_pending_store_submission=true per the standing rule - the pending v16.10.3 submissions are replaced; User visibility stays Public; no TestFlight).
Later versions again need a new explicit request.
v16.10.6 (owner's Trend Micro screenshot, 14 December 2026: TSPY.Win32.TRX.XXPE50F13036, Predictive Machine Learning, Admin exe quarantined): the Admin
password session check reads the sign-in time with WTSQuerySessionInformation (LogonTime) instead of enumerating explorer.exe processes. Do not enumerate
other processes. Owner chose "Isama, v16.10.6": the release and Store upload are v16.10.6
(v16.10.5 plus this), the same way (PR #91, replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight).
Done 14 December 2026: v16.10.6 merged to main (PR #91, Windows CI green; GitHub release v16.10.6-build-674). Store run 49206805070 (first attempt,
replace_pending_store_submission=true): new User (1152921505702699843; visibility Public) and Admin (1152921505702700036; visibility Private) submissions
were created and committed, replacing the v16.10.3 submissions; Partner Center reported "accepted for processing" (PreProcessing). Certification is not
guaranteed. Whether Trend Micro still flags v16.10.6 is for the owner to check (office PC: no exception possible - false-positive report to Trend Micro
or code signing). v16.10.7 and later need a new explicit request.
v16.10.7 (owner, 14 December 2026: Trend Micro flagged the published v16.10.6 Admin too; "sige subukan mo baguhin lahat"): no WTS / file-index /
screen-DC / WindowFromPoint imports; SetWindowDisplayAffinity in the User edition only; Preload removed; the Admin approval holds until Windows starts
again (a Fast Startup shut down may not ask - told to the owner). Keep the Admin exe free of system-wide window / session / process queries. Not uploaded.
New owner request (14 December 2026, "push at upload sa store pagkapasa"): release v16.10.7 (User and Admin; fewer system APIs in the Admin exe) after its
Windows CI passes (PR #92 to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing
rule; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 14 December 2026: v16.10.7 merged to main (PR #92, Windows CI green; GitHub release v16.10.7-build-679). Store run 49216254870 (first attempt,
replace_pending_store_submission=true): new User (1152921505702700258; visibility Public) and Admin (1152921505702700406; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. Whether Trend Micro still
flags v16.10.7 is for the owner to check. v16.10.8 and later need a new explicit request.
v16.10.8 (owner, 14 December 2026: "YUNG SA BEAM FORMATTER AT SLAB, PER FLOOR ANG PAG INSERT PARA MA EDIT YUNG PREFIX"; "HUWAG NG HIWALAY NA UPLOAD
NG LAYOUT AT SCHEDULE"): Beam / Slab Formatter "Load source DXF" takes the schedule and its layout in one pick (FloorBatch.Split; no separate layout
button); Multiple floors adds one floor at a time ("Add floor (schedule + layout)…", FloorBatch.AddFloor) and opens its Prefix cell for typing.
Not uploaded.
New owner request (14 December 2026, "push at upload sa store"): release v16.10.8 (User and Admin; formatter floors one at a time, schedule and layout in
one pick) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per
the standing rule; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 14 December 2026: v16.10.8 merged to main (PR #93, Windows CI green; GitHub release v16.10.8-build-682). Store run 49226776694 (first attempt,
replace_pending_store_submission=true): new User (1152921505702701009; visibility Public) and Admin (1152921505702701056; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.9 and later need a
new explicit request.
v16.10.9 (owner, 14 December 2026: "BAT DI NAMAN MAG LOAD YUNG MULTIPLE FLOORS?"; "DI NAMAN NALOLOAD TAPOS NA BUBUILD PREVIEW"): Multiple floors shows the
formatted schedule of the chosen floor under the table (FloorBatch.PreviewOne, built off the window thread; Result = marks and layout labels to change);
Add floor takes the files of one or several floors at once (FloorBatch.AddFiles, also drag and drop), read off the window thread; a typed prefix fills a
blank floor title; the main Load source DXF opens Multiple floors when the files are of several floors (ManyFloorsException). Not uploaded.
New owner request (14 December 2026, "push at upload sa store"): release v16.10.9 (User and Admin; Multiple floors preview, several floors at once, background
loading) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the
standing rule; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.10.10 (owner, 14 December 2026: "MAY I BUTTON PERO WALA NAMAN INFORMATION"): the info icon is hidden while the open tab has no note
(InfoButton.Icon); never show an "i" with nothing behind it. Not uploaded.
Done 14 December 2026: v16.10.9 merged to main (PR #94; the first Windows CI hung in tests/TabSwitchProbe.cs - probe watchdog fixed, CI green; GitHub
release v16.10.9-build-686). Store run 49250896403 (first attempt, replace_pending_store_submission=true): new User (1152921505702703329; visibility
Public) and Admin (1152921505702703130; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing"
(PreProcessing). Certification is not guaranteed. v16.10.10 and later need a new explicit request.
Store listing (owner, 14 December 2026: "inuupdate mo ba yung laman ng microsoft store?"; "yung description feautures etc..???"): store/listings.json
description and features rewritten for the current workspaces (they dated from 20 November); release notes per version (releaseNotesByVersion
"x.y.z.0") or defaultReleaseNotes instead of "maintenance update". Add a releaseNotesByVersion entry for each Store upload. Takes effect on the next upload.
New owner request (14 December 2026, "push at upload sa store"): release v16.10.10 (User and Admin; info icon hidden without a note, current Store listing
description / features / release notes) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with
replace_pending_store_submission=true per the standing rule - the pending v16.10.9 submissions are replaced; User visibility stays Public; no TestFlight).
Later versions again need a new explicit request.
v16.10.11 (owner, 14 December 2026: "yung save open print etc na buttons bat iba iba ang location niya"; "gawin consistent naman"; supersedes the
header placement of 11 December and the Bill of Quantities bar in the header of 19 November): in every workspace window the commands are one row right
under the header, at the far left (WorkspaceWindow.PlaceBar, also the Bill of Quantities bar); Save ▾ / Open ▾ / Print ▾ first in that order
(ScopeBar.First), then the sheet's commands; POW Studio the same in its header. Not uploaded.
Owner (14 December 2026, "isama mo na yung v16.10.11 sa upload"): the release and Store upload are v16.10.11 (v16.10.10 plus Save / Open / Print in the
same place in every workspace), the same way (PR #95 to main, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing
rule - the pending v16.10.9 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.10.12 (owner, 14 December 2026, Beam Formatter screenshot: "bakit di talaga magkakaheight yung buttons at textbox? tapos magkakadikit talaga sila?"):
in command bars (BarAlign) single-line text boxes and number boxes take the command button height; wrapped rows have 8 px between them; a label after
a button / box starts a new 16 px group. Not uploaded.
Owner (14 December 2026, "isama mo na yung v16.10.12 sa upload", while the v16.10.11 Store run 49269319996 was already uploading): v16.10.11 finishes,
then v16.10.12 (v16.10.11 plus the command bar heights / row gap) is released the same way (PR to main, then publish_microsoft_store=true with
replace_pending_store_submission=true per the standing rule - the pending v16.10.11 submissions are replaced; User visibility stays Public; no TestFlight).
Later versions again need a new explicit request.
Done 14 December 2026: v16.10.11 merged to main (PR #95; the first Windows CI failed in test_store_submission on the old listing wording - test fixed,
CI green; GitHub release v16.10.11-build-691). Store run 49269319996 (first attempt, replace_pending_store_submission=true): new User
(1152921505702704657; visibility Public) and Admin (1152921505702704460; visibility Private) submissions were created and committed; Partner Center
reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.12 follows (PR #96).
Done 14 December 2026: v16.10.12 merged to main (PR #96, Windows CI green; GitHub release v16.10.12-build-695). Store run 49273454385 (first attempt,
replace_pending_store_submission=true): new User (1152921505702703898; visibility Public) and Admin (1152921505702704896; visibility Private) submissions
were created and committed, replacing the v16.10.11 submissions; Partner Center reported "accepted for processing" (PreProcessing). Certification is not
guaranteed. v16.10.13 and later need a new explicit request.
v16.10.13 (owner, 14 December 2026: "bakit yung 2L at 4L di sumusunod sa formatting"): the beam schedule LEG cell is written plain (TemplateLayout.LegText /
Plain); the template cell's inline {\fArial|b1...;} override is not copied. Not uploaded.
v16.10.14 (owner, 14 December 2026: "yung layout ang irescale mo, kasi tama na yung size ng table noon"; supersedes the schedule scaled by k of
v16.9.0): in the layout + schedule DXF the schedule keeps its template size; the layout model space is one block (DTCE_LAYOUT, LayoutMarks.LayoutBlock)
inserted at 1/k left of the schedule (EXPLODE to edit); layout extents from the entities, not the header. Not uploaded.
New owner request (15 December 2026, "push at iupload"): release v16.10.14 (User and Admin; v16.10.13 beam schedule legs plain, v16.10.14 layout scaled
into a block with the schedule at its template size) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true
with replace_pending_store_submission=true per the standing rule - the pending v16.10.12 submissions are replaced; User visibility stays Public; no
TestFlight). Later versions again need a new explicit request.
Done 15 December 2026: v16.10.14 merged to main (PR #97, Windows CI green; GitHub release v16.10.14-build-698). Store run 49436274323 (first attempt,
replace_pending_store_submission=true): new User (1152921505702712238; visibility Public) and Admin (1152921505702712357; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.15 and later need a
new explicit request.
v16.10.15 (owner, 15 December 2026: "bat yung slab hindi na format yung layout"): RCDC slab mark lists written on several MTEXT lines ("S5, S6,
S12\PS13 ...") are read as one row (SlabScheduleReader.MarkText: line breaks = commas); they were left out of the schedule and the layout. Not uploaded.
New owner request (15 December 2026, "push at upload sa store"): release v16.10.16 (User and Admin; v16.10.15 slab mark lists on several lines read in the
schedule and layout; v16.10.16 the first Windows CI of PR #98 crashed after DesignLoadsFileTests passed - a Wind terrain progress report reached a
closed sheet; WindDesignForm.ShowProgress now ignores it) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with
replace_pending_store_submission=true per the standing rule - the pending v16.10.14 submissions are replaced; User visibility stays Public; no
TestFlight). Later versions again need a new explicit request.
Done 15 December 2026: v16.10.16 merged to main (PR #98; the first Windows CI crashed after DesignLoadsFileTests passed - fixed in v16.10.16, CI green;
GitHub release v16.10.16-build-702). Store run 49454786552 (first attempt, replace_pending_store_submission=true): new User (1152921505702713339; visibility
Public) and Admin (1152921505702713315; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing"
(PreProcessing). Certification is not guaranteed. v16.10.17 and later need a new explicit request.
v16.10.17 (owner, 15 December 2026: "isama mo sa whats new yung version no"): the Store "What's new" starts with "Version x.y.z: "
(scripts/submit_store.py prepare, User and Admin). Takes effect on the next Store upload. Not uploaded.
New owner request (15 December 2026, "push at upload sa store"): release v16.10.17 (User and Admin; What's new starts with the version number) after its
Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule -
the pending v16.10.16 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 15 December 2026: v16.10.17 merged to main (PR #99, Windows CI green; GitHub release v16.10.17-build-705). Store run 49461525214 (first attempt,
replace_pending_store_submission=true): new User (1152921505702713749; visibility Public) and Admin (1152921505702713840; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing". What's new starts with "Version 16.10.17: ". Certification is not
guaranteed. v16.10.18 and later need a new explicit request.
v16.10.18 (owner, 15 December 2026: "yung sa formatter isang access code na yun"): the Schedule Formatters (Beam, Slab, Column, Foundation) are one
grant - ProgramAccess.Formatters = BeamFormatter | SlabFormatter, either bit opens all four (Allows); the desktop generator / User request list one
"Schedule Formatters" choice. The iPhone app and web generator are unchanged (each of their Beam / Slab choices opens all four). Not uploaded.
v16.10.19 (owner, 15 December 2026: "si user dapat mamili ng workspace na irerequest di pwede blangko"): the User access window makes no request
until at least one workspace is checked (LoginForm.RequestFor null, Copy request disabled); requests always carry the "-A" workspaces. Not uploaded.
New owner request (15 December 2026, "push at upload sa store"): release v16.10.19 (User and Admin; v16.10.18 one access for the Schedule Formatters, v16.10.19
no blank access request) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with
replace_pending_store_submission=true per the standing rule - the pending v16.10.17 submissions are replaced; User visibility stays Public; no TestFlight).
Later versions again need a new explicit request.
Done 15 December 2026: v16.10.19 merged to main (PR #100; the first two Windows CIs failed on access tests that still expected separate Beam / Slab grants -
AccessProtocolTests, CertificationCacheTests fixed; main had the same "no blank request" change from another session, merged keeping LoginForm.RequestFor;
CI green; GitHub release v16.10.19-build-712). Store run 49474880758 (first attempt, replace_pending_store_submission=true): new User (1152921505702714686;
visibility Public) and Admin (1152921505702714711; visibility Private) submissions were created and committed; Partner Center reported "accepted for
processing". Certification is not guaranteed. v16.10.20 and later need a new explicit request.
Google Drive (owner, 15 December 2026: "yung user edition pwede mo ba iupload lagi dito" - folder "DTCE TOOL KIT", id 1BuqP0DyTUTV2ggMS6tRhcRamopCSAdZx;
"yung exe file lang ang iupload"): after each release put the User exe (DTCE-Tool-Kit-v<version>.exe) there. The Drive connector refuses files over about
7 MB, so the 23 MB exe could not be uploaded (v16.10.19); the owner uploads it or a Drive credential is needed. The exe alone has no fonts\ (Inter) and no
tools\qpdf (PDF export) - tell the owner. Never put the Admin edition or any key there.
v16.10.20 (owner, 15 December 2026: Trend Micro flagged the Store v16.10.19 Admin again, TSPY.Win32.TRX.XXPE50F13036; "ok naman sa previous";
v16.10.17 -> v16.10.19 changed only the access request text / one formatter grant): a rebuild with a new version number only, no feature change.
The lasting fixes are a Trend Micro false-positive report and code signing.
New owner request (15 December 2026, "sige gawin mo v16.10.20 at upload sa store"): release v16.10.20 (User and Admin) after its Windows CI passes (PR to main
for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.19 submissions
are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.10.21 (owner, 15 December 2026: "yung sa foundation formatter, three digits"): Foundation Formatter marks are F-001, F-002 ... (prefix-001, as the
Beam / Slab formatters). Not uploaded.
Done 15 December 2026: v16.10.20 merged to main (PR #101, Windows CI green; GitHub release v16.10.20-build-715). Store run 49489308878 (first attempt,
replace_pending_store_submission=true): new User (1152921505702715083; visibility Public) and Admin (1152921505702714575; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing". Certification is not guaranteed. Whether Trend Micro still flags v16.10.20
is for the owner to check. v16.10.21 and later need a new explicit request.
v16.10.22 (owner, 15 December 2026: "saka pwede magupload din ng layout"): Foundation Formatter "Load source DXF" takes the footing schedule and the
RCDC foundation layout in one pick (FootingFormatterForm.Split); Export writes the layout with the new marks (layer "Footing Nos") and the schedule
beside it (src/FootingLayoutExport.cs, LayoutMarks). The owner's DXF files are project data: never commit them. Not uploaded.
New owner request (15 December 2026, "push at upload sa store"): release v16.10.22 (User and Admin; v16.10.21 F-001 marks, v16.10.22 Foundation Formatter
layout) after its Windows CI passes (PR #102 to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per
the standing rule - the pending v16.10.20 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new request.
v16.10.23 (owner, 15 December 2026: "ALISIN MO NA YUNG NASA TEMPLATE"; "2L A 2.00 4L A 2.00B"): the beam template cells carry no inline bold Arial override;
every LEG cell is A 2.00 plain. The owner's Store request covers it: the release and Store upload are v16.10.23 (v16.10.22 plus this), the same way (PR #102).
v16.10.24 (owner, 15 December 2026: "YUNG MGA BEAM, SLAB, COLUMN, FOOTING MARK ILAGAY SA A 2.00B"): beam, slab, column (and ACI beam) and footing schedule
marks are text style A 2.00B, 2.0 high, plain text (FootingFormatter.MarkStyle); body cells stay plain. Not uploaded.
Done 15 December 2026: v16.10.23 merged to main (PR #102, Windows CI green; GitHub release v16.10.23-build-720). Store run 49495294041 (first attempt,
replace_pending_store_submission=true): new User (1152921505702715842; visibility Public) and Admin (1152921505702715564; visibility Private) submissions
were created and committed, replacing the v16.10.20 submissions; Partner Center reported "accepted for processing". Certification is not guaranteed.
v16.10.24 and later need a new explicit request.
New owner request (15 December 2026, "push at upload sa store"): release v16.10.24 (User and Admin; marks A 2.00B) after its Windows CI passes (PR #103 to main,
then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.23 submissions are replaced; User
visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 15 December 2026: v16.10.24 merged to main (PR #103, Windows CI green; GitHub release v16.10.24-build-725). Store run 49501524875 (first attempt,
replace_pending_store_submission=true): new User (1152921505702716196; visibility Public) and Admin (1152921505702716195; visibility Private) submissions
were created and committed, replacing the v16.10.23 submissions; Partner Center reported "accepted for processing". Certification is not guaranteed.
v16.10.25 and later need a new explicit request.
v16.10.25 (owner, 16 December 2026: "yung layout sa beam formatter huwag mo iblock"; supersedes the DTCE_LAYOUT block of v16.10.14): the formatter
layout DXF is scaled 1/k in place, loose in model space (LayoutMarks.ScaleInPlace: lines, polylines, texts, MTEXT \H, circles, arcs, hatches,
inserts, dimensions with their *D blocks and a DSTYLE DIMSCALE / DIMLFAC override); only entity types that cannot be scaled go into a block
(named in the message). Same for the Slab, Column and Foundation formatters. Not uploaded.
New owner request (16 December 2026, "push at upload sa store"): release v16.10.25 (User and Admin; formatter layout scaled in place, not a block) after its
Windows CI passes (PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.24
submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 16 December 2026: v16.10.25 merged to main (PR #104, Windows CI green; GitHub release v16.10.25-build-728). Store run 49786733121 (first attempt,
replace_pending_store_submission=true): new User (1152921505702732357; visibility Public) and Admin (1152921505702732416; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing". Certification is not guaranteed. v16.10.26 and later need a new request.
v16.10.26 (owner, 16 December 2026: square footing with different bars along B and L - "magkaiba ang dimension ng column nila", "lagyan mo lang ng
note"): Foundation Formatter keeps the RCDC bars and only names such footings in a note (FootingFormatter.SquareDiffers); never equalize the mats. Not uploaded.
v16.10.27 (owner, 16 December 2026: "bakit magkakaiba ang row height"; "remark sa pinaka dulo if one way or two way"): slab schedule rows
are all 7 high (the original-marks list runs wider); REMARKS column at the end with ONE WAY / TWO WAY from the RCDC layout span arrows
(src/SlabTypes.cs; no arrow: long / short >= 2), one-way and two-way slabs never merged; "--" without the layout. Not uploaded.
v16.10.28 (owner, 16 December 2026: "hindi ibig sabihin blangko ... wala ng design doon ... yung nasa pinakataas hanggang level sa pinakababa";
"gaya nung 0 to 5.10 e merge mo na"): Column Formatter blank level bands take the section drawn above them down to the lowest schedule level
(ColumnScheduleReader.Continue), then same bands merge; blanks above a column's highest section stay blank. Not uploaded.
New owner request (16 December 2026, "push at upload sa store"): release v16.10.28 (User and Admin; v16.10.26 square footing note, v16.10.27 slab rows one
height and ONE WAY / TWO WAY remarks, v16.10.28 column blank level bands) after its Windows CI passes (PR to main for the GitHub release, then
publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.25 submissions are replaced; User
visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 16 December 2026: v16.10.28 merged to main (PR #105, Windows CI green; GitHub release v16.10.28-build-731). Store run 49838351044 (first attempt,
replace_pending_store_submission=true): new User (1152921505702735281; visibility Public) and Admin (1152921505702735017; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing". Certification is not guaranteed. v16.10.29 and later need a new request.
iPhone 1.1.4 (owner, 17 December 2026, TestFlight export compliance screenshots of 1.1.3 build 520.1; answered "None of the algorithms mentioned above";
"Paki update yung ios version"): ios/ is 1.1.4 with ITSAppUsesNonExemptEncryption = NO in Info.plist (Apple crypto only, no data encrypted), so the
export compliance question no longer comes per build. No feature change. A TestFlight upload still needs the owner's explicit request.
Owner (18 December 2026, "oo upload mo na sa test flight"): iPhone 1.1.4 to TestFlight only (not App Store review). Done 18 December 2026: PR #106 merged to
main (Windows and native-ios CI green; GitHub release v16.10.28-build-734). Run 50193506297 (publish_ios=true, first attempt): DTCE Access Admin 1.1.4
build 734.1 uploaded; Apple processing VALID. Apple warned again that from April 2027 uploads need the iOS 27 SDK (Xcode 27). Later uploads need a new request.
v16.10.29 (owner, 18 December 2026, Footing Estimate "Load foundation schedule DXF" screenshot: every mark "no RCDC footing / columns beside the row
- quantity 1"; the owner's SCHEDULE OF FOUNDATION was saved in AutoCAD without the RCDC column): a mark without RCDC footing / columns takes its count
from the footing labels of the foundation layout - picked with the schedule (Ctrl+click both) or in the same "layout + schedule" DXF
(FootingScheduleImport.LabelCounts / QuantitiesFromLayout); mats stay 1; the rest stay 1 with one note. Not uploaded.
v16.10.30 (owner, 18 December 2026: "dapat yung mga naload na dxf schedule nakikita din or naeedit"): loading a foundation / column schedule DXF in the
Bill of Quantities opens the Manual footing / column schedules manager right after (ProgramOfWorksForm.OpenSchedule), where the loaded types are listed
and edited / deleted. Not uploaded.
v16.10.31 (owner, 18 December 2026: "hindi lang foundation pati beam column slab"; Beam Estimate screenshot "yung black na cell"): the Beam and Slab
estimates have "View / edit schedules (DXF and manual)" listing every loaded DXF mark and the manual ones, opened after a DXF load; a DXF beam
schedule is edited in place in the estimate, a DXF slab schedule becomes per-mark manual schedules first (asked); the DXF file is never changed.
Grid dropdown cells paint their own background (DropdownChrome.Attach), never the native combo background (black on Windows). Not uploaded.
v16.10.32 (owner, 18 December 2026: "pwede mo ba iedit yung save open print more sa tabi ng i button"; chose "Header, tabi ng i"; supersedes the row under
the header of v16.10.11): the workspace command row sits in the header at the right, beside the info icon, when it fits with room for the title
(WorkspaceWindow.PlaceBar); too wide, it stays under the header.
New owner request (18 December 2026, "push at upload sa store"): release v16.10.32 (User and Admin; v16.10.29-v16.10.32) after its Windows CI passes (PR to
main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule; User visibility stays
Public; no TestFlight). Later versions again need a new explicit request.
Done 18 December 2026: v16.10.32 merged to main (PR #107, Windows CI green; GitHub release v16.10.32-build-736). Store run 50224498463 (first attempt,
replace_pending_store_submission=true): new User (1152921505702754408; visibility Public) and Admin (1152921505702754443; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. The Admin .exe was given
to the owner. v16.10.33 and later need a new explicit request.
v16.10.33 (owner, 18 December 2026: "sa drop down sa boq di pwede magsearch tapos kapag nag enter di naman nagiinput"): dropdown cells of every grid
(ComboKeyGuard) search as you type (start, word start, then anywhere; list opens on the match, "Search:" tip above the cell) and Enter writes the
highlighted item (the open list's own selection, also a mouse-hovered one) into the cell and moves down. Not uploaded.
v16.10.34 (owner, 18 December 2026: "sa rc estimate, pwede mo lagyan ng id para malaman ko kung anong row yung kinuha yung estimate"; "kagaya nung may
automatic id"): Beam / Slab Estimate "Entry ID (auto)" column (EstimateRowIds, BM-001 / SL-001, first display column, appended last so column indices
stay), saved as attribute id, EstimateInput.RowId shown in the reports and BOQ cut sources. Not uploaded.
New owner request (19 December 2026, "push at upload sa store"): release v16.10.34 (User and Admin; v16.10.33 dropdown search / Enter, v16.10.34 Beam / Slab
Estimate entry IDs) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true
per the standing rule - the pending v16.10.32 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new request.
Done 19 December 2026: v16.10.34 merged to main (PR #108; the first Windows CI failed - the Entry ID column could not be moved before the frozen first
column, fixed in EstimateRowIds.Add; CI green; GitHub release OK). Store run 50437071844 (replace_pending_store_submission=true): User 1152921505702764885
(visibility Public) created and committed, "accepted for processing". Admin 1152921505702765024 (visibility Private) was created and committed, but the job
failed on an HTTP 500 from the Store API while polling; the read-only store_status run 50437724105 then showed both User and Admin v16.10.34 in
PreProcessing (v16.10.32 Published). Certification is not guaranteed. v16.10.35 and later need a new explicit request.
v16.10.35 (owner, 19 December 2026: "kapag nag undo redo ako bat bumabalik sa start, di ko nakikita if ano ang naundo at redo"): table Undo / Redo
(GridEditHistory) keep the scroll position, select the changed cells (first one current and in view) and show a short note naming the change and its
row / column (GridEditHistory.ShowChange / Changes). Not uploaded.
New owner request (19 December 2026, "push at upload sa store"): release v16.10.35 (User and Admin; Undo / Redo keep the table position and show the
change) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per
the standing rule - the pending v16.10.34 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new request.
v16.10.36 (owner, 19 December 2026: "allow maginput ng beam/col/slab/ftg mark, kasi kapag naginput ako tapos lumipat ng cell di naman nagpapakita
yung mark"): dropdown search (ComboKeyGuard) no longer opens the list (an open list dropped the typed choice on a click elsewhere); exact item first;
typed dropdowns keep the typed text, match the listed case or add the mark to that cell's list. Owner (same day): v16.10.36 goes in the v16.10.35
release and Store upload (PR #109, replace_pending_store_submission=true per the standing rule).
v16.10.37 (owner, 19 December 2026: arrow down "kagaya sa excel"; status bar "natatakpan yung input row ko"; "kapag nagselect ako ng no. sana makita ko
yung sum"): in every GridAppearance table Up / Down leave the cell even in typing mode started by a click (GridEditKeys; F2 / F4 / click in the text = caret
mode), Left / Right too until something is typed; a dropdown list opened by the click closes unchanged on the arrows (ComboKeyGuard.ClickOpened); the table
scrolls to keep the current row in view when it gets shorter (GridStatusBar.KeepCurrentInView); selected numbers show Sum / Count / Average at the bottom
right (src/SelectionSum.cs). Goes in the PR #109 release and Store upload.
v16.10.38 (owner, 19 December 2026: "bakit yung drop down may sariling drop down sa loob"): selected dropdown cells were painted natively (Windows ▾ button)
by the selection painter and then got our chevron too; DropdownChrome.Paints cells are skipped by the selection painter and DropdownChrome draws the
current-cell ring. Goes in the PR #109 release and Store upload.
Done 19 December 2026: v16.10.38 (v16.10.35-v16.10.38) merged to main (PR #109, Windows CI green; GitHub release v16.10.38-build-748). Store run 50443017694
(first attempt, replace_pending_store_submission=true): new User (1152921505702765120; visibility Public) and Admin (1152921505702765609; visibility Private)
submissions were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.39 and
later need a new explicit request.
v16.10.39 (owner, 19 December 2026: "sa calculation yung id na ang ipapakita para madaling hanapin"; "hindi na yung description etc."): BOQ
calculation report lines name each source by its Entry ID only (QuantityReportLayout.IdOf: BM-001, F-001, W001; a "20mm" diameter part kept;
no ID = text kept); the inputs of each ID are in Appendix A. Not uploaded.
v16.10.40 (owner, 19 December 2026, again: "bakit yung drop down may ibang drop down din sa loob niya"): the edit-mode combo of a table
cell (opened by a click) is painted like the cell - no native frame / ▾ button (DropdownChrome.DrawEditing, attached on
EditingControlShowing). Not uploaded.
v16.10.41 (owner, 19 December 2026: "if mag input ako tapos mag type automatic na magdelete or override yung laman niya"): a clicked table
cell starts editing with its text selected (GridAppearance BeginEdit(true); formula text selected too), so typing replaces it as in Excel;
F2 / a click in the text edits part of it. Not uploaded.
v16.10.42 (owner, 19 December 2026: "sa drop down kapag nag f2 ... right arrow ... pupunta sa dulo ng text hindi sa susunod na cell"): after
F2 / F4 or a click in its text, a typed dropdown cell keeps Left / Right / Home / End for its caret (GridEditKeys.ComboCaret on the combo's
own text box); without F2 they go to the next cell. Not uploaded.
v16.10.43 (owner, 19 December 2026: "ayusin mo din yung presentation ng calculation sa reports lalo na sa Reinforced concrete works"): BOQ
calculation reports write a source with several bars one line per bar (position named, result on the right), then the source total
(QuantityReportLayout.Parts, RichReport.CalcPart); the rebar TOTAL TO BUY is calculated only in the reinforcing steel record (not twice);
formulas do not repeat their result. Not uploaded.
v16.10.44 (owner, 19 December 2026: "paki ayos talaga yung drop down tapos doon sa pagtytype"): the first key typed into a dropdown cell closes a list
opened by the click and keeps the cell's value (ComboKeyGuard.CloseKeeping) - an open list was cancelled by the next click and dropped the typed
choice; typed dropdowns complete the first matching item as in Excel (ComboKeyGuard.Complete, completion selected). Not uploaded.
v16.10.45 (owner's Edit beam schedule screenshot, 19 December 2026: "Mixed/unknown stirrup legs or diameters"): the beam schedule editor shows and
saves only the tie bar number ("%%C10" from a DXF -> 10; ManualBeamSchedule.DiaDigits / LegDigits) and RevisedSchedule.AddTies accepts 2 / 2L and %%C10 / O10.
Not uploaded.
v16.10.46 (owner, 19 December 2026: "ayaw mag search ng slab mark"; "diba lahat yun sa rc works"): grids that commit a dropdown cell on every change
(slab / beam / column / footing marks, wall footing type, extra works, openings, finishes, pipe size, steel paint) wait while the user types a search
(ComboKeyGuard.Searching) and commit on Enter or leaving the cell - the recalculation after the first key had ended the edit. Not uploaded.
v16.10.47 (owner, 19 December 2026: "iba iba yung laman ng 3rd level atbs sa rc works"; chose tabs under the table, the same tabs everywhere): every RC
estimate (Beam, Column, Slab, Footing, Wall Footing, RC Wall) has Measurements, Selected <member> details, Report preview, Rebar by grade and diameter
(src/RcDetailTabs.cs RcRowText, RebarSummary.AddRebarSummaryTabs, RcWorksheetLayout). Not uploaded.
v16.10.48 (owner, 19 December 2026: "icheck pano icocompute yung distribution bars"; "kung ano ang tama"; CONT strip stays on the entered adjacent span):
slab top distribution bars are cut panel width + 1/2 class B lap per CONT end + 90° hook 12 db per END / free end (no 2 Ld); count unchanged. Not uploaded.
v16.10.49 (owner, 19 December 2026: "oo sundan mo yung rcdc"; RCDC top layout / BBS checked; supersedes the v16.10.48 laps / hooks): slab top
distribution bars as the RCDC BBS - own side of each support strip, strip = short span / 4, count over the strip less 2 cover, length = panel width
- (strip - cover) at each end with top bars - cover at an end without; straight. Main top bars unchanged pending the span basis. Not uploaded.
v16.10.50 (owner, 19 December 2026: "oo clear span, sundan mo na rin rcdc"): Slab Estimate spans are clear spans; top bars as RCDC - short clear span / 4
past the face both ways, CONT = ext + support width + next ext, END = (support width - cover) + ext + leg t - 50, no Ld; setting "Support (beam) width mm"
(default 300). Bottom bars unchanged. Not uploaded.
v16.10.51 (owner, 19 December 2026: "dapat if nag add row ako anywhere in between dapat nag aauto renumber yung id"; supersedes "an existing ID is never
changed" of 17 November / 18 December): automatic IDs (prefix-nnn of the table) follow the row order in the BOQ tables, steel tables and Beam / Slab
estimates (src/RowIdRenumber.cs); typed IDs of another form kept; excluded rows keep their place; renamed IDs follow in other tables' ID columns
(never the Schedule mark). Masonry wall IDs (W001, DXF) are not renumbered. Not uploaded.
v16.10.52 (owner's Slab Estimate screenshot, 19 December 2026: "anong mali dito", "Enter whole long CONT count"): blank hidden CONT / END counts take
the schedule default at every recalculation (SlabEstimatorForm.FillBlankCounts) - a slab mark pasted or filled down left them blank; typed counts kept.
Owner ("paki push yung last"): v16.10.52 to main for the GitHub release after its Windows CI passes; no Store upload.
v16.10.53 (owner, 19 December 2026: "paki check nga yung rebar sa rc works, di maselect if grade 60 or grade 40"): the Slab Estimate concrete / steel
grade lists are never disabled after a saved profile is read (BOQ project or slab file); they show the saved values (ShowStoredProfile) and a new
choice replaces the profile. Goes with v16.10.52 in PR #110 (GitHub release; no Store upload).
New owner request (19 December 2026, "AT PUSH AND UPLAOD SA STOERW"): release v16.10.53 (User and Admin; v16.10.39-v16.10.53) after its Windows CI passes (PR #110
to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.38
submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 19 December 2026: v16.10.53 merged to main (PR #110; Windows CI: MemberSchedulesTests and EarthworkFootingTests failed on the ID renumbering - fixed,
one run cancelled when DesignLoadsFileTests hung, then green; GitHub release v16.10.53-build-755). Store run 50475045416 (first attempt,
replace_pending_store_submission=true): new User (1152921505702767204; visibility Public) and Admin (1152921505702766531; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.54 and later need a
new explicit request.
v16.10.54 (owner, 19 December 2026: "Wala bang mas easiest way para sa settings sa rc works? Or mas mabilis na pagselect?"; chose "Isang setting
sa lahat"): Reinforced Concrete Start card "Materials for all members" (src/RcProjectMaterials.cs): f'c, <= 12 mm and >= 16 mm grades and commercial
lengths chosen once, applied to every RC member and the existing footing / canopy / RC wall rows; the card shows the common value and names members
that differ; Member settings still overrides one member. Nothing new is saved. Not uploaded.
v16.10.55 (owner, 19 December 2026: "button mag open window na may sariling tabs ... check yung options kada tab yung mga needed lang"; chose
the "RC settings" plan; supersedes the v16.10.54 card and the Member settings window): one "RC settings" window (src/RcProjectMaterials.cs
RcSettingsWindow; RC Start button and "RC settings…" first in each RC estimate's Settings menu): tab "All members" (f'c, grades as option
buttons, commercial lengths as check boxes), then one tab per member with "Same as All members" and only its needed options, bound to the
existing controls; "More settings…" opens the older full panel. Nothing new is saved. Not uploaded.
New owner request (19 December 2026, "Push and upload sa lahat ng apps"): release v16.10.55 (User and Admin; v16.10.54 / v16.10.55 RC settings window)
after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the
standing rule - the pending v16.10.53 submissions are replaced; User visibility stays Public). iPhone app and web generator unchanged (no new program;
iPhone 1.1.4 already on TestFlight), so no TestFlight upload. Later versions again need a new explicit request.
Done 19 December 2026: v16.10.55 merged to main (PR #111, Windows CI green; GitHub release v16.10.55-build-758). Store run 50505304313 (first attempt,
replace_pending_store_submission=true): new User (1152921505702768243; visibility Public) and Admin (1152921505702768393; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. iPhone / web unchanged.
v16.10.56 and later need a new explicit request.
v16.10.56 (owner, 19 December 2026: "Push sa windows, yung acess generators lahat. Lagyan mo ng every workspaxe yung sa web and ios version i group mo
sila tapos lagyan mo ng sub checkbox lalo na sa design sheets"): the access lists show every workspace in groups with sub check boxes
(ProgramAccess.Workspaces, src/AccessAppList.cs; web mobile/app.mjs v1.2.0; iPhone AccessView.swift 1.1.5) - Windows User request and Admin generator,
web and iPhone the same list (AccessRequestAppsTests checks it). Workspaces sharing one access check together; access bits unchanged. Keep the three
lists in step when a workspace is added.
New owner request (same message): release v16.10.56 after its Windows and native-ios CI pass (PR to main for the GitHub release with the web generator
zip, then one run with publish_microsoft_store=true, replace_pending_store_submission=true per the standing rule - the pending v16.10.55 submissions are
replaced; User visibility stays Public - and publish_ios=true: DTCE Access Admin 1.1.5 to TestFlight only, not App Store review). Pages stays off.
Later versions again need a new explicit request.
Done 19 December 2026: v16.10.56 merged to main (PR #112, Windows and native-ios CI green; GitHub release from push run 50525758367). Run 50525764891
(first attempt, replace_pending_store_submission=true, publish_ios=true): new User (1152921505702769437; visibility Public) and Admin (1152921505702770075;
visibility Private) submissions were created and committed, "accepted for processing" (PreProcessing); DTCE Access Admin 1.1.5 build 761.1 uploaded to
TestFlight, Apple processing VALID (not submitted for App Store review). Certification is not guaranteed. v16.10.57 and later need a new explicit request.
v16.10.57 (owner, 19 December 2026: "Isang check box na lang sa formatter, structural report boq"; "Design loads din"): in all three access lists
Schedule Formatters, Bill of Quantities (Estimators + Bar Bending Schedule together), Design Loads and STAAD and Structural Report are one check box
each; Design Sheets keeps its sub check boxes for the other sheets. iPhone app 1.1.6 (owner: "Bat sa ios di sila iisang chelcbox" -
TestFlight 1.1.5 build 761.1 still has the v16.10.56 list). Not uploaded.
New owner request (19 December 2026, "Push at upload sa lahat ng apps"): release v16.10.57 after its Windows and native-ios CI pass (PR to main for the
GitHub release with the web generator zip, then one run with publish_microsoft_store=true, replace_pending_store_submission=true per the standing rule -
the pending v16.10.56 submissions are replaced; User visibility stays Public - and publish_ios=true: DTCE Access Admin 1.1.6 to TestFlight only, not App
Store review). Pages stays off. Later versions again need a new explicit request.
Done 19 December 2026: v16.10.57 merged to main (PR #113, Windows and native-ios CI green; GitHub release from run 50532418664, build 764). Store: new User
(1152921505702770536; visibility Public) and Admin (1152921505702770535; visibility Private) submissions were created and committed, "accepted for
processing". Certification is not guaranteed. TestFlight: DTCE Access Admin 1.1.6 build 764.1 uploaded ("Upload succeeded"), but the job failed because
Apple processing was not confirmed within its 7.5 min wait; check TestFlight before uploading again. ios/ci/app_store.py check now waits up to 30 min.
v16.10.58 and later need a new explicit request.
v16.10.58 (owner, 20 December 2026: "same column sana yung grade 60 nakakalito"): RC settings rebar rows list Grade 40 then Grade 60 in both rows
(12 mm and below, 16 mm and above), so each grade sits in the same column. Not uploaded.
v16.10.59 (owner, 20 December 2026: "bat di padin pwede mag type sa slab mark? paki check na din sa iba"): SLAB MARK, the Column / Footing / Wall
Footing / canopy Schedule mark and the BBS BEAM MARK edit as typed dropdowns like BEAM MARK (ComboKeyGuard.AllowTyping; the v16.10.36 typed-mark
handling had applied only to BEAM MARK); used marks stay on the slab list (KeepUsed). Register new mark columns with AllowTyping. Not uploaded.
v16.10.60 (owner's video, 20 December 2026: "paki check din itong drop down" - a second blue box inside the clicked slab mark cell and bolder
text): the edited dropdown cell draws no ring of its own (the cell's ring only), its text with the cell font at the cell position, owner-drawn
edit area (DropdownChrome.DrawEditItem). Not uploaded.
v16.10.61 (owner, 20 December 2026: "kapag magdedelete ilagay if anong entry id ang dinedelete"): the row delete question names the entry IDs
of the rows (GridEditHistory.DeleteText / IdColumn / RowIds; "row N (no ID)" without one; tables without an ID column keep the old question). Not uploaded.
New owner request (20 December 2026, "push at upload sa store"): release v16.10.62 (User and Admin; v16.10.58-v16.10.62: RC settings grade columns, typed marks, dropdown editing field, entry IDs in the delete question; v16.10.62 fixes the CI hang of v16.10.61) after its Windows CI passes (PR to main for the
GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.57 submissions are
replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.10.62: the first Windows CI of PR #114 hung in RowHistoryUiTests; the table dropdown editing control no longer gets its DrawMode changed during the edit
(that recreates its window; DropdownChrome.DrawEditItem removed). Never set DrawMode / other handle-recreating properties on a grid editing control.
Test grids that hold dropdown values not on the list need a DataError handler (else Windows shows a modal dialog and the CI hangs).
Done 20 December 2026: v16.10.62 merged to main (PR #114; the first two Windows CIs hung in RowHistoryUiTests - a test grid without a DataError handler showed the
modal error dialog - fixed, CI green; GitHub release v16.10.62-build-769). Store run 50613420320 (first attempt, replace_pending_store_submission=true): new User
(1152921505702774553; visibility Public) and Admin (1152921505702774168; visibility Private) submissions were created and committed; Partner Center reported
"accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.63 and later need a new explicit request.
v16.10.63 (owner, 21 December 2026: "mahirap mag type sa slab mark"; "magtytype pumupunta agad sa una"): typed dropdowns complete only when one item
starts with the typed text (ComboKeyGuard.Complete; marks share prefixes, the first key filled the first mark); typed text that completes nothing marks the
cell dirty (OnText) so it is kept. Not uploaded.
v16.10.64 (owner, 21 December 2026: column schedule "i merge mo na yung level ... max and min ... elevation nasa left ... sa baba yung column mark"; "lahat ng blangko ... iisang level lang yun"; supersedes the level columns of v16.9.3): Column Formatter schedule levels are rows on the left, marks (with old marks) in the bottom row; neighbouring levels with the same section for every mark of the block merge into one "min TO max" band; a column ending below a band top does not split it (cell notes TOP EL.); read back via LAYOUT|LEVEL ROWS / SPAN|. Not uploaded.
v16.10.65 (owner, 21 December 2026, Drawing1.dxf: "kagaya na lang ng nauna ... pero kagaya sa dxf file yung nasa loob"; "alisin yung parang triangle na nasa border"): Column Formatter cells (v16.10.64 rows kept) show the section, the main bars, CONFINING ZONE = lo (FULL HEIGHT), and Z1 MAIN LINK / Z1 OTHERS / Z2 LINKS with spacing; no continuation triangle (Marker); ties in hidden TIES| data. Not uploaded.
v16.10.66 (owner, 21 December 2026: "sige gawin mong automatic"): Column Formatter chooses the layout - every column with one section on all floors: the owner's Drawing1 layout (section per mark on top, one row per floor FOUNDATION / GF / 2F with confining zone and Z1 / Z2 ties, LAYOUT|TIE ROWS, ReadTieRows); main bars / size changing between floors: the section per level of v16.10.65. Not uploaded.
New owner request (21 December 2026, "push at upload sa store"): release v16.10.66 (User and Admin; v16.10.63 typed dropdown completion, v16.10.64-v16.10.66 column schedule level rows / Drawing1 cells / automatic layout) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.62 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
New owner request (21 December 2026, "push at upload sa store"): release v16.10.66 (User and Admin; v16.10.63 typed dropdown completion, v16.10.64-v16.10.66 column schedule level rows / Drawing1 cells / automatic layout) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.62 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.10.67 (owner, 21 December 2026: "paki ayos yung reports din na as a whole, parang mas okay yung calculations doon sa RC Works na individual"; "bat walang scroll doon sa report ng RC Works"): BOQ Detailed / Extensive report section "Reinforced concrete — calculation per member" (ProfessionalReportExport perMember, QuantityReportLayout.MemberRecord): each RC member by Entry ID with concrete, forms, excavation, gravel and each bar, identical members once; text boxes keep the scroll indicator visible (ScrollChrome.Showing). Not uploaded.
Owner (21 December 2026, "isama mo na yung v16.10.67 sa upload"): the release and Store upload are v16.10.67 (v16.10.66 plus the BOQ report RC calculation per member and the visible scroll in report boxes), the same way (PR #115, replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight); give the Admin zip link after. The v16.10.66 CI run was superseded before merge (nothing released or uploaded).
v16.10.68 (owner, 21 December 2026: "yung footing ID gawin F-XXX huwag IF MF"): Footing Estimate rows from a foundation schedule DXF keep the automatic Entry ID F-001 ...; IF / MF marks go only in the Schedule mark column (an ID copied from the mark by an earlier import is renumbered). Not uploaded.
Owner (21 December 2026, "isama mo na yung v16.10.68 sa upload"): the release and Store upload are v16.10.68 (v16.10.67 plus the F-nnn footing IDs), the same way (PR #115, replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight); give the Admin zip link after.
v16.10.69 (owner dark-mode Beam Estimate screenshot: BEAM MARK blank): table dropdown cells on a light cell draw dark text, never the palette ink (white in dark mode) (DropdownChrome). Not uploaded.
Owner (21 December 2026, "isama mo na yung v16.10.69 sa upload", while the v16.10.68 Store run 50729521499 was already uploading): v16.10.68 finishes, then v16.10.69 (v16.10.68 plus the dark-mode dropdown text) is released the same way (PR to main, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.68 submissions are replaced; User visibility stays Public; no TestFlight); give the Admin zip link after.
Done 21 December 2026: v16.10.68 merged to main (PR #115, Windows CI green; GitHub release v16.10.68-build-774). Store run 50729521499 (first attempt, replace_pending_store_submission=true): new User (1152921505702780364; visibility Public) and Admin (1152921505702780363; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.69 follows (PR #116).
Done 21 December 2026: v16.10.69 merged to main (PR #116, Windows CI green; GitHub release v16.10.69-build-777, Admin zip link given). Store run 50733294673 (first attempt, replace_pending_store_submission=true): new User (1152921505702781037; visibility Public) and Admin (1152921505702780887; visibility Private) submissions were created and committed, replacing the v16.10.68 submissions; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.70 and later need a new explicit request.
v16.10.70 (owner, dark mode: "bat yung drop down white yung bg?"): table dropdown cells use the palette cell colour (WorksheetColors.Input / Output) as their background reference, not grid.DefaultCellStyle (white in dark mode) (DropdownChrome). Not uploaded.
v16.10.71 (owner, 21 December 2026: "mas gusto ko itong format sa reports lalo na sa reinforced concrete works na part"; "wala pa din scroll bar sa reports ng RC WORKS"): the BOQ report RC calculation per member is written in the RC estimate report format (purchase summary, quantities per member with REINFORCEMENT TAKEOFF / CALCULATION TRACE) as a fixed-width block (RichReport.Pre); multiline text boxes with scroll bars keep the native frame and scroll bars (ControlChrome.KeepsScrollBars - the rounded frame's NCCALCSIZE hid them). Not uploaded.
v16.10.72 (owner, 21 December 2026: "huwag naman sana ganon na style na monospaced yung sa reports"; supersedes the fixed-width block of v16.10.71; "yung walang Lo full height ata yon"): the BOQ report RC calculation per member keeps the estimator's parts (purchase summary, commercial bars, per member works / takeoff table / total / trace) in the report font as tables and calculation lines (QuantityReportLayout.RcRecord, headers RC | Item | Calculation | Result); never fixed-width text in reports. Column Formatter: no RCDC lo = "Full height" in Schedule values and CONFINING ZONE = FULL HEIGHT. Not uploaded.
New owner request (21 December 2026, "push at upload sa store"): release v16.10.72 (User and Admin; v16.10.70 dark-mode dropdown background, v16.10.71 / v16.10.72 BOQ report RC part in the estimator order in report type and report box scroll bars, no RCDC lo = full height) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.69 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.10.73 (owner, 21 December 2026, dark-mode Column Formatter screenshot: "di mo ba napansin yung white part na di mabasa"): the formatter "SELECTED ROW DETAILS" caption follows its details box colours (FormatterChrome.DetailPane). The owner's Store request covers it: the release and Store upload are v16.10.73 (v16.10.72 plus this), the same way (PR #117, replace_pending_store_submission=true per the standing rule; User visibility stays Public; no TestFlight).
v16.10.74 (owner, 21 December 2026: "bat sa column formater andaming polylines na overlapping?"; "tapos bat nasa layer 0"; "ilagay sa annotate"): Column Formatter DXF lines are written only where nothing is drawn yet (ColumnFormatter.Unique; cell box rectangles kept invisible for the reader, edges as lines); table / cell box / tie table lines on Annotate; only the owner's template layers pass through, never layer 0 (TemplateLayers.Of). Not uploaded.
Done 21 December 2026: v16.10.73 merged to main (PR #117, Windows CI green; GitHub release v16.10.73-build-782). Store run 50742340660 (first attempt, replace_pending_store_submission=true): new User (1152921505702780903; visibility Public) and Admin (1152921505702780929; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.74 and later need a new explicit request.
New owner request (21 December 2026, "push at upload sa store"): release v16.10.74 (User and Admin; column schedule DXF without doubled lines, table lines on Annotate, never layer 0) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.73 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.10.75 (owner's video, 21 December 2026: "pansinin mo yung scroll bar, pakicheck na din sa iba"): a click or drag on a scroll bar no longer runs Windows' tracking loop (it drew the old light scroll bar over ours): ScrollChrome tracks arrows, paging and the thumb itself for table scroll bars (ScrollBar.OnScroll), panels and text boxes; list boxes / list views / tree views unchanged. Not verified on Windows. Not uploaded.
v16.10.76 (owner, 21 December 2026: "sa column formatter sundan mo symbol ng bars"; "yung bilog sa cross section ng column"): Column Formatter bar symbols are fixed by diameter as the owner's Drawing1 (ColumnFormatter.FixedSymbol): Ø25 X, Ø20 vertical line, Ø16 filled dot; other sizes the remaining symbols. Not uploaded.
Done 21 December 2026: v16.10.74 merged to main (PR #118, Windows CI green; GitHub release v16.10.74-build-785). Store run 50748990894 (first attempt, replace_pending_store_submission=true): new User (1152921505702781713; visibility Public) and Admin (1152921505702781881; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing" (PreProcessing). Certification is not guaranteed. v16.10.75 and later need a new explicit request.
New owner request (21 December 2026, "push at upload sa store"): release v16.10.76 (User and Admin; v16.10.75 scroll bar click / drag without the native bar, v16.10.76 column schedule bar symbols by diameter) after its Windows CI passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending v16.10.74 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
Done 21 December 2026: v16.10.76 merged to main (PR #119, Windows CI green; GitHub release v16.10.76-build-788). Store run 50758356297 (first attempt, replace_pending_store_submission=true): new User (1152921505702782286; visibility Public) and Admin (1152921505702782745; visibility Private) submissions were created and committed; Partner Center reported "accepted for processing". Certification is not guaranteed. v16.10.77 and later need a new explicit request.
v16.10.77 (owner, 23 December 2026: "bakit sa bbs nasa footing na tab na pero load beam schedule pa din?"; "same sa column slab"): the BBS command-row schedule
button follows the tab - Beam "Load beam schedule DXF", Column "Load column schedule DXF" (moved there), hidden on Slab / Footing / Wall Footing, whose
schedule DXF is loaded in the Bill of Quantities and taken with Load from Bill of Quantities (the empty-tab note says so). Not uploaded.
New owner request (23 December 2026, "push at upload sa store"): release v16.10.77 (User and Admin; BBS schedule button follows the tab) after its Windows CI
passes (PR to main for the GitHub release, then publish_microsoft_store=true with replace_pending_store_submission=true per the standing rule - the pending
v16.10.76 submissions are replaced; User visibility stays Public; no TestFlight). Later versions again need a new explicit request.
v16.10.78 (owner, 23 December 2026: "WHAT IF MERON AKONG SECTION NA NAGRERQUIRE NA MAY GRADE 40 OR GRADE 60?"; "LIKE LINTEL BEAM GRADE 40 NA ATA TALAGA YON";
"ICHECK MO PANO ITO MAINCORPORATE"; "PUSH MO NA DIN AFTER"): rebar grade per row (src/RowGrade.cs) - Beam / Slab Estimate column "Rebar grade" (Same as
settings default; G40 / G60 all, or mixed by size); the row's lines carry the grade, lengths from the member configuration regraded (RowGrade.Regrade), the
commercial bar lap follows each line's grade (CommercialBars.LapOf); saved as attribute "grade". Column Estimate and the Miscellaneous Structures
have the same column (owner: "PATI SA COLUMN AT RC WALL"); RC Wall rows show their Grade <=12 / >=16 mm cells (were hidden); footing / canopy rows already had theirs. RC settings Miscellaneous structures lists each structure's grades (Lintel Beam ...; defaults unchanged). Wall Footing stays per member. Not uploaded.
Done 23 December 2026: v16.10.77 merged to main (PR #120, Windows CI green; GitHub release v16.10.77-build-791). Store run 51273991252 (first attempt,
replace_pending_store_submission=true): new User (1152921505702808449; visibility Public) and Admin (1152921505702807876; visibility Private) submissions
were created and committed; Partner Center reported "accepted for processing". Certification is not guaranteed. v16.10.78 and later need a new request.
