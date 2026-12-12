# Wave/Particle Demo

This repository contains Unity standalone assets and an example scene that demonstrate how to build and recreate the wave and particle simulations used in a series of VRChat worlds published by K_Cat (KilkennyCat).
Unlike the VRChat version of this repository, the scripts here use C# and don't require the VRChat SDK or UdonSharp (U#).

## Technical notes:
Because VRChat world projects don't allow GPU compute shaders, most assets included here were built using a lesser-known approach called a Custom Render Texture (CRT).
This technique lets numerical solutions run on the GPU. The output is passed directly to rendering shaders as a render texture without requiring data to pass through the CPU. In most cases, a CRT performs the compute, and its output texture feeds into another custom display shader. 

One benefit is that, like a compute shader, the CRT can be run selectively, updating only when required, not every frame. This results in a very efficient model that allows these simulations to run on mobile devices and standalone VR headsets. 

This project uses the Unity Built-in Render Pipeline. In a separate project, I have also ported these assets to the Universal Render Pipeline to support VR/XR URP platforms such as BasisVR and Somnium Space.

The repository currently contains two pre-configured demonstration scenes: ParticleDemo and WaveDemo. The two scenes illustrate how to build separate particle and wave simulations.

## Prerequisite

Start a new UNITY project using the Built-in render pipeline, and add TextMeshPro, as the demo UI uses it.
Note: the demo project was built with Unity 6000.3.30f1

## Usage

With the project established, clone this repository into the Assets folder.

Once the new assets are imported, two scenes should be available in the repository's scenes folder:
- WavePanel: This contains an example of the 'trippy' wave interference panel as used in some of my worlds. The simulation uses a custom render texture to calculate the real and imaginary components of a wave interference pattern in a single pass. A custom fragment shader then displays the output texture, scrolling the phase to create the illusion of wave motion.
- 
![Double Slit Wave Pattern](https://github.com/SimulCat/simulcat.github.io/blob/main/phasedemo/waveamber.gif)
- ParticlePanel: This simulation comprises two overlaid quantum scattering simulations generated from the same quantum scattering model.
  1. A particle scattering simulation that operates in two modes, pulsed and continuous.
  2. A probability density overlay.
![Double Slit Particle Pattern](https://github.com/SimulCat/simulcat.github.io/blob/main/particledemo/particleblue.gif)
