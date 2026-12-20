using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class WebcamFeed : MonoBehaviour
{
    private RawImage image;
    private WebCamTexture webcam;
    public WebCamTexture Webcam => webcam;

    private void OnEnable()
    {
        image = GetComponent<RawImage>();
        if (WebCamTexture.devices.Length == 0)
        {
            Debug.LogWarning("No webcam detected.");
            return;
        }
        webcam = new WebCamTexture();
        image.texture = webcam;
        webcam.Play();
    }

    private void OnDisable()
    {
        if (webcam == null) return;
        webcam.Stop();
        image.texture = null;
        Destroy(webcam);
        webcam = null;
    }

    private void Update()
    {
        if (webcam == null || webcam.width <= 16) return;
        var fitter = GetComponent<AspectRatioFitter>();
        if (fitter != null) fitter.aspectRatio = (float)webcam.width / webcam.height;
    }
}