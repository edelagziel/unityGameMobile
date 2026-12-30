# Android permissions

Every permission in the final merged manifest of Battle Forge (`com.edenalan.battleforge`), who added it and why.

**Checked on:** 2026-12-30, Unity 6000.6.7f1, Development Build with Google Mobile Ads 11.8.0, in the packaged manifest (command below).

| Permission | Who added it | Why | Does the player see a question? |
| --- | --- | --- | --- |
| `android.permission.INTERNET` | Unity, because our Unity Gaming Services packages use the network. The ad SDK needs it too | Sign-in, Cloud Save, Remote Config, Analytics, loading ads | No |
| `android.permission.VIBRATE` | **Our game**, in `Assets/Plugins/Android/AndroidManifest.xml` | Haptics. We call `Vibrator` through JNI (Java Native Interface), so Unity cannot see that we need it and we add the line ourselves | No |
| `android.permission.POST_NOTIFICATIONS` | The package `com.unity.mobile.notifications` 2.5.0 | The return reminder | Yes, on Android 13+, only after a Yes to our own question |
| `com.edenalan.battleforge.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | The AndroidX Core library, which comes with Unity's GameActivity | Internal: keeps other apps from sending messages to receivers that our app registers while it runs. It gives the game no access to anything | No |
| `com.google.android.gms.permission.AD_ID` | **The ad SDK** (`play-services-ads-api` 25.6.0) | Reads the phone's advertising ID, the number ad networks use to recognize a phone | No |
| `android.permission.ACCESS_ADSERVICES_AD_ID` | **The ad SDK** (`play-services-ads-api`) | The same advertising ID through Android's own ad services | No |
| `android.permission.ACCESS_ADSERVICES_ATTRIBUTION` | **The ad SDK** (`play-services-ads-api`) | Lets Android report which ad led to an install or an action | No |
| `android.permission.ACCESS_ADSERVICES_TOPICS` | **The ad SDK** (`play-services-ads-api`) | Reads the general interest topics Android picks for the user, to choose ads | No |
| `android.permission.ACCESS_NETWORK_STATE` | **The ad SDK**: new since we installed it. Unity writes the line, and Google's library asks for it too | Checks if the phone is online | No |
| `android.permission.WAKE_LOCK` | **The ad SDK**, through `play-services-measurement-sdk-api` and AndroidX WorkManager | Keeps the phone awake for a moment to finish background work | No |
| `android.permission.FOREGROUND_SERVICE` | **The ad SDK**, through AndroidX WorkManager (`work-runtime` 2.7.0) | Lets a long background job run. Our game starts none | No |

## Other entries the ad SDK added

They are not permissions, but they came with the SDK and are in our app now.

| Entry | From | What it is |
| --- | --- | --- |
| `meta-data` `com.google.android.gms.ads.APPLICATION_ID` | The plugin, from **Google Mobile Ads Settings** | The AdMob app ID. Ours is Google's sample ID |
| `activity` `AdActivity` | `play-services-ads-api` | The full-screen window that shows the ad |
| `activity` `NotificationHandlerActivity`, `OutOfContextTestingActivity` | `play-services-ads-api` | Google's internal screens |
| `activity` `GoogleApiActivity`, `HsdpShimActivity` | `play-services-base`, `com.google.android.play:hsdp` | Google Play services' own screens |
| `provider` `MobileAdsInitProvider`, `service` `AdService` | `play-services-ads-api` | Start the SDK and its background work |
| `meta-data` `OPTIMIZE_INITIALIZATION`, `OPTIMIZE_AD_LOADING`, `gms.version`, `UNITY_VERSION` | The SDK and the plugin | SDK settings and versions |
| `queries` (browser, custom tabs, calendar, SMS, phone, `com.android.vending`) | `play-services-ads-api`, `hsdp` | Lets the SDK see if the phone has an app that can open an ad's link |
| WorkManager services and receivers (`androidx.work…`), its startup entry, Room's `MultiInstanceInvalidationService` | AndroidX libraries the SDK uses | Run the SDK's background jobs |
| `uses-library` `android.ext.adservices`, `org.apache.http.legacy` | AndroidX ads library, the plugin | Optional system libraries |

## What we do not ask for

- `SCHEDULE_EXACT_ALARM` / `USE_EXACT_ALARM`: "around the same time tomorrow" does not need an exact alarm. *Schedule at exact time* stays off in the Mobile Notifications settings.
- `RECEIVE_BOOT_COMPLETED`: *Reschedule on Device Restart* stays off. A phone restart drops the reminder, and the next time the player leaves the game there is a new one. WorkManager asks for this permission too, but Google's ad library removes it with `tools:node="remove"`, so it is not in our app.

## How to check it

After a Development Build for Android, in the project folder. This is the manifest that goes into the APK:

```
powershell -Command "Select-String -Path 'Library\Bee\Android\Prj\IL2CPP\Gradle\launcher\build\intermediates\packaged_manifests\debug\processDebugManifestForPackage\AndroidManifest.xml' -Pattern '<uses-permission'"
```

Who added a line is in the merger report, `Library\Bee\Android\Prj\IL2CPP\Gradle\launcher\build\outputs\logs\manifest-merger-debug-report.txt`: look for the permission and read the `ADDED from […]` line under it. `[:unityLibrary]` is Unity or our own manifest, `[:unityLibrary:mobilenotifications.androidlib]` is the notifications package, `[com.google.android.gms:…]` and `[:unityLibrary:GoogleMobileAdsPlugin.androidlib]` are the ad SDK. Do not take the list itself from the report: it also names permissions that were removed.
