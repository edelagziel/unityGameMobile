# Google Mobile Ads: how we added it

| What | Version |
| --- | --- |
| Google Mobile Ads for Unity (`com.google.ads.mobile`, from OpenUPM) | **11.8.0**, pinned in `Packages/manifest.json` |
| External Dependency Manager (`com.unity.external-dependency-manager`, comes with it) | 2.1.1 |
| Google Mobile Ads Android SDK (`play-services-ads`, downloaded by Gradle) | 25.6.0 |
| Unity | 6000.6.7f1 |

Docs we follow: [quick start](https://developers.google.com/admob/unity/quick-start) and [rewarded ads](https://developers.google.com/admob/unity/rewarded).

## Steps we did

1. Added the OpenUPM registry (scope `com.google`) and the pinned version to `Packages/manifest.json`. These are the same lines that **Project Settings → Package Manager** writes.
2. Opened the project. Unity downloaded the plugin and the External Dependency Manager, and updated `packages-lock.json`.
3. Let the Android Resolver run. It wrote `mainTemplate.gradle`, `gradleTemplate.properties` and `settingsTemplate.gradle` in `Assets/Plugins/Android`, and `ProjectSettings/AndroidResolverDependencies.xml`. All of them are committed, so a clean pull builds the same SDK.
4. Put Google's **sample** app ID in **Assets → Google Mobile Ads → Settings** (Android only). It is saved in `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`.
5. Built and ran before writing any ads code (Development Build, Galaxy S20 Ultra, 2026-12-30). The build succeeded and the game started as before.

## Steps the guides did not mention

- After the registry is added, Unity opens **Project Settings → Package Manager** by itself. Nothing to change there.
- The course slides say to press **Enable** when the dependency manager asks. Version 2.1.1 asks "Run auto-resolution now?" with the buttons **Always Resolve**, **Skip** and **Resolve**.
- An ad that is already loaded also plays in airplane mode. To test "no ad", turn airplane mode on first and then start the game: the next load fails and the button stays off.
- A full-screen ad pauses the game (`OnApplicationPause`), the same as leaving it. Our return reminder would come in the middle of an ad, so `AppLifecycle` does not schedule it while `IAdsService.IsShowing` is true.

## How the code uses it

`AdMobAdsService` is the only file with Google's `using` line. Screens see `IAdsService`. The Editor gets `DummyAdsService`. `RewardedOffer` holds the rules for any "watch an ad for Cash" button, and `WinAdController` puts one on the Victory screen.

We checked every Google call against the rewarded ads page: `MobileAds.Initialize` once per launch, `RewardedAd.Load`, `CanShowAd`, `Show` with the reward callback, `Destroy`, and a new load after `OnAdFullScreenContentClosed`. After a failed load we wait 30 seconds and try at most three times, because the page warns against loading again right away.

## One thing the AI got wrong

**What it said.** For Milestone 8, Claude wrote a command in PERMISSIONS.md that lists the `uses-permission#` lines of Gradle's merger report, and explained that each line is a permission of our app.

**Why it is wrong.** With the ad SDK the report has the line `uses-permission#android.permission.RECEIVE_BOOT_COMPLETED`, but the final manifest does not have this permission. The line is there because Google's ad library **removes** it: another library (WorkManager) asks for it, and `play-services-ads-api` marks it `tools:node="remove"`.

**The doc line that fixed it.** [Android's manifest guide](https://developer.android.com/build/manage-manifests), under `tools:node="remove"`: "Remove this element from the merged manifest."

**The fix.** PERMISSIONS.md now takes the list from the packaged manifest, the one inside the APK, and uses the report only to see who added each line.

## Clean pull on a second laptop

Pull `milestone-9`, open the project, **Build And Run**, and write the result here.

| Date | Who | Result |
| --- | --- | --- |
| 2026-12-30 | Eden | The game works on his side (he told Alan) |
