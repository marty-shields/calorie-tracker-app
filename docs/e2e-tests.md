# E2E tests
Running the E2E suite on a phone or an emulator, and where the results go. Set up first: [Windows](dev-setup-windows.md#e2e-one-time-setup) or [Linux](dev-setup-linux.md#setup). On Linux, `e2e-local.sh` runs the tests on a throwaway emulator ([details](dev-setup-linux.md#throwaway-emulator-for-agents)). CI runs them on emulators ([CI](dev-setup-build.md#ci)).

## Each run
1. Connect the device and unlock it; keep it unlocked (Developer options → **Stay awake** helps). A locked device fails each test.
2. Build the App: `dotnet build src/CalorieTracker.App -f net11.0-android`. The tests install this APK; they don't build it. The Settings version scenario expects the installed package's `versionName`, so any build works; CI and `e2e-local.sh` build with `-p:ApplicationDisplayVersion=1.0.0-e2e.<run id>` (`1.0.0-e2e.<epoch>` locally) so it proves the line reads the build's version rather than the `1.0.0` default. Build and test from the same commit.
3. Run the tests: every scenario the Debug app runs (all but `@upgrade`, see [Tags](#tags)), the smoke scenarios, one feature's:
   ```
   dotnet test tests/CalorieTracker.E2E.Tests --filter "Category!=upgrade"
   dotnet test tests/CalorieTracker.E2E.Tests --filter "Category=smoke"
   dotnet test tests/CalorieTracker.E2E.Tests --filter "FullyQualifiedName~.SettingsFeature."
   ```
   A feature's class is its `Feature:` title in PascalCase plus `Feature`: `Feature: Back navigation` is `BackNavigationFeature`. Keep the dots around it: `~` matches any part of the name, and `SettingsFeature` would also match a longer name such as `MoreSettingsFeature`.
   Every `dotnet test` command above also needs `-- 'TestRunParameters.Parameter(name="ChromedriverExecutable", value="<path>")'` (combine it with the other run settings in the same `--`). Without it the run fails: Appium's own Chromedriver download is not allowed, because it fetches an unpinned binary. Download the Chromedriver at `CHROMEDRIVER_VERSION` in `.github/workflows/qa-pipeline.yml` from [Chrome for Testing](https://googlechromelabs.github.io/chrome-for-testing/), check it against `CHROMEDRIVER_SHA256` there, and pass its path. It must match the device's WebView major version. `e2e-local.sh` does all of this for you.
   With more than one device connected, add `-- 'TestRunParameters.Parameter(name="DeviceUdid", value="<id from adb devices>")'`.

- Every scenario clears the data of the app under test, "Calorie Tracker (Dev)" by default. Another build runs only on an emulator, so the app on a phone is never touched.
- A plain `dotnet test` skips the E2E tests (`[Explicit]`).
- After a killed run: stop the `node` process running Appium (`node_modules/appium/index.js`), turn auto-rotate back on (`adb shell settings put system accelerometer_rotation 1`), and remove Appium's helper apps (`adb uninstall` `io.appium.uiautomator2.server`, `io.appium.uiautomator2.server.test`, `io.appium.settings`).

## Tags
- `@smoke`: a quick check of the main paths.
- `@dashboard`: the grouping tag for the Today (Dashboard) screen's scenarios; run them together with a `Category=dashboard` filter (e.g. `e2e-local.sh "Category=dashboard"`). Every `Dashboard.feature` scenario carries it, plus the Diary scenarios that assert a meal's fold state.
- `@release`: also runs on the Release build. It is a separate tag, on the launch, app-lifecycle and settings `@smoke` scenarios (the code a trimmed build is most likely to break) and the upgrade seed. The diary journeys (`Journeys.feature`) and `FoodSearch.feature` are `@smoke` only; Journey 3 needs the Debug-only [scan seam](#scan-seam).
- `@today`: the scenario reads or adds entries for today's date, so it fails at the start within 5 minutes of the device's local midnight instead of crossing the day. The scenarios that depend on the time of day (such as the meal the Add sheet picks) also pin the app's clock ([Clock seam](#clock-seam)).
- `@upgrade`: installs another build, so the shards leave it out and it runs in its own workflow (below).
- `@upgrade-seed`: the first half of the next release's upgrade check ([Upgrade](#the-upgrade-check)). The shards and the Release E2E run it like any other scenario, so every release proves its own seed works.

## Scan seam
An emulator has no barcode to scan. In the Debug app only (`#if DEBUG`, `src/CalorieTracker.App/Scanning/E2EScanSeam.cs`), a file `e2e-barcode.txt` in the app's external files folder makes the scanner return its digits and delete it instead of opening the camera, and the barcode `5012345678900` finds the top search result for "oat" without the network. `Journeys.feature` uses it (`a barcode is held in front of the camera`). Every other scan and lookup is untouched, and the Release app has none of it, so scenarios that need it are not `@release`. The same Debug seam replaces the online text search call (`E2EOnlineSearchSeam.cs`) only while the file `e2e-online-search.txt` exists in the same folder (`FoodSearchOnline.feature` writes it in its Background; without it the real search runs): the whole text typed picks the answer ("fizzy cola" finds three products, "oat" is offline, "milk" is busy, anything else finds nothing), so `FoodSearchOnline.feature` never reaches the network; a tap on one of the three finds it through the barcode lookup and stores it as a scan does.

## Clock seam
The Add sheet, Foods, Scan and Serving pick a meal by the time of day (`MealWindows.MealFor`), and an emulator's clock is not fixed. In the Debug app only (`#if DEBUG`, `src/CalorieTracker.App/Diagnostics/E2EClockSeam.cs`), while a file `e2e-clock.txt` in the app's external files folder holds a time such as `19:30`, the app's `TimeProvider` reads that time of day on the device's date at the first clock read after the file is written or changes, and then keeps running from it (the clock is not frozen). The file may also hold a whole-day offset before the time, such as `-2d 12:00` (two days ago at noon; `E2EClockPin` parses it, and `E2EClockPinTests` covers the format). The step `the app clock reads 19:30` writes it and then moves Today to tomorrow and back, so it reads the clock again. The date is still the device's, so these scenarios carry `@today`. `the app clock reads 2 days ago at 12:00` writes the offset form, taps the date strip label to load the shifted today and checks that the label reads that date; `the app clock is the device's` deletes the file and checks the label reads the device's date (both do nothing on the Release app, which has no seam, so a scenario that uses them and is `@release` saves everything dated today there; `UpgradeSeed.feature` does). Without the file the clock is the device's, and the Release app has none of it, so scenarios that use it are not `@release`. Every meal starts folded, on Today and on a past or future day alike; there is no time-of-day default (see Dashboard). Steps that read or tap a meal's entries (`DashboardScreen.OpenAndReadEntries`, `OpenAndCountEntries`, `OpenAndReadMealTotal`, `OpenEntry`) still open a meal that starts folded first.

## Other builds
Run settings choose the build under test. The Debug app is the default.
- `AppPackage` and `AppApk`: the app's package and its APK. A package other than `uk.martinshields.calorietracker.debug` runs only on an emulator (`emulator-*`), so the app on a phone is never touched. The run fails before it installs anything when `AppApk` or `PreviousApk` holds another package than `AppPackage` (`aapt2 dump packagename`, from the newest build-tools in `ANDROID_HOME`), so the rule covers the app that is really installed. The Release app has no run-as, so the tests read its files as root, which emulator images allow.
- The Release app keeps WebView debugging off (`AddBlazorWebViewDeveloperTools` is Debug only), and the tests drive its screens through the WebView's DevTools socket. Only a `userdebug` or `eng` image opens that socket for every app, so a Release run needs one, such as the AOSP image `emulator-start.sh` installs. On another image the run fails at the start. If the app shows a WebView with no DevTools socket (a new image or WebView that stopped doing this), the launch fails with that reason and so does every later launch in the run, without waiting.
- `PreviousApk`: the last release's APK of the same app, for `@upgrade`. `.github/scripts/previous-apk.sh <out apk> [Debug|Release]` builds it from the latest `v*` tag: the Debug app by default, or the x64 Release app signed with the debug key. Build it on the machine that builds the App, or with the same debug keystore: one APK installs over another only when the same key signs both. With it set, the run installs nothing at the start: `upgrade-e2e.sh` has installed this APK with its settings ([Upgrade](#the-upgrade-check)).

`e2e-run.sh` (and so `e2e-local.sh`) passes these from `E2E_APP_PACKAGE`, `E2E_APP_APK` and `E2E_PREVIOUS_APK`. With `E2E_PREVIOUS_APK` set, `e2e-local.sh` runs `upgrade-e2e.sh` instead, and the filter must be `Category=upgrade`:
```
dotnet restore src/CalorieTracker.App -p:Configuration=Release
dotnet publish src/CalorieTracker.App -c Release -f net11.0-android -p:AndroidPackageFormat=apk -r android-x64 --no-restore -o <folder>
E2E_APP_PACKAGE=uk.martinshields.calorietracker E2E_APP_APK=<folder>/uk.martinshields.calorietracker-Signed.apk \
  .github/scripts/e2e-local.sh "Category=release"

.github/scripts/previous-apk.sh <file>
E2E_PREVIOUS_APK=<file> .github/scripts/e2e-local.sh "Category=upgrade"

.github/scripts/previous-apk.sh <release file> Release
E2E_APP_PACKAGE=uk.martinshields.calorietracker E2E_APP_APK=<folder>/uk.martinshields.calorietracker-Signed.apk \
  E2E_PREVIOUS_APK=<release file> .github/scripts/e2e-local.sh "Category=upgrade"
```

The scenarios that need them:
- **Release build** (`release-e2e.yml`): one job builds the x64 Release APK, signed with the debug key and never published. On one emulator it starts cleanly (`release-smoke.sh`), then the `@release` scenarios run on it. On another, the upgrade check installs it over the last release's x64 Release APK, which `previous-apk.sh` builds with the same debug keystore, passed from the build job.
- **Upgrade** (`@upgrade`): the Debug app in `upgrade-e2e.yml` and the Release app in `release-e2e.yml`. See [The upgrade check](#the-upgrade-check).
- **Backup and restore** (`@backup`, Release app only): no scenario uses this tag yet, so it is not listed under [Tags](#tags). The step bindings are in `Steps/InstallSteps.cs`: save data, back the app up with `bmgr backupnow` on Android's local transport, then uninstall and install it again, which restores the backup as on a new phone.

## The upgrade check
The check needs a last release: with no `v*` tag yet, the upgrade jobs skip their steps (`has-release.sh`) and pass. It starts once the first release is published.

`upgrade-e2e.sh <previous apk> <tries>` runs it in two halves, so this commit's steps never drive the last release's screens. A change to a screen's selectors can't fail it.
1. The last release saves its settings. `upgrade-e2e.sh` uninstalls the app, builds the E2E project of the latest `v*` tag, and runs that project's `@upgrade-seed` scenario (`UpgradeSeed.feature`) on the previous APK with its own steps and Appium. The scenario chooses the Dark theme, sets a daily target of 1900 with the app's clock two days back and then 2100 today (on the Debug app, so the target history holds 1900 from two days ago and 2100 from today), adds one diary entry (100 g of the first food found by "oat", in Lunch, today) and marks that food as a favourite with the star on Serving, through the last release's screens, and leaves the app installed with them.
2. This build checks them. This commit's `@upgrade` scenario (`Upgrade.feature`) runs with `PreviousApk` set. It checks that the installed APK is `PreviousApk` (same SHA-256), installs this build over it with `adb install -r`, then checks that the Dark theme is still chosen, the daily target is 2100, Lunch still lists the one 100 g entry, its food is still a favourite (filled star on Serving, listed under Favourites in search before typing), and the `TargetHistory` rows, read from a copy of the database, are 1900 from two days ago and 2100 from today (only the 2100 row on the Release app, which has no clock seam).

The device state between the halves is the contract. The tag's project defines what the first half saves, and the current one checks it:
- The app is installed from `PreviousApk`, under `AppPackage` (`E2E_APP_PACKAGE`), and has not been cleared.
- Its Settings has the Dark theme chosen and a daily target of 2100, and its Today screen lists one 100 g entry under Lunch for today (a food found by "oat", which is also a favourite). As the app gains features, save more here and check it in `Upgrade.feature` once a release has it.
- The entry is dated by the day the seed ran, and `Upgrade.feature` looks for it on Today. A run that crosses midnight between the halves fails (accepted: the halves run minutes apart; rerun it).
- The first half takes the run settings `AppPackage`, `AppApk` (the previous APK), `DeviceUdid` and `ChromedriverExecutable` and the `@upgrade-seed` category. Keep all of these, since a later release's check runs an older project with them.

A failed try starts both halves again from an uninstalled app. A tag older than `UpgradeSeed.feature` has no seed scenario. For such a tag, the first half runs the E2E project of the commit that added the feature instead (`upgrade-seed-ref.sh` picks it). That commit's CI ran it against that release's build, and the commit never changes. `upgrade-seed-ref.sh` fails if a tag that contains that commit has no seed scenario.

## A red emulator shard
A failed shard's job summary says `infra` or `test`. `classify-shard-failure.sh <log>` decides it from the shard's output (`e2e-output.log` in the results artifact):
- `infra`: the log shows the emulator or its UiAutomator2 server failing, and no assertion failing. The signatures are `Could not find a connected Android device`, `adb: device offline`, `instrumentation process is not running`, `adb shell date +%s failed (255)`, `WEBVIEW_<package> didn't appear`, `The emulator did not recover`, and `An ANR dialog for <package>`, the warning `emulator-recover.sh` prints when it closes a system app's "isn't responding" dialog before a try. The app's own ANR dialog doesn't count.
- `test`: anything else. A log with an assertion failure (an NUnit `Expected:` line) is `test` even when it also shows a signature, so a real failure is never called infrastructure. That holds for the ANR signature too: the dialog is closed before every try, so an assertion that fails on the last try failed on a clear screen. A UI timeout alone is `test`.

The rule:
1. On `infra`, rerun the failed job once. GitHub keeps the first attempt's logs and summary in the run's attempt list.
2. If the rerun fails, or the verdict was `test`, the failure is real. Don't rerun again: find the cause. A second `infra` verdict does not license a third run, and a signature that keeps coming back is a bug in the emulator setup or the app to fix.
3. The `infra` verdict is a heuristic. `WEBVIEW didn't appear` can also come from an app that fails to start, so one rerun is the limit.

Between tries, `e2e-run.sh` also checks the emulator (`emulator-recover.sh`). A device that doesn't answer gets `adb reconnect`, then a restart of the emulator with the job's flags. Before a retry, the UiAutomator2 server is stopped and uninstalled, so Appium installs a fresh one. If the device still doesn't answer, the job fails with an `Emulator` error instead of running the retry on a dead device.

Before every try, the first one too, it closes any "isn't responding" (ANR) or "has stopped" dialog on the screen (`emulator-dialogs.sh`). Such a dialog takes Android back, covers the file picker and the share sheet and keeps the keyboard down, so every try behind it fails the same way. It taps the dialog's Wait button, else force-stops the app it names, else broadcasts `CLOSE_SYSTEM_DIALOGS`, and prints an `Emulator` warning naming the app (`An ANR dialog for com.android.launcher3 was on the screen; closed it by tapping Wait.`).

Most of those dialogs came from the boot. A guest still busy just after `sys.boot_completed` can leave the launcher without a focused window, and a key sent then makes it "not respond". So `emulator-wait.sh` hides error dialogs (`hide_error_dialogs`) before anything else, sends no key, waits up to 2 minutes for a window to have focus before `wm dismiss-keyguard`, and closes a dialog that is already up.

A failed or cancelled job's results artifact is kept 7 days, a passed one's 1 day. Each attempt uploads its own, named after the job's artifact with the attempt number added (`e2e-results-3-2` is shard 3's rerun).

## Screenshots of a screen state
A review sometimes needs a screenshot of a state the existing scenarios do not leave on screen, such as a screen with seeded data or dark mode. Take it from a throwaway scenario in a detached copy of the branch, never in the working tree under review:
1. `git worktree add --detach <dir> <commit>` and work only in `<dir>`. Delete it afterwards with `git worktree remove --force <dir>`. Never commit the scenario.
2. Add a feature file and a small step file under `tests/CalorieTracker.E2E.Tests/Features` and `Steps` in the copy. Seed data with the existing step a step you add for the purpose. Reuse the existing steps in `Steps/` to open the screen, such as `I have opened Settings`, instead of writing new ones.
3. Capture the screen inside the scenario, while the emulator is up: `adb -s emulator-5554 exec-out screencap -p > <file>`, or the Appium driver's `GetScreenshot()` as `Hooks/AppHooks.cs` does for a failed scenario. `e2e-local.sh` stops the emulator when the run ends, so there is nothing to capture afterwards. For dark mode run `adb -s emulator-5554 shell cmd uimode night yes` (or `no` for light) and wait a few seconds before capturing. Save the images outside the repo.
4. Run only that scenario from the copy: `.github/scripts/e2e-local.sh "FullyQualifiedName~<FeatureName>"`. In an agent's shell, first run `adb start-server` in its own command (see [Throwaway emulator for agents](dev-setup-linux.md#throwaway-emulator-for-agents)).

## Results
- `tests/CalorieTracker.E2E.Tests/TestResults/E2E/<yyyyMMdd-HHmmss>/` per run. A failed scenario saves its screen, page source, app log and Appium log in its own folder there.
- A phone run's files can show notifications, the phone's serial number and what the tests typed. Keep them local; turn on Do Not Disturb during a run.
