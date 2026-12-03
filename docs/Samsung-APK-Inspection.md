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
