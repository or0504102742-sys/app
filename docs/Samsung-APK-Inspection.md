# Samsung APK inspection notes (Buds2 Manager + Galaxy Wearable)

Date: 2026-12-03

These notes record static inspection of the two APK files supplied in the conversation:
- Galaxy Wearable (Samsung Gear)
- Galaxy Buds2 Manager

This is an inventory of symbols and identifiers found in the APK DEX files. It is not proof that Buds2 commands are compatible with Galaxy Buds3 FE. Do not send guessed control packets to a connected headset.

## Findings in Galaxy Buds2 Manager

The DEX strings include the accessory service UUID:

`2e73a4ad-332d-41fc-90e2-16bef06523f2`

Accessory-specific class names and message types found include:

- `com.samsung.accessory.hearablemgr.core.service.message.MsgNoiseControls`
- `MsgNoiseControlsUpdate`
- `MsgNoiseControlsWithOneEarbud`
- `MsgSetEqualizerType`
- `MsgSetTouchAndHoldNoiseControls`
- `RedirectMsgNoiseControls`
- `RedirectMsgSetEqualizerType`
- `RedirectMsgTouchAndHoldNoiseControls`

UI/controller symbols found include:

- `TouchControlController`
- `TouchController`
- `NoiseControlsWithOneEarbudController`
- `DoubleTapSideController`
- `EqualizerActivity`
- `TouchAndHoldActivity`
- `CardNoiseControls`

Settings/state symbols found include:

- `noiseControlsAnc`, `noiseControlsAmbient`, `noiseControlsOff`
- `equalizerType`, `equalizerMode`
- `leftBatteryLevel`, `rightBatteryLevel`, `cradleBatteryLevel`
- `batteryLeft`, `batteryRight`, `batteryCase`
- `ancWithOneEarbud`, `forCallTouchAndHold`

Equalizer preset symbols include Normal, Bass Boost, Soft, Dynamic, Clear, and Treble Boost.

## What this means for GalaxyBudsStudio

1. Keep the Buds3 FE-specific RFCOMM framing and battery parser separate from the Buds2 implementation.
2. Treat the UUID as a useful discovery/connection clue, not as proof of protocol compatibility.
3. The APK reveals useful feature/message class names, but DEX string extraction alone does not reveal complete message serialization, payload layouts, or numeric command IDs.
4. Do not enable ANC, EQ, or touch-control writes based only on these names. First recover the exact message encoding and verify it against a Buds3 FE device.
5. Battery reporting should continue to use the separately documented Buds3 FE status-frame offsets; do not substitute Buds2 field layouts.

## Next engineering steps

- Decompile the relevant Buds2 message classes and trace their constructors/serialization methods to identify message IDs and payload encoding.
- Compare those message structures with the Buds3 FE protocol implementation and the upstream Buds3 FE captures.
- Implement only commands whose packet format is understood.
- Add captured request/response fixtures and parser tests before enabling any write operation in the UI.
- Validate every feature against the physical Buds3 FE, including reconnection and state read-back.

## Safety and compatibility boundary

The supplied Buds2 Manager APK targets a different product generation. Its UI features and symbol names are useful research leads, not a compatibility guarantee. The Galaxy Wearable APK is a companion/device-management application and should not be mistaken for the Buds3 FE manager's complete device protocol implementation.


## Additional inspection: Galaxy Buds3 FE Manager APK supplied later

The newly supplied APK filename identifies package `com.samsung.accessory.pearlmgr`, version `8.5.26070351`. Its DEX contains the model/flavor strings `FLAVOR_MODEL: pearl`, `BuildConfig.FLAVOR_model :pearl`, and a number of `Pearl_`-prefixed implementation symbols. It also explicitly contains product strings for Galaxy Buds3 FE, Galaxy Buds3, and Galaxy Buds3 Pro. This is much stronger evidence that this is the relevant Samsung manager family than the earlier Buds2 Manager APK.

### More specific implementation symbols found

- Noise reduction / ambient: `Pearl_RedirectMsgSetNoiseReduction`, `Pearl_RedirectMsgNoiseControls`, `Pearl_MsgNoiseControlsUpdate`, `Pearl_RedirectMsgSetAmbientMode`, `Pearl_RedirectMsgAmbientSoundLevel`
- Touchpad: `Pearl_RedirectMsgSetTouchpadOption`, `Pearl_SetTouchpadOption`, `Pearl_RedirectMsgTouchAndHoldNoiseControls`, `Pearl_TouchControlController`
- Equalizer: `Pearl_RedirectMsgSetEqualizerType`, `Pearl_EqualizerActivity`, `Pearl_SoundCraftEqualizerDetailActivity`
- Battery/state: `leftBatteryLevel`, `rightBatteryLevel`, `cradleBatteryLevel`, `batteryLeft`, `batteryRight`, `batteryCase`
- Message/event names include `NOISE_REDUCTION_MODE_UPDATE`, `MSG_ID_NOISE_CONTROLS_UPDATE`, `TOUCH_UPDATED`, `MSG_ID_STATUS_UPDATED`, `EQUALIZER_TYPE_UPDATED`, `AMBIENT_SOUND_UPDATED`, `LOCK_TOUCHPAD_UPDATED`, and `EXTENDED_STATUS_UPDATED`.

The APK also contains the same accessory service UUID:
`2e73a4ad-332d-41fc-90e2-16bef06523f2`.

### Engineering conclusion

This APK is now the primary Samsung reference for the project. It gives us model-family-specific class names, feature names, and event names for the exact Buds3 FE manager family. However, the current inspection extracted DEX strings and symbols only. It did not yet recover the numeric message IDs, exact serialized payload layouts, or all validation/acknowledgement rules. Those must be obtained by decompiling the relevant classes and tracing their serialization/dispatch methods before implementing writes in the Windows app.

The separately supplied Galaxy Wearable APK includes product catalog strings for Galaxy Buds3 FE and the same UUID, but appears to be the broader companion application; the pearl manager APK is the more relevant source for feature control.

Do not treat symbol names or UI labels as proof that a command has been correctly implemented. Keep the Buds3 FE-specific protocol and battery parsing isolated, and verify every write/read-back against a physical headset.
