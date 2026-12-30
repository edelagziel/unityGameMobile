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

## Clean pull on a second laptop

Pull `milestone-9`, open the project, **Build And Run**, and write the result here.

| Date | Who | Result |
| --- | --- | --- |
|  | Eden |  |
