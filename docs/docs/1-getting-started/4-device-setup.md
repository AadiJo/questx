---
title: Headset Setup
---
# Headset Setup

This page covers everything you need to prepare a Quest headset for QuestX: enabling Developer Mode, applying the required system settings, and installing the QuestX app.

## Prerequisites

Before applying the settings, you need to:

1. **Complete the initial Quest setup** (Meta account, guardian boundaries, system tutorials) if this is a brand-new headset
2. **Enable Developer Mode** on the headset — see below

### Enable Developer Mode

Developer Mode is required by both the setup page and the manual procedure. You only need to do this once per headset.

#### Requirements

- A [Meta Developer Account](https://developers.meta.com/sign-up/) (free, must be verified at [developers.meta.com/manage/verify](https://developers.meta.com/manage/verify/))
- The **Meta Horizon** mobile app installed on a phone paired with your Quest
- A USB-C data cable (the cable that ships with the Quest works)

#### Steps

1. Open the **Meta Horizon** app on your phone
2. Tap the **headset icon** in the toolbar
3. Tap your paired headset at the top of the screen
4. Tap **Headset Settings → Developer Mode**
5. Toggle Developer Mode **On**
6. Restart your Quest headset for the change to take effect

For the official walkthrough (with screenshots and a video), see [Enable developer mode on your headset](https://developers.meta.com/horizon/documentation/android-apps/enable-developer-mode/#enable-developer-mode-on-your-headset) on the Meta developer docs.

#### Authorize USB Debugging

After enabling Developer Mode, connect the Quest to your computer with a USB-C data cable. When prompted inside the headset, select **Always allow from this computer** to authorize USB debugging. This lets the setup page, ADB, and Meta Quest Developer Hub communicate with the headset.

<img src="/img/headset-setup/always_allow.webp" alt="Always allow from this computer prompt on the Quest" width="800"/>

## Apply the Headset Settings

QuestX needs the same headset settings as QuestNav, so QuestNav's setup page can apply them:

1. Keep the Quest connected to your computer over USB
2. Open [setup.questnav.gg](https://setup.questnav.gg/) in a browser
3. Follow the on-screen prompts

The page applies the required system settings (Wi-Fi, Bluetooth, Guardian, power, screen timeout) and installs two apps:

- **[QuestNav KeepAwake](https://github.com/QuestNav/QuestNavKeepAwake)**: a companion app that keeps the Quest from sleeping during operation. The Quest 3 and 3S sleep timers cannot be disabled through normal Android settings, so KeepAwake holds a wake lock and signals the headset that it is being worn. It starts on boot and runs in the background.
- **QuestNav**: not needed for QuestX. It serves its web interface on the same port as QuestX (5801), so remove it with `adb uninstall gg.QuestNav.QuestNav`.

## Install QuestX

QuestX has no published releases. Build the APK as described in [Development Setup](../development/development-setup), then install it over USB:

```
adb install <path-to-apk>
```

## Next Steps

With the Quest configured and QuestX installed, proceed to [Mounting](./mounting) to learn how to attach the headset to your robot.

:::note Need to set up a headset by hand?
The manual procedure (configuring system settings yourself and installing the APK via ADB, MQDH, or SideQuest) lives in [Development → Manual Headset Setup](../development/manual-setup). It is preserved for reference and edge cases.
:::
