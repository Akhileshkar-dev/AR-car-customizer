# AR Car Customizer — Audi R8

An interactive Augmented Reality (AR) vehicle customizer application built using Unity 6 and AR Foundation for Android devices.

## Features
- **AR Plane Detection & Tap-to-Place**: Reliable surface scanning and grounded vehicle placement on detected horizontal AR surfaces.
- **One-Finger Drag-to-Move**: Smooth, ground-preserving repositioning of the placed vehicle across the floor.
- **Centered Pinch-to-Scale**: Smooth two-finger zoom scaling outward symmetrically from the vehicle's geometric center while maintaining ground contact.
- **In-Place Showroom Rotation**: Dedicated UI rotation button smoothly turning the vehicle around its true vertical center.
- **Wheel Customization**: 6 distinct rim geometries with custom material finishes (Style 1: Factory Silver, Style 2: Dark Gunmetal, Style 3: Polished Chrome, Style 4: Matte Bronze, Style 5: Champagne Gold, Style 6: Multi-Spoke).
- **Body Paint Customization**: Real-time exterior car paint color selection (Pink, Red, Blue, Green, Yellow, Black, White).
- **Body Texture Customization**: High-resolution material finishes including Carbon Fiber, Titanium, Forged Carbon, Matte Black, and Brushed Aluminium.
- **Body Customization**: Dynamic spoiler and bumper styling options.
- **Info & Capture**: Vehicle specifications panel and AR screenshot capture.
- **Complete Restore-to-Default**: Non-destructive reset restoring position, scale, rotation, default pink color, Rim Style 1, and default textures in-place.

## Project Structure
- `Assets/`: Scenes, 3D models (Audi R8 FBX, Rims), Materials, Shaders, Textures, and C# Scripts.
- `Packages/`: Unity Package Manager manifest and dependencies (AR Foundation, XR Core Utilities, Universal RP, Input System).
- `ProjectSettings/`: Unity project configuration and quality/graphics settings.
