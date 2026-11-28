# Google Cloud setup for FamilyWall

FamilyWall reads Google Calendar data with OAuth (read-only). You need one Google Cloud project; every family account links to the same OAuth client.

## 1. Create the project and enable the API
1. Open https://console.cloud.google.com/ and create a project, e.g. `FamilyWall`.
2. **APIs & Services > Library** > search **Google Calendar API** > **Enable**.

## 2. OAuth consent screen
1. **APIs & Services > OAuth consent screen** (Google Auth Platform > Branding / Audience).
2. User type: **External**. App name `FamilyWall`, support email = your email.
   On **Branding**, set:
   - Application home page: `https://github.com/jacquesvg/TVClock`
   - Privacy policy link: `https://github.com/jacquesvg/TVClock/blob/main/PRIVACY.md`
   - Leave the logo and authorised domains empty (a logo triggers verification).
3. Scopes (Data access): add `.../auth/calendar.readonly`, `openid`, `email`.
4. **Audience > Publish app** so the status is **In production**.
   - In *Testing* mode refresh tokens expire after 7 days and the TV would need re-linking weekly.
   - The app is not verified; when linking, family members click **Advanced > Go to FamilyWall (unsafe)** once.

## 3. Create the OAuth client
1. **APIs & Services > Credentials > Create credentials > OAuth client ID**.
2. Application type: **Desktop app**. Name: `FamilyWall TV`.
3. Copy the **Client ID** and **Client secret** (for desktop clients Google treats the secret as non-confidential).

## 4. Link accounts from your phone/PC
1. On the TV open FamilyWall > **Settings**; it shows the setup address, e.g. `http://192.168.1.50:8080`.
2. Open that address on a phone/PC on the same Wi-Fi.
3. First time only: paste the Client ID and Client secret and save.
4. Click **Add Google account** > sign in > allow access.
5. The browser ends on a page that **cannot load** (`http://127.0.0.1/?code=...`). Copy the full address from the address bar and paste it into the setup page > **Link**.
6. Repeat step 4–5 for each family member.

Calendars appear on the TV after the next sync (default every 5 minutes, or press **Sync now** in Settings).
