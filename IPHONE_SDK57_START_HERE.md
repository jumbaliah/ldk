# Long Drive King 1.9.1 - SDK 57 iPhone test

## Why this replacement exists

Your current iPhone's Expo Go rejects Expo SDK 54. This ZIP upgrades **only LDK** to Expo 57, React Native 0.86, and React 19.2.3. The existing gameplay, UI, game state, original art, and `ldk-v16-state` local save key are preserved.

## Windows CMD - first clean install

1. Stop the old Metro server in its terminal (`Ctrl+C`).
2. Back up `C:\Users\jumba_ypy52d\ldk` or rename it to `ldk-backup-1.9.0`.
3. Extract the ZIP's `ldk` folder to `C:\Users\jumba_ypy52d\ldk`.
4. Open a NEW CMD terminal and run:

```cmd
cd C:\Users\jumba_ypy52d\ldk
node -v
npm install
npx expo install --fix
npx expo install --check
npm run full
npx expo start --tunnel --clear
```

**Use `npm install` on the first run** because this source ZIP intentionally does not include the stale SDK 54 `package-lock.json`. `npm install` generates the correct new lockfile. **After that**, future clean installs can use `npm ci` when the resulting lockfile is retained and committed.

Or run `MIGRATE_FROM_1.8.1.cmd` once and then `START_IPHONE.cmd`.

## Node 24.13.0 Windows crash

If you see `Assertion failed: !(handle->flags & UV_HANDLE_CLOSING)`, use a portable Node.js 22 x64 ZIP in `ldk\.tools\node22` and run in an LDK-only CMD window:

```cmd
cd C:\Users\jumba_ypy52d\ldk
set "PATH=%CD%\.tools\node22;%PATH%"
node -v
npm install
npx expo install --fix
npm run full
npx expo start --tunnel --clear
```

Use Node 22.13 or newer. **Do not modify Windows' global Node installation or permanent PATH.** GolfDock can continue using its current Node 24. `.tools` is ignored by Git.

## Account / connectivity

Sign into the same Expo account on the iPhone Expo Go app and computer (`npx expo whoami`). Expo Go must support SDK 57. Tunnel mode may require installing `@expo/ngrok` when prompted; it should not be installed globally unless you want to.

If needed, test Safari on your iPhone with the local Metro URL `/status` when using LAN mode. Ensure your project does not connect to an old Metro instance in a different folder.

## What to verify on the phone

- Home loads with original arcade art, and the Tee Off action responds.
- Start meter, strike, flight completes, result screen displays.
- Swing again three times, no blocking ad (native ad SDK purposely absent).
- Buy an upgrade, open world select and locker, navigate back.
- Quit Expo Go and reopen LDK: coins, shots and upgrades persist.
- Power-cycle/background during meter and flight; ensure no unresponsive screen or duplicate coins.
- Confirm smaller and larger text scales / iPhone safe area are usable.

## What this does NOT claim

No native iPhone run, Metro JavaScript bundle, fresh `npm install`, `npx expo-doctor` or real-device performance could be executed by the authoring environment: it cannot contact npm registry. The package and deterministic source tests were verified offline, not the installed SDK 57 runtime. **This is the specific migration you need in order to reach device verification, not proof the game is store-ready.**

Ads require a custom native development build and valid IDs/consent flows, not Expo Go. `.env.example` keeps ID placeholders; no secrets are needed for this offline test. Do not activate monetization in Expo Go.

## Updated animation testing
See `ANIMATION_PASS_1.9.1.md`; the iPhone 1.9.0 is proven to open but 1.9.1 is still unverified.
