# Galaxy Buds3 FE Bluetooth protocol notes

This project uses the documented, hardware-verified read protocol for Galaxy Buds3 FE. It does not claim that every control opcode is verified.

## Hardware-verified read path

Reference: [MasimbaTakudzwa/galaxy-buds-menubar](https://github.com/MasimbaTakudzwa/galaxy-buds-menubar), especially its [PROTOCOL.md](https://github.com/MasimbaTakudzwa/galaxy-buds-menubar/blob/main/PROTOCOL.md) and [BudsStatus.swift](https://github.com/MasimbaTakudzwa/galaxy-buds-menubar/blob/main/Sources/BudsProtocol/BudsStatus.swift).

- Transport: Classic Bluetooth RFCOMM, Samsung GEARMANAGER service UUID `2e73a4ad-332d-41fc-90e2-16bef06523f2`; the upstream project reports SDP channel 27.
- Frame: `FD | length(2, LE) | message ID | payload | CRC16/XMODEM(2, LE) | DD`.
- Length is the low 10 bits of the 2-byte length header and counts message ID + payload + CRC.
- CRC-16/XMODEM is calculated over message ID + payload.
- RFCOMM is a byte stream; reads can contain partial or multiple frames.

### Verified battery fields

Offsets below are relative to the decoded message payload:

| Message | Left | Right | Case |
|---|---:|---:|---:|
| `0x60` STATUS_UPDATED | `p[1]` | `p[2]` | `p[6]` |
| `0x61` EXTENDED_STATUS_UPDATED | `p[2]` | `p[3]` | `p[7]` |

A value of 0 means that component was not reported (for example, the case while the buds are outside it). This application displays unavailable values as “לא זמין”; it never fabricates percentages.

The upstream author reports that the left/right/case values were compared with the phone readings on real Buds3 FE hardware. This application has not yet been physically tested against the user's own headset.

## Windows reference implementation reviewed

[Kaandonmez/BluetoothBatteryMonitor](https://github.com/Kaandonmez/BluetoothBatteryMonitor) contains a Windows 10/11 C# RFCOMM battery provider and parser tests. It is useful as a Windows implementation reference. Its generic Galaxy Buds packet offsets and request path are not identical to the dedicated Buds3 FE captures above, so this project does not copy those offsets blindly.

## Controls: not yet hardware-confirmed

The upstream Buds3 FE notes list `0x79` (noise control) and `0x86` (EQ) as candidate opcodes, with value mappings still awaiting hardware confirmation. They are experimental only. ANC mode readback, EQ write/readback, touch remapping, ear-detection and case-open detection are not claimed as working here.

## Attribution

Protocol facts and Buds3 FE-specific offsets are credited to the references above. The parser in this repository is an independent C# implementation; no upstream app UI or binary is bundled.
