# Android permissions

Every permission in the final merged manifest of Battle Forge (`com.edenalan.battleforge`), who added it and why.

**Checked on:** 2026-12-27, Unity 6000.6.7f1, Development Build, against the merger report (command below).

| Permission | Who added it | Why | Does the player see a question? |
| --- | --- | --- | --- |
| `android.permission.INTERNET` | Unity, because our Unity Gaming Services packages use the network | Sign-in, Cloud Save, Remote Config and Analytics | No |
| `android.permission.VIBRATE` | **Our game**, in `Assets/Plugins/Android/AndroidManifest.xml` | Haptics. We call `Vibrator` through JNI (Java Native Interface), so Unity cannot see that we need it and we add the line ourselves | No |
| `android.permission.POST_NOTIFICATIONS` | The package `com.unity.mobile.notifications` 2.5.0 | The return reminder | Yes, on Android 13+, only after a Yes to our own question |
| `com.edenalan.battleforge.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | The AndroidX Core library, which comes with Unity's GameActivity | Internal: keeps other apps from sending messages to receivers that our app registers while it runs. It gives the game no access to anything | No |

## What we do not ask for

- `SCHEDULE_EXACT_ALARM` / `USE_EXACT_ALARM`: "around the same time tomorrow" does not need an exact alarm. *Schedule at exact time* stays off in the Mobile Notifications settings.
- `RECEIVE_BOOT_COMPLETED`: *Reschedule on Device Restart* stays off. A phone restart drops the reminder, and the next time the player leaves the game there is a new one.

## How to check it

After an Android build, in the project folder:

```
powershell -Command "Select-String -Path 'Library\Bee\Android\Prj\IL2CPP\Gradle\launcher\build\outputs\logs\manifest-merger-*-report.txt' -Pattern '^uses-permission#' -Context 0,1"
```

Each `uses-permission#…` line is a permission, and the `ADDED from […]` line under it names who added it: `[:unityLibrary]` is Unity or our own manifest, `[:unityLibrary:mobilenotifications.androidlib]` is the notifications package, `[androidx.core:core:…]` is AndroidX.
