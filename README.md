# ContactGuard — Yalnız Kontaktlar

Android app that lets only your saved contacts call you. Calls from any other number
are rejected before the phone rings: no ringtone, no screen, no notification.

**Platform:** Android 10 (API 29) or newer. iOS does not allow apps to reject calls.

## How it works

The app registers a system `CallScreeningService` and asks to hold the
**call screening role**. For each incoming call Android asks the service what to do:

| Caller | Result |
| --- | --- |
| Number saved in contacts | Rings normally |
| Number not in contacts | Rejected silently |
| Hidden / private number | Rejected (can be turned off) |
| Same unknown number again within 3 min | Let through, if "Allow repeated calls" is on |

If contacts permission is revoked, the app lets every call through instead of blocking
everyone. Any unexpected error also lets the call through.

The decision logic lives in `CallDecider.kt` and has no Android dependencies, so it is
covered by plain JVM unit tests.

## Install

1. Download `ContactGuard-<version>.apk` from the latest GitHub release or the
   workflow artifacts.
2. Open it on the phone. Allow "Install unknown apps" for the browser/file manager when asked.
3. Open **Yalnız Kontaktlar**, then:
   - tap **Zəng yoxlama tətbiqi kimi seç** and confirm,
   - tap **Kontaktlara icazə ver** and allow.
4. The card turns green: protection is on.

On some phones (Xiaomi, Huawei, Oppo) also allow the app to run in the background /
disable battery optimisation for it.

## Build

Requirements: JDK 17, Android SDK 35.

```bash
./gradlew testDebugUnitTest     # unit tests
./gradlew assembleRelease       # app/build/outputs/apk/release/app-release.apk
```

### Release signing

The release build is signed with the key from these environment variables:

| Variable | Meaning |
| --- | --- |
| `SIGNING_STORE_FILE` | path to the `.jks` keystore |
| `SIGNING_STORE_PASSWORD` | keystore password |
| `SIGNING_KEY_ALIAS` | key alias |
| `SIGNING_KEY_PASSWORD` | key password |

Without them the release APK is signed with the debug key. In GitHub Actions the keystore
comes from the repository secret `SIGNING_KEY_BASE64` (base64 of the `.jks`) plus the three
password/alias secrets above. Keep the same key for every release, otherwise Android will
refuse to update the installed app.

## Project layout

```
app/src/main/java/com/knownns/contactguard/
  CallDecider.kt                    decision rules (pure Kotlin)
  ContactsOnlyScreeningService.kt   system call-screening entry point
  GuardStore.kt                     settings + blocked-call history
  MainActivity.kt
  ui/MainScreen.kt, ui/Theme.kt     Jetpack Compose UI
app/src/test/...                    unit tests
.github/workflows/build.yml         CI: tests, signed APK, GitHub release on v* tags
```

## Privacy

Contacts are read only on the device to check incoming numbers. The app has no internet
permission and sends nothing anywhere.
