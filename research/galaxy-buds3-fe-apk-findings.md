# Galaxy Buds3 FE APK reconnaissance — 2026-12-05

## Source inspected
- User-provided file: `Galaxy.apk`
- Package archive size: 52,170,046 bytes
- APK archive contains 4,333 entries and `classes.dex`.
- The embedded resource strings identify the device as `Galaxy Buds3 FE`, model `SM-R420`.

## Samsung component and message names observed
The DEX string table contains these names (names only; they are not a complete protocol specification):

- `Gemstone_BluetoothSocketConnector`
- `Gemstone_BluetoothManager`
- `Gemstone_MsgSetTouchpadOption`
- `Gemstone_MsgNoiseControlsUpdate`
- `Gemstone_MsgSetTouchAndHoldNoiseControls`
- `Gemstone_MsgEqualizeCustom`
- `Gemstone_MsgStatusUpdated`
- `Gemstone_MsgExtendedStatusUpdated`
- `Gemstone_MsgUniversalAcknowledgement`
- `Gemstone_MsgVersionInfo`
- `Gemstone_MsgVersionInfoLong`
- `Gemstone_RedirectMsgSetAmbientMode`
- `Gemstone_RedirectMsgSetEqualizerType`
- `Gemstone_RedirectMsgSetNoiseReduction`
- `Gemstone_RedirectMsgSetTouchpadOption`
- `Gemstone_RedirectMsgLockTouchpad`
- `Gemstone_RedirectMsgNoiseControls`
- `Gemstone_RedirectMsgNoiseReductionLevel`
- `Gemstone_RedirectMsgAmbientSoundLevel`
- `Gemstone_RedirectMsgCustomizeSound`
- `Gemstone_RedirectMsgSimple`

## Settings vocabulary observed
The DEX string table also contains:
- `touchpadOptionLeft`, `touchpadOptionRight`
- `noiseReduction`, `noiseReductionLevel`
- `noiseControlsAdaptive`, `noiseControlsAmbient`, `noiseControlsAnc`, `noiseControlsOff`
- `LOCK_TOUCHPAD`, `SET_TOUCHPAD_OPTION`
- `EQUALIZER`, `EQUALIZER_STATUS`, `equalizerMode`
- `EQUALIZER_DETAIL_A_BASS_BOOST`, `EQUALIZER_DETAIL_B_SOFT`, `EQUALIZER_DETAIL_C_DYNAMIC`, `EQUALIZER_DETAIL_D_CLEAR`, `EQUALIZER_DETAIL_E_TREBLE_BOOST`, `EQUALIZER_DETAIL_F_NORMAL`, `EQUALIZER_DETAIL_G_CUSTOM`
- `AMBIENT_SOUND`, `AMBIENT_SOUND_LEVEL`, `AMBIENT_SOUND_VOLUME_LEFT`, `AMBIENT_SOUND_VOLUME_RIGHT`, `AMBIENT_SOUND_TONE`, `AMBIENT_DURING_CALLS`

## What this proves — and what it does not
This is strong evidence that Samsung's Buds3 FE manager contains code paths for the listed setting categories. It does **not** reveal the numeric message IDs, serialization schema, field numbers, checksums, request/acknowledgement sequence, or whether every setting is writable on every firmware revision.

The APK is an Android application package, not a ready-made Windows library. This project will use the findings to guide a clean-room, documented compatibility implementation; it will not copy or redistribute Samsung's proprietary application code or resources.

## Safe implementation policy
1. Keep device-write actions disabled until the exact payload and acknowledgement have been independently verified against a physical SM-R420.
2. Clearly label UI-only preferences as local preferences; never imply they were stored in the earbuds.
3. Parse and display only battery/status values whose frame layout is supported by observed packets and tests.
4. Add protocol tests using captured, anonymized frames before enabling any write operation.
5. Preserve a diagnostics export that records connection state, software version, and test outcomes without exposing unnecessary device identifiers.

## Next reverse-engineering tasks
- Inspect the relevant DEX class bytecode and enum/parcel definitions for exact message identifiers and field serialization.
- Compare the Android Bluetooth socket setup and framing with this project's RFCOMM transport.
- Capture controlled read/write sessions with a physical Buds3 FE, recording acknowledgements and resulting status updates.
- Validate each feature independently: touch options, lock touchpad, noise mode, ambient level, and EQ preset/custom EQ.
