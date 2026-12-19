# Shader Master

I build interactive graphics experiments in Unity. This repository brings together my work on gesture controls, GPU painting, ray marching and lighting.

**Unity 6** · **Universal Render Pipeline** · **Shader Graph** · **HLSL** · **C#**

## Webcam interaction

In [Webcam Black and White](Assets/Scenes/Webcam%20Black%20and%20White.unity), waving one hand turns the live camera feed grayscale. Hold still and the color returns.

[WebcamFeed.cs](Assets/Webcam/WebcamFeed.cs) displays the camera feed on a Unity `RawImage`. [WebcamHandTracker.cs](Assets/Webcam/WebcamHandTracker.cs) uses MediaPipe to follow the wrist and detect changes in horizontal direction. Each detected wave activates the [grayscale shader](Assets/Webcam/Webcam%20Grayscale.shadergraph) for **0.7 seconds**.

## Shader studies

### GPU paintbrush

A [C# controller](Assets/UnityShadersBible/Chapter%203/brush/BrushController.cs) casts a ray from the cursor onto a mesh and converts the UV coordinates at the hit point into pixels on a 512 × 512 render texture. The [compute shader](Assets/UnityShadersBible/Chapter%203/brush/brush.compute) uses `smoothstep` to soften the brush edge and `lerp` to blend the stroke with the existing color.

### Ray-marched lemon

In [Shader Graph](Assets/UnityShadersBible/Chapter%203/Ray%20marching/Ray%20marching.shadergraph), the **Edge** parameter sets the height of a cutting plane. A [custom HLSL function](Assets/UnityShadersBible/Chapter%203/Ray%20marching/RayMarching.hlsl) clips the lemon above that plane and marches a ray from the camera to find the cut surface. It uses the hit position to map the pulp and rind onto the exposed slice.

### Lighting and effects

- [Billboarding](Assets/UnityShadersBible/Chapter%201/billboardEffect/BillBoardEffect.shader) uses the camera’s orientation to turn a mesh toward the viewer.
- [Custom lighting](Assets/UnityShadersBible/chapter%202/Custom%20light) explores Lambert diffuse shading, Blinn–Phong highlights and GGX reflections.
- [Procedural lightning](Assets/UnityShadersBible/Chapter%204/lighting/Materials/HLSL/CustomBolt.hlsl) uses time, noise and UV coordinates to animate a bolt.

## Try it in Unity

Add the repository folder to Unity Hub and open it with **Unity 6000.6.12f1**. Once the packages load, open a scene from the Project window and press **Play**.

| Scene | What to try |
| --- | --- |
| [Webcam Black and White](Assets/Scenes/Webcam%20Black%20and%20White.unity) | Allow camera access. When the overlay says **Hand tracked**, wave from side to side. |
| [Webcam Scene](Assets/Scenes/Webcam%20Scene.unity) | Watch the tracking status change while the video stays in color. |
| [compute shader](Assets/UnityShadersBible/Chapter%203/compute%20shader/compute%20shader.unity) | Hold the left mouse button and drag over the quad. Select **Quad** to adjust brush color, radius and softness. |
| [ray marching](Assets/UnityShadersBible/Chapter%203/Ray%20marching/ray%20marching.unity) | Select [lemon.mat](Assets/UnityShadersBible/Chapter%203/Ray%20marching/lemon.mat) and change **Edge** in the Inspector to move the cut. |

The webcam scenes use the included [MediaPipe Unity plugin](Packages/com.github.homuler.mediapipe) and [hand tracking model](Assets/Webcam/hand_landmarker.bytes). The paintbrush requires a GPU that supports compute shaders.

## Credits

I made the [chapter studies](Assets/UnityShadersBible) while working through *The Unity Shaders Bible* by Jettelly. I built the [webcam experiments](Assets/Webcam) separately to explore gesture input.
