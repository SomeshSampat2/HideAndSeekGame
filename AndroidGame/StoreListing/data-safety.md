# Play Console — Data safety answers for Chroma Hide

What the app actually does (checked in code):

- **Solo play** runs on the device. Settings (volume, sensitivity, quality, role) and the round counters that pace
  ads live in local `PlayerPrefs`. The only network traffic in solo is the ad service below.
- **Ads** are served by Google AdMob through the Google Mobile Ads Unity plugin 11.7.0 (Google Mobile Ads SDK
  25.5.0) with Google's User Messaging Platform (UMP 4.0.0). A full-screen interstitial is requested after every
  2 multiplayer rounds or every 3 solo rounds, at the results screen. Ads are initialised only after the UMP
  consent flow allows ad requests.
- **Online play (WITH FRIENDS)** uses Unity Gaming Services: Authentication (anonymous sign-in only), Multiplayer
  Services sessions (Lobby) and Relay. The host creates a private session, friends join by code. The only
  user-entered text is an optional display name, stored as a Lobby player property visible to the room members.
- No in-app purchases and no analytics SDK of our own. The merged manifest requests `INTERNET` and
  `ACCESS_NETWORK_STATE`, plus the permissions merged from the Google Mobile Ads SDK:
  `com.google.android.gms.permission.AD_ID`, `ACCESS_ADSERVICES_AD_ID`, `ACCESS_ADSERVICES_ATTRIBUTION`,
  `ACCESS_ADSERVICES_TOPICS`, `WAKE_LOCK` and `FOREGROUND_SERVICE`.

## Google Mobile Ads SDK disclosures (version 25.5.0, as of December 2026)

From <https://developers.google.com/admob/android/privacy/play-data-disclosure>:

| SDK data | Play category | Collected | Shared | Ephemeral | Purposes |
| --- | --- | --- | --- | --- | --- |
| IP address, may be used to estimate general location | Location > Approximate location | Yes | Yes | No | Advertising or marketing; Analytics; Fraud prevention, security, and compliance |
| User product interactions (app launch, taps, video views) | App activity > App interactions | Yes | Yes | No | Advertising or marketing; Analytics; Fraud prevention, security, and compliance |
| Diagnostic information (app launch time, hang rate, energy usage) | App info and performance > Diagnostics | Yes | Yes | No | Advertising or marketing; Analytics; Fraud prevention, security, and compliance |
| Device and account identifiers (advertising ID, app set ID) | Device or other IDs | Yes | Yes | No | Advertising or marketing; Analytics; Fraud prevention, security, and compliance |

All of it is encrypted in transit. Ad ID collection can be stopped by removing the `AD_ID` permission from the
manifest (not done here) and Limited Ads may stop its transmission. The SDK does not support user deletion
requests; users can reset or delete their advertising ID in Android settings.

## Unity's published disclosures (as of December 2026)

From <https://docs.unity.com/en-us/authentication/privacy-and-consent/google-data-safety> and
<https://docs.unity.com/en-us/mps-sdk/privacy/google-data-safety-mps-sdk>:

| Service | Data type | Collected | Shared | Ephemeral | Required | Purpose |
| --- | --- | --- | --- | --- | --- | --- |
| Authentication | Personal identifiers (anonymous player ID) | Yes | Yes (Unity and its vendors, to provide the service) | No | Yes | App functionality, account management |
| Lobby | Approximate location | Yes | No | No | Yes | App functionality |
| Lobby | Personal identifiers | Yes | No | Yes | Yes | App functionality |
| Lobby | App diagnostics | Yes | No | No | Yes | Diagnostics |
| Relay | Approximate location | Yes | No | No | Yes | Analytics, app functionality |
| Relay | Personal identifiers | Yes | No | Yes | Yes | App functionality |
| Relay | App activity | Yes | No | No | Yes | Analytics, app functionality |
| Relay | Other app performance data | Yes | No | No | Yes | Analytics, app functionality |

All of it is encrypted in transit. Authentication and Lobby offer data deletion; Relay does not.

## Suggested form entries

| Play category | Data type | Collected | Shared | Optional | Purposes |
| --- | --- | --- | --- | --- | --- |
| Location | Approximate location | Yes | Yes | No | App functionality, Analytics, Advertising or marketing, Fraud prevention, security, and compliance |
| Personal info | User IDs | Yes | Yes | No | App functionality, Account management |
| Personal info | Name (display name / nickname) | Yes | No | Yes | App functionality |
| App activity | Other actions | Yes | No | No | App functionality, Analytics |
| App activity | App interactions | Yes | Yes | No | Advertising or marketing, Analytics, Fraud prevention, security, and compliance |
| App info and performance | Diagnostics | Yes | Yes | No | Analytics, Advertising or marketing, Fraud prevention, security, and compliance |
| App info and performance | Other app performance data | Yes | No | No | Analytics |
| Device or other IDs | Device or other IDs (advertising ID, app set ID) | Yes | Yes | No | Advertising or marketing, Analytics, Fraud prevention, security, and compliance |

Other answers:

- Data encrypted in transit: **Yes**.
- Users can request deletion: **Yes**, through the contact address in the privacy policy (`docs/privacy-policy.html`). The game does not show the
  anonymous player ID today; adding a Player ID line to Settings would make deletion requests easier to action.
  Users can reset or delete their advertising ID in Android settings.
- Advertising ID: **used** by Google AdMob. Financial info, contacts, photos, audio, health: **not collected**.
- Not directed to children under 13.

This is a reading of Unity's and Google's SDK tables and Google's definitions, not legal advice. Re-check both
pages before each submission, and update this file if the game changes its ad, analytics, purchase or account setup.
