# External display on iOS

The dedicated display uses the iOS 27 scene accessory API when available. Earlier systems retain mirroring.

Connect with Control Center → Screen Mirroring before pressing Play. Under Graphics → Display, **Auto** selects the TV resolution when it detects a receiver. **TV** forces the separate 16:9 settings and shorter queue. **Device** keeps rendering locally. The TV setting defaults to 1920×1080 and has its own saved resolution.

When iOS supplies an external scene, the TV receives the Metal picture and the device keeps the controls. Look for “Playing on external display” on the device and “external Metal output” in log.txt. A receiver that only mirrors continues to show the device screen. Connecting or disconnecting during gameplay moves the picture, preserving its aspect until the next launch. AirPlay and the receiver can still add latency.
