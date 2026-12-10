# Play Console — Data safety answers for Chroma Hide

What the app actually does (checked in code):

- **Solo play** sends nothing off the device. Settings (volume, sensitivity, quality, role) live in local `PlayerPrefs`.
- **Online play (WITH FRIENDS)** uses Unity Gaming Services: Authentication (anonymous sign-in only), Multiplayer
  Services sessions (Lobby) and Relay. The host creates a private session, friends join by code. The only
  user-entered text is an optional display name, stored as a Lobby player property visible to the room members.
- No ads, no in-app purchases, no analytics SDK, no advertising ID (the merged manifest has only `INTERNET` and
  `ACCESS_NETWORK_STATE`).
- Matchmaker, Unity Analytics, Unity Ads and Unity IAP are not used.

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
| Location | Approximate location | Yes | No | No | App functionality, Analytics |
| Personal info | User IDs | Yes | Yes | No | App functionality, Account management |
| Personal info | Name (display name / nickname) | Yes | No | Yes | App functionality |
| App activity | Other actions | Yes | No | No | App functionality, Analytics |
| App info and performance | Diagnostics | Yes | No | No | Analytics |
| App info and performance | Other app performance data | Yes | No | No | Analytics |

Other answers:

- Data encrypted in transit: **Yes**.
- Users can request deletion: **Yes**, through the contact address in the privacy policy (`docs/privacy-policy.html`). The game does not show the
  anonymous player ID today; adding a Player ID line to Settings would make deletion requests easier to action.
- Advertising ID: **not used**. Financial info, contacts, photos, audio, health: **not collected**.
- Not directed to children under 13.

This is a reading of Unity's SDK tables and Google's definitions, not legal advice. Re-check Unity's pages before
each submission, and update this file if the game ever adds ads, analytics, purchases or accounts.
