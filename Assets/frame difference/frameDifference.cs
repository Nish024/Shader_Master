using UnityEngine;
using UnityEngine.UI;

public class frameDifference : MonoBehaviour
{
    [SerializeField] private WebcamFeed webcamFeed;
    [SerializeField] private Material motionMaterial;
    [SerializeField] private RawImage displayImage;

    private RenderTexture previousFrame;
    private RenderTexture motionMask;

    private void Update()
    {

        if (webcamFeed == null) return;

        WebCamTexture webcam = webcamFeed.Webcam;
        if (webcam == null || webcam.width <= 16) return;

        // Create RenderTextures once the webcam has a real resolution
        if (previousFrame == null)
        {
            previousFrame = new RenderTexture(webcam.width, webcam.height, 0);
            motionMask = new RenderTexture(webcam.width, webcam.height, 0);
            if(displayImage != null) displayImage.texture = motionMask;
            Graphics.Blit(webcam, previousFrame); // seed the first frame
            return;
        }

        if (!webcam.didUpdateThisFrame) return;

        motionMaterial.SetTexture("_MainTex", webcam);
        motionMaterial.SetTexture("_PrevTex", previousFrame);
        Graphics.Blit(webcam, motionMask , motionMaterial);
        displayImage.texture = motionMask;

        // Compute motion mask here using `webcam` (current) and `previousFrame`,
        // then copy current frame into previousFrame:
        Graphics.Blit(webcam, previousFrame);
    }

    private void OnDisable()
    {
        if (previousFrame != null) { previousFrame.Release(); Destroy(previousFrame); }
        if (motionMask != null) { motionMask.Release(); Destroy(motionMask); }
    }


}